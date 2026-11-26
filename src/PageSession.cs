using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace CodexOverture
{
    // One CDP connection to the Codex app page. Skin and menu scripts are also registered
    // for every later document load, so a page reload keeps them.
    internal sealed class PageSession : ISkinPage, IDisposable
    {
        private readonly AssetLibrary library;
        private readonly Dispatcher dispatcher;
        private CdpClient cdp;
        private string skinScriptId;
        // One skin update at a time: wallpaper transfers share one chunk buffer in the page, and
        // each update replaces the previous registered script.
        private readonly SemaphoreSlim skinTurn = new SemaphoreSlim(1, 1);
        private string menuScriptId;

        internal PageSession(AssetLibrary library, Dispatcher dispatcher)
        {
            this.library = library;
            this.dispatcher = dispatcher;
        }

        // Raised on the dispatcher thread.
        internal event Action<IDictionary<string, object>> MessageReceived;

        internal event Action Disconnected;

        internal CdpClient Cdp { get { return cdp; } }

        internal async Task AttachAsync(PageTarget target)
        {
            cdp = await CdpClient.ConnectAsync(new Uri(target.WebSocketUrl), TimeSpan.FromSeconds(5));
            cdp.EventReceived += OnCdpEvent;
            cdp.Closed += () => dispatcher.BeginInvoke(new Action(() =>
            {
                Action handler = Disconnected;
                if (handler != null) handler();
            }));
            cdp.Start();
            await cdp.SendAsync("Page.enable");
            await cdp.SendAsync("Runtime.enable");
            await cdp.SendAsync("Page.setBypassCSP", Param("enabled", true));
            await cdp.SendAsync("Runtime.addBinding", Param("name", PageScripts.BindingName));
        }

        public async Task ApplySkinAsync(Preferences preferences, bool evaluateNow)
        {
            await skinTurn.WaitAsync();
            try { await ApplySkinNowAsync(preferences, evaluateNow); }
            finally { skinTurn.Release(); }
        }

        private async Task ApplySkinNowAsync(Preferences preferences, bool evaluateNow)
        {
            string path = library.Resolve(preferences.Background, false);
            // A file over the limit (replaced by hand after it was chosen) shows Codex's own look; the
            // skin and the menu still go in, so another background can be picked.
            if (path != null && AssetLibrary.TooBig(path))
            {
                Log.Write("background over the size limit, not shown: " + path);
                path = null;
            }
            // The file itself is too big for a registered script: it is sent once into the page,
            // unchanged, and the script refers to it by key. After a reload skin.js asks again.
            string key = null;
            if (path != null)
            {
                key = IntroTransfer.WallpaperKey(preferences.Background, path);
                if (evaluateNow) await IntroTransfer.EnsureWallpaperAsync(cdp, path, key);
            }
            // A big file takes seconds to send. The strength or layout saved meanwhile (the slider
            // may be dragged during it) wins; a different background has its own update queued.
            Preferences latest = library.Load();
            double strength = preferences.Strength;
            string layout = preferences.Layout;
            if (string.Equals(latest.Background, preferences.Background, StringComparison.OrdinalIgnoreCase))
            {
                strength = latest.Strength;
                layout = latest.Layout;
            }
            bool video = path != null && AssetLibrary.IsVideo(path);
            Dictionary<string, object> config = PageScripts.SkinConfig(key, video, strength, layout,
                video ? Mp4Info.VideoEnd(path) : 0);
            skinScriptId = await InstallAsync(skinScriptId, PageScripts.Build("skin.js", config), evaluateNow);
        }

        internal async Task InstallMenuAsync()
        {
            menuScriptId = await InstallAsync(menuScriptId, PageScripts.Build("menu.js", new Dictionary<string, object>()), true);
        }

        public Task SendMenuStateAsync(object state)
        {
            return cdp.EvaluateAsync("window.__overture && window.__overture.menu && window.__overture.menu.setState(" +
                Json.Write(state) + ")");
        }

        public Task SendPreviewAsync(string id, string dataUrl)
        {
            return cdp.EvaluateAsync("window.__overture && window.__overture.menu && window.__overture.menu.setPreview(" +
                Json.Write(id) + "," + Json.Write(dataUrl) + ")");
        }

        public async Task SendVideoAsync(string id, string videoPath)
        {
            if (videoPath != null) await IntroTransfer.SendAsync(cdp, videoPath, IntroTransfer.PreviewVideoVariable);
            else await cdp.EvaluateAsync("window." + IntroTransfer.PreviewVideoVariable + "=null;true");
            await cdp.EvaluateAsync("window.__overture && window.__overture.menu && window.__overture.menu.setVideo(" +
                Json.Write(id) + ")");
        }

        public void Dispose()
        {
            if (cdp != null) cdp.Dispose();
        }

        private async Task<string> InstallAsync(string previousId, string script, bool evaluateNow)
        {
            string source = PageScripts.WhenReady(script);
            if (previousId != null)
            {
                try { await cdp.SendAsync("Page.removeScriptToEvaluateOnNewDocument", Param("identifier", previousId)); }
                catch (CdpException) { }
            }
            IDictionary<string, object> added = await cdp.SendAsync("Page.addScriptToEvaluateOnNewDocument", Param("source", source));
            if (evaluateNow) await cdp.EvaluateAsync(source, TimeSpan.FromSeconds(20));
            return Json.Str(added, "identifier");
        }

        private void OnCdpEvent(string method, IDictionary<string, object> parameters)
        {
            if (method != "Runtime.bindingCalled" || Json.Str(parameters, "name") != PageScripts.BindingName) return;
            IDictionary<string, object> message;
            try { message = Json.ReadObject(Json.Str(parameters, "payload") ?? ""); }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            dispatcher.BeginInvoke(new Action(() =>
            {
                Action<IDictionary<string, object>> handler = MessageReceived;
                if (handler != null) handler(message);
            }));
        }

        private static Dictionary<string, object> Param(string key, object value)
        {
            return new Dictionary<string, object> { { key, value } };
        }
    }
}

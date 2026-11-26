using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

namespace CodexOverture
{
    internal sealed class PageTarget
    {
        internal PageTarget(string id, string url, string webSocketUrl)
        {
            Id = id;
            Url = url;
            WebSocketUrl = webSocketUrl;
        }

        internal string Id { get; private set; }
        internal string Url { get; private set; }
        internal string WebSocketUrl { get; private set; }
    }

    internal static class CdpTargets
    {
        internal static string FetchList(int port, int timeoutMs)
        {
            var request = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/json/list");
            request.Proxy = null;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }

        // Only app:// pages served on our loopback port count as Codex. The remembered id
        // keeps a reconnect on the same window; otherwise the main window's page wins.
        // mainOnly leaves out the auxiliary windows: attaching to one (the overlay can be listed
        // before the main window at startup) would keep the skin off the main window for good.
        internal static PageTarget SelectAppPage(string listJson, int port, string preferredId, bool mainOnly = false)
        {
            object[] items;
            try { items = Json.Read(listJson) as object[]; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
            if (items == null) return null;

            string prefix = "ws://127.0.0.1:" + port + "/devtools/page/";
            var pages = new List<PageTarget>();
            foreach (IDictionary<string, object> item in items.OfType<IDictionary<string, object>>())
            {
                string url = Json.Str(item, "url") ?? "";
                string socket = Json.Str(item, "webSocketDebuggerUrl") ?? "";
                if (Json.Str(item, "type") != "page"
                    || !url.StartsWith("app://", StringComparison.OrdinalIgnoreCase)
                    || !socket.StartsWith(prefix, StringComparison.Ordinal))
                    continue;
                pages.Add(new PageTarget(Json.Str(item, "id"), url, socket));
            }
            if (pages.Count == 0) return null;
            // Auxiliary windows (the avatar overlay) load the same page with an initialRoute query.
            Func<PageTarget, bool> main = page => page.Url.IndexOf("initialRoute=", StringComparison.OrdinalIgnoreCase) < 0;
            if (mainOnly) pages = pages.Where(main).ToList();
            if (pages.Count == 0) return null;
            return pages.FirstOrDefault(page => page.Id == preferredId)
                ?? pages.FirstOrDefault(main)
                ?? pages[0];
        }
    }
}

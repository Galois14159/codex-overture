using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CodexOverture
{
    // Page scripts live in src/page/*.js and are embedded as resources. Each file is an
    // immediately invoked function whose argument is the __CONFIG__ placeholder.
    internal static class PageScripts
    {
        internal const string BindingName = "__overtureHost";
        private const string Placeholder = "__CONFIG__";

        // A line "/* include other.js */" is replaced by that script, so shared code lives once.
        private const string IncludeStart = "/* include ";
        private const string IncludeEnd = " */";

        internal static string Build(string name, object config)
        {
            string source = Load(name);
            for (int start = source.IndexOf(IncludeStart, StringComparison.Ordinal); start >= 0;
                start = source.IndexOf(IncludeStart, start, StringComparison.Ordinal))
            {
                int end = source.IndexOf(IncludeEnd, start + IncludeStart.Length, StringComparison.Ordinal);
                if (end < 0) break;
                string included = Load(source.Substring(start + IncludeStart.Length, end - start - IncludeStart.Length));
                source = source.Substring(0, start) + included + source.Substring(end + IncludeEnd.Length);
                start += included.Length;
            }
            int at = source.LastIndexOf(Placeholder, StringComparison.Ordinal);
            if (at < 0) throw new InvalidOperationException("Page script " + name + " has no config placeholder.");
            return source.Substring(0, at) + Json.Write(config) + source.Substring(at + Placeholder.Length);
        }

        // Scripts registered for new documents run before <body> exists, and in every frame:
        // Codex briefly adds an about:blank iframe as its UI mounts, where the skin would ask
        // for its file again and the host would re-apply the skin in the page. Only the top
        // frame runs them.
        internal static string WhenReady(string script)
        {
            return "(function(){if(window!==window.top)return;var run=function(){" + script + "};" +
                "if(document.body)run();else document.addEventListener('DOMContentLoaded',run,{once:true});})();";
        }

        // backgroundKey names the background file already sent into the page (see
        // IntroTransfer.EnsureWallpaperAsync); null means Codex's own look.
        // videoEnd: when a video background's last frame ends, in seconds (0 when unknown), for the
        // seamless loop in seamless.js.
        internal static Dictionary<string, object> SkinConfig(string backgroundKey, bool video, double strength, string layout,
            double videoEnd = 0)
        {
            return new Dictionary<string, object>
            {
                { "background", backgroundKey },
                { "video", video },
                { "strength", strength },
                { "layout", layout },
                { "videoEnd", videoEnd }
            };
        }

        internal static Dictionary<string, object> SplashConfig(TimeSpan? loopStart, double videoEnd)
        {
            return new Dictionary<string, object>
            {
                { "loopStart", loopStart.HasValue ? (object)loopStart.Value.TotalSeconds : null },
                { "videoEnd", videoEnd },
                { "readyTimeoutMs", 90000 },
                { "fadeMs", 320 }
            };
        }

        private static string Load(string name)
        {
            using (Stream stream = typeof(PageScripts).Assembly.GetManifestResourceStream("CodexOverture.page." + name))
            {
                if (stream == null) throw new InvalidOperationException("Missing page script " + name + ".");
                using (var reader = new StreamReader(stream, Encoding.UTF8)) return reader.ReadToEnd();
            }
        }
    }
}

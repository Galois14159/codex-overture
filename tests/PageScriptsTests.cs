using System;
using System.Collections.Generic;

namespace CodexOverture.Tests
{
    internal static class PageScriptsTests
    {
        [Test]
        private static void BuildInsertsConfigAsJson()
        {
            string script = PageScripts.Build("skin.js", PageScripts.SkinConfig("backgrounds/sea.png|1", false, 0.25, Preferences.CardLayout));
            Assert.True(script.IndexOf("__CONFIG__", StringComparison.Ordinal) < 0, "placeholder replaced");
            Assert.True(script.Contains("\"strength\":0.25"), "strength serialized");
            Assert.True(script.Contains("\"background\":\"backgrounds/sea.png|1\""), "background serialized");
        }

        [Test]
        private static void BuildEscapesHostileText()
        {
            var config = new Dictionary<string, object> { { "background", "\"</style><script>" }, { "strength", 1 } };
            string script = PageScripts.Build("skin.js", config);
            Assert.True(!script.Contains("\"</style><script>\""), "quotes and tags are escaped");
        }

        [Test]
        private static void WhenReadyDefersUntilTheDocumentHasABody()
        {
            string wrapped = PageScripts.WhenReady("doIt();");
            Assert.True(wrapped.Contains("doIt();") && wrapped.Contains("DOMContentLoaded"), "wrapper");
        }

        [Test]
        private static void RegisteredScriptsSkipChildFrames()
        {
            Assert.True(PageScripts.WhenReady("doIt();").StartsWith("(function(){if(window!==window.top)return;", StringComparison.Ordinal), "top frame only");
        }

        [Test]
        private static void SharedLoopCodeIsIncluded()
        {
            foreach (string name in new[] { "splash.js", "skin.js" })
            {
                string script = PageScripts.Build(name, new Dictionary<string, object>());
                Assert.True(script.Contains("function seamlessLoop(first, second, options)"), name + " includes seamless.js");
                Assert.True(!script.Contains("/* include "), name + " has no include marker left");
            }
        }

        [Test]
        private static void EscapeSkipsTheIntro()
        {
            string script = PageScripts.Build("splash.js", PageScripts.SplashConfig(null, 0));
            Assert.True(script.Contains("event.key === 'Escape'") && script.Contains("fade('skipped')"), "escape fades the intro");
        }

        [Test]
        private static void LoopConfigsCarryTheVideoEnd()
        {
            Assert.True(PageScripts.Build("splash.js", PageScripts.SplashConfig(TimeSpan.FromSeconds(2), 4.8)).Contains("\"videoEnd\":4.8"), "intro");
            Assert.True(PageScripts.Build("skin.js", PageScripts.SkinConfig("k", true, 0.5, Preferences.CardLayout, 20)).Contains("\"videoEnd\":20"), "background");
        }

        [Test]
        private static void TheMenuUsesNoBrowserTooltips()
        {
            string script = PageScripts.Build("menu.js", new Dictionary<string, object>());
            Assert.True(!System.Text.RegularExpressions.Regex.IsMatch(script, @"\.title\s*=|['""]title['""]"), "no title attributes");
        }

        [Test]
        private static void UnknownScriptThrows()
        {
            Assert.Throws<InvalidOperationException>(() => PageScripts.Build("missing.js", null));
        }
    }
}

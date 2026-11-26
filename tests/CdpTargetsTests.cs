namespace CodexOverture.Tests
{
    internal static class CdpTargetsTests
    {
        private const string List = @"[
 {""id"":""DEV"",""type"":""page"",""url"":""devtools://devtools/bundled/inspector.html"",""webSocketDebuggerUrl"":""ws://127.0.0.1:9347/devtools/page/DEV""},
 {""id"":""SW"",""type"":""service_worker"",""url"":""app://codex/sw.js"",""webSocketDebuggerUrl"":""ws://127.0.0.1:9347/devtools/page/SW""},
 {""id"":""MAIN"",""type"":""page"",""url"":""app://codex/index.html"",""webSocketDebuggerUrl"":""ws://127.0.0.1:9347/devtools/page/MAIN""},
 {""id"":""OTHER"",""type"":""page"",""url"":""app://codex/overlay.html"",""webSocketDebuggerUrl"":""ws://127.0.0.1:9347/devtools/page/OTHER""}
]";

        [Test]
        private static void SelectsFirstAppPage()
        {
            PageTarget target = CdpTargets.SelectAppPage(List, 9347, null);
            Assert.Equal("MAIN", target.Id, "id");
            Assert.Equal("app://codex/index.html", target.Url, "url");
            Assert.Equal("ws://127.0.0.1:9347/devtools/page/MAIN", target.WebSocketUrl, "socket");
        }

        [Test]
        private static void SkipsAuxiliaryWindowPages()
        {
            const string list = @"[
 {""id"":""OVERLAY"",""type"":""page"",""url"":""app://-/index.html?initialRoute=%2Favatar-overlay"",""webSocketDebuggerUrl"":""ws://127.0.0.1:9347/devtools/page/OVERLAY""},
 {""id"":""MAIN"",""type"":""page"",""url"":""app://-/index.html"",""webSocketDebuggerUrl"":""ws://127.0.0.1:9347/devtools/page/MAIN""}
]";
            Assert.Equal("MAIN", CdpTargets.SelectAppPage(list, 9347, null).Id, "main window page");
        }

        [Test]
        private static void TheLauncherWaitsForTheMainWindowPage()
        {
            const string overlayOnly = @"[
 {""id"":""OVERLAY"",""type"":""page"",""url"":""app://-/index.html?initialRoute=%2Favatar-overlay"",""webSocketDebuggerUrl"":""ws://127.0.0.1:9347/devtools/page/OVERLAY""}
]";
            Assert.True(CdpTargets.SelectAppPage(overlayOnly, 9347, null, true) == null, "no attach to the overlay");
            Assert.Equal("OVERLAY", CdpTargets.SelectAppPage(overlayOnly, 9347, null).Id, "still counts as Codex with CDP");
            Assert.True(CdpTargets.SelectAppPage(overlayOnly, 9347, "OVERLAY", true) == null, "not even when remembered");
        }

        [Test]
        private static void PrefersTheRememberedTarget()
        {
            Assert.Equal("OTHER", CdpTargets.SelectAppPage(List, 9347, "OTHER").Id, "id");
        }

        [Test]
        private static void RejectsOtherPortsAndHosts()
        {
            Assert.True(CdpTargets.SelectAppPage(List, 9341, null) == null, "wrong port");
            Assert.True(CdpTargets.SelectAppPage(List.Replace("127.0.0.1", "192.168.1.5"), 9347, null) == null, "remote host");
        }

        [Test]
        private static void InvalidListGivesNull()
        {
            Assert.True(CdpTargets.SelectAppPage("not json", 9347, null) == null, "garbage");
            Assert.True(CdpTargets.SelectAppPage("{}", 9347, null) == null, "object instead of array");
        }
    }
}

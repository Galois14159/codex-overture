# Codex Overture

给 Windows 上的 Codex 桌面版（Microsoft Store 版）加一段有声开场动画和自定义背景。

从「Codex Overture」入口打开 Codex 时，程序会：

- 在 Codex 加载的这段时间播放你选的开场视频，播完后无缝循环结尾的一段，直到 Codex 界面准备好再淡出；想跳过时按 Esc；
- 在 Codex 界面下面铺一张图片或一段循环视频作为背景，只铺中间的聊天区，或者铺满整个窗口；
- 在 Codex 左侧图标栏加一个「皮肤」按钮，导入、切换、管理背景和开场动画。

不修改 Codex 的安装文件，不注册开机启动，也不需要管理员权限。

https://github.com/user-attachments/assets/4225ed6a-27f6-4edd-a37b-6bd1e3de7ea4

> 演示视频中的龙娘开场动画和背景视频来自 [wynneceles/ai-boot-animations](https://github.com/wynneceles/ai-boot-animations)，原样使用，按 [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.zh-hans) 授权；角色形象的著作权归原设计者。Codex Overture 本身不附带任何素材。

![铺满整个窗口的背景和打开的「皮肤」菜单](docs/images/screenshot.jpg)

## 特点

- **开场和背景都用你自己的素材**：一个工具同时管开场动画和背景，图片、视频都行，原样显示，不缩放、不重新压缩。
- **有声开场，在 Codex 里面播放**：开场是你自己的 MP4，带声音，直接在 Codex 页面里播放，不是另开一个窗口盖在上面。
- **按帧设置循环起点，循环无缝**：Codex 没加载完时，开场从你指定的那一帧循环到结尾；调整时能看到这一帧的画面。接缝处没有停顿，普通方式导出的 MP4 即可。
- **像 Codex 自带的功能**：「皮肤」按钮放在 Codex 左侧图标栏里，菜单用 Codex 自己的颜色、图标和明暗模式，拖动排序的手感和 Codex 拖动对话一致，鼠标停在素材上就能预览。
- **背景在界面下面，不挡字**：可以只铺中间的聊天区，也可以铺满整个窗口；每张背景的深浅单独保存。
- **小、零依赖**：压缩包约 265 KB，程序约 390 KB（其中约 180 KB 是图标）；只用 Windows 自带的 .NET Framework，不需要安装 Node.js、Python 或其他运行环境。

> ⚠️ **安全提示**：从「Codex Overture」打开 Codex 时，Codex 会开启一个只对本机开放的调试端口（`127.0.0.1:9347`），程序靠它把开场和皮肤放进 Codex 页面。Codex 运行期间，这台电脑上的其他程序也能通过这个端口控制 Codex，而 Codex 能执行命令。外部网络连不上这个端口。请只在自己的电脑上使用。

非官方项目，与 OpenAI 无关。Codex 是 OpenAI 的商标。

## 安装和使用

需要 Windows 10 或 11，以及从 Microsoft Store 安装的 Codex。

1. 在 Releases 页面下载 `Codex Overture.zip`。从网上下载的压缩包，先右键 →「属性」→ 勾选「解除锁定」，再解压。
2. 解压到一个固定的文件夹，双击里面的 `Codex Overture.exe`。桌面和开始菜单会出现「Codex Overture」快捷方式。如果 Windows 提示「已保护你的电脑」，点「更多信息」→「仍要运行」。
3. 以后从「Codex Overture」打开 Codex。可以右键它 →「固定到任务栏」。从原来的 Codex 图标打开的是原版 Codex，没有开场和皮肤。
4. 点 Codex 左侧图标栏里设置齿轮上方的调色板图标，打开「皮肤」菜单，导入自己的图片和视频。程序不自带任何素材。

Codex 已经从原来的图标打开时点「Codex Overture」，程序会提示你从托盘退出 Codex，检测到退出后自动带着皮肤重新打开。程序不会强制结束 Codex。

## 皮肤菜单

菜单分「背景」和「开场动画」两个标签，外观跟随 Codex 自己的下拉菜单和明暗模式。

- **选择**：点一行即选中。「无」表示不用背景或不播开场。
- **导入**：列表最后一行「+ 导入背景」或「+ 导入开场动画」。导入的文件会复制到程序文件夹的 `data` 里，原文件可以随便移动或删除。
- **改名、删除**：鼠标停在一行上时右侧出现图标。改名时按回车或点别处保存，按 Esc 取消；删除要再点一次确认。
- **排序**：按住一行上下拖动。新导入的排在最后，改名不会改变位置。
- **预览**：鼠标停在素材上，旁边显示缩略图，视频会静音循环播放。背景只预览没选中的（选中的已经铺在界面上了），开场动画每一个都能预览。
- **铺满方式**：「聊天区」只铺中间的聊天卡片；「窗口」铺满整个窗口。
- **背景深浅**：0% 看不到背景，100% 完全不透明。每张背景单独保存。
- **循环起点**：开场动画从哪一帧开始循环到结尾，0 表示不循环、播完停在最后一帧。每个开场单独保存，调整时右侧显示这一帧的画面。

## 素材要求

| | 背景 | 开场动画 |
| --- | --- | --- |
| 格式 | PNG、JPG 图片，或 MP4 视频（静音循环） | MP4（推荐 H.264 视频 + AAC 音频） |
| 大小 | 单个不超过 128 MB | 单个不超过 128 MB |
| 时长 | 视频不超过 30 秒 | 不超过 30 秒 |
| 推荐尺寸 | 图片：和屏幕一样或更大，例如 1920×1080、2560×1440、2560×1600、3840×2160<br>视频：1920×1080 | 1920×1080；高分屏可以用 2560×1440 |
| 推荐帧率 | 视频 24 或 30 帧 | 30 帧，60 帧也可以 |
| 推荐比例 | 和屏幕相同（常见 16:9 或 16:10） | 16:9 |

素材原样显示，不缩放、不重新压缩。超过推荐值不会被拒绝，只是文件更大、更耗显卡和 CPU，清晰度也不会再明显提高。

视频推荐 H.264 编码。HEVC（H.265）的视频 Codex 也能播放，但 Windows 没装 HEVC 扩展时程序读不出它的首帧：启动时的遮罩是纯黑的，菜单里的预览直接播放视频。

常见的屏幕分辨率是 1920×1080，其次是 2560×1440；笔记本常见 16:10 的 2560×1600 等，高分屏笔记本和 4K 显示器是 3840×2160 左右。不确定时，在「设置」→「系统」→「屏幕」→「显示分辨率」里查看。

- **开场**：Codex 冷启动通常要几十秒，开场播完时界面可能还没好，所以结尾最好设计一段能首尾相接的画面，再在菜单里设好循环起点。循环是无缝的，普通方式导出的 MP4 即可，不需要特殊的编码参数。开场完整显示、不裁切，比例和窗口不同时上下或两侧留黑边。开场播放时 Codex 也在加载，帧率越高越占 CPU，一般 30 帧就够流畅。
- **视频背景**：建议 10 到 30 秒、首尾相接、画面变化柔和，1920×1080、24 或 30 帧即可。和图片一样等比铺满、裁掉多出的边缘。它在 Codex 窗口可见时一直播放，主要由显卡解码和合成，会持续占用一部分显卡（实测 1080p 30 帧时约两三成），笔记本上风扇可能因此常转；Codex 最小化或缩到托盘时自动暂停。在意耗电和风扇声时，用图片背景，平时的开销和原版 Codex 相当。
- **图片背景**：等比放大铺满，比例和区域不同时会裁掉边缘，重点内容放在画面中间。

## 数据、更新和卸载

- 设置和导入的素材都在程序文件夹里的 `data` 子文件夹：`data\settings.json`、`data\backgrounds`、`data\intros`，以及程序自动生成的视频首帧图 `data\cache`（可以随时删除，需要时会重新生成）。备份或换电脑时，把整个程序文件夹拷走即可。
- **更新**：先从托盘退出 Codex，把新版压缩包解压到原来的文件夹并替换同名文件。发布包里没有 `data` 文件夹，素材和设置不受影响。
- **卸载**：双击 `卸载 Codex Overture.cmd` 删除快捷方式，然后删除整个程序文件夹。固定到任务栏的图标要自己右键「从任务栏取消固定」。

## 从源码构建

只用 Windows 自带的 .NET Framework 4.8 编译器（C# 5），不需要安装 Visual Studio。运行测试还需要 Node.js：检查页面脚本语法；装了 Edge 时，还会在无头 Edge（和 Codex 同一个浏览器内核）里实际操作一遍菜单。

    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1            # 生成 Codex Overture.exe
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test      # 运行单元测试
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Package   # 生成 dist\Codex Overture.zip

### 项目结构

- `src/*.cs`：启动器（`Launcher`）、Codex 进程与窗口（`CodexApp`）、CDP 客户端（`CdpClient`、`CdpTargets`）、页面连接（`PageSession`）、把文件传进页面（`IntroTransfer`）、组装页面脚本（`PageScripts`）、菜单请求（`MenuController`）、素材与设置（`AssetLibrary`）、MP4 时长和帧（`Mp4Info`）、首帧图与遮罩（`PosterMaker`、`CoverWindow`）、菜单缩略图（`Thumbnails`）、快捷方式（`Setup`）、提示退出 Codex 的对话框（`QuitPrompt`）、版本信息（`AssemblyInfo`）、开发用诊断（`Diagnostics`）。
- `src/page/*.js`：注入 Codex 页面的脚本，构建时作为资源嵌进 exe。`skin.js` 背景，`menu.js` 菜单，`splash.js` 开场，`seamless.js` 无缝循环（由 `/* include seamless.js */` 并进 `skin.js` 和 `splash.js`）。
- `tests/`：单元测试、测试用的示例视频，以及在无头 Edge 里操作菜单的冒烟测试 `menu-smoke.js`。
- `docs/images/`：README 里的截图。
- `src/app.ico`：程序和快捷方式的图标，构建时编进 exe。
- `package/`：打包时放进压缩包的使用说明和卸载脚本。

### 工作原理

- **启动**：用 `IApplicationActivationManager::ActivateApplication` 带 `--remote-debugging-address=127.0.0.1 --remote-debugging-port=9347` 启动商店版 Codex，再通过 Chrome DevTools Protocol 连接它的页面。样式和菜单用 `Page.addScriptToEvaluateOnNewDocument` 注册，页面刷新后自动恢复；菜单操作通过 `Runtime.addBinding` 回传给程序，文件选择、复制和设置读写都在程序里完成。
- **开场**：在 Codex 页面里用 `<video>` 播放，由 Codex 自带的 Chromium 解码。连上页面之前，用一个跟随 Codex 窗口的原生窗口显示开场首帧，盖住 Codex 的加载画面。
- **无缝循环**：两个 `<video>` 放同一个文件，一个播放，另一个停在循环起点、提前解码好；播到最后一帧时，在这一帧该结束的那次绘制里换过去，接缝处不需要跳转，也不依赖关键帧位置。
- **素材传输**：页面拿不到本地文件，视频和图片由程序分块传进页面，拼成 Blob URL 使用。
- **循环起点**：按帧保存，帧时间从 MP4 的 `stts`、`ctts`、`elst` 读出，不需要解码。

### 诊断

`Codex Overture.exe --diag <名字>`，结果写到 `%TEMP%\CodexOverture-diag.txt`：`launch`（带调试端口冷启动并记录时间线）、`shot`（截图）、`menu`（注入菜单并截图）、`splash`（播放当前开场动画）、`cover`（显示首帧遮罩 3 秒）。运行日志在 `%TEMP%\CodexOverture.log`。

## 许可

本项目以 MIT 许可证发布，见 `LICENSE`。

部分页面选择器和视频传输方式参考了 Terra Skin Studio（MIT 许可），许可全文见 `THIRD_PARTY_NOTICES.txt`。

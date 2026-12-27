# Goo desktop app: where the experiment stands

It started in [PR 124](https://github.com/SuperJMN/DotnetDeployer.Fleet/pull/124). For now, releases carry it next to the Avalonia app, which is still the main one. To stop releasing it, remove `GooDesktop` and `GooAndroid` from `deployer.yaml`: if one of their packages cannot be generated, nothing is released.

This refers to Goo 0.34.3 and Goo.Widgets 0.25.0.

## What works

`src/DotnetDeployer.Fleet.GooApp`, opened by `GooDesktop` and `GooAndroid`, covers sign in, projects, jobs, the job page with its live log, workers, secrets and settings, in light and dark. It was tried on Linux with Wayland and software Vulkan, with sample data.

Not tried: a real GPU, Windows, macOS, the file dialogs, and starting a deploy or package build that succeeds.

The layout adapts to the window, down to 360 × 360. `Viewport` holds the breakpoints: below 760 the sections move to the bottom, below 980 the rail loses its labels, and rows stack in two lines when their page has no room for columns. Where the panels of the job page do not fit, the log gets its own tab. A page keeps its state when the window is resized. It was checked at 360 × 640, 412 × 892, 800 × 600, 892 × 412, 960 × 540 and 1240 × 800.

**Remote and keyboard.** Arrows move the focus with Goo's directional navigation, Enter or OK opens, and Back returns to the previous page with the focus on the row it was opened from. Widgets of Goo keep up and down for themselves in text fields, combo boxes and menu buttons, which would trap a remote, so `Shell` sees those keys first. The log and the job overview have nothing to focus, so `ArrowScroll` lets the arrows scroll them.

## What is missing

- **Android.** `GooAndroid` runs on a TCL Smart TV Pro (Android 14, 32-bit, Mali-G52) with sample data and keys sent over ADB. It uses about 200 MB. The physical remote has not been tried there.
- **Goo APK of release 1.0.1.** It closes when opened, because it was built before the fix in [PR 129](https://github.com/SuperJMN/DotnetDeployer.Fleet/pull/129). Use a later release.
- **Phones without Vulkan 1.3.** Since 0.34.3 Goo draws them with the CPU instead of closing, and scrolling is jerky. On Adreno GPUs the app brings its own driver, Turnip, and draws with the GPU: see [`native/README.md`](../src/DotnetDeployer.Fleet.GooAndroid/native/README.md). Tried on a Xiaomi 12T Pro (Android 15, Adreno 730), whose own driver only has Vulkan 1.1: scrolling looks smooth there, though nobody measured it. Goo has no public way to choose the driver, which was suggested in [goo#1163](https://github.com/obselate/goo/issues/1163). Phones with other GPUs still use the CPU.
- **Black bars on the TV.** Partial redraws left black bars next to whatever changed, and scrolling left a black line. `Design/TileRedraw.cs` avoids both from inside Goo, which has no public option: it redraws whole tiles and keeps their contents, and turns off the copies Goo makes when scrolling. Tried on the TV on 2026-12-27, dark and light, without bars. Goo 0.34.3 still needs it: without it the bars come back.
- **Speed on the TV.** Moving the focus or opening a menu takes 0.05 to 0.07 s. A change that covers most of the window, such as opening a page, takes about half a second, and so do some key presses in Settings. The cause is unknown.
- **Slow start on the TV.** The window appears after 3.3 s, stays black until 6.7 s and shows the projects after 10 s.
- **Keyboard on the TV.** It covers the password field when signing in.
- **Explanation screen on the TV.** After a crash, `StartActivity` does not show which button has the focus.
- **Lost focus.** Seen once on the TV: a job ended while its ⋮ button had the focus, the list moved and the focus disappeared. OK did nothing and Back closed the app. Not reproduced.
- **Initial focus.** Opening the app focuses nothing until the first key.

## Requests filed with Goo

Goo 0.34.2 includes the six filed in its own repository. The adaptive shell is still open.

| Request | Issue |
|---|---|
| Content that depends on its container's width | [goo#1128](https://github.com/obselate/goo/issues/1128) |
| Arrow keys that move focus by position | [goo#1129](https://github.com/obselate/goo/issues/1129) |
| The remote's OK button | [goo#1130](https://github.com/obselate/goo/issues/1130) |
| Back as navigation | [goo#1131](https://github.com/obselate/goo/issues/1131) |
| 32-bit Android | [goo#1132](https://github.com/obselate/goo/issues/1132) |
| MCP for Android apps | [goo#1133](https://github.com/obselate/goo/issues/1133) |
| Adaptive shell and master-detail | [goo-widgets#321](https://github.com/obselate/goo-widgets/issues/321) |

## Next steps

1. On the TV, keep the password field above the keyboard and find out why start-up and full redraws are slow.
2. Try it on a real phone, with and without Vulkan 1.3.

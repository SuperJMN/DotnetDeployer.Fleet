# Goo desktop app: where the experiment stands

Resumed on 2026-12-23 and kept on the branch `claude/project-thread-t0u7cj` ([PR 124](https://github.com/SuperJMN/DotnetDeployer.Fleet/pull/124)). The Avalonia app is still the one that is released.

This refers to Goo 0.34.2 and Goo.Widgets 0.25.0.

## What works

`src/DotnetDeployer.Fleet.GooApp`, opened by `GooDesktop` and `GooAndroid`, covers sign in, projects, jobs, the job page with its live log, workers, secrets and settings, in light and dark. It was tried on Linux with Wayland and software Vulkan, with sample data.

Not tried: a real GPU, Windows, macOS, the file dialogs, and a deploy or package build that succeeds.

The layout adapts to the window, down to 360 × 360. `Viewport` holds the breakpoints: below 760 the sections move to the bottom, below 980 the rail loses its labels, and rows stack in two lines when their page has no room for columns. Where the panels of the job page do not fit, the log gets its own tab. A page keeps its state when the window is resized. It was checked at 360 × 640, 412 × 892, 800 × 600, 892 × 412, 960 × 540 and 1240 × 800.

**Remote and keyboard.** Arrows move the focus with Goo's directional navigation, Enter or OK opens, and Back returns to the previous page with the focus on the row it was opened from. Widgets of Goo keep up and down for themselves in text fields, combo boxes and menu buttons, which would trap a remote, so `Shell` sees those keys first. The log and the job overview have nothing to focus, so `ArrowScroll` lets the arrows scroll them.

## What is missing

- **Android.** `GooAndroid` runs on a TCL Smart TV Pro (Android 14, 32-bit, Mali-G52) with sample data and keys sent over ADB. It starts in about 3.5 s and uses about 200 MB. The physical remote has not been tried there.
- **Phones without Vulkan 1.3.** Goo does not start on them, even on a recent Android. A Xiaomi 12T Pro (Android 15, Adreno 730) only offers Vulkan 1.1. The app shows the reason in its first screen. It works on an emulated phone with Android 15 and Vulkan 1.3.
- **Black bars on the TV.** Partial redraws left black bars next to whatever changed. Redrawing the whole window removes them, but each frame then takes over half a second on that GPU. `Design/TileRedraw.cs` redraws only the tiles that change and keeps their contents, by replacing a Vulkan function inside Goo, which has no public option. It has not been tried on the TV yet, nor reported.
- **Slow full redraws on the TV.** Any change that covers most of the window, such as opening a page, still costs that half second.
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

1. Check on the TV that `TileRedraw` removes the bars and that moving the focus is quick.
2. Try it on a real phone with Vulkan 1.3.

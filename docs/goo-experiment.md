# Goo desktop app: where the experiment stands

Resumed on 2026-12-23 and kept on the branch `claude/project-thread-t0u7cj` ([PR 124](https://github.com/SuperJMN/DotnetDeployer.Fleet/pull/124)). The Avalonia app is still the one that is released.

This refers to Goo 0.34.1 and Goo.Widgets 0.25.0. Goo 0.34.2 announces the features asked for below except the adaptive shell, and was not on NuGet yet on 2026-12-23.

## What works

`src/DotnetDeployer.Fleet.GooApp`, opened by `GooDesktop` and `GooAndroid`, covers sign in, projects, jobs, the job page with its live log, workers, secrets and settings, in light and dark. It was tried on Linux with Wayland and software Vulkan, with sample data.

Not tried: a real GPU, Windows, macOS, the file dialogs, and a deploy or package build that succeeds.

The layout adapts to the window, down to 360 × 360. `Viewport` holds the breakpoints: below 760 the sections move to the bottom, below 980 the rail loses its labels, and rows stack in two lines when their page has no room for columns. Where the panels of the job page do not fit, the log gets its own tab. A page keeps its state when the window is resized. It was checked at 360 × 640, 412 × 892, 800 × 600, 892 × 412, 960 × 540 and 1240 × 800.

## What is missing

- **Arrow keys and TV remote.** Arrows do not move focus between controls. From reading the packages, on Android Goo ignores the remote's centre button and Back only closes overlays. This was not run on Android.
- **Android TV.** `GooAndroid` builds for `arm64-v8a` and `x86_64` but has not been run yet. Goo needs Android 13, Vulkan 1.3 and a 64-bit system. The TV that was checked has Android 14 and Vulkan 1.3 but runs only 32-bit apps, so Goo cannot run on it.

## Requests filed with Goo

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

1. Update to Goo 0.34.2 when it reaches NuGet.
2. Add arrow-key focus with Goo's own directional navigation, and remember the focus of each page.
3. Add `android-arm` to `GooAndroid` and try it on the TV.

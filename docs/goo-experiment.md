# Goo desktop app: where the experiment stands

Paused on 2026-12-22 and kept on the branch `claude/project-thread-t0u7cj` ([PR 124](https://github.com/SuperJMN/DotnetDeployer.Fleet/pull/124)). The Avalonia app is still the one that is released.

This refers to Goo 0.34.1 and Goo.Widgets 0.25.0. Check their changelogs before picking it up again.

## What works

`src/DotnetDeployer.Fleet.GooDesktop` covers sign in, projects, jobs, the job page with its live log, workers, secrets and settings, in light and dark. It was tried on Linux with Wayland and software Vulkan, with sample data.

Not tried: a real GPU, Windows, macOS, the file dialogs, and a deploy or package build that succeeds.

## What is missing

- **Responsive layout.** Only the navigation narrows, below 980, and the window cannot go below 760 × 520. At 960 × 540 the project list looks right. At 412 × 892 Projects, Jobs and the job page break.
- **Arrow keys and TV remote.** Arrows do not move focus between controls. From reading the packages, on Android Goo ignores the remote's centre button and Back only closes overlays. This was not run on Android.
- **Android TV.** There is no Android project yet. Goo needs Android 13, Vulkan 1.3 and a 64-bit system. The TV that was checked has Android 14 and Vulkan 1.3 but runs only 32-bit apps, so Goo cannot run on it.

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

1. Review those issues and update the Goo packages.
2. Make the app responsive: sections at the bottom on narrow windows, as Zafiro's `ShellView` does, and stacked rows in Projects, Jobs and the job page.
3. Add arrow-key focus and remember the focus of each page. A trial with 14 buttons worked with Goo's public API: give each control an `ElementHandle`, handle `OnKeyDown` at the root, and focus the nearest `BorderBox` in the arrow's direction. Virtual lists need more work, because hidden rows are not mounted.
4. Create the Android project and try it on a 64-bit phone. A 32-bit TV has to wait for goo#1132.

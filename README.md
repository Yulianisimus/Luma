# Luma

Lightweight, minimalist media player for Windows supporting **Video**, **Audio**, and **Photo** formats. Built with WPF, C# (.NET), and `libmpv`.

## Features
- **All-in-One Media Support:** Plays video, audio, and images with adaptive UI modes for each media type.
- **Explorer-Synced Order:** Automatically matches the exact file sorting order of your Windows Explorer folder.
- **Customizable HUD:** Adjustable accent colors, panel opacity, auto-hide timer, seek step, and per-mode UI toggles.
- **Mouse Wheel Control:** Scroll over the player to change the volume in video and audio (5% per step), or to zoom in photo mode.
- **Shuffle & Repeat Hotkeys:** Press **S** to toggle Shuffle (audio) and **R** to toggle Repeat. Both keys can be remapped in Settings → Hotkeys.
- **Bilingual Interface:** Instant switching between **Ukrainian (UA)** and **English (EN)**.
- **Portable & Self-Contained:** No external runtimes or codecs required.

## Default Controls
| Action | Key / Input |
| --- | --- |
| Play / Pause | `Space` or click on the video |
| Volume up / down | Mouse wheel, `↑` / `↓` |
| Mute | `M` |
| Fullscreen | `F` |
| Seek back / forward | `←` / `→` |
| Frame step back / forward | `,` / `.` |
| Previous / next file | `PgUp` / `PgDn` |
| Speed -0.1x / +0.1x / reset | `[` / `]` / `Backspace` |
| Shuffle (audio) | `S` |
| Repeat | `R` |

All hotkeys can be changed in the Settings menu.

## Download & Run
1. Download the latest version: **[Luma.zip](https://github.com/Yulianisimus/Luma/releases/latest/download/Luma.zip)** (or open the **[Latest Release](https://github.com/Yulianisimus/Luma/releases/latest)** page for release notes and older versions).
2. Extract the archive to any folder.
3. Run `Luma.exe`.

> **Note:** On first launch, Windows SmartScreen may show a warning because the app is not digitally signed. Click **More info → Run anyway**.

## Build from Source
Requirements: [.NET SDK](https://dotnet.microsoft.com/download) and `libmpv-2.dll` (x64):

    dotnet publish -c Release -r win-x64 --self-contained true -p:DebugType=None -o ./publish

Copy `libmpv-2.dll` into the `./publish` folder alongside `Luma.exe`.

## Credits
Created by **Yulianisimus**, **Gemini** & **Claude**.

# Luma

Lightweight, minimalist media player for Windows supporting **Video**, **Audio**, and **Photo** formats. Built with WPF, C# (.NET), and `libmpv`.

## Features
- **All-in-One Media Support:** Plays video, audio, and images with adaptive UI modes for each media type.
- **Explorer-Synced Order:** Automatically matches the exact file sorting order of your Windows Explorer folder.
- **Customizable HUD:** Adjustable accent colors, panel opacity, auto-hide timer, seek step, and per-mode UI toggles.
- **Window Pinning:** Use the pin button in the title bar to choose **Normal mode**, **Always on top** (above all other windows) or **Always on bottom** (behind all other windows).
- **Mouse Wheel Control:** Scroll over the player to change the volume in video and audio (5% per step), or to zoom in photo mode.
- **Shuffle & Repeat Hotkeys:** Press **S** to toggle Shuffle (audio) and **R** to toggle Repeat. Both keys can be remapped in Settings → Hotkeys.
- **Easy Default Player Setup:** One button in Settings adds Luma to the Windows list of apps and opens the Windows default apps page, so you can pick Luma without browsing for `Luma.exe`.
- **Subtitles & Audio Tracks:** The **CC** button in the control bar lets you pick an audio track and a subtitle track, turn subtitles off, or load an external subtitle file (`.srt`, `.ass`, `.ssa`, `.vtt`, `.sub`). Subtitle files with a similar name next to the video are loaded automatically.
- **Resume Playback (optional):** Enable **Remember playback position** in Settings and Luma will offer to continue a video or audiobook from where you stopped. Off by default; turning it off deletes the saved positions.
- **Windows Media Keys:** Play/Pause, Next and Previous keys, and the Windows volume/media panel, control Luma.
- **Single Window:** Opening another file (for example by double-click) plays it in the already running Luma instead of starting a new window.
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
| Play / Pause, Next, Previous | Keyboard media keys |

All hotkeys can be changed in the Settings menu.

## Download & Run
1. Download the latest version: **[Luma.zip](https://github.com/Yulianisimus/Luma/releases/latest/download/Luma.zip)** (or open the **[Latest Release](https://github.com/Yulianisimus/Luma/releases/latest)** page for release notes and older versions).
2. Extract the archive to any folder.
3. Run `Luma.exe`.

> **Note:** On first launch, Windows SmartScreen may show a warning because the app is not digitally signed. Click **More info → Run anyway**.

## Set Luma as the Default Player
Windows does not allow any app to change default apps silently, so this takes a few clicks - but you do **not** need to search for `Luma.exe` in Explorer:

1. Open Luma, click the **gear icon** (Settings), scroll down to **Default player** and click **Set as default player**.
2. Confirm the message. Luma registers itself in Windows and opens the **Default apps** page.
3. On that page choose **Luma** from the list under **Video player**, **Music player** and **Photo viewer** (skip the ones you do not want).

On Windows 11, the Default apps page works per file type: open the **Luma** entry and set it for the formats you want.
For a single rare format (for example `.opus`), right-click the file → **Open with** → **Luma** → **Always**.

## Create a Shortcut
Luma is portable, so there is no installer. To launch it quickly:

- **Desktop shortcut:** right-click `Luma.exe` → **Show more options** (Windows 11) → **Send to** → **Desktop (create shortcut)**.
- **Start menu / taskbar:** right-click `Luma.exe` → **Pin to Start** or **Pin to taskbar**.

If you move the Luma folder later, open Luma again and click **Set as default player** once more so Windows learns the new location.

## Build from Source
Requirements: [.NET SDK](https://dotnet.microsoft.com/download) and `libmpv-2.dll` (x64):

    dotnet publish -c Release -r win-x64 --self-contained true -p:DebugType=None -o ./publish

Copy `libmpv-2.dll` into the `./publish` folder alongside `Luma.exe`.

## Credits
Created by **Yulianisimus**, **Gemini** & **Claude**.

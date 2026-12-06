# Luma

Lightweight, minimalist media player for Windows supporting **Video**, **Audio**, and **Photo** formats. Built with WPF, C# (.NET), and `libmpv`.

## Features
- **All-in-One Media Support:** Plays video, audio, and images with adaptive UI modes for each media type.
- **Explorer-Synced Order:** Automatically matches the exact file sorting order of your Windows Explorer folder.
- **Customizable HUD:** Adjustable accent colors, panel opacity, auto-hide timer, seek step, and per-mode UI toggles.
- **Bilingual Interface:** Instant switching between **Ukrainian (UA)** and **English (EN)**.
- **Portable & Self-Contained:** No external runtimes or codecs required.

## Download & Run
1. Go to the **[Releases](https://github.com/Yulianisimus/Luma/releases)** section and download the latest `Luma-v1.0.zip`.
2. Extract the archive to any folder.
3. Run `Luma.exe`.

> **Note:** On first launch, Windows SmartScreen may show a warning because the app is not digitally signed. Click **More info → Run anyway**.

## Build from Source
Requirements: [.NET SDK](https://dotnet.microsoft.com/download) and `libmpv-2.dll` (x64):

    dotnet publish -c Release -r win-x64 --self-contained true -p:DebugType=None -o ./publish

Copy `libmpv-2.dll` into the `./publish` folder alongside `Luma.exe`.

## Credits
Created by **Yulianisimus** & **Gemini**.

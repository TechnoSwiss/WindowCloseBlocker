# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A WinForms (.NET 8, `net8.0-windows`) tray app for a Surface Go 2 tablet. It keeps a small always-on-top window over the top-right corner of the primary screen so accidental taps can't hit the close buttons of maximized windows. There are no tests and no designer files: all UI is built in code.

## Commands

- Build: `dotnet build -c Release`
- Run: `dotnet run` (only one instance can run, because of a named mutex; exit any running copy from its tray menu first)
- Ship a standalone exe: `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish`

## Architecture

- `TrayContext` (an `ApplicationContext`, with no main form) owns the `NotifyIcon`, the menu, and the pause state: active, paused until a deadline (`_resumeAtUtc` set, polled by a 250 ms timer), or paused indefinitely (`_paused` with `_resumeAtUtc == null`). Pausing hides `BlockerForm` and resuming shows it.
- `BlockerForm` is the blocker itself. Key details that are easy to break:
  - It must never take focus: `WS_EX_NOACTIVATE` + `ShowWithoutActivation` + returning `MA_NOACTIVATE` from `WM_MOUSEACTIVATE`. `WS_EX_TOOLWINDOW` keeps it out of Alt+Tab.
  - Sizing is manual: `AutoScaleMode.None`, logical sizes × `DeviceDpi / 96` (the app runs PerMonitorV2, set in the csproj).
  - Rotation is handled by `SystemEvents.DisplaySettingsChanged` and also by a 1 s watchdog that repositions when the primary screen's bounds change and re-asserts `HWND_TOPMOST`. Rotation events can fire before the new bounds are reported, so keep the watchdog.
  - `OnFormClosing` cancels the close unless `AllowClose` is set, which only Exit does.
- `Icons` draws the ⃠ symbol with GDI+ for the blocker and for the tray icons (red when on, gray when paused). There is no `.ico` resource.
- `Settings` is JSON in `%APPDATA%\WindowCloseBlocker\settings.json`. `Startup` manages the HKCU Run key; on launch it rewrites the key if it exists, so the path follows the exe when it moves.

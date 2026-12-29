# Window Close Blocker

A tiny Windows tray app that parks an always-on-top "no" symbol (⃠) over the top-right corner of the screen, where a maximized window's close button sits, so stray taps while handling a tablet don't close apps.

- Stays on top and absorbs taps/clicks, but never takes focus from the app underneath.
- Follows screen rotation and resolution or scaling changes on the primary display.
- **Tray icon:** tap it to pause the blocker. It comes back on its own after the pause length (10 seconds by default). Tap again to bring it back sooner.
- **Tray menu (right-click / press and hold):** pause for the set length, pause until you resume it, resume now, change the pause length (5 s to 1 min), change the blocker size (Small/Medium/Large), start with Windows, exit.

Settings are saved in `%APPDATA%\WindowCloseBlocker\settings.json`. "Start with Windows" uses the per-user `HKCU\...\Run` registry key.

## Build

Requires the .NET 8 SDK.

```
dotnet build -c Release
```

Standalone single-file exe (no .NET install needed on the target machine, about 70 MB):

```
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Copy `publish\WindowCloseBlocker.exe` to the device, run it, then turn on **Start with Windows** from the tray menu.

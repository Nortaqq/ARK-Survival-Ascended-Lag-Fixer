# ARK: Survival Ascended Lag Fixer

A WinUI 3 application that fixes stuttering and lag issues in ARK: Survival Ascended (ASA) by:

1. **Forcing high-priority process + dedicated GPU** (if available)
2. **Disabling Windows Game Mode** optimizations that hurt ASA performance
3. **Applying proven .ini tweaks** including the critical `r.Streaming.PoolSize=2000` fix

## Features

- ✅ One-click process detection and priority boost
- ✅ Automatic GPU preference setting (NVIDIA/AMD)
- ✅ Game Mode disable for ARK process
- ✅ Automatic GameUserSettings.ini optimization
- ✅ Auto-start option for seamless fixes

## Requirements

- Windows 10 (version 1809 or later) or Windows 11
- Visual Studio 2022 with:
  - .NET 8.0 SDK
  - Windows App SDK
  - Desktop development with C++ workload
- ARK: Survival Ascended installed

## Building the Project

1. **Open in Visual Studio 2022 or Cursor**
   - Open the `ArkLagFixer.csproj` file
   - Restore NuGet packages (should happen automatically)

2. **Add Asset Images** (Required)
   - Create or add the following images in the `Assets` folder:
     - `SplashScreen.scale-200.png` (620x300)
     - `LockScreenLogo.scale-200.png` (24x24)
     - `Square150x150Logo.scale-200.png` (300x300)
     - `Square44x44Logo.scale-200.png` (88x88)
     - `Square44x44Logo.targetsize-24_altform-unplated.png` (24x24)
     - `StoreLogo.png` (50x50)
     - `Wide310x150Logo.scale-200.png` (620x300)

3. **Build**
   - Press `F5` to build and run
   - Or use `dotnet build` from command line

## How to Use

1. **Start ARK: Survival Ascended**
2. **Run ArkLagFixer.exe**
3. **Click "1. Locate ARK: ASA Process"** - Finds the running game
4. **Click "2. Apply Performance Boost"** - Applies priority and GPU fixes
5. **Click "3. Edit GameUserSettings.ini"** - Optimizes game settings (optional)
6. **Play** - Enjoy smooth gameplay without 5-step freezes!

## What It Does

### Process Priority
- Sets ARK process to `High` priority class
- Prevents Windows from throttling the game

### GPU Preference
- Forces Windows to use dedicated GPU (NVIDIA/AMD)
- Prevents integrated graphics from being used

### Game Mode Disable
- Disables Windows Game Mode for ARK process
- Game Mode can cause stuttering in ASA

### INI Optimizations
- `r.Streaming.PoolSize=2000` - **Critical fix for 5-step freeze**
- `r.Streaming.MaxTempMemoryAllowed=200` - Memory optimization
- `bUseVSync=False` - Disables V-Sync
- `FrameRateCap=0` - Removes FPS cap
- Optimized scalability settings for better performance

## Legal Notice

This application only modifies:
- Your own process priority (requires no special permissions)
- Your own game configuration files
- Windows registry settings for GPU preference

No reverse-engineering, memory hacking, or EULA violations.

## Troubleshooting

**"ARK not running"**
- Make sure ARK: Survival Ascended is running before clicking "Locate Process"

**"Access Denied" when setting priority**
- Run the application as Administrator (right-click → Run as Administrator)

**INI file not found**
- Click "Edit GameUserSettings.ini" and manually browse to:
  - `%LocalAppData%\ASA\Saved\Config\Windows\GameUserSettings.ini`

## Credits

Developed by PlayNexus // © 2025 Nortaq

---

**Note:** This tool is for educational and research purposes. Use at your own risk.


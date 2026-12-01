# OpenLock

**Live screen guard for Windows** — Keep the display and background work running while keyboard and mouse stay blocked until you enter your PIN. Local, offline, no ads.

## Why OpenLock?

At work (or at home), you often need the **screen to stay on**: long exports, uploads, builds, monitoring dashboards, batch jobs, presentations, or any task that must not sleep. But you also need to **step away from the desk** without letting anyone use your session.

**Windows lock (Win + L)** turns the screen off and hides everything. **OpenLock** adds a different option: the **live desktop stays visible**, work keeps running, and input is blocked behind a PIN.

> OpenLock is a convenience layer for shared or semi-public spaces. It is **not** a replacement for full Windows security where regulations require it.

## Download

| | |
|---|---|
| **Direct EXE** | [**Download OpenLock.exe**](https://github.com/kenyoste/openlock/releases/latest/download/OpenLock.exe) |
| **All releases** | [Releases](https://github.com/kenyoste/openlock/releases/latest) |

### Quick start

1. Download `OpenLock.exe` (keep `OpenLock.exe.config` in the same folder if included).
2. Place both in a folder where you can write data (e.g. Desktop or `C:\Tools\OpenLock`).
3. Run the app. Default PIN is **1234** — **change it** under **PIN settings** on first use.
4. Press **Ctrl + Alt + L** or click **Lock screen** before you walk away.
5. Choose from **15 languages** via the custom language menu (top right).

### PIN & privacy

- Your **OpenLock PIN** is stored **only on this PC**, **encrypted**. It is never sent over the internet.
- Your **Windows sign-in password** is never read or changed.
- Change the default PIN **1234** as soon as you install.

## Features

- Live display — no fullscreen screenshot wallpaper; you see real progress on screen.
- Background apps keep running (compiles, copies, playback, etc.).
- Transparent input guard — mouse or keyboard triggers the PIN pad.
- 15-second trial mode to test the workflow.
- System tray control; optional “prevent sleep while OpenLock is open”.
- 15 UI languages.

## Repository

This repo includes **full source** and the **pre-built binary**:

| Path | Description |
|------|-------------|
| `download/` | Published `OpenLock.exe`, config, runtime `data/` |
| `src/OpenLock/` | Application source (C# / WPF) |
| `src/OpenLock/Views/` | `Main.xaml`, `Prompt.xaml`, `SplashView.xaml` |
| `src/OpenLock/Assets/` | `logo.png`, `app.ico`, `app.manifest`, `Fonts/` |
| `outputs/OpenLock/` | Local build output (gitignored) |

### Build locally

```powershell
.\build.ps1                             # → outputs\OpenLock\
.\build.ps1 -OutDir .\download          # publish into download\
```

Requirements: Windows 10/11 x64, .NET Framework 4.8, PowerShell.

## Requirements

- Windows 10/11 (64-bit)
- [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) (preinstalled on most systems)

## Security note

OpenLock’s transparent lock is **not** the same as a **Windows secure session lock**. Physical access, advanced malware, or determined attackers may bypass user-mode overlays. For **highly sensitive** data, compliance environments, or unattended machines, use **Windows lock (Win + L)** or your organisation’s endpoint policy.

OpenLock does **not** stop someone from seeing what is on the screen — it blocks **input** while keeping the image live.

## Disclaimer

**Use at your own risk.**

OpenLock is provided “as is”, without warranty of any kind. The author and contributors (**@kenyoste**) are **not liable** for any loss, damage, unauthorised access, data loss, corrupted work, missed deadlines, financial harm, or any other outcome arising from use or misuse of this software — including cases where third parties interact with or observe an unlocked or partially protected session.

You are responsible for choosing the right security controls for your workplace, choosing a strong PIN, keeping your device physically safe, and complying with your employer’s IT policies.

By downloading or running OpenLock, you accept this disclaimer.
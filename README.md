# OpenLock

**Live screen guard for Windows** — Keep the display and real desktop visible while keyboard and mouse stay blocked until you enter your PIN. Local, offline, no ads.

**Current version:** 1.0.2

## Why OpenLock?

You often need the **screen to stay on**: uploads, builds, dashboards, presentations, batch jobs. You also need to **step away** without someone using your session.

**Windows lock (Win + L)** hides the desktop. **OpenLock** keeps the **live screen** visible, lets background work continue, and blocks input behind a PIN.

> OpenLock is a convenience layer for shared or semi-public spaces. It is **not** a replacement for full Windows session security where regulations require it.

## Download

| | |
|---|---|
| **Direct EXE** | [**Download OpenLock.exe**](https://github.com/kenyoste/openlock/releases/latest/download/OpenLock.exe) |
| **Source & folder build** | Clone this repo and use `download/` (recommended — includes `Assets/`) |

### What to ship to end users

Keep these next to each other (same folder):

```
OpenLock.exe
OpenLock.exe.config
Assets/
  logo.png
  app.ico
  Fonts/
    SpaceGrotesk-Regular.ttf
    SpaceGrotesk-Bold.ttf
```

Fonts are also **embedded in the EXE** and are extracted on first run if `Assets\Fonts` is missing. Users do **not** need to install Space Grotesk on Windows.

### Quick start

1. Copy the files above into a writable folder (e.g. `C:\Tools\OpenLock`).
2. Run `OpenLock.exe`. **Default UI language is English** (saved in `data\lang.txt` after you pick another language).
3. **Create your PIN first** — on first run there is no default PIN; lock and trial stay disabled until you set one in PIN settings.
4. Press **Ctrl + Alt + L** or **Lock screen** before you walk away.
5. Pick from **15 languages** in the top-right menu.

## Features

### Lock & input

- Transparent full-screen shields on all monitors; real desktop stays visible.
- Low-level keyboard/mouse guard with on-screen PIN pad (and physical keyboard input when the prompt is open).
- **Ctrl + Alt + L** global hotkey, 3-second cancel countdown, 15-second trial mode.
- Optional **prevent sleep** while OpenLock is open.
- System tray menu: open panel, lock, exit.
- Premium splash entrance animation; bundled **Space Grotesk** typography.

### Security & privacy (local)

| Data | Protection |
|------|------------|
| OpenLock PIN (`data\pin.dat`) | PBKDF2-SHA256 + **DPAPI** (current user) |
| Wrong-PIN cooldown (`data\attempts.dat`) | **DPAPI**; persists across restarts |
| Activity log (`data\sessions.dat`) | **DPAPI**; migrates from legacy `sessions.txt` |
| Network | None — everything stays on the PC |

**Hardening**

- Must create a PIN before lock or trial.
- Escalating lockout after repeated wrong PINs (1 min → 5 min → …).
- **Process guard** child: if the main process dies during lock, **Win + L** is requested.
- Watchdog: stalls during lock can trigger **Win + L**.
- Foreign foreground (e.g. **Task Manager**) → **Win + L** fallback; after **Win + L** + unlock, **OpenLock PIN** is still required (session does not auto-unlock).
- Correct PIN verification runs off the UI thread; PIN material is cleared from memory after use.

### Activity log (last 3 sessions)

Per lock session the panel shows recent events. Stored lines are capped at **100** per session (when exceeded, the oldest **10** drop).

- Mouse activity: logged sparingly (~every 2.5s) so the log stays readable; full count remains in the session header.
- Keyboard: merged key lines (rapid typing → one token e.g. `hello`, slow keys separated).
- **Wrong PIN**: typed attempt line + “Wrong PIN” marker.
- **Successful unlock**: the **correct** PIN keystrokes are **not** kept; earlier wrong attempts and pre-PIN activity remain.
- OpenLock does **not** hide screen content — shoulder surfing is still possible.

## Repository layout

| Path | Description |
|------|-------------|
| `download/` | Published `OpenLock.exe`, config, `Assets/`, local `data/` at runtime |
| `src/OpenLock/` | C# / WPF source, `build.ps1` |
| `src/OpenLock/Views/` | `Main.xaml`, `Prompt.xaml`, `SplashView.xaml` |
| `src/OpenLock/Assets/` | Logo, icons, manifest, `Fonts/`, icon build scripts |
| `outputs/OpenLock/` | Local build output (gitignored) |

### Build locally

```powershell
.\build.ps1                    # → outputs\OpenLock\
.\build.ps1 -OutDir .\download # publish into download\
```

Requirements: Windows 10/11 x64, .NET Framework 4.8, PowerShell.

Close a running `OpenLock.exe` before rebuilding into `download\` (the file is locked while the app runs).

## Requirements

- Windows 10/11 (64-bit)
- [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) (preinstalled on most systems)

## Security note

OpenLock is **user-mode** software. **Ctrl + Alt + Del**, admin tools, or killing the process may bypass or reduce protection. Screen content remains visible. For high-sensitivity data or compliance, use **Windows lock (Win + L)** and your organisation’s policies — OpenLock complements that, it does not replace it.

## Disclaimer

**Use at your own risk.**

OpenLock is provided “as is”, without warranty of any kind. The author and contributors (**@kenyoste**) are **not liable** for any loss, damage, unauthorised access, data loss, or other harm arising from use or misuse of this software.

You are responsible for a strong PIN, physical security of the device, and workplace IT policy.

By downloading or running OpenLock, you accept this disclaimer.
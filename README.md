<p align="center">
  <img src="wwwroot/img/noborders-mark-large.svg" width="96" alt="NoBorders icon" />
</p>

<h1 align="center">NoBorders</h1>
<p align="center">A Windows borderless-window manager for games.</p>
<p align="center">Windows 10/11 (x64) · portable, no installer</p>

---

## Overview

NoBorders strips the title bar and borders off a game window and positions it
exactly where you want — full screen on a specific monitor, offset onto part
of an ultrawide, centered in a corner, whatever your setup needs. It runs
quietly in the system tray, keeps enforcing your chosen layout for as long as
the game is open (including re-correcting it if the game resets its own
window on a menu/cutscene), and reapplies the same profile automatically the
next time you launch that game.

It's aimed at games that don't offer a real borderless-fullscreen option, or
whose own version doesn't behave on multi-monitor/ultrawide setups — pick the
window once, and NoBorders remembers it by process name or window title from
then on.

Ships as a single self-contained `.exe` — copy it anywhere and run it, no
install step.

## Screenshots

**Games — Display**: per-game, per-monitor size & position, with a live
coverage preview.

![Games tab — Display](docs/images/games-display.png)

**Settings — Monitors**: per-monitor baseline defaults new games inherit,
including monitors that aren't currently connected.

![Settings — Monitors](docs/images/settings-monitors.png)

**Settings — Hotkeys**: rebindable global hotkeys with live registration
status.

![Settings — Hotkeys](docs/images/settings-hotkeys.png)

<details>
<summary>More settings pages</summary>

| | |
|---|---|
| ![Permissions](docs/images/settings-permissions.png) | ![Artwork](docs/images/settings-artwork.png) |
| ![Behaviour](docs/images/settings-behaviour.png) | ![Ignore List](docs/images/settings-ignore-list.png) |
| ![Diagnostics](docs/images/settings-diagnostics.png) | ![About](docs/images/about.png) |

</details>

## Features

**Games — Display**
- Per-game, per-monitor profiles: target monitor, width/height, offset X/Y,
  with live result preview (coverage % and "fits on screen" check).
- Steppers for all four values (±1, Shift ±10, Ctrl ±100), plus one-click
  align buttons (left/center/bottom/right-centered).
- "Lock cursor to window bounds" — confines the mouse to the game window,
  applied the instant you toggle it.
- Enable/Disable Borderless and Re-Apply, right from the hero panel.
- Load Monitor Defaults pulls that monitor's saved baseline onto the game.
- Save Changes / single-level Undo, shared with the Matching tab.

**Games — Matching**
- Match a game by process name or window title (regex), with a live test
  panel showing which of your currently open windows match.
- Editable display name — type a cleaner name and press Enter (or use
  "fetch from running window") — and per-game artwork. The executable path is captured automatically the first time a
  game's window is matched to a real running process — shown read-only here
  — rather than being a field you edit directly.

**Monitors (Settings)**
- Baseline width/height/offset/lock-cursor defaults per monitor, inherited
  by newly-added games.
- Remembers monitors that are currently disconnected (last-known
  resolution and when each was last connected — highlighted after 90 days),
  separate from the connected list.
- "Apply to All Games" pushes a monitor's baseline onto every existing game
  at once; "Detect Displays" re-scans.

**Hotkeys**
- Two global hotkeys (default `Ctrl+F10` add-focused-app, `Ctrl+F11`
  re-apply/refresh), rebindable by pressing a new combo — modifier keys
  light up live as you hold them — with live active/disabled/conflict
  status.

**Artwork**
- Optional personal SteamGridDB API key for hero banners/icons; falls back
  to the game's own `.exe` icon if left blank.
- Picker auto-applies on an unambiguous match, otherwise lets you choose
  from candidates.

**Permissions**
- One-click "Restart as Administrator" (needed for some anti-cheat-protected
  games) and an "Always start as Administrator" toggle.
- In-app elevation prompt when a tracked game needs admin rights NoBorders
  doesn't currently have.

**Ignore List**
- Hide specific processes from every "add game" picker and the Matching
  live-test, on top of built-in system-process filtering.

**Behaviour**
- Minimize to tray (keeps enforcing while hidden), start with Windows, start
  minimized.
- Sync tracked games to Wallpaper Engine — see **Wallpaper Engine** below.

**Wallpaper Engine**
- Optional sync (Settings → Behaviour): every actively-tracked game gets a
  `running`/`pause` rule added to Wallpaper Engine's own Application Rules,
  so your wallpaper pauses while you play. NoBorders only ever touches rules
  it added itself — anything you've configured by hand in Wallpaper Engine
  is left alone, including removal when a game stops being tracked.
- Since Wallpaper Engine only reloads its rules at its own startup, NoBorders
  offers to restart it for you whenever a synced change hasn't been picked
  up yet.

**Appearance**
- Dark or Light theme, covering the full UI, the tray right-click menu, and
  the window title bar.
- Accent color that themes the whole app and the tray/taskbar icon: Violet
  (default), Blue, Orange, Green, Red, Mono, or any custom color from a
  color-wheel picker.

**Diagnostics**
- Live Activity Log (filter by Info/Warn/Error, free-text search,
  pause/auto-scroll, per-entry detail with Copy/Restart-as-Admin).
- Verbose logging toggle, session error counter, and a "Full Reset" that
  wipes every setting and restarts fresh (confirmation-gated).
- Export Log — saves the last 2000 lines to a timestamped file, wherever you
  choose.

**About**
- Shows the running version and the in-app changelog, pulled straight from
  `CHANGELOG.md`.

**Tray icon**
- Follows the accent color (see Appearance above), dims when enforcement is
  paused.
- Right-click menu shows your tracked games with a live borderless-status
  dot, plus Pause/Resume Enforcement.

## Known Bugs / Limitations

- **Settings and the Activity Log are in-app panels, not separate OS
  windows** — a deliberate design choice, not a gap.
- **WebView2 rendering has historically been fragile around sleep/wake and
  minimized startup** (fixed across several past releases for three
  distinct trigger paths) — no open issue currently, but worth
  regression-watching if a blank/grey window ever reappears.

## Requirements

- Windows 10/11, 64-bit.
- Administrator rights only needed for games protected by anti-cheat that
  blocks un-elevated window changes — NoBorders prompts for this itself when
  it detects the mismatch.

## Installation

No installer — download `NoBorders.exe`, put it anywhere, run it. All
settings live under `%LOCALAPPDATA%\NoBorders`.

## Quick Start

1. Launch a game, then press **Ctrl+F10** (or click **+** in the Games list)
   to add its window.
2. On the **Display** tab, pick a target monitor and set width/height/offset,
   or use an align button for one-click centering/edge placement.
3. Toggle **Enable Borderless** — NoBorders keeps enforcing that layout for
   as long as the game runs, including across restarts.

See [CHANGELOG.md](CHANGELOG.md) for release history.

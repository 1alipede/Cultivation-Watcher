<div align="center">

<img src="docs/banner.png" alt="Cultivation Watcher" width="100%">

**Watches your training in Tale of Cultivation and tells you on Discord the moment your gains stop.**

![Windows](https://img.shields.io/badge/Windows-11-4FD8FF?style=flat-square&labelColor=090C11)
![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204-FF703D?style=flat-square&labelColor=090C11)
![Dependencies](https://img.shields.io/badge/dependencies-none-E8EFF7?style=flat-square&labelColor=090C11)

[**Download**](https://github.com/1alipede/Cultivation-Watcher/releases/latest) · [Quick Start](#quick-start) · [Webhook](#create-a-webhook) · [Alerts](#discord-alerts) · [Anti AFK](#anti-afk) · [How It Works](#how-it-works) · [Privacy](#privacy-and-security) · [Build](#build-from-source)

<img src="docs/preview.gif" alt="The window while it watches Qi, then Physique, and then sees the training stop" width="352">

</div>

## Features

| | |
|---|---|
| **Qi and Physique** | Reads the gains that float above your character |
| **In the background** | Works while other windows cover the game, as long as it is not minimized |
| **Discord alerts** | A ping with a picture of your game when something is wrong |
| **Anti AFK** | An optional right-click before the 20-minute idle kick. If you use another window, the game comes to the front for about a third of a second, then your window is back. Keep Roblox open, not minimized |
| **Energy ring** | Full after each gain, empty when the alert goes out |
| **Living eye** | Shows on the taskbar whether you are training |
| **Stay on top** | Pin the window above all others |

## Quick Start

1. [Create a webhook](#create-a-webhook) in Discord and copy its link.
2. [**Download the app**](https://github.com/1alipede/Cultivation-Watcher/releases/latest), open it and paste the link into **Webhook Link**.
3. Enter your **Discord ID** if you want to be pinged. To copy it, turn on **Developer Mode** in Discord, right-click your name and choose **Copy User ID**.
4. Press **Send a Test**, then **Start**.

> [!WARNING]
> **Microsoft Defender flags version 1.0.2** as `Trojan:Win32/Wacatac.B!ml`, so Windows may block or delete the download. This looks like a false alarm. [Why, and what you can do](#why-antivirus-programs-flag-it).

> [!TIP]
> Zoom in until you can easily read the gains yourself, and close the game's menus. The app reads the same picture that you see.

## Create a Webhook

A webhook is a link that lets the app post messages in one Discord channel. You need a server where you have the **Manage Webhooks** permission. Your own server always works: press **+** in the server list, then **Create My Own**.

1. Make a **private channel** that only you can see. The pictures show your game, and that includes its chat.
2. Point at the channel and press the gear, **Edit Channel**.
3. Open **Integrations**, then **Webhooks**.
4. Press **New Webhook**. Click the new webhook to open it, and change its name if you like.
5. Press **Copy Webhook URL**.
6. Paste it into **Webhook Link** in the app and press **Send a Test**. A test message appears in your channel.

> [!CAUTION]
> Keep the link secret. Anyone who has it can post in your channel. If it leaks, delete the webhook in the same place and create a new one.

## The Eye

The eye in the window and on the taskbar shows the state at a glance.

| <img src="docs/eye-asleep.png" width="72"> | <img src="docs/eye-watching.png" width="72"> | <img src="docs/eye-alarm.png" width="72"> | <img src="docs/eye-blind.png" width="72"> |
|:---:|:---:|:---:|:---:|
| **Asleep** | **Watching** | **Alarm** | **Blind** |
| Not started | Blinks and looks around | You stopped, or Roblox closed | Roblox is minimized |

The eye changes at once when Roblox is minimized or closed. When your gains stop, it changes with the alert, after the time you set in **Alert After**.

## Discord Alerts

<img src="docs/alerts.png" alt="The six messages that the app sends to Discord" width="100%">

| Alert | When | Ping |
|---|---|:---:|
| **You Stopped Cultivating** | No gain for 15 to 300 seconds, as you choose | Yes |
| **Roblox Disconnected** | The game shows a disconnect message | Yes |
| **I Cannot See the Game** | Roblox is minimized | Yes |
| **Roblox Is Closed** | The game is not open | Yes |
| **Cultivating Again** | The gains are back | No |

While you stay stopped, it reminds you every 5 minutes, up to 3 times.

## Anti AFK

Off until you turn it on. Choose 1 to 18 minutes.

- It uses a **right-click**, because a left click could press a button in the game.
- The countdown starts over while you play, so it does not click then.
- If you use another window, it waits until you leave the mouse and keyboard alone for 2 seconds, for up to about a minute. After that it clicks anyway, and a key you press at that moment can go to the game.
- For the click, the game comes to the front for about a third of a second, and your window and mouse go back to where they were.
- It runs only after you press **Start**.
- **It cannot click while Roblox is minimized**, so Roblox can still kick you. Leave the game open behind your other windows.

> [!WARNING]
> Roblox or the game may not allow automatic clicking. Check the rules first. You use this at your own risk.

## How It Works

```mermaid
flowchart LR
    A[Game window] -->|picture about once a second| B[Windows text reader]
    B --> C{Gain found?}
    C -->|yes| D[Ring fills up]
    C -->|no, for too long| E[Discord webhook]
    D --> A
```

The app takes a picture of the game window with **Windows Graphics Capture** and reads it with the **OCR that is built into Windows**. It tries several color filters, because Qi is light blue and Physique is orange. Two readings within 10 seconds count as a gain, so a single mistake does not matter.

## Privacy and Security

- **It does not touch the game.** It does not read or change game memory, and it injects nothing.
- **Pictures are not saved.** Only the newest one is kept in memory. A picture leaves your PC only with an alert or a test, and only to your own webhook.
- **Your webhook link is encrypted** in `settings.txt` for your Windows account. Never share that file.
- **No tracking.** The app contacts nothing but your Discord webhook.

## Why Antivirus Programs Flag It

On VirusTotal, 4 of 70 engines flag version 1.0.2, and one of them is Microsoft. The other 66 detected nothing, including Kaspersky, BitDefender, ESET and Malwarebytes. Scanned on December 25, 2026.

| Engine | Label |
|---|---|
| Microsoft | `Trojan:Win32/Wacatac.B!ml` |
| Bkav Pro | `W32.Malware.57D3E6BC` |
| SecureAge | `Malicious` |
| Tamiza | `ML:MSIL/Generic.T5` |

**Why this looks like a false alarm**

- The `!ml` in the Microsoft label stands for machine learning: a model rated the file as suspicious. It is not a match with a known virus.
- The app is new and not signed. It also takes pictures of a window, sends them to Discord and can click. Harmful programs do such things too, so a model can easily mistake it for one. Here they are the features of the app, and they only do what this page describes.
- Microsoft did not flag version 1.0.1. The app itself changed only in how its window is drawn.

**What you can do**

- **Check it.** The full source is in this repository, and you can [build the app yourself](#build-from-source).
- **Use version 1.0.1.** [It works the same](https://github.com/1alipede/Cultivation-Watcher/releases/tag/v1.0.1), but its animations are less smooth. Microsoft did not flag it on December 25, 2026.
- **Do not turn your antivirus off for it.** If you are not sure, do not use the app.

[Full report for version 1.0.2](https://www.virustotal.com/gui/file/d52587b5686fc7884553c57648479c087bdec050943c4e39d61e4888d019e5de). Only a file with this SHA-256 is the original:

`d52587b5686fc7884553c57648479c087bdec050943c4e39d61e4888d019e5de`

## Good to Know

- An open menu or a boss fight with bright effects can hide the gains and cause an alert.
- With the camera far away the letters are tiny, and it misses about half of the gains.
- The gain in an alert can have a wrong digit, because it is read from a picture.
- Tested only on Windows 11.

## Build from Source

Nothing to install. The script uses the C# compiler that comes with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

| Path | What it is |
|---|---|
| `src/Core.cs` | The rules: what counts as a gain, when to alert, when to click |
| `src/Screen.cs` | Takes and reads the pictures |
| `src/Mouse.cs` | The right-click for Anti AFK |
| `src/App.cs` | Settings, Discord messages and the watching itself |
| `src/Window.cs`, `src/Eye.cs` | The window and the living eye |
| `src/icon.py` | Makes the icon from `src/eyes.webp` (needs Python and Pillow) |

To run every test, use `bash test/all.sh` in Git Bash. The tests open a small pretend game and take the mouse for a moment.

---

<div align="center">
<sub>A fan project. Not affiliated with Roblox or Tale of Cultivation.</sub>
</div>

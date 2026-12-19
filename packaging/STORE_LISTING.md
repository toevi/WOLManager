# WOL Manager: Microsoft Store texts and settings (DRAFT, 2026-12-19)

Texts can be pasted into Partner Center as they are. Field limits in brackets.
Product: WOL Manager, Store ID 9NQLVGRXGWWH, identity `toevi.WOLManager`. Package: `build-msix.ps1` ->
`packaging\Output\WOLManager_<ver>.0_x64.msix`.

## Submission settings

- **Pricing:** free, all markets, public, discoverable, release as soon as possible.
- **Category:** Utilities + tools; secondary: Developer tools.
- **Privacy:** "Yes, my product uses personal information" (forced by Partner Center with `runFullTrust`; the app
  sends nothing to the author, as PRIVACY.md says); privacy policy URL:
  https://github.com/toevi/WOLManager/blob/main/PRIVACY.md
- **Website:** https://github.com/toevi/WOLManager - **Support:** https://github.com/toevi/WOLManager/issues
- **Declarations:** only "Customers can install this product to alternate drives".
- **Age rating (IARC):** utility app, every answer "No". Result: 3+ / PEGI 3 / ESRB Everyone (saved 2026-12-19).
- **Notes for certification:** "WOL Manager manages computers on the local network. No account or test data is
  needed. Click Add to enter any computer (name, IP, MAC) or Add Scan to discover computers on the LAN. Wake Up
  sends a Wake-on-LAN packet; RDP, SSH and Network Share open the standard Windows tools; Info / Port Scan
  checks common TCP ports of the selected computer only."

## Store listing: English (United States)

**Product name:** `WOL Manager`

**Short description** (up to 270 characters):

> Wake up computers on your network with Wake-on-LAN, see which ones are online, and restart, shut down or connect to them with RDP, SSH or a network share in one click. Free and open source: no ads, no account, no purchases.

**Description** (up to 10 000 characters):

> WOL Manager keeps the computers on your local network in one list. See at a glance which ones are online, wake up the ones that are off, and connect to any of them in one click.
>
> WAKE UP AND POWER CONTROL
> • Wake-on-LAN magic packets sent through every active network adapter (works with several adapters and Hyper-V switches)
> • After Wake Up the computer is watched for up to two minutes, with a notification when it comes online
> • Remote restart and shutdown of Windows computers, with a confirmation first
>
> CONNECT IN ONE CLICK
> • Remote Desktop (RDP) to the selected computer
> • SSH in Windows Terminal, with the user name saved per computer
> • Network share in File Explorer, with a sign-in window when the share needs a password (the password is never put on a command line)
>
> FIND AND CHECK COMPUTERS
> • Add Scan discovers computers on your LAN and adds the ones you tick
> • Info / Port Scan pings a computer, guesses its operating system and checks 20 common TCP ports
> • Online status refreshed every 10 seconds, by ping or by a TCP check
> • Notes for every computer: role, location, owner
>
> PRIVATE
> Your list stays on your PC. No account, no ads, no telemetry: nothing is sent to the author. The app only talks to the computers you add or scan.
>
> GOOD TO KNOW
> • Windows 10 (version 2004) or later, Windows 11 (x64).
> • Wake-on-LAN must be enabled in the computer's BIOS/UEFI and network adapter settings. Turning off Fast Startup in Windows helps.
> • Remote restart and shutdown need administrator rights on the target computer. SSH needs the OpenSSH Client (a Windows optional feature).
> • WOL Manager is free and open source under the MIT license: https://github.com/toevi/WOLManager. There is no paid version, no in-app purchases and no donations. Bug reports and ideas: GitHub Issues (a hobby project, no guaranteed support).

**Product features** (up to 20, each up to 200 characters):

> Wake-on-LAN through every active network adapter
> Online / offline status of every computer, refreshed every 10 seconds
> Notification when a woken computer comes online
> Remote restart and shutdown of Windows computers
> One-click Remote Desktop, SSH and network share
> Discover computers on the LAN with Add Scan
> Ping, OS guess and scan of 20 common TCP ports
> Notes for every computer
> No ads, no account, nothing sent to the author
> Free and open source (MIT), no purchases or donations

**Search terms** (up to 7, each up to 40 characters, 21 words in total):

> wake on lan; wol; magic packet; remote shutdown; rdp; network tools; port scanner

**Copyright** (up to 200): `© 2025–2026 Tomek Masłowski (tmfgroup)`

**What's new:** leave empty for the first version.

**Screenshots** (1920x1080, fictional computers, made with a demo build that reads its own list):

1. `screenshots/01-main.png`: `All your computers and their status at a glance`
2. `screenshots/02-edit.png`: `Name, IP, MAC, port and notes for every machine`
3. `screenshots/03-about.png`: `Free and open source: no ads, no account, no data collection`
4. `screenshots/04-help.png`: `Wake-on-LAN, restart, shutdown, RDP, SSH and port scan`

**Store logos:** `Assets/AppIcon-512.png` (1:1 box art / app tile icon if Partner Center asks for one).

**runFullTrust justification** (Submission options > Restricted capabilities, up to 500 characters):

> WOL Manager is a classic Windows desktop app (WinForms, .NET 9) packaged as MSIX. runFullTrust is required for packaged Win32 desktop apps; the app cannot start without it. It is used to send Wake-on-LAN packets, ping computers, check TCP ports and start the standard Windows tools the user asks for (mstsc, ssh, shutdown.exe, File Explorer). No services or drivers, no system changes, no data collection. Source: https://github.com/toevi/WOLManager

**Publishing:** not yet. The owner decides when to submit (2026-12-19: "na razie bez publikacji").

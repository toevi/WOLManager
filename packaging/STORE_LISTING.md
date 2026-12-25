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
> • Your computer list is saved on this PC only. Uninstalling the app removes it, so write down or back up your list before uninstalling.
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

(Partner Center refuses "remote shutdown" (Enter clears it). Submission 1 used "Remote shutdown software";
submission 2 uses "shutdown". Keywords are saved only when the field is left (click another field) before Save,
and leftover text in the field after the 7th keyword must be deleted first.)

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

## Store listing: Polish (pl-pl), listing-only language

The app interface is English only; the Polish listing says so in its first lines.

**Product name:** `WOL Manager`

**Short description:**

> Wybudzaj komputery w sieci przez Wake-on-LAN, sprawdzaj, które są włączone, i jednym kliknięciem restartuj je, wyłączaj albo łącz się z nimi przez RDP, SSH lub udział sieciowy. Darmowa i otwarta: bez reklam, bez konta, bez zakupów. Interfejs po angielsku.

**Description:**

> WOL Manager trzyma komputery z Twojej sieci lokalnej na jednej liście. Od razu widać, które są włączone; wyłączone wybudzisz, a z każdym połączysz się jednym kliknięciem.
>
> Uwaga: interfejs aplikacji jest po angielsku.
>
> WYBUDZANIE I ZASILANIE
> • Pakiety Wake-on-LAN (magic packet) wysyłane przez każdą aktywną kartę sieciową (działa z kilkoma kartami i przełącznikami Hyper-V)
> • Po wybudzeniu aplikacja obserwuje komputer do dwóch minut i powiadamia, gdy się włączy
> • Zdalny restart i wyłączanie komputerów z Windows, zawsze po potwierdzeniu
>
> POŁĄCZENIE JEDNYM KLIKNIĘCIEM
> • Pulpit zdalny (RDP) do wybranego komputera
> • SSH w Terminalu Windows, z nazwą użytkownika zapamiętaną dla każdego komputera
> • Udział sieciowy w Eksploratorze plików, z oknem logowania, gdy udział wymaga hasła (hasło nigdy nie trafia do wiersza poleceń)
>
> WYSZUKIWANIE I SPRAWDZANIE
> • Add Scan wyszukuje komputery w sieci LAN i dodaje te, które zaznaczysz
> • Info / Port Scan pinguje komputer, zgaduje jego system i sprawdza 20 popularnych portów TCP
> • Stan online odświeżany co 10 sekund, przez ping albo test TCP
> • Notatki przy każdym komputerze: rola, miejsce, właściciel
>
> PRYWATNIE
> Lista zostaje na Twoim komputerze. Bez konta, bez reklam, bez telemetrii: nic nie trafia do autora. Aplikacja łączy się tylko z komputerami, które dodasz albo wyszukasz.
>
> WARTO WIEDZIEĆ
> • Windows 10 (wersja 2004) lub nowszy, Windows 11 (x64).
> • Wake-on-LAN musi być włączony w BIOS/UEFI komputera i w ustawieniach karty sieciowej. Pomaga wyłączenie szybkiego uruchamiania w Windows.
> • Zdalny restart i wyłączanie wymagają uprawnień administratora na komputerze docelowym. SSH wymaga Klienta OpenSSH (funkcja opcjonalna Windows).
> • Lista komputerów jest zapisana tylko na tym komputerze. Odinstalowanie aplikacji ją usuwa, więc przed odinstalowaniem zanotuj albo skopiuj swoją listę.
> • WOL Manager jest darmowy i otwarty, na licencji MIT: https://github.com/toevi/WOLManager. Nie ma wersji płatnej, zakupów w aplikacji ani darowizn. Błędy i pomysły: GitHub Issues (projekt hobbystyczny, bez gwarancji wsparcia).

**Product features:**

> Wake-on-LAN przez każdą aktywną kartę sieciową
> Stan online / offline każdego komputera, odświeżany co 10 sekund
> Powiadomienie, gdy wybudzony komputer się włączy
> Zdalny restart i wyłączanie komputerów z Windows
> RDP, SSH i udział sieciowy jednym kliknięciem
> Wyszukiwanie komputerów w sieci LAN (Add Scan)
> Ping, rozpoznanie systemu i skan 20 popularnych portów TCP
> Notatki przy każdym komputerze
> Bez reklam, bez konta, nic nie trafia do autora
> Darmowa i otwarta (MIT), bez zakupów i darowizn

**Search terms:**

> wake on lan; wybudzanie komputera; magic packet; zdalne wyłączanie; rdp; narzędzia sieciowe; skaner portów

**Copyright:** `© 2025–2026 Tomek Masłowski (tmfgroup)`

**Screenshots:** the same four files; captions:

1. `Wszystkie komputery i ich stan w jednym miejscu`
2. `Nazwa, IP, MAC, port i notatki dla każdego komputera`
3. `Darmowa i otwarta: bez reklam, bez konta, bez zbierania danych`
4. `Wake-on-LAN, restart, wyłączanie, RDP, SSH i skan portów`

**Publishing:** not yet. The owner decides when to submit (2026-12-19: "na razie bez publikacji").

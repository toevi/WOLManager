# WOL Manager — Privacy Policy

Last updated: 19 December 2026

This policy covers WOL Manager for Windows in every form it is distributed: the installer from
GitHub Releases, the winget package and, once published, the Microsoft Store app.

## Summary

WOL Manager does not collect, store, send or share any personal information with its author or
anyone else. It has no account, no ads, no analytics and no telemetry.

## What stays on your computer

- **Your computer list.** Names, IP addresses, MAC addresses, SSH user names and notes you enter
  are saved only in `%APPDATA%\WOLManager\computers.json` on your computer. If that file cannot be
  read, WOL Manager keeps a copy next to it (`computers.json.broken-<date>`) so nothing is lost.
- **Passwords.** When you sign in to a network share, the user name and password go straight to
  Windows to open the connection. WOL Manager does not save them and does not pass them on a
  command line.

## When WOL Manager uses the network

WOL Manager does not connect to any server of its author. It only talks to the computers you add
or ask it to scan, inside your own network or at addresses you enter:

- **Wake-on-LAN** sends a broadcast "magic packet" on your local network.
- **Status checks** ping each computer in your list (ICMP, or a TCP connection if you chose TCP)
  every 10 seconds while the app is running.
- **Network scanner** pings the addresses of your local subnets and reads the Windows ARP table
  to find MAC addresses.
- **Info / Port Scan** tries TCP connections to 20 common ports of the selected computer. It reads
  no data from them.
- **RDP, SSH, Network Share, Restart and Shutdown** start the Windows tools for that (Remote
  Desktop Connection, an SSH client, File Explorer, `shutdown.exe`), which connect to the selected
  computer.
- **Links in About** open your web browser.

## Microsoft Store and Windows

Microsoft may collect information when you download, install or update apps through the Microsoft
Store, winget or Windows, under the Microsoft Privacy Statement (https://privacy.microsoft.com). The
author of WOL Manager does not receive personal information from that process.

## Children

WOL Manager collects no data from anyone, including children.

## Changes

If this policy changes, the new version will be published at this address with a new date.

## Contact

Questions about this policy: open an issue at https://github.com/toevi/WOLManager/issues.

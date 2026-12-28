![Obstruo Resolve logo: a winged vault lock with a keyhole above the Obstruo Resolve name](readme-assets/obstruo-resolve.webp)

# Obstruo Resolve

[![License: Apache 2.0](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/Obstruo-Security/Obstruo-Resolve)](https://github.com/Obstruo-Security/Obstruo-Resolve/releases/latest)
[![Platform: Windows 10/11](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6)](https://github.com/Obstruo-Security/Obstruo-Resolve)

**Windows DNS-layer content filtering and bypass-resistant parental control. An [Obstruo Security](https://github.com/Obstruo-Security) project by [DarkNem4377](https://github.com/DarkNem4377).**

Obstruo filters the internet at the DNS layer for an entire Windows machine. A
background Windows service runs a local DNS resolver that returns `NXDOMAIN` for
blocked domains and forwards everything else, pins the system to itself, closes
the common ways around a DNS filter, and defends itself against being switched
off. A separate, non-elevated dashboard lets a parent — or a person practising
self-control — manage rules behind a PIN. Nothing leaves the machine: all
configuration, blocklist data, and history live in an encrypted local database.

> Formerly named **Obstruo Security**, which is now the name of the project family.
> Downloads up to v1.0.4 still show the old name in the app.

*Platform: Windows 10/11 · Runtime: .NET 10 · Architecture: x64*

---

## 🖥️ Dashboard

![Obstruo dashboard before activation: status bar along the top, protection summary on the left, live activity feed, bypass attempts and blocklist on the right, all counters at zero](readme-assets/dashboard.png)

*Captured in v1.0.4 before protection was activated, so the counters read zero and the
status shows "Unknown". They fill in once the service is running and starts blocking.
v1.0.5 changes some of these tiles.*

- **Top bar** — threat level, protection state, and service uptime, with buttons to
  stop protection, open settings, or uninstall. Stopping, uninstalling, and saving
  settings all require your PIN or password.
- **Status strip** — whether the upstream DNS resolvers are responding, how many
  blocklist rules are loaded, and which build you are running.
- **Protection summary** — blocked lookups today and this week, a breakdown by
  category, an hourly activity chart, and the most-blocked domains of the day.
- **Live activity feed** — each blocked domain as it happens, with its time and
  category. Filter it by adult, chat, games, AI, bypass, malware, or custom blocks.
- **Bypass attempts** — today's blocked lookups of sites in the bypass category,
  such as VPNs and proxies (built in from **v1.0.5**; empty by default before that).
- **Blocklist** — rule counts per category, and PIN-protected buttons to add or
  remove your own domains (removing is new in **v1.0.5**). Built-in domains are always shown masked (`e*****e.com`).

## 🛡️ Features

> Features marked **(v1.0.4)** are only in the [v1.0.4 pre-release](https://github.com/Obstruo-Security/Obstruo-Resolve/releases/tag/v1.0.4).
> The current stable download, v1.0.3, does not include them. **(v1.0.5)** marks what
> is in the source code but not released yet.

**Content filtering**
- System-wide blocking across every browser and app — filtering happens below
  the application layer, so it can't be sidestepped by switching browsers.
- Curated built-in blocklist of 5,900+ domains (adult, adult chat, adult games,
  AI-adult) plus your own custom rules, with per-category on/off toggles.
- **VPN and proxy blocking (v1.0.5)** — a starter list of 55 well-known VPN, web
  proxy, and Tor sites. In v1.0.4 and earlier this bypass category ships empty.
- The malware category is supported but **ships empty**; it only blocks what a
  blocklist feed you configure puts in it.
- **SafeSearch enforcement (v1.0.4)** for Google, YouTube (Moderate or Strict), and Bing,
  applied at the DNS layer. On by default; DuckDuckGo offers no DNS mechanism and
  is reported honestly as unsupported.
- Optional **blocklist-feed sync** over HTTPS, to add domains from a source you
  configure. Feeds are not signature-checked, so only use a source you trust.

**Bypass resistance**
- Pins system DNS to the local resolver and blocks queries to any other DNS
  server on port 53.
- Locks encrypted DNS: blocks DoH/DoT endpoints and applies browser policies so
  Chromium/Firefox can't quietly resolve around the filter.
- **Fail-closed by design** — if the resolver can't run, name resolution stops
  rather than silently reopening the internet.

**Control & safety**
- PIN- or password-gated changes, with a recovery code if you lose both. Windows Hello
  is deliberately not offered: it would accept whoever is signed in to Windows,
  including the person being filtered.
- **Temporary blocks (v1.0.4)** — a custom block can lift itself after 15 minutes,
  1 hour, 1 day, or 1 week. Allow-list exceptions stay until you remove them,
  and can't override a domain that is on the blocklist.
- **Emergency pause** with a hard maximum duration, a cooldown between uses, and
  automatic resume — it can't be chained into a permanent bypass.
- **Self-protection** — a watchdog process keeps the service alive, a tamper
  detector reverts external DNS changes within seconds, and the service
  auto-restarts and survives reboots.

**Visibility**
- Live activity feed, block counts, per-category metrics, and uptime, all reported
  by the running service. The "Slipped through" and "Trend analysis" tiles in
  v1.0.4 and earlier are fixed text, not measurements; **v1.0.5** removes them.
- Blocked VPN and proxy lookups are recorded as incidents **(v1.0.5)**. v1.0.4 can
  do this only with a feed that fills the bypass category.
- Export the activity log to CSV or JSON **(v1.0.4)**.
- Logs auto-wipe on a configurable schedule (30-day default).
- Optional **LAN mode** (off by default) to filter DNS for other devices on the
  local network that point at this machine.

## ⚙️ How it works

Obstruo is a small set of cooperating components:

| Component | Runs as | Responsibility |
|---|---|---|
| **Service** | Windows Service (LocalSystem) | Local DNS resolver, blocklist matching, DoH/port-53 locking, tamper detection, LAN mode, logging, retention, and the IPC server |
| **Dashboard (UI)** | Standard user (WPF) | Status, activity feed, settings, setup wizard, and uninstall — a remote control for the service |
| **Watchdog** | Standalone process | Restores original DNS if an install or the service dies mid-flight |
| **Installer** | Elevated (WPF) | Install/upgrade with rollback, EULA acceptance, and service registration |

The dashboard never touches the database or privileged settings directly. It
talks to the service over an **authenticated named pipe** using a versioned JSON
message contract; every change is verified against the stored credential
service-side. All persistent data lives in a **SQLCipher-encrypted database**
whose key is a random value sealed with Windows DPAPI under the SYSTEM account —
so a standard (non-administrator) user cannot read or copy it.

## 🔒 Security & privacy model

Obstruo is built for two distinct situations, and is honest about the difference:

- **Parental control (family):** the person being filtered is a **standard user**
  without administrator rights. Here the boundaries are real — the encrypted
  database and SYSTEM-scoped key are not readable, and the DNS/DoH locks can't be
  removed without the PIN.
- **Self-control:** the person being filtered **is** the administrator. Here
  Obstruo is deliberate, high-friction resistance rather than an unbreakable
  wall — an administrator can always dismantle software on their own machine.

The full threat model — adversary, both deployment scenarios, and every
boundary spelled out — is in [SECURITY-MODEL.md](SECURITY-MODEL.md). DNS
filtering also has inherent limits (a full commercial VPN tunnels around any
DNS-based filter); those are documented in
[docs/FILTERING-LIMITATIONS.md](docs/FILTERING-LIMITATIONS.md).

**Privacy:** Obstruo runs entirely locally. It makes no telemetry or analytics
calls; the only outbound request it can make is to a blocklist-feed URL you
configure. Blocked-domain history stays on the machine and auto-wipes on
schedule.

## 📦 Installation

Download the latest `Obstruo-vX.Y.Z-win-x64.zip` from the
[Releases](https://github.com/Obstruo-Security/Obstruo-Resolve/releases) page, extract it, and
run `Obstruo.Installer.exe` (installation registers a Windows service and
requires administrator approval).

> The release marked **Latest** is the stable one. v1.0.4 is a pre-release for testing.

> Builds are currently **self-signed**, so Windows SmartScreen will warn on
> machines that don't already trust the certificate. Verify the download against
> the published `.sha256` before installing.

## 🔧 Build from source

Requires the **.NET 10 SDK** on Windows (the UI, Installer, and Watchdog target
Windows).

```bash
dotnet build Obstruo.slnx
dotnet test  Obstruo.Tests/Obstruo.Tests.csproj
```

Build the full release layout (installer + payload + standalone watchdog) and a
distributable zip:

```powershell
pwsh ./scripts/publish.ps1
```

Always use the script — assembling the `publish/` folder by hand risks shipping a
stale payload. To trust a self-signed build on your own machine:

```powershell
pwsh ./scripts/sign-selfsigned.ps1 -Path ./publish -Trust   # elevated shell
```

## 🗂️ Repository layout

| Project | Target | Role |
|---|---|---|
| `Obstruo.Service` | `net10.0` (Windows Service) | DNS resolver, blocklist store, IPC server, tamper/DoH/LAN, database, retention |
| `Obstruo.UI` | `net10.0-windows` (WPF) | Dashboard, authentication, setup wizard, settings, uninstall |
| `Obstruo.Watchdog` | `net10.0-windows` | Restores DNS if an install dies mid-flight |
| `Obstruo.Installer` | `net10.0-windows` (WPF) | Install/upgrade with rollback, EULA, service registration |
| `Obstruo.Shared` | `net10.0` | IPC contracts, enums, logging, domain masking |
| `Obstruo.Tests` | `net10.0` | xUnit test suite |

## 📚 Documentation

- [Filtering limitations & threat model](docs/FILTERING-LIMITATIONS.md) — what DNS
  filtering can and cannot catch, and the family vs self-control distinction.
- [Blocklist feed format](docs/BLOCKLIST-FEED.md) — the JSON format for the
  Settings → Blocklist Feed sync.
- [Recovery](docs/RECOVERY.md) — credential recovery and last-resort removal.
- [Threat model](SECURITY-MODEL.md) — adversary, deployment scenarios, and
  security boundaries.
- [Reporting a vulnerability](SECURITY.md) — how to disclose a security or
  privacy issue responsibly.

## 📄 License

Obstruo Resolve is open source under the **[Apache License 2.0](LICENSE)** — you
are free to use, modify, and redistribute it, including commercially, subject to
the terms of the license (see also [NOTICE](NOTICE)).

Additional documents:

- [EULA](Obstruo.Installer/Resources/EULA.txt) — End User License Agreement (shown at install).
- [Privacy Policy](Obstruo.Installer/Resources/PRIVACY-POLICY.txt) — local-only data handling.
- [Third-Party Notices](Obstruo.Installer/THIRD-PARTY-NOTICES.txt) — open-source attributions.

---
© 2026 DarkNem4377 · Licensed under Apache-2.0.

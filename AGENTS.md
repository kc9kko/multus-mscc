# AGENTS.md — working rules (multus-mscc)

This is Stew's repo on Shack and on stew-HP. Canonical remote: <https://github.com/N8VET/multus-mscc.git>. Owner: Stew (N8VET).

These are the same rules as `CLAUDE.md`. If the two files differ, `CLAUDE.md` wins.

Old root docs from before this rewrite are in `archive/docs/`. The order that wrote these pages is `.mscc-coord/reorg-06-docs.md`.

## Who owns what

Stew, in this repo: MSCC-AV (`source/client/`), Windows servers (`source/servers-windows/`), Ubuntu servers (`source/servers-linux/`), Pi servers (`source/servers-rpi/`), PSoC and keyer firmware and flash tools (`source/firmware/`), SWR meters (`swr-meter/`, HF and LF), and Maximus. Maximus is not a folder in this tree yet.

Ron owns the live WPF client, in `mscc-station` and `C:\mscc-net9`. A snapshot sits in `archive/wpf/`. This repo does not build or ship that client. Ron's Pi 2W and Orange Pi experiments stay in his repo until a project is finished and Stew decides to support it here.

## Layout

`source/client/`, `source/servers-windows/` (`output/` is git-ignored), `source/servers-linux/`, `source/servers-rpi/`, `source/firmware/` (`radio-psoc`, `keyer`, `programmers`, `black-pill`, `utilities`), `factory/`, `swr-meter/` (`HF/HF_SWR_R4_3`, `LF/LF_SWR_R4_3`), `releases/` (one current kit per flavor), `testing/` (`windows`, `amd64`, `arm64`), `tools/scripts/`, `archive/`, `docs/`, `.mscc-coord/`.

The operator map is `README.md`. The long map is `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`.

## Versions and release flow

Do not bump a version unless the order says so. Today: Windows ms-sdr **3.221**, Ubuntu ms-sdr **3.217**, Pi ms-sdr **3.227**, MSCC-AV app **1.8.0**, kit **R12-13-0**. The kit number and the app version both live in `source/client/kit-versions.md`. That file feeds the kit README version table and the GitHub Release notes table.

Build in `source/`. Compiler output is git-ignored (`output/`, `publish/`, `bin/`, `obj/`). Copy a kit into `testing/windows`, `testing/amd64`, or `testing/arm64` and try it. When the test passes, clear `testing/` and put the current kit in the matching `releases/` folder and attach it to a GitHub Release. One current kit per flavor. MSCC kit `.exe` and `.deb` files are not committed. SWR meter `.bin` files under `releases/swr-meter-hf/` and `releases/swr-meter-lf/` are committed.

## Standing Build rules

- Commit only. Build does not push.
- One machine at a time.
- Pull before a new commit on a host. Build itself never pulls, merges, or rebases. That pull is for the person, or a later order that says Stew has pulled.
- After a Build order: write the report file, commit it, and reply with only the hash and the path.
- STOP notes up front. Plain definite wording. Printable checklists.
- Shack is the radio PC: never run servers or kit executables, never Connect.
- Never touch `C:\mscc-net9`, the retired `C:\mscc-avalonia`, or the real `%LocalAppData%`. `C:\mscc-av` is written only by deploy-to-working-folder.ps1 when an order says so.
- Never run `Initialize.bat`.
- Never commit `bin/`, `obj/`, `publish/`, or kit binaries.
- 192.168.x.x addresses may stay visible. Every other real IP is written `x.x.x.NNN` (the last octet is kept). 127.0.0.1, ::1, and 0.0.0.0 may stay. Version numbers that look like IPs are not IPs; leave them.
- PSoC and Keil firmware builds only on Shack.
- stew-HP `.deb` work ends with `pkexec apt install` and a version check.
- MSCC-AV Windows briefs end with publish, then deploy, then Stew compiles `Avalonia.aip`.
- No new protocol commands without Stew's OK.

## Later items

The list, with a priority on each item, is in `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`. Do not start those items from a docs order.

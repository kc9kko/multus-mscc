# reorg-07: pre-push IP mask and tracking fix

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

## What this does for you

This order gets the tree ready for the later squash and first push.

- Stew's IP rule is applied in every tracked file: **192.168.x.x may stay
  visible.** Every other real IP is masked.
- The packaging script
  `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`
  is tracked (it is needed to build the Linux UI package).
- A proof grep shows no leftover non-192.168 real IPs.
- The standing IP rule in `CLAUDE.md` and `AGENTS.md` is updated to match.

No compile. No version or program-logic changes. Do not squash and
do not push. The squash brief is `.mscc-coord/reorg-08-squash-first-push.md`.
Leave that file untracked. Do not add it in this order.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Do not run** any `.exe`, server, Connect, `Initialize.bat`, or
  `stage.ps1`. Shack is the radio PC.
- **Do not push. Do not pull, merge, or rebase.**
- **Do not change program source logic** and **do not bump versions.**
  Windows ms-sdr stays **3.219**. Ubuntu stays **3.216**. Pi stays
  **3.227**. The Avalonia app stays **1.8.0**. The kit stays
  **R12-02-0**. If a code default is a non-192.168 real IP (none were
  found when this brief was written), change **only that default
  value** to a placeholder. Do not change any other line of logic.
- **Do not delete** leftover binaries from disk.
- **Never commit** `bin/`, `obj/`, `publish/`, kit `.exe` / `.deb`
  files, `source/servers-windows/output/`, or anything under
  `testing/` except `testing/README.md`. The one exception in this
  order is the ignored packaging script named above, which you will
  un-ignore and add.
- Use PowerShell. Do not use `&&` between commands; use `;`. Windows
  PowerShell 5.1 is enough. `pwsh` is not required.
- If a STOP below is hit, stop, write what you found, and do not
  commit a half-done tree.

## Mask style (already decided)

Use **`x.x.x.NNN`**, keeping the last octet.

Examples: `x.x.x.157` becomes `x.x.x.157`. `x.x.x.96` becomes
`x.x.x.96`. The typo `x.x.x.99` becomes `x.x.x.99`.

Do not use a different placeholder form (`10.1.2.x`, `192.0.2.x`,
`x.x.x.x` with no last octet) for a newly masked address. Convert
those older placeholder forms to `x.x.x.NNN` when you find them, so
the tree has one style.

If you ever have to change a **code default** (a string that a
program parses as an IP), do not put `x.x.x.NNN` in the code; that
value will not parse. Use `192.168.0.1` as the placeholder default,
and write in the report that only the default changed, not the
logic. Notes, reports, comments, and logs use `x.x.x.NNN`.

## What may stay visible

- **192.168.x.x** (Stew's rule).
- **127.0.0.1** and **::1** (loopback).
- **0.0.0.0** (listen-all / unknown).
- **255.255.255.0** and **255.255.255.255** (netmask / broadcast).
- **Version numbers and other dotted quads that are not addresses**,
  including: WPF and Actual Installer `10.x` (`FileVersion 10.13.2.0`,
  Actual Installer `10.10.0.0`); assembly versions such as `1.0.0.0`
  and `4.0.0.0`; Avalonia `1.8.0.0`; PSoC Creator versions such as
  `4.2.0.641` and `4.4.0.80`; installer names such as `020.03.04.1`
  and `023.02.17.01`; autoconf / Android / Java path versions;
  libusb "section 9.6.2.1" citations; the C standard cite
  `C11 6.3.1.4`; and a Zulu Java path `zulu8.64.0.19-...`.
- ISO timestamps are not IPv6. Do not treat them as addresses.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not.
3. `git status` should be a clean tree on `main` at `fa8c0f9`
   (`Reorg 06: report`), plus this brief (untracked) and, if present,
   the untracked order 8 brief. Record `git log -3 --oneline` and
   `git branch -vv` in the report. **STOP** if HEAD is not `fa8c0f9`
   (or a later commit Stew has already accepted), or if the tree has
   unexpected dirty files. Add this brief in the first commit of this
   order. **Do not add** `.mscc-coord/reorg-08-squash-first-push.md`.
4. Confirm
   `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`
   is on disk (1,982 bytes today) and is ignored. **STOP** if it is
   missing.

## Decisions already made (do not reopen)

1. 192.168.x.x stays visible. Every other real IP is masked as
   `x.x.x.NNN` (last octet kept). This applies to notes, reports,
   history files, and code defaults alike.
2. Version numbers that look like IPs are not IPs. Leave them.
3. The typo `x.x.x.99` is masked as `x.x.x.99`. The adjacent
   real address `192.168.12.99` stays, because it is 192.168.
4. Older placeholder IPs `x.x.x.96`, `x.x.x.99`, `x.x.x.10`,
   `x.x.x.96`, and `x.x.x.99` are rewritten to `x.x.x.NNN` so
   one style is used.
5. The packaging script named above is source, not build output. It
   must be tracked. Un-ignore it with a negation rule, then `git add`
   that file only. Do not add other ignored files under `bin/`.
6. No squash and no push in this order.

## Steps

Every step below is **Immediate**.

### 1. Mask the known non-192.168 addresses

Replace every hit below. Keep surrounding wording. Do not rewrite the
rest of those files.

| File | From | To |
|---|---|---|
| `source/servers-windows/mscc-remote-audio/LINUX-REMOTE-MIC-TX-TROUBLESHOOT.md` | `x.x.x.94` | `x.x.x.94` |
| same file | `x.x.x.96` | `x.x.x.96` |
| `source/servers-windows/mscc-remote-audio/REMOTE-AUDIO-PUNCHLIST.md` | `x.x.x.157` | `x.x.x.157` |
| same file | `x.x.x.1` | `x.x.x.1` |
| `source/servers-rpi/CLAUDE-history.md` | `x.x.x.99` | `x.x.x.99` |
| `.mscc-coord/reorg-06-report.md` | `x.x.x.99` | `x.x.x.99` |
| `.mscc-coord/cmd-121b-report.md` | `x.x.x.96` | `x.x.x.96` |
| same file | `x.x.x.99` | `x.x.x.99` |
| `.mscc-coord/cmd-114-avalonia-host-switch-fix.md` | `x.x.x.10` | `x.x.x.10` |
| `.mscc-coord/cmd-115-avalonia-windows-remote-audio.md` | `x.x.x.10` | `x.x.x.10` |
| `.mscc-coord/cmd-124-report.md` | `x.x.x.96` | `x.x.x.96` |
| same file | `x.x.x.99` | `x.x.x.99` |

In the Tailscale packet line, keep the port and the rest of the
layout: `x.x.x.94.xxxxx > x.x.x.96.9101` becomes
`x.x.x.94.xxxxx > x.x.x.96.9101`.

In `CLAUDE-history.md`, the typo sentence should still say the typo
was corrected to `192.168.12.99`.

### 2. Find any other real IP and mask it the same way

Search all tracked text. Do not skip `archive/` or history files.

```
git grep -I -n -E "([0-9]{1,3}\.){3}[0-9]{1,3}"
```

Mask every remaining real non-192.168 address as `x.x.x.NNN`. Leave
the allowed items listed above. If a new real IP appears in **code**
as a default, change only that default to `192.168.0.1` and record
it in the report.

### 3. Update the standing IP rule in the living docs

In `CLAUDE.md` and `AGENTS.md`, replace the short "Mask IPs (LF ends
in .96, HF ends in .99)" line with Stew's rule, in definite wording:

192.168.x.x addresses may stay visible. Every other real IP is
written `x.x.x.NNN` (the last octet is kept). 127.0.0.1, ::1, and
0.0.0.0 may stay. Version numbers that look like IPs are not IPs;
leave them.

The two files must still agree. If they differ, `CLAUDE.md` wins.

### 4. Track the packaging script

In `source/client/.gitignore`, the line `bin/` currently hides the
script. The existing re-include `!packaging/mscc-avalonia/usr/bin/`
does not cover `usr/share/.../bin/`. After that re-include, add:

```
!packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/
!packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh
```

Then:

```
git add source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh
```

Confirm `git ls-files` lists that path, `git check-ignore -v` on it
prints nothing, and no other new file under a `bin/` folder is
staged. `git ls-files -ci --exclude-standard` must be empty.

### 5. Proof greps

**IPs.** Re-run the IPv4 search on tracked text. Every hit must be
one of: a 192.168.x.x address; 127.0.0.1; 0.0.0.0; a 255.255.255.x
netmask or broadcast; or a version / citation / path as listed
above. Print the leftover non-192.168 hits in the report, each with
a short reason (version, loopback, netmask, citation, path).
**STOP** if any leftover is a real host address, a Tailscale
address, a 10.42.x address, `x.x.x.99`, `10.1.2.x`, or
`192.0.2.x`.

Do not treat ISO timestamps as IPv6. Search separately for real
IPv6 (leave `::1`). **STOP** if you find an unmasked real IPv6
address.

**Secrets.** Search tracked text for tokens, private keys, and
password assignments, for example:

```
git grep -I -i -E "(api[_-]?key|secret[_-]?key|github_pat|ghp_[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}|BEGIN (RSA |OPENSSH |EC )?PRIVATE|xox[baprs]-|sk_live_|password\s*[:=]\s*['\"][^'\"]+|Authorization: Bearer)"
```

**STOP** if a real secret is found. Mentions of the word "password"
in ordinary prose are not a secret.

### 6. PathCheck and size check (Immediate; no build)

Confirm these exist. **STOP** if any is missing:

- `CLAUDE.md`, `AGENTS.md`, `README.md`
- `.mscc-coord/MSCC-WHERE-THINGS-LIVE.md`
- `source/client/kit-versions.md` with `kit=R12-02-0` and `gui=1.8.0`
- the packaging script, now tracked
- `docs/NOT-IN-GIT-COPY-LIST.md`

Also:

- `git ls-files -ci --exclude-standard` is empty.
- No tracked file is over 100 MiB. Report the tracked file count,
  the total tracked size, and the largest tracked file (after this
  order the packaging script is an extra tracked file of 1,982
  bytes).
- Versions unchanged: 3.219 / 3.216 / 3.227 / 1.8.0 / R12-02-0.
- You did not touch `mscc-station`, `C:\mscc-net9`,
  `C:\mscc-avalonia`, or `%LocalAppData%`. You may record their
  directory mtimes (order 6 had `C:\mscc-avalonia` at 2026-11-29
  1:12:34 PM ET and `C:\mscc-net9` at 2026-11-28 11:54:56 AM ET).

### 7. Commits (no push)

```
git commit -m "Reorg 07: pre-push IP mask and tracking fix"
```

Include this brief, the masked files, the living-doc rule update,
the `.gitignore` change, and the newly tracked packaging script.
Do not stage `publish/`, `output/`, kit binaries, or the order 8
brief. Do not push. Record the hash.

Then write `.mscc-coord/reorg-07-report.md` with: pre-check, every
file you edited, the from/to for each masked address, confirmation
that no code default had to change (or the exact default you
changed), the proof-grep leftovers with reasons, the packaging
script now tracked, `ls-files -ci` empty, tracked size, both commit
hashes, confirmation you did not run any program, and confirmation
you did not touch `mscc-station` / `C:\mscc-net9` /
`C:\mscc-avalonia` / `%LocalAppData%`. Then:

```
git add .mscc-coord/reorg-07-report.md
git commit -m "Reorg 07: report"
```

Do not push.

**Chat reply:** after both commits, reply in chat with **only** the
report commit hash and the path `.mscc-coord/reorg-07-report.md`.

## Checklist (print and tick)

- [ ] Remote is `https://github.com/N8VET/multus-mscc.git`
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [ ] Did not change program source logic or bump versions (Windows ms-sdr 3.219, Ubuntu 3.216, Pi 3.227, app 1.8.0, kit R12-02-0)
- [ ] Non-192.168 real IPs masked as `x.x.x.NNN` in all tracked files; 192.168.x.x left visible
- [ ] Version numbers that look like IPs were left alone
- [ ] Living-doc IP rule updated in `CLAUDE.md` and `AGENTS.md`
- [ ] Packaging script un-ignored, `git add`ed, and tracked; `git check-ignore` is quiet on it
- [ ] Order 8 brief not staged
- [ ] IP proof grep has no leftover real non-192.168 host addresses
- [ ] Secret grep is clean
- [ ] `git ls-files -ci --exclude-standard` is empty; PathCheck passed; no tracked file over 100 MiB
- [ ] Commit 1: `Reorg 07: pre-push IP mask and tracking fix`
- [ ] Commit 2: `Reorg 07: report`

# Reorg 08 report

Work was only in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`. Nothing was pulled, merged, rebased, or pushed. Build does not push. `pre-squash-backup` stays on this PC. Stew pushes `main` himself with GitHub Desktop.

## Pre-check

Remote fetch and push: `https://github.com/N8VET/multus-mscc.git` only. No second remote.

```
4cbbff1 Reorg 07: report
5313515 Reorg 07: pre-push IP mask and tracking fix
fa8c0f9 Reorg 06: report
54e8724 Reorg 06: docs for new layout
caf709b Reorg 05b: report
```

Starting HEAD is `4cbbff1c385839198d656b9a762011524e2621ac` (`Reorg 07: report`). `main` tracks `origin/main` (gone). The tree was clean except the untracked brief `.mscc-coord/reorg-08-squash-first-push.md`. Order 7 has passed and Stew said go.

The shell starts in `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`. Every command for this order changed directory to multus-mscc before git or file work. No file under `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%` was written. Directory mtimes at pre-check:

- `C:\mscc-avalonia` `2026-11-29T13:12:34.7126470-05:00`
- `C:\mscc-net9` `2026-11-28T11:54:56.4860841-05:00`
- `%LocalAppData%` `2026-11-28T16:42:45.6574272-05:00`

## Proof grep

The order 7 checks were run again on this HEAD.

The IPv4 search found 44 distinct dotted quads and 516 hits. No leftover real non-192.168 host address. What remains is 192.168.x.x, 127.0.0.1, 0.0.0.0, netmask `255.255.255.0`, broadcast `255.255.255.255`, and version, citation, or path quads (installer names, WPF and Actual Installer FileVersions, Avalonia `1.8.0.0`, PSoC Creator, fldigi, the C11 cite, USB spec sections, the Zulu Java path, GLM, portaudio linker versions, an Android CMake path, and one byte sequence inside a keyer PDF).

The secret pattern matches once: the documented search command in `.mscc-coord/reorg-07-prepush.md`. That line is the pattern itself, not a token. No real secret.

`git ls-files -ci --exclude-standard` is empty. 5,176 tracked files. No tracked file is over 100 MiB. Largest tracked file is 12,717,715 bytes, `source/firmware/programmers/windows/keyer-flash/keyer-flash-gui.exe`.

The packaging script is tracked. Nothing is tracked under `source/servers-windows/output/` or `archive/**/publish/`. `testing/` tracks only `testing/README.md`.

Tracked `.exe` and `.deb` files are firmware programmer tools, not kits: `proficio-flash-tools_1.0.5_all.deb`, `keyer-flash-gui.exe`, `keyer-flash.exe`, two copies of `dfu-util.exe`, `stm32-app-flash.exe`, and `source/firmware/utilities/bootloader.exe`.

Versions, read from the files, not from a build: Windows ms-sdr `VERSION_MINOR` 219, Ubuntu 216, Pi 227, app `gui=1.8.0`, kit `R12-02-0`.

## Copy list

In `docs/NOT-IN-GIT-COPY-LIST.md`, the row for `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh` now says the script is in git, 1,982 bytes, and is **not needed** as a hand copy to NEW-HP. A fresh clone already has it. The other rows were left alone.

## Backup

`pre-squash-backup` is created at the commit that contains this report. That branch is not pushed. Build does not push any branch, tag, or `git push --all`.

## After this commit

This file is committed on the old `main` before the backup is recorded. It is not edited after the squash. Build then records `pre-squash-backup`, makes one orphan commit `multus-mscc initial import (reorganized, R12-02-0)`, checks that `git diff --stat pre-squash-backup HEAD` prints nothing, and renames that branch to `main`. The old history stays only on `pre-squash-backup`.

The import-commit hash will be in the Build chat reply (only the hash and `.mscc-coord/reorg-08-report.md`).

## GitHub Desktop (Stew)

1. Open GitHub Desktop.
2. Select the repository multus-mscc at `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
3. Confirm the current branch is `main`, and the remote is N8VET/multus-mscc (`https://github.com/N8VET/multus-mscc.git`).
4. Open the History tab. You should see one commit: `multus-mscc initial import (reorganized, R12-02-0)`.
5. `pre-squash-backup` may appear as a local branch. Stay on `main`. Do not click Publish branch on `pre-squash-backup`. Do not push that branch.
6. Confirm there are no uncommitted changes. If Desktop shows changed files, stop and ask before pushing.
7. Click Push origin. That publishes `main` only. If Desktop asks to publish a branch while you are on `main`, that is the first push of `main`. If it asks while you are on `pre-squash-backup`, switch back to `main` and do not publish the backup.
8. On https://github.com/N8VET/multus-mscc confirm: the default branch is `main`, there is one commit, and `pre-squash-backup` is not on GitHub.

## Checklist

Items that are true in this commit are ticked. The squash steps run after this file is committed. This file is not edited again. The chat reply is sent only if those steps succeed.

- [x] Order 7 has passed review and Stew said go
- [x] Remote is `https://github.com/N8VET/multus-mscc.git` only
- [x] Did not pull, merge, rebase, or push
- [x] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [x] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [x] Pre-squash IP / secret / size / ignore proofs passed
- [x] This brief and the report were committed on old `main` (or already in HEAD) before the backup was recorded
- [ ] `pre-squash-backup` points at that pre-squash HEAD
- [ ] One import commit: `multus-mscc initial import (reorganized, R12-02-0)`
- [ ] `git diff --stat pre-squash-backup HEAD` is empty
- [ ] `main` now points at the import commit; old history is only on `pre-squash-backup`
- [x] Did not push. Did not publish `pre-squash-backup`
- [ ] Working tree is clean, so Stew can push `main` from GitHub Desktop

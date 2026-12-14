# reorg-08: squash to one commit, then Stew pushes

**Repo:** `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc` on **Shack** only.
Stew's repo (`N8VET/multus-mscc`). Do not touch Ron's `mscc-station`.

**Do this order only after order 7 has been reviewed and has passed,
and only after Stew says go.**

## What this does for you

This order replaces the local multi-commit reorg history with **one**
new commit on `main`, with the same files as the pre-squash HEAD. A
local backup branch keeps the old history. **Build does not push.**
After Build finishes, **Stew pushes `main` himself with GitHub
Desktop.** The backup branch stays on this PC only.

## STOP notes (read first)

- Work on **Shack only**, in `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
- **Never touch** `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`,
  `C:\mscc-net9`, `C:\mscc-avalonia`, or anything under `%LocalAppData%`.
- **Do not run** any `.exe`, server, Connect, `Initialize.bat`, or
  `stage.ps1`. Shack is the radio PC.
- **Do not push. Do not pull, merge, or rebase.** Do not
  `git push --all`. Do not publish tags or extra branches. The first
  push is Stew's, of `main` only, with GitHub Desktop.
- **Never publish** the local branch `pre-squash-backup`. Do not
  push it. Do not click **Publish branch** on it in GitHub Desktop.
- **Do not change program source logic** and **do not bump versions.**
  Windows ms-sdr stays **3.219**. Ubuntu stays **3.216**. Pi stays
  **3.227**. The Avalonia app stays **1.8.0**. The kit stays
  **R12-02-0**.
- **Never commit** `bin/`, `obj/`, `publish/`, kit `.exe` / `.deb`
  files, `source/servers-windows/output/`, or anything under
  `testing/` except `testing/README.md`. After order 7 the packaging
  script
  `source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`
  is tracked on purpose; it stays tracked.
- **Do not** `git add -A` or `git add .`. Those can pick up ignored
  kit binaries. Stage only what this brief names, or commit the
  already-staged tree after the orphan checkout.
- Use PowerShell. Do not use `&&` between commands; use `;`. Windows
  PowerShell 5.1 is enough. `pwsh` is not required.
- If a STOP below is hit, stop, write what you found, and do not
  replace `main` with a bad tree. The backup branch must still point
  at the pre-squash commit.
- Confirm `origin` is `https://github.com/N8VET/multus-mscc.git`.
  **Do not push to Ron's repo** (`w4mmp-ron/mscc-station`). Do not
  add that remote.

## What Stew does after Build finishes (Build does not push)

The backup branch is a local safety copy of the old reorg history.
It must not be published.

1. Open **GitHub Desktop**.
2. Select the repository **multus-mscc** at
   `C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`.
3. Confirm the current branch is **main**, and the remote is
   **N8VET/multus-mscc** (`https://github.com/N8VET/multus-mscc.git`).
4. Open the **History** tab. You should see **one** commit:
   `multus-mscc initial import (reorganized, R12-02-0)`.
5. Look at the branch list. **pre-squash-backup** may appear as a
   local branch. Stay on **main**. Do **not** click **Publish
   branch** on `pre-squash-backup`. Do not push that branch.
6. Confirm there are no uncommitted changes. The change list should
   be empty. If Desktop shows changed files, stop and ask before
   pushing.
7. Click **Push origin**. That publishes **main** only. If Desktop
   asks to publish a branch while you are on **main**, that is the
   first push of `main`, and that is the one you want. If it asks
   while you are on `pre-squash-backup`, switch back to **main** and
   do not publish the backup.
8. On https://github.com/N8VET/multus-mscc confirm: the default
   branch is `main`, there is one commit, and `pre-squash-backup`
   is **not** on GitHub.

## Standing Build rules (still in force)

- Commit only. Build does not push.
- One machine at a time.
- Pull before a new commit on a host. Build itself never pulls,
  merges, or rebases.
- After this order: write the report, then reply with only the
  import-commit hash and the report path.
- STOP notes up front. Plain definite wording. Printable checklists.
- Shack is the radio PC: never run servers or kit executables, never
  Connect.
- Never touch `C:\mscc-net9`, `C:\mscc-avalonia`, or the real
  `%LocalAppData%`.
- Never run `Initialize.bat`.
- Never commit `bin/`, `obj/`, `publish/`, or kit binaries (except
  the packaging script already tracked after order 7).
- IP rule: 192.168.x.x may stay visible. Every other real IP is
  written `x.x.x.NNN` (last octet kept). 127.0.0.1, ::1, and 0.0.0.0
  may stay. Version numbers that look like IPs are not IPs.
- PSoC and Keil firmware builds only on Shack.
- No new protocol commands without Stew's OK.

## Pre-check

1. `cd C:\Users\n8vet\OneDrive\Documents\github\multus-mscc`
2. `git remote -v` must be `https://github.com/N8VET/multus-mscc.git`
   for fetch and push. **STOP** if it is not, or if a second remote
   points at Ron's repo.
3. Order 7 must already be on `main` and must have passed review.
   At the start of this order, HEAD should be `4cbbff1`
   (`4cbbff1c385839198d656b9a762011524e2621ac`, `Reorg 07: report`).
   The layout commit just before it is `5313515`
   (`Reorg 07: pre-push IP mask and tracking fix`). **STOP** if HEAD
   is not `4cbbff1` (or a later commit Stew has already accepted).
4. `git status` should be clean except this brief if it is still
   untracked. Record `git log -5 --oneline`, `git rev-parse HEAD`,
   and `git branch -vv` in the report.
5. Repeat the order 7 proof checks. **STOP** if any fails:
   - IP grep: no leftover real non-192.168 host addresses
     (192.168.x.x, loopback, 0.0.0.0, netmasks, and version /
     citation / path dotted quads may remain).
   - Secret grep clean (same patterns as order 7).
   - `git ls-files -ci --exclude-standard` is empty.
   - No tracked file over 100 MiB.
   - The packaging script is tracked.
   - No tracked kit `.exe` or `.deb`. No tracked
     `source/servers-windows/output/`. No tracked `publish/` under
     `archive/`.
   - Versions unchanged: 3.219 / 3.216 / 3.227 / 1.8.0 / R12-02-0.

## Decisions already made (do not reopen)

1. The published history will be **one** new commit on `main`, not
   the multi-commit reorg history.
2. That commit's tree must be **identical** to the pre-squash HEAD.
   `git diff --stat pre-squash-backup HEAD` must print nothing.
3. The old history is kept on a local branch named
   `pre-squash-backup`. That branch is never pushed.
4. Build does not push. Stew pushes `main` with GitHub Desktop.
5. The import commit message is:
   `multus-mscc initial import (reorganized, R12-02-0)`.

## Steps

### 1. Put this brief (and the report shell) on old `main` first

The later `git diff --stat` must be empty, so anything that should
be in the import has to be on `main` **before** you record the
backup.

If this brief is still untracked:

```
git add .mscc-coord/reorg-08-squash-first-push.md
```

Also fix one stale sentence left from order 7. In
`docs/NOT-IN-GIT-COPY-LIST.md`, the row for
`source/client/packaging/mscc-avalonia/usr/share/mscc-avalonia/bin/mscc-avalonia-remote-audio.sh`
still says the file stays off the index and is **needed to build**
on a fresh clone. After order 7 that script is tracked. Update that
row (and any sentence that still says it is untracked) to say it is
in git, 1,982 bytes, and is **not needed** as a hand copy to NEW-HP.
Leave the other rows alone. Stage that file in this same commit.

Write `.mscc-coord/reorg-08-report.md` now, **before** the orphan
checkout, with: the pre-check results, the starting HEAD (`4cbbff1`
unless Stew accepted a later commit), the proof-grep summary,
confirmation the copy-list row was fixed, confirmation the backup
branch will not be pushed, and the GitHub Desktop steps Stew will
use. Leave a line
that says the import-commit hash will be in the Build chat reply
(only the hash and this report path). **Do not edit this report
after the squash.** Editing it would dirty the tree or add a second
commit. Then:

```
git add .mscc-coord/reorg-08-report.md
git commit -m "Reorg 08: squash brief"
```

Do not push. If this brief and a complete report are already in
HEAD, skip the extra commit.

The working tree must now be clean. **STOP** if it is not.

### 2. Record the backup and the pre-squash hash

```
git rev-parse HEAD
git branch pre-squash-backup HEAD
```

Write down that hash. `pre-squash-backup` must point at it. Do not
push this branch.

### 3. Orphan checkout and the one import commit

```
git checkout --orphan squash-temp
```

The index should already hold the same tracked files as
`pre-squash-backup`. Look at `git status`. **STOP** if unexpected
files are staged, or if ignored kit binaries are staged. **Do not**
`git add -A` or `git add .`.

```
git commit -m "multus-mscc initial import (reorganized, R12-02-0)"
```

### 4. Prove the tree matches, then replace `main`

```
git diff --stat pre-squash-backup HEAD
```

This must print **nothing**. Also `git diff --quiet pre-squash-backup HEAD`
must exit 0. **STOP** if it does not. If that happens, stay on
`squash-temp`, do not rename `main`, and leave `pre-squash-backup`
as it is.

If the diff is empty:

```
git branch -M main
```

You are now on `main`. `git log --oneline` should show **one**
commit with the import message. Confirm:

```
git rev-parse pre-squash-backup
git log -1 --format="%H %s" pre-squash-backup
git log -1 --format="%H %s" HEAD
git diff --stat pre-squash-backup HEAD
```

`pre-squash-backup` still has the old hash (the many-commit history).
`HEAD` is the new single import commit. The diff is still empty.

Do not add another commit. Do not amend. Do not push.

### 5. PathCheck after the replace

- Remote is still only `https://github.com/N8VET/multus-mscc.git`.
- Current branch is `main`, one commit, tree clean.
- `pre-squash-backup` exists locally and was not pushed
  (`git ls-remote --heads origin` must not list
  `pre-squash-backup`; it should still be empty if nothing has
  ever been pushed).
- `git ls-files -ci --exclude-standard` is empty.
- No tracked file over 100 MiB.
- The packaging script is still tracked.
- No tracked kit `.exe` / `.deb`, no tracked `output/`, no tracked
  `archive/**/publish/`.
- You did not touch `mscc-station`, `C:\mscc-net9`,
  `C:\mscc-avalonia`, or `%LocalAppData%`.

### 6. Chat reply (no second commit)

Do not edit and do not commit the report again. Reply in chat with
**only** the import-commit hash and the path
`.mscc-coord/reorg-08-report.md`.

## Checklist (print and tick)

- [ ] Order 7 has passed review and Stew said go
- [ ] Remote is `https://github.com/N8VET/multus-mscc.git` only
- [ ] Did not pull, merge, rebase, or push
- [ ] Did not touch `mscc-station`, `C:\mscc-net9`, `C:\mscc-avalonia`, or `%LocalAppData%`
- [ ] Did not run servers, kit executables, Connect, `Initialize.bat`, or `stage.ps1`
- [ ] Pre-squash IP / secret / size / ignore proofs passed
- [ ] This brief and the report were committed on old `main` (or already in HEAD) before the backup was recorded
- [ ] `pre-squash-backup` points at that pre-squash HEAD
- [ ] One import commit: `multus-mscc initial import (reorganized, R12-02-0)`
- [ ] `git diff --stat pre-squash-backup HEAD` is empty
- [ ] `main` now points at the import commit; old history is only on `pre-squash-backup`
- [ ] Did not push. Did not publish `pre-squash-backup`
- [ ] Working tree is clean, so Stew can push `main` from GitHub Desktop

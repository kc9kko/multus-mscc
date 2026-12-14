# releases

This folder holds the current kit for each kind of install. It is a window onto the finished files, not a second copy of the source.

1. Build the kit.
2. Copy it into `testing/`. That folder syncs with OneDrive. Install from there, including an offline install when every file that machine needs is in the testing folder.
3. When the kit is stable, put that one current kit in the matching folder here, and upload the same files to a GitHub Release.
4. MSCC `.exe` and `.deb` files are not committed. Meter `.bin` files in `releases/swr-meter-hf/` and `releases/swr-meter-lf/` are committed.
5. Older kits are not deleted. Move them to `releases/_old/`. That folder stays on disk and is ignored by git.

| Folder | What it is |
|---|---|
| `windows-mscc-av/` | Current MSCC-AV Windows installer |
| `windows-legacy-wpf/` | Last official WPF Windows installer, kept for an old machine |
| `ubuntu-amd64/` | Current Ubuntu kit (servers and MSCC-AV together) |
| `pi-arm64/` | Raspberry Pi 64-bit kit, when one is shipped |
| `utilities/` | Later offline / utilities kit |
| `swr-meter-hf/` | Current stable HF meter firmware (tracked `.bin`) |
| `swr-meter-lf/` | Current stable LF meter firmware (tracked `.bin`) |
| `_old/` | Older kits, still on disk, not in git |

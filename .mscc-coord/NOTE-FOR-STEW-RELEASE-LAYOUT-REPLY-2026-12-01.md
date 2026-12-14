# Note for Stew: your release layout questions (2026-12-01)

Stew,

Thanks for the map and the plan. The `releases/` folder with copies is fine with me. My answers:

1. **MSCC.aip paths: yes, done.** The project now uses paths relative to its own folder:
   SourceDir = `payload`, the output folder = `..\..\..\installers\windows`, and the ReadMe page =
   `settings-note.rtf`. I tested it: built from another folder, it made the same installer as
   R11-30-3 (same size, same files inside), and R12-01-0 was built with it. It should build on
   Shack as it is.

2. **The two old .aip files: yes, removed.** The repo-root `MSCC.aip` (R11-16-0) and
   `mscc-ui/MSCC.aip` (R9-6-1) are gone; nothing used them. `mscc-ui/installer/windows/MSCC.aip`
   is now the only one. Also in R12-01-0.

3. **Moving windows-wpf or the payload into releases/: no.** Please leave them where they are.
   stage.ps1, the server projects, MSCC.aip and our release steps all use those folders, and the
   copies in `releases/` already give you one place to look.

Your Windows servers in windows-wpf (ms-sdr 3.219, recv 3.158, trans 3.162) are in the R12-01-0
Windows installer. I'll test FM, session release and calibration writes on Windows later and
let you know.

73,
Ron

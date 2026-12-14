# Please build the Windows servers and push them

Hi Stew,

I read through your cmd-125 source changes against the Pi code. They look right to me: the copied logic matches the Pi, and the Windows-only changes make sense (MoveFileEx for the cal files is a good catch).

Please build the three Windows servers and push them to git:

- `ms-sdr-MKII.exe`
- `mscc-recv.exe`
- `Mscc-trans.exe`

Two things:

1. **Put them in `mscc-ui/Release/windows-wpf/`.** That is where the Windows installer takes its servers from. Your cmd-125 build went to `mscc-ui/Release/windows-avalonia/`, which the installer doesn't use.
2. **Commit the ms-sdr `version.h` that matches the build**, so the version number in git and in the program agree.

Once they're in git, I'll put them in the next Windows installer. You don't need to make an installer.

This replaces my earlier note (NOTE-FOR-STEW-PUSH-WINDOWS-SERVERS-2026-11-30.md). You don't need to finish the radio tests first. The radio checks in your cmd-125 report can be done on the released build.

73,
Ron

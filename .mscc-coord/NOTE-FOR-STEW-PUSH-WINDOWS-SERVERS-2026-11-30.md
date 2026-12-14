# Please push the Windows servers

Hi Stew,

Thanks for catching the Windows servers up with the Pi (cmd-125). The source is in git, but the built programs are not, so I can't put them in a release yet.

When you have tested them with the radio, please push the three server programs:

- `ms-sdr-MKII.exe` (3.218)
- `mscc-recv.exe` (3.158)
- `Mscc-trans.exe` (3.162)

**Please put them in `mscc-ui/Release/windows-wpf/`.** That is the folder the Windows installer takes its servers from. Your cmd-125 build wrote them to `mscc-ui/Release/windows-avalonia/` instead, and the installer would not pick them up from there.

Please also commit the ms-sdr `version.h` that matches the build, so the next build doesn't jump a number.

Once they're pushed, I'll cut a release with them in the Windows installer. You don't need to build an installer.

73,
Ron

# Reply to your test list (cmd-125 and cmd-126)

Hi Stew,

Thanks for the test list. Three things:

## 1. Ubuntu tests are yours

I don't have an Ubuntu machine, so I can't test the Ubuntu side. Please do these three on your Ubuntu laptop:

- FM mode
- Session release
- Calibration writes

## 2. Windows servers: please push them

I'll do the three Windows tests, but the new exes aren't in git yet. Your build put them in `mscc-ui/Release/windows-avalonia/` on your machine. `mscc-ui/Release/windows-wpf/` still has the old ones.

As in my earlier note (`NOTE-FOR-STEW-BUILD-AND-PUSH-WINDOWS-SERVERS-2026-11-30.md`), please build ms-sdr-MKII.exe, mscc-recv.exe and Mscc-trans.exe into `mscc-ui/Release/windows-wpf/` and push them with the matching `version.h` files. Then I'll test them on Windows.

## 3. Drop the "board SWR" fallback idea

The board SWR in the Windows ms-sdr is the old mWattmeter-III code in `meter.c`. It isn't in the project and its thread start is commented out in `main.c`, so it never reads anything. The `SWR = 0.0` you added in `comm-port.c` is only a placeholder.

The WiFi meter is the only real SWR source, the same as on the Pi. With no WiFi meter, CAT RM reporting 1.0 is the right answer. There's no need to bring the old wattmeter code back.

73,
Ron

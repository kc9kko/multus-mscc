# Windows servers

This folder is the Windows server tree: ms-sdr, recv, trans, mscc-init, remote audio, and the Windows `init-files`. It is not the GUI.

The WPF client is in `archive/wpf/windows-work-tree/mscc-mscc/mscc-new/`. MSCC-AV is `source/client/`.

Build with Visual Studio, Configuration **MFC**, Platform **Win32**. Output is `output/` next to these projects. That folder is git-ignored. Do not commit the rebuilt programs.

## Contents

| Path | Role |
|------|------|
| `ms-sdr-MKII/` | Windows ms-sdr |
| `SDRcore-recv/` | Windows receive DSP |
| `SDRcore-trans/` | Windows transmit DSP |
| `mscc-init/` | Init helper |
| `mscc-remote-audio/` | MsccRemotePhones and notes |
| `init-files/` | Windows kit default ini files |

## Counterparts

| This tree | Other trees |
|-----------|-------------|
| `ms-sdr-MKII/` | `source/servers-rpi/ms-sdr-linux/` and `source/servers-linux/ms-sdr/` |
| `SDRcore-recv/` | `source/servers-rpi/SDRcore-recv-linux/` and `source/servers-linux/recv/` |
| `SDRcore-trans/` | `source/servers-rpi/SDRcore-trans-linux/` and `source/servers-linux/trans/` |

Workspace map: [`../../README.md`](../../README.md).

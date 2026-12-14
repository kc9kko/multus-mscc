# Note for Ron: Session_Release leaves the last client stream running

From Stew (n8vet), 2026-11-28. This is a request for a server change. The client work is already on the way and is not enough on its own.

## Symptom

Stew connected a Windows client to a remote host, then changed Host to 127.0.0.1 and connected to the local servers. Both sets of servers were left running. Radio control is now stable after a client fix (cmd-114), but the audio and the spectrum still jump back and forth between the two radios.

One radio is on an antenna and the other is on a dummy load, so the jump is obvious: signals appear, then disappear. Closing and restarting the client does not stop it. It stops only when the remote servers are shut down.

Stew has used this setup for a long time, but he has always stopped the Linux or Pi servers before switching hosts. Quick back-and-forth with both servers left running was not tested until now.

## Root cause

### 1. ms-sdr keeps the last client's address after Session_Release

When a client claims the session, the server copies the client's address into `si_gui` and sets `G_Remote_GUI_Attached`:

- Windows: `mscc-ui/windows-work-tree/ms-sdr-MKII/source/main-controller.c` lines 181-182 (`si_gui = *peer`).
- linux/, rpi/: `linux/ms-sdr-linux/source/main-controller.c` and `rpi/ms-sdr-linux/source/main-controller.c` lines 175-176.
- Solidus: `Solidus/servers/ms-sdr-linux/source/main-controller.c` lines 173.

`Session_Release()` clears the session (`G_client_session_active`, `G_session_client`, `G_MSCC_Initialized`, `G_gui_running`) and does **not** clear `si_gui` or `G_Remote_GUI_Attached`:

- Windows: same file, lines 200-208.
- linux/ and rpi/: lines 194-202.
- Solidus: lines 191-199.

After that, spectrum, meters and other GUI packets still go to the old peer:

- `Gui_send_param` falls back to `si_gui` while `G_Remote_GUI_Attached` is TRUE (Windows lines 434-439; linux/ and rpi/ lines 432-434; Solidus line 435).
- Panadapter frames fall back to `si_gui` whenever no session is valid, with no `G_Remote_GUI_Attached` check (Windows lines 666-672; linux/ and rpi/ lines 666-671; Solidus line 672).

`Session_Release()` is used in every leave path, including the client-leaving message (`CMD_CHECK_GUI_STATUS` 0xFE with data 0: Windows lines 1495-1502; linux/ lines 1466-1473; rpi/ around 1474) and the keep-alive timeout (`Flusher_thread` Client FAILED: Windows `main.c` line 511; linux/ `main.c` line 574). Those paths have the same gap.

### 2. sdrcore-recv (mscc-recv) keeps sending operator audio to the last host

Remote RX audio is MSA1 UDP from recv to the client (default port 9100). The destination is `g_dest` in `remote_phones.c`, set by `CMD_SET_REMOTE_RX_HOST` (0x25) and `CMD_SET_REMOTE_RX_CTRL` (0x28). The sender thread keeps calling `sendto(..., g_dest)` until `stop_sender()` runs:

- Windows: `mscc-ui/windows-work-tree/SDRcore-recv/sources/remote_phones.c` -- `g_dest` at line 28, `sendto` at lines 180-181, host stored at lines 319-321, CTRL enable starts the sender and disable calls `stop_sender()` at lines 347-350.
- linux/ and rpi/: `linux/SDRcore-recv-linux/sources/remote_phones.c` and `rpi/SDRcore-recv-linux/sources/remote_phones.c` -- `sendto` at lines 178-179, CTRL start/stop at lines 344 and 346. Those two files are identical.
- Solidus has the same file at `Solidus/servers/SDRcore-recv-linux/sources/remote_phones.c`.

ms-sdr only forwards 0x25 and 0x28 to recv when the client sends them (Windows `main-controller.c` lines 2112-2125; linux/ lines 2082-2095). `Session_Release()` does not send CTRL enable=0, so recv does not stop. The audio stream to the last client's IP:9100 continues until recv itself is stopped, or until a later client sends Remote RX off.

sdrcore-trans (Mscc-trans) is not a sender to the client. `remote_mic.c` only binds and `recvfrom`s the mic stream on port 9101 (Windows `mscc-ui/windows-work-tree/SDRcore-trans/sources/remote_mic.c` bind at line 457, `recvfrom` at line 319; linux/ `SDRcore-trans-linux/sources/remote_mic.c` bind at line 445, `recvfrom` at line 308). There is no last-peer fallback on the trans side.

## Requested fix (every server tree)

Please make this change in all four trees: Windows `ms-sdr-MKII`, `linux/`, `rpi/`, and `Solidus/`. recv needs the matching change in each tree's `SDRcore-recv` / `SDRcore-recv-linux`.

On every `Session_Release()`, including the 0xFE-with-0 client-leaving path and the keep-alive timeout:

1. Set `G_Remote_GUI_Attached = FALSE`.
2. Clear `si_gui`, or restore it from `MSCC_IP` (the configured local client address), so a released server does not keep using the last live peer.
3. Stop every stream to that old peer, including operator audio: send `CMD_SET_REMOTE_RX_CTRL` to recv with enable=0 so `remote_phones_set_ctrl` runs `stop_sender()`.

After this, a released server must send no spectrum, no meters, no keep-alives, and no MSA1 audio to the last client.

## What the client already does

This is background for you, not a substitute for the server fix. The old server will still emit the stale stream until the change above ships. The client can only ignore it.

- **cmd-114**, commit `2ed89c9e`: the Avalonia client drops radio UDP (port 8889) whose source IP is not the connected host, and a connect-only Stop sends `CMD_CHECK_GUI_STATUS` (0xFE) with 0 so the server can release the session at once instead of waiting for the keep-alive timeout. That is why radio control now stays on the connected host. The stale spectrum and meter packets are still arriving; the client drops them.
- **cmd-115** (brief is written, not built yet) adds the same source-IP filter on the audio receiver (port 9100). Turning Remote RX off on Disconnect is already in the client when Remote is on. That still cannot stop a recv that was left enabled, and it does not help a client that then connects to a different host.

WPF has the same radio-UDP gap as Avalonia had before cmd-114. The server fix helps every client.

## How to test

Leave both servers running. Do not stop the remote servers before switching.

1. Client on Windows. Connect to host A (radio on an antenna). Confirm frequency, spectrum, meters, and (if Remote is on) audio are from A.
2. Disconnect, set Host to 127.0.0.1, connect to the local servers (radio on a dummy load). The display and audio must stay on the local radio only: no antenna signals jumping in, no flip back to A, and no MSA1 audio from A.
3. Switch back to A. Only A must show and be heard.
4. Repeat the switch quickly several times, both directions, with no pause to stop servers.
5. Confirm on linux/ and rpi/ servers as well as Windows ms-sdr-MKII.

If you want a log check: after step 2, the released server's log should show `Session_Release` and must not keep sending panadapter or `remote_phones: sendto` to the client's IP.

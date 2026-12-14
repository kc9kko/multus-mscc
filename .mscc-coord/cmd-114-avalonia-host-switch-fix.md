# cmd-114 -- Avalonia: stop a stale remote server from hijacking a local connection (source filter + client-leave)

> **STOP -- read first.** Build commits only. **No push, no pull, no merge, no rebase, no installer, no GitHub Release, no version bump** (Avalonia stays **1.8.0**). Follow repo-root `CLAUDE.md` and `AGENTS.md`. Avalonia only: `Avalonia/`. **Do not edit** `rpi/`, `Solidus/`, `installers/rpi/`, `linux/`, any ms-sdr / sdrcore server source (including `mscc-ui/windows-work-tree/ms-sdr-MKII`), the WPF client or its Core (`mscc-ui/windows-work-tree/...`, read-only reference), or `mscc-ui/Avalonia-Migration`. **Do not edit `Controls/UiChromeTheme.cs`.** **No new radio protocol commands** (this brief uses opcodes the client and servers already have). No firmware. Never commit bin/obj/publish, screenshots, scratch files, or `.mscc-coord/status/*`. Do not rewrite whole files: this clone has `core.autocrlf=true`; keep each file's line endings and touch only the lines you change. Stew pushes.
>
> **Hardware safety (Shack is the radio PC).** **Do not start `ms-sdr-MKII.exe`, `mscc-recv.exe`, or `Mscc-trans.exe`. Do not click Connect with Launch Servers on. Do not touch `%LocalAppData%\MSCC-NET9`.** The one test in section 4 uses a throwaway script in `%TEMP%` on loopback test ports 18888 and 18889 only (never 8888 or 8889). Stew runs every real connect test.
>
> **Stop and report (do not work around):** a package will not restore; OneDrive locks `bin`/`obj` (access denied: report it, do not move the repo); `git fetch` shows origin moved (behind). If you conclude the fix needs a server change or a new protocol command, stop, write what you found in your report, and do not implement it.
>
> **Time box.** One implementation pass, then one verification pass (build + the %TEMP% test). No screenshots. No test projects or scratch files in the repo.

**Host:** `windows-shack` (Shack), checkout `C:\Users\n8vet\OneDrive\Documents\github\mscc-station`, PowerShell. Written on Shack at `5689534a` (cmd-113 Build; origin/main ahead 2 / behind 0).

## The bug (Stew, on Shack)

Stew connected to the remote servers on stew-HP and it worked. He set Host back to 127.0.0.1 (local client, local servers on Shack). The client still showed the remote radio, flipped to local, then back to remote. Closing and restarting MSCC did not help. It cleared only after he stopped the servers on stew-HP.

## Root cause (read-only findings on Shack)

1. **The client accepts UDP from any sender.** `Avalonia/src/MSCC.Core/Protocol/UdpRadioTransport.cs`: the receive socket is `new UdpClient(localPort)` (line 33), which binds `0.0.0.0:8889`. `ReceiveLoopAsync` (lines 94-120) reads `result.Buffer` and raises `PacketReceived`; it never looks at `result.RemoteEndPoint`. Local and remote servers use the same ports (client sends to 8888, listens on 8889), so a packet from the wrong server is indistinguishable from a packet from the right one.
2. **The remote server keeps streaming to Shack after the client is gone.** The ms-sdr server copies the client's address into `si_gui` when a client claims the session and never clears it: `mscc-ui/windows-work-tree/ms-sdr-MKII/source/main-controller.c` line 181 (`si_gui = *peer`), and `Session_Release()` (lines 200-208) clears the session but **not** `si_gui` or `G_Remote_GUI_Attached`. Panadapter frames then go to `si_gui` whenever no session is valid (lines 666-672), and `Gui_send_param` does the same while `G_Remote_GUI_Attached` is TRUE (lines 434-439). `linux/ms-sdr-linux/source/main-controller.c` has the same code (`si_gui = *peer` at 175, `Session_Release` 194-202, fallback sends at 432, 470-474, 670). So stew-HP keeps sending spectrum and meter packets to Shack's IP on port 8889 until its servers are stopped. Restarting MSCC cannot stop that.
3. **A connect-only session sends nothing to the server when it ends.** `UdpRadioService.Stop()` (`Avalonia/src/MSCC.Core/Services/UdpRadioService.cs` lines 362-433) sends only `CMD_SET_STOP`, and only if this client launched the servers (lines 370-375, 395-403). A remote (or Launch Servers off) session sends no leave message, so the server holds the session until its own keep-alive check releases it (about 15 s Linux, about 45 s Windows), and even then keeps `si_gui`.
4. **The keep-alive watchdog is also fooled.** `CMD_SET_KEEP_ALIVE` handling (`UdpRadioService.cs` line 1771) runs for any received packet, so a stale remote server can keep the "server alive" watch satisfied while the local server is dead.

Other answers: no broadcast and no auto-discovery exist in the Avalonia client. The only UDP listeners are `UdpRadioTransport` (8889), `SwrMeterService` (own port), and `RemoteAudio/UdpAudioReceiver.cs` (Linux remote audio). The saved ini and `%LocalAppData%\MSCC-NET9\mscc.ini`, `Multus_mscc.ini`, `mscc-rpi.ini` hold only 127.0.0.1 (no saved remote host). Stew's `HOST` in `%LocalAppData%\MSCC-Avalonia\mscc-avalonia.ini` is 127.0.0.1. **WPF has the identical bug:** its `UdpRadioTransport.cs` is byte-for-byte the same file (same SHA-256). WPF is not edited here.

## Do this (Avalonia only)

### 1. Source filter in `UdpRadioTransport.cs`

- After `ReceiveAsync` (line 100), drop the datagram and `continue` unless the sender's IP is accepted. Do not raise `PacketReceived` for dropped packets.
- Accepted: sender IP equals the configured remote IP (`_remoteEndPoint.Address`, already resolved at line 28; map IPv4-mapped IPv6 addresses to IPv4 before comparing). **Also accepted:** the configured remote IP is this computer and the sender IP is this computer (loopback, or any unicast address of a local network interface). That covers Host = `127.0.0.1`, `localhost`, this PC's name, and this PC's LAN address, where the server may reply from a different local address.
- Compare **IP only, not source port** (the servers can reply from more than one socket).
- Build the local-address set once, lazily, with `NetworkInterface.GetAllNetworkInterfaces()`. Compare against the remote address first (cheap). Rebuild the set only when a sender misses the set and the set is older than 30 seconds. Never call DNS or enumerate interfaces per packet.
- Add `public long DroppedPackets` (use `Interlocked`). Log once per distinct sender IP, up to 16 senders, as ` UdpTransport: ignored packets from {ip} (not the connected host {remote})`. No per-packet logging.
- Do not change the send path, the bind, the constructor signature, or the buffer sizes.
- Add `public long DroppedPackets => _transport?.DroppedPackets ?? 0;` to `UdpRadioService`.

### 2. Tell the server we are leaving (existing opcode)

In `UdpRadioService.Stop()` (lines 362-433), for a session that was started and was **not** launched by this client (`!_launchedSubsystemsThisSession`, `_started`, transport connected): before `_transport.Dispose()`, send `CMD_CHECK_GUI_STATUS` (0xFE) with `(short)0`, using the same `SendAsync(...).Wait(500)` pattern as the STOP send. Log ` Sent CMD_CHECK_GUI_STATUS (0xFE) 0 (client leaving, connect-only session)`. The servers already handle this: `main-controller.c` lines 1495-1507 (Windows) and 1466-1473 (linux/): when the sender owns the session they call `Session_Release()` immediately; any other sender is ignored. **Do not send it when this client launched the servers** (that path keeps the existing `CMD_SET_STOP` behavior, unchanged). **Never send `CMD_SET_STOP` to a connect-only host.** Update the comment above `Stop()` so it says what is sent in each case.

### 3. Check only (do not change)

- Read `MainViewModel.cs` `OnHostChanged` (line 8534) and the Host field's enabled state. `ConnectAsync` (line 1988) already builds a new `UdpRadioService` for every connect, so a host change takes effect on the next Connect. Report whether the Host box can be edited while connected. Do not change it.
- Confirm `DisposeRadio()` (line 9574) runs `Stop()` on Disconnect (line 2077), on a failed connect, and on window close. No change expected.

### 4. Verify (no servers, no radio)

- `dotnet build Avalonia/MSCC.Avalonia.sln -c Release`: 0 errors, no new warnings from your edits. Do not publish.
- Write a throwaway PowerShell script in `%TEMP%` (not in the repo) that loads the built `MSCC.Core.dll` and checks `UdpRadioTransport` on loopback with local port **18889** and remote port **18888** (never 8888/8889):
  1. Remote = `127.0.0.1`: a datagram sent from loopback to 18889 is delivered (PacketReceived fires, DroppedPackets 0).
  2. Remote = `x.x.x.10` (TEST-NET, nothing answers): the same datagram is **dropped** (PacketReceived does not fire, DroppedPackets 1, one log line).
  3. Remote = this PC's LAN IPv4 address: a datagram from loopback is delivered.
  Delete the script afterward. Confirm no `ms-sdr`, `mscc-recv`, `Mscc-trans`, or `MSCC.Avalonia` process is left running, and `%LocalAppData%\MSCC-NET9` is unchanged.
- Do not run `MSCC.Avalonia.exe` against any host.

### 5. Commit

Commit only (no push). Message: `Avalonia: ignore UDP from hosts other than the connected one; send client-leaving on connect-only Stop`. Stage only the files you changed (expected: `UdpRadioTransport.cs`, `UdpRadioService.cs`). Do not stage `.mscc-coord/status/*`.

## Server-side finding (report only, not done here)

Fixing the cause on the servers needs a server change, which this brief does not make: `Session_Release()` should also set `G_Remote_GUI_Attached = FALSE` and restore `si_gui` from `MSCC_IP`, so a released server stops sending to the last client. Files: `mscc-ui/windows-work-tree/ms-sdr-MKII/source/main-controller.c`, `linux/ms-sdr-linux/source/main-controller.c`, and the matching `rpi/` and `Solidus/` copies. Until that ships, stew-HP's servers still stream to the last client's IP after it disconnects; the client filter in section 1 makes that harmless. Include this paragraph in your report.

## Report back to Stew

Commit hash; files changed with line ranges; the three test results from section 4; the answer to section 3 (can Host be edited while connected); confirmation that no servers were started, no process left running, `%LocalAppData%\MSCC-NET9` unchanged.

## Note for cmd-115 (Windows remote audio, not started)

`RemoteAudio/UdpAudioReceiver.cs` also binds `0.0.0.0` and accepts any sender (it never uses the sender address from `Receive`). Remote audio on Windows must filter by the connected host the same way, and Disconnect / host change must send remote RX off (`SetRemoteRxAsync(..., enable:false)`) before the client leaves. `Disconnect` already does this when Remote is on (`MainViewModel.cs` lines 2044-2052).

## Stew's check (printable; on Shack, with stew-HP servers running)

- [ ] Host = stew-HP, Launch Servers off, Connect: the remote radio shows. Disconnect. `%LocalAppData%\MSCC-Avalonia\logs\mscc.log` shows `Sent CMD_CHECK_GUI_STATUS (0xFE) 0 (client leaving, connect-only session)`.
- [ ] **Do not stop the servers on stew-HP.** Host = 127.0.0.1, Launch Servers on, Connect: only the local radio shows (frequency, mode, S-meter, spectrum). Leave it 2 minutes: no flip to the remote radio.
- [ ] The log shows one `ignored packets from ... (not the connected host 127.0.0.1)` line (the stale stream from stew-HP is still arriving and is being dropped; this is expected until the server fix).
- [ ] Disconnect (local servers stop), close MSCC, start it again with Host 127.0.0.1, Connect: same result.
- [ ] Host = stew-HP again, Connect: works as before, no `ignored packets` line for stew-HP.
- [ ] Host = this PC's LAN address with local servers started by WPF or `Start-MsccServers.bat` (Launch Servers off): connects and shows the local radio.
- [ ] Optional: with local servers left running, Host = stew-HP, Connect: only the remote radio shows.
- [ ] On stew-HP after the pull: Linux builds, local connect works, remote connect to Shack servers (if used) works.

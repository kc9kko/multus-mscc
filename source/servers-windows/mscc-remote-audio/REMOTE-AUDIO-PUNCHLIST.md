# Remote audio — punch list

**Date:** 2026-09-13  
**Status:** Remote operate **field-proven both ways, including WSJT-X TX RF.** Soak / new Windows installer next. `rpi/` still read-only.  
**Working rule:** implement and prove everything on **`linux/`** (Ubuntu radio). Do **not** edit **`rpi/`** until that is working; then reconcile Pi from the proven `linux/` bits.

Related: [STEW-REMOTE-AUDIO.md](STEW-REMOTE-AUDIO.md), [README.md](README.md), **[REMOTE-WSJTX-CHECKLIST.md](REMOTE-WSJTX-CHECKLIST.md)** (pick up tomorrow).

---

## Left off (2026-09-13)

**Soak + new Windows Advanced Installer.** Operator will run this for a while.

Proven:

| Client | Servers | WSJT-X |
|--------|---------|--------|
| WPF (Windows) | Ubuntu `linux/` | CAT + TUNE RF (Tailscale) |
| Avalonia (Ubuntu) | Windows `C:\mscc-net9` | CAT + TUNE RF |

Linux trans: `DIGITAL_MIC_GAIN=0` zeroed SSB; floor **0→50** in remote 2/3. **Windows trans has the same floor** (rebuild 2026-09-13 14:49 `Mscc-trans.exe`). WPF **9.13.x**: CAT via `CreateFile` + Eltima COM5 DOS-name repair; Launch Servers / 127.0.0.1 disables Remote.

**Installer should pick up from `C:\mscc-net9` / `mscc-ui/Release/windows-wpf/`:** `MSCC.Wpf.exe` (9.13+), `ms-sdr-MKII.exe` (headless ICMP), `mscc-recv.exe` (0x25/0x28 + opcode 3), `Mscc-trans.exe` (opcode 3 + mic floor). Do **not** require `MsccRemotePhones.exe`.

### Local vs Remote (WPF 9.12.4) — do not mix seats

Remote CAT opens Settings COM (`comm-port.ini`, ms-sdr end of the pair). Local ms-sdr also opens that COM. Sticky Remote from yesterday + **Launch Servers** caused the COM-port popup.

| Mode | UI | Remote checkbox | CAT |
|------|----|-----------------|-----|
| **Local** | Launch Servers **on**, Server **127.0.0.1** | **Disabled** (grey). Forced off. | Local ms-sdr owns COM. |
| **Remote client** | Launch Servers **off**, Server = other host IP | Enabled. You check it. | Client Kenwood on that COM → 8888. |

- **Every WPF launch:** Remote **off**. Audio is last **Phones/Digital** only (never restore R-Phones).  
- Checking Launch Servers turns Remote off. Loopback IP same.  
- `C:\mscc-net9` **9.12.4**.

**Windows radio host for Ubuntu Avalonia:** MSCC-Remote is the **launcher**, not the servers. Click **Start servers** → Task Manager must show `ms-sdr-MKII`, `mscc-recv`, `Mscc-trans`. Keep **WPF closed** on that PC (session lock). Headless stay-up: `SIO_UDP_CONNRESET` / ignore `WSAECONNRESET` (ICMP to `127.0.0.1:8889` with no local GUI used to `Stop_all`).

| Piece | State |
|-------|--------|
| **`linux/` recv + ms-sdr** | `0x25` HOST + `0x28` CTRL (enable/monitor/port 9100). Mute local phones (R-Phones) / VirtualA (R-Digital) unless monitor. INI fallback still. |
| **`linux/` trans** | Opcode **2** operator mic UDP 9101; opcode **3** digital mic UDP 9101; no VirtualB on 3. |
| **`linux/` ms-sdr** | Forwards `0x9B` 0–3. Digital **levels** for 0 and 3; Phones for 1 and 2. Never persist 2/3 in `user_controls.ini`. |
| **WPF 9.12.4** | Phones↔Digital; Remote as above. Popup VAC/phones, EQ phones-only. **Remote disabled** if Launch Servers or 127.0.0.1. Startup never restores Remote. |
| **CAT** | Remote on → client opens Settings COM (`comm-port.ini`, ms-sdr end of the pair), Kenwood **TS-2000** (`MSCC.Core` `KenwoodTs2000` → 8888 FA/MD/TX). WSJT-X settings **unchanged**. Hamlib sends `VX0;TX;` and does not read a reply — do **not** answer `TX0;`/`RX0;` (leftovers made WSJT unkey). Latch TX before `IF;`. |
| **Cal** | Tables live on the **radio host**. **Ubuntu QRP CAL done 2026-09-12** — remote power matches. Windows cal files are not used. |

Field: Windows `x.x.x.157` ↔ Ubuntu `x.x.x.1`. WSJT-X decode/levels good. TUNE/PTT holds with 9.12.3.

### Ubuntu build — bring this host up to speed

Servers already have items **1–3** in **`linux/`**. Rebuild/install current `linux/` recv, trans, ms-sdr on the laptop if binaries are stale, then:

1. **QRP CAL on Ubuntu Avalonia** (AMP off, dummy load / wattmeter at the Proficio). CALIBRATE now pops the dummy-load Yes/No like WPF; POWER slider enables after that. Same for TX IQ / freq if those INIs are still factory.  
2. Confirm `$HOME/power_cal.ini` (and IQ) exist after cal.  
3. Do **not** copy Windows `%LocalAppData%\MSCC-NET9` cal files onto Ubuntu.  
4. Do **not** edit **`rpi/`** yet.

WPF client **9.12.4** in `C:\mscc-net9`.

### Windows servers (this pass) — Ubuntu Avalonia → radio here

Same protocol as `linux/`. Rebuild **ms-sdr-MKII**, **SDRcore-recv**, **SDRcore-trans** (windows-work-tree) and drop into `C:\mscc-net9` (Launch Servers on this PC).

| Binary | What landed |
|--------|-------------|
| **SDRcore-recv** | Live `0x25` HOST + `0x28` CTRL; mute local play unless monitor; `0x9B` **3** opens VirtualA path then mute; `G_recv_audio_mode` |
| **SDRcore-trans** | `0x9B` **3** = MSA1 digital mic (no VirtualB); fill for mode 2 **or** 3 |
| **ms-sdr-MKII** | Forwards `0x25`/`0x28` to recv; persist **0/1** only; Digital levels for 0 and 3 |

CAT to the radio is still **8888** (client Kenwood → freq/mode/PTT). Windows COM CAT stays for **local** WSJT when Remote is off.

**Tested 2026-09-12:** Ubuntu Avalonia → Windows `x.x.x.157:8888`. Servers stay up (headless ICMP fix). Remote audio working. Use MSCC-Remote **Start servers**; keep local WPF closed so it does not steal the session.

### Next

- Finish Avalonia Remote popup + `KenwoodTs2000` on `$HOME/ms-sdr-cat` (on Ubuntu).  
- Copy proven `linux/` → `rpi/` for a Pi `.deb`.

### Linux opcode 3 — implementer spec

Today recv/trans only switch on 0 / 1 / 2. **3 is ignored.** `0x25`/`0x28` stay as-is (HOST/CTRL). 2 vs 3 is only which AF class.

| `0x9B` | Recv speaker | Recv MSA1 tap | Mute on radio | Trans mic |
|--------|--------------|---------------|---------------|-----------|
| 0 Digital | VirtualA | off unless CTRL enable (should not) | — | VirtualB |
| 1 Phones | operator | off unless CTRL | — | operator |
| 2 R-Phones | operator (like 1) | post-DSP AF → 9100 | operator phones (unless monitor) | MSA1 9101 → operator mic ring |
| **3 R-Digital** | **do not play VirtualA** | **same MSA1 9100**, but recv is in **Digital** DSP/levels (DIG-U/L, digital volume) | **VirtualA** (not operator phones) | **MSA1 9101 → digital mic ring** (not VirtualB) |

Same UDP ports as R-Phones. Client will later play/capture VAC; **do not** require VAC on the radio.

**Recv (`linux/SDRcore-recv-linux`)**

- `commands.h`: `#define REMOTE_DIGITAL_AUDIO 3`
- `udp_thread.c` `CMD_SET_AUDIO_DEVICE`: case **3** — close operator **and** VirtualA play streams (or open a dummy/IQ-only if the callback must keep running). DSP callback must still run so `remote_phones_feed` keeps sending. Mute **VirtualA** while CTRL enable=1; leave operator phones alone (R-Digital is not a voice seat).
- Keep feeding MSA1 from the current post-DSP `outcplx` when `remote_phones_enabled()` — that AF is whatever mode/filters the radio is in. Client will be in DIG-U when testing WSJT.
- `0x25`/`0x28` unchanged.

**Trans (`linux/SDRcore-trans-linux`)**

- `commands.h`: `REMOTE_DIGITAL_AUDIO 3`
- `udp_thread.c` case **3**: `G_audio_mode = 3`. **Do not** open VirtualB capture (same idea as DIGITAL+TUNE/CW: I/Q output-only, or operator I/Q out + no digi capture). Callbacks pull `remote_mic_fill_stereo_96k` when mode is **2 or 3**.
- `main.c`: today `remote_mic_fill` only if `G_audio_mode == REMOTE_AUDIO` (2). Extend to **2 || 3**.
- `remote_mic` already listens 9101 always — no HOST. Log “use when AUDIO_DEVICE=2 or 3”.

**ms-sdr (`linux/ms-sdr-linux`)**

- Already forwards any `0x9B` byte to recv **and** trans — 3 will arrive once cores handle it.
- `user_controls.c`: **3 uses Digital levels** (mic/speaker), not Phones. Today only `== 0` is Digital; `else` is Phones including 2. Treat **0 and 3** as Digital levels; **1 and 2** as Phones.
- **Do not** write 2 or 3 into `user_controls.ini` `AUDIO_DEVICE` (boot stays 0/1).

**Smoke (before WPF changes)**

- WPF R-Phones (2) still works (regression).
- From Ubuntu logs: `CMD_SET_AUDIO_DEVICE` **3** on recv and trans (can inject with a tiny UDP send of `0x9B` data=3 after Connect, or wait for WPF).
- Recv log: HOST/CTRL still start MSA1; VirtualA not playing.
- Trans log: REMOTE DIGITAL, `remote_mic` ready, no VirtualB open.

**Linux opcode 3 is in `linux/`** (recv/trans/ms-sdr). Spec above is the implemented contract, not remaining work.

---

## What already works

| Path | How |
|------|-----|
| Control | WPF Connect → Ubuntu radio UDP **8888** |
| Operator **mic TX** | Remote + Phones → `0x9B` **2**, MSA1 **9101**. Remote + Digital → **3**, same port, VAC Digital Mic. |
| Operator **phones RX** | `0x25`/`0x28` → MSA1 **9100**. Popup plays operator device (phones) or Digital Speaker VAC. |
| CAT | Remote on: TS-2000 on Settings COM → FA/MD/TX on 8888. Remote off: COM free for local ms-sdr. |
| Local Digital / Phones | Remote **off** → `0x9B` 0 or 1. Headless WSJT on Ubuntu unchanged. |
| Mute shack AF | Recv mutes phones (2) or VirtualA (3) unless **Monitor at radio**. |
| Cal | On the radio host only (`power_cal.ini`, IQ). Not in the WPF client folder. |

**Windows:** MSCC.Wpf **9.12.3**. `MsccRemotePhones.exe` leftover only.  
**Linux operator:** Avalonia popup/CAT PTY not started.

---

## Direction (agreed)

Radio host stays the appliance. Operator AF + CAT live on the **operate PC** **only when Remote is on**. With Remote **off** (or no UI at all), AF + CAT stay **on the radio host** — that is Ron’s Pi + WSJT-X path and it must keep working.

**UI (operate rail)**

- **Audio** button: **Phones ↔ Digital** only (never cycles through remote).
- **Remote** checkbox: master “this PC is the operator seat.” Do **not** grey it on Digital.
- Remote **on** → button text/function become **R-Phones** / **R-Digital**; open the AF popup.
- Remote **off** → back to the same local Phones/Digital; close AF; no popup.
- Last Phones/Digital and last Remote on/off are sticky independently.

| Remote | Audio button | Opcode `0x9B` | AF | CAT |
|--------|--------------|---------------|----|-----|
| off | Phones | 1 | Radio local phones | CAT on the radio host (ms-sdr) |
| off | Digital | 0 | Radio VirtualA/B (or local VAC if servers are here) | CAT on the radio host |
| on | R-Phones | 2 | MSA1 voice to this PC | This PC proxies CAT → Connect host |
| on | R-Digital | **3** (new) | Same VAC as local Digital, UDP to Connect host | Same CAT proxy |

**Two seats for WSJT-X / CAT — keep both:**

| Seat | How | Typical |
|------|-----|---------|
| **Radio host** (Pi/Ubuntu) | Remote **off**, Audio **Digital** (`0x9B` = 0). VirtualA/B + CAT (`$HOME/ms-sdr-cat` or tty0tty). **No UI required.** | Ron: small monitor, only WSJT-X; servers already running |
| **Operate PC** | Remote **on**, Audio **R-Digital** (`0x9B` = 3). VAC + CAT **proxy** on this PC. | Stew: WSJT on the laptop, radio in the other room |

The checkbox is which seat is live — not “WSJT settings never change across machines.” Each seat keeps **its own** WSJT device/CAT config. Connect host is *which radio*.

**Headless (keep):** ms-sdr already does `User_Controls_Apply_To_Cores()` — pushes `AUDIO_DEVICE` from `user_controls.ini` to recv/trans with **no client**. CAT (PTY / `/dev/tnt0`) is independent of the GUI. Workflow: open UI (or Init), set **Digital**, close UI; next `mscc start` still comes up Digital. Do **not** require the operate UI to stay open for local digi.

**Must not break that:**

- Closing the UI, or Connect with Remote **off**, must **not** switch AF off Digital, mute VirtualA/B, or move CAT onto a proxy.
- Do **not** persist `0x9B` = 2 or 3 as the radio’s boot mode. `user_controls.ini` `AUDIO_DEVICE` stays **0 or 1** (local Digital/Phones). Remote is a **client** sticky.
- If a Remote client **disconnects** (or Remote goes off), recv enable=0 and restore last **local** 0/1 so the Pi can keep WSJT without a GUI.
- A spectrum-only Connect (Remote off) is a spectator; it must not steal the shack’s Digital/CAT.

**Push live settings over 8888** — do not write `remote-phones.ini` for the normal path.

- Keep **`0x9B`** as mode 0 / 1 / 2 / 3 (small integer; cannot carry an IP).
- Add **two 4-byte opcodes** on the existing `SDRcore_recv_send_param` hop (client → ms-sdr → recv). Assign unused bytes at implement time (must be free on ms-sdr, recv, and trans).

| New opcode (name) | Byte | Payload | Recv does |
|-------------------|------|---------|-----------|
| **CMD_SET_REMOTE_RX_HOST** | **`0x25`** | IPv4, 4 bytes **network order** | MSA1 destination |
| **CMD_SET_REMOTE_RX_CTRL** | **`0x28`** | uint32 LE: port[15:0] \| enable<<16 \| monitor<<17 | start/stop stream + mute |

Do **not** put phones vs digital in CTRL (`0x9B` 2 vs 3 is the AF class). Send **HOST then CTRL**. Smoke: `mscc-remote-audio/set-remote-rx.py`. Not `0x0E` (Solidus).

Remote **on:** host = client’s own IPv4 (route to Connect host, not `0.0.0.0` from an unconnected socket), port **9100**, enable=1, monitor=0 unless checked, then `0x9B` = 2 or 3.  
Remote **off:** enable=0, then `0x9B` = 0 or 1. Recv stops UDP and restores local phones (unless monitor).

**`linux/` live opcodes (this pass):** recv + ms-sdr forward `0x25`/`0x28` without restart. INI still used if the client never sent a host. Trans does not handle these.

Trans does **not** need HOST. Mic TX is already “whoever sends to **9101**.” Opcode 2/3 only selects that ring vs local/VAC.

`remote-phones.ini` remains a **fallback** if the client never sent a host.

**AF UI** is an owned popup (same pattern as LOG and S/W): session position, reopen activates. Bind `Ui*` chrome (LOG/S/W still hardcode dark — Remote should follow the user scheme). Closing the popup does **not** turn Remote off; the checkbox does. TX host = Connect host (no second IP box).

**Trees:** all server work for this plan is **`linux/`** (`SDRcore-recv-linux`, `SDRcore-trans-linux`, `ms-sdr-linux`). Treat **`rpi/`** as read-only until Ubuntu remote AF is proven, then port/reconcile. Windows server trees later only if a Windows box is the radio host. Clients (WPF / Avalonia) talk to this Ubuntu radio; they are not `rpi/` work.

---

## Punch list

### 1. Mute local phones when remote RX is on

**Problem:** Radio speaker keeps playing operator AF while UDP RX is active.

**Want:** Mute **operator phones only** (not I/Q, not VirtualA/B).

| Item | Notes |
|------|--------|
| Recv: when remote RX stream is active, do not play operator AF locally | **Done on `linux/`** (live CTRL + INI) |
| Default: mute local phones | Unattended radio / remote op |
| **Monitor at radio** (in the Remote popup) | Default **off**. On = keep local phones for a second person in the shack |
| Remote RX off | Restore previous local phones behavior |
| Confirm trans I/Q and digi sinks unchanged | Regression check |
| Can ship with INI RX still | Then hang the same mute on enable=1 from (2) |
| **`linux/` INI mute (this pass)** | Recv zeros operator phones when `ENABLED=1` and `MONITOR=0`. VirtualA not muted. `MONITOR=1` keeps shack speaker. Restart recv after INI change. |

### 2. Client drives RX enable + destination

**Problem:** RX is INI-only (`ENABLED` / `HOST`). Restart servers after edit. Linux-to-Linux cannot turn it on from the operator seat.

**Want:** Remote checkbox **on** means:

1. Send **CMD_SET_REMOTE_RX_HOST** + **CMD_SET_REMOTE_RX_CTRL** (enable, port, monitor)
2. Send `0x9B` = 2 (R-Phones) or 3 (R-Digital)
3. Checkbox **off** → enable=0, unmute local phones (unless monitor), `0x9B` = 0 or 1

| Item | Notes |
|------|--------|
| Recv starts/stops MSA1 live — no process restart | **Done on `linux/` + WPF sends HOST/CTRL** |
| Client fills HOST from the 8888 socket’s local IPv4 | No typing IP on the radio |
| Init GUI may **show** current HOST/ENABLED | Fallback / debug, not the operator workflow |
| Recv still honors INI if the client never sent a destination | Backward compatible |
| Trans unchanged for HOST | Still listens **9101** |

### 3. Remote AF popup inside WPF and Avalonia

**Problem:** Extra Windows exe, launcher paths, two windows, no Linux player.

**Want:** Same popup in **MSCC.Wpf** and **MSCC.Avalonia**.

| Item | Notes |
|------|--------|
| Shared wire: MSA1 RX 9100, TX 9101, jitter, EQ | **MSCC.Core** (or small shared AF lib) — not copied twice |
| Windows playback/capture | WASAPI (port from MsccRemotePhones / NAudio) |
| Linux playback/capture | Pulse/PipeWire (or PortAudio) — this **is** the Linux remote-audio GUI |
| Popup: devices, volume, mute, EQ (phones only), monitor-at-radio, status | LOG/S/W owned-window pattern; `Ui*` brushes |
| TX host = Connect host | No second IP box |
| Open when Remote checks on; close AF when Remote checks off | **WPF done (9.11.2).** X leaves Remote on. Avalonia not started. |
| Stop launching `MsccRemotePhones.exe` once in-UI AF works | See companion note below |
| Linux-to-Linux smoke | Avalonia operator ↔ Ubuntu or Pi radio host |

### 4. Remote Digital + CAT proxy

**Problem:** Digi apps (WSJT-X) on the operator PC cannot use phones AF. CAT today lives **inside ms-sdr** on the radio host (Windows COM / Linux `$HOME/ms-sdr-cat`). It does not follow Connect.

**Want:** Remote + Digital = **R-Digital** (`0x9B` = 3).

| Item | Notes |
|------|--------|
| Recv + trans + ms-sdr handle **`0x9B` = 3** | **Done on `linux/`.** `rpi/` later. |
| Recv: Digital seat + MSA1; mute VirtualA | Done. |
| Trans: MSA1 9101 into digital TX path | Done. `remote_mic_fill` for 2 and 3. |
| ms-sdr: Digital **levels** for 3 | Done. Never persist 3. |
| WPF: send 3 + VAC devices | **Done (9.12.x).** EQ off. Digital Speaker/Mic in Settings. |
| **CAT** on the operator PC | **WPF done (9.12.3).** `KenwoodTs2000` in Core; COM when Remote on; no TX0;/RX0; replies; TX latch for `IF;`. Avalonia = same engine + PTY later. |
| Local Digital + Remote **off** | **Keep:** WSJT + CAT on the radio host. |
| Disconnect / Remote off | enable=0, `0x9B` = last local 0/1. |

---

## Solidus (later — do not paint into a corner)

Resurrected standalone rig: **RPi in the radio**, front **~5″ display**, early MSCC. Local appliance **and** optional remote computer. Tree: [`Solidus/`](../Solidus/) (`client/Avalonia`, `servers/`, `Proficio/`). Avalonia is heading there. **Not this sprint.**

That is the same two-seat model as Ron’s Pi + WSJT:

| On the box | Remote computer |
|------------|-----------------|
| Servers + CAT + Digital/Phones | Connect 8888; Remote on = operator AF/CAT here |
| Small screen: WSJT-X only, or Avalonia as the front panel | WPF or Avalonia as a client |

ms-sdr already has **appliance** hooks: `Apply_Appliance_Startup()`, `G_Transceiver_type == SOLIDUS`, temp/GPIO/fan, **`CMD_SET_SOLIDUS_STATUS` (`0x0E`)**. Headless cores without a GUI is the Solidus boot path.

**Do not break / extra work later:**

- Keep **headless Digital + CAT** with UI closed (5″ can show only WSJT-X).
- **Do not reuse opcode `0x0E`** (or other Solidus/extended I2C bytes) for remote RX. New RX opcodes must be unused on ms-sdr, recv, **and** trans.
- Client Connect must **not** steal AF/CAT unless Remote is on (front panel or shack WSJT still owns the seat).
- Boot/`user_controls.ini` stays local **0/1**, never 2/3 — the radio comes up as an appliance.
- Disconnect Remote → restore local 0/1 (someone can walk up to the box).
- Avalonia on the 5″ is the **front panel**, not MsccRemotePhones. In-UI AF belongs in Avalonia; keep the Remote popup **optional** (owned window) so a dense 800×480 face is still possible. Today’s shell is `MinWidth="1024"` — Solidus will need a compact layout later; do not assume a large AF window.
- Solidus hardware (MCP23017, TX relay, fan, temp) stays independent of MSA1 remote AF.

---

## Companion exe (Windows fallback only)

`MsccRemotePhones.exe` is operator-side, not required because the radio host is Windows.

- WPF day-to-day path no longer launches it (in-UI popup). Keep the project as a reference / fallback until Avalonia ships.
- Linux never uses it (Avalonia popup, not started).

---

## Out of scope (still later)

- Remote Digital over WAN / multi-operator mix
- Requiring the operate UI to stay open for shack WSJT-X (headless Digital must remain)
- Embedding into firmware / STM32
- Init GUI as the operator workflow (debug display only)
- Solidus 5″ compact Avalonia layout / kiosk (use the same opcodes; different chrome later)

---

## Suggested order

Prove on **this Ubuntu radio (`linux/`)** first. **`rpi/` is last**, after it works here.

1. ~~**`linux/` recv** — item 1 mute + monitor.~~ **Done.**  
2. ~~**`linux/` recv + ms-sdr** — item 2 `0x25`/`0x28`.~~ **Done.**  
3. ~~**WPF Remote Phones popup + checkbox.**~~ **Done (9.11.2).**  
4. ~~**`linux/` opcode 3**~~ **Done.**  
5. ~~**WPF send 3 + VAC + CAT/PTT**~~ **Done (9.12.3).** Local/remote COM safety **9.12.4**.  
6. ~~**Ubuntu host QRP cal**~~ **Done (2026-09-12)** — remote power correct. Rebuild `linux/` debs if binaries lag sources.  
7. ~~**Windows servers opcode 2/3 + HOST/CTRL**~~ **Done in sources** (rebuild recv/trans/ms-sdr-MKII).  
8. ~~**Avalonia client ↔ Windows servers**~~ **Remote audio field-ok 2026-09-12.** CAT PTY polish if still needed.  
9. **Reconcile `rpi/`** after Ubuntu stays solid.  
10. Retire `MsccRemotePhones.exe` from the tree after Avalonia.

Field notes:  
- 2026-09-10: WPF + Ubuntu INI `HOST=` + MsccRemotePhones, opcode 2 mic.  
- 2026-09-11: WPF 9.11.2 in-UI popup + live `0x25`/`0x28`.  
- 2026-09-12: WPF ↔ Ubuntu (R-Digital/CAT/QRP). Ubuntu Avalonia ↔ Windows servers remote audio. ms-sdr headless ICMP fix. WPF **9.12.4** Launch Servers / loopback disables Remote (no COM grab). Windows `x.x.x.157` ↔ Ubuntu `x.x.x.1`.

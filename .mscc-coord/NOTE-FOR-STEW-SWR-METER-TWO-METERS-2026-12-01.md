# Note for Stew: two SWR meters, and the meter box goes away (2026-12-01)

Stew,

This answers your note `NOTE-FOR-RON-swr-meter-per-radio-2026-11-30.md`: (a) can ms-sdr follow the
meter for the radio in use, and (b) the "Enable external SWR meter" box. Both are done on the Pi
side and tested on my rig. Below is how it works now, how to set up the meter, and what is left
for the Windows and Ubuntu servers and Avalonia.

## How the meter, the server and the client fit together

- **The meter talks only to ms-sdr (the server).** ms-sdr reads the readings, checks for a fault,
  blocks transmit on a fault, and handles RESET and the tune flag.
- **ms-sdr passes the readings and the fault on to the client.** That works with the client on
  the same computer as the servers or on another one, even over the internet.
- **The client never talks to the meter itself.** So it needs no meter on/off setting, no listen
  port and no meter addresses. That is why the box goes away (your question b, more below).

## Setting up the meter: broadcast

Set the meter's UDP target address to the **broadcast address of your network**, `x.x.x.255`
(for example `192.168.12.255` on a 192.168.12.x network), port **6999**.

- Every computer on that network hears the meter, so whichever computer runs the servers gets it.
  Nothing changes on the meter when the servers move to another computer.
- With two meters (HF and LF), both broadcast; ms-sdr picks the right one (below).
- **The one limit:** a broadcast does not leave the local network. The meter and the computer
  that runs the servers must be on the same network. We'll cross that bridge if we ever need it.

## (a) Two meters: Pi ms-sdr 3.227

Two new mscc.ini settings (Pi: `~/.local/mscc/mscc.ini`):

```
SWR_METER_IP_HF=hf-swr-meter.local;
SWR_METER_IP_LF=lf-swr-meter.local;
```

- Each one can be a number (`192.168.12.222`) or a name (`hf-swr-meter.local`). Your meter
  firmware names itself HF-SWR-METER or LF-SWR-METER, so those names work as they are.
- **The band picks the meter:** below 1.8 MHz ms-sdr uses the LF meter, otherwise the HF meter.
  It uses the frequency the radio is on (`G_tune_freq`), so it follows band changes by itself, with
  no reconnect and no new command from the client. That is what the Maximus needs with HF and LF
  both live.
- **On a switch** ms-sdr starts fresh: the old meter's readings, fault and transmit block are
  cleared, and the client is told the meter is offline until the new one reports. If the old
  meter is still faulted when you go back to its band, its next report blocks transmit again at
  once, so protection is never lost.
- **Only one of the two set:** that band uses it, and the other band takes any meter except that
  one.
- **Names are looked up in their own thread**, every 30 s, so a slow or failed lookup never holds
  up the meter thread or fault detection. A name that can't be found is logged once
  ("not found yet"), not every 30 s (SD card wear).
- **Neither set:** everything works as before. `SWR_METER_IP=` still works as a single filter,
  and it may now be a name too. **Bug fixed:** before, a name there never matched the sender's
  number, so every reading was dropped and the meter seemed dead.
- **`SWR_METER_TO_GUI` now defaults to 1** (it was 0): ms-sdr sends the readings to the client
  unless the ini says `SWR_METER_TO_GUI=0;`. The 0 default was "until the clients are ready";
  both clients have handled the readings for a long time, and the client's own meter listener is
  gone now (below). Faults were always sent; that hasn't changed.

All of this is in one file: `rpi/ms-sdr-linux/source/swr_wifi_meter.c` (plus the version).
The settings are listed in `swr-meter/SWR-METER-MSCC-SUMMARY.txt`.

Example log at start (my Zero):

```
Swr_wifi_meter_main STARTED. ... hf=hf-swr-meter.local lf=lf-swr-meter.local ... to_gui=1
Swr_wifi. HF meter hf-swr-meter.local = 192.168.12.222
Swr_wifi. LF meter lf-swr-meter.local: not found yet (trying every 30 s, logged once)
```

and on a band change: `Swr_wifi. band now LF: using the LF meter (lf-swr-meter.local)`.

## (b) The "Enable external SWR meter" box: removed from WPF

You were right that the name was misleading. Looking closer, the client doesn't need the box at
all, nor the port row or the HF / LF address boxes:

- The box only started the **client's own** listener for the meter. With ms-sdr passing the
  readings on, that listener is not needed, and with the meter on broadcast it would hear the
  meter a second time (or fight ms-sdr for the port on the same computer).
- The HF / LF address boxes only fed a second, client-side meter filter. ms-sdr picks the meter
  now, and that filter would get in the way: an address saved there (it filled itself in) would
  throw away the LF meter's readings on LF.

WPF 12.1.1 (in R12-01-1):

- The SWR Meter section is gone from Settings: with no box, no port row and no address boxes
  there was nothing left to set, and an empty section would only confuse people. The meter set-up
  (broadcast, and `SWR_METER_IP_HF=` / `SWR_METER_IP_LF=` in the server's mscc.ini) goes in the
  Operator's Guide instead.
- An old `SWR_ENABLE=1` in MSCC_Client.ini is ignored and the client's listener stays off.
- No client-side meter filter (`SwrMeterIpFilter` is null).
- RESET goes through ms-sdr (0x2E) as before; if that can't be sent, the client tries the meter
  directly at the address ms-sdr reports with the fault (0x0F).

## Tested on my rig (one HF meter, Zero with ms-sdr 3.227, WPF test builds of 12.1.1)

- The HF meter name was looked up and the readings showed in the client through ms-sdr.
- TUN into a good load: the tune flag on and off reached the meter.
- TUN into a mismatch: fault latched at SWR 2.94 (44.8 W forward, 10.8 W reflected), ms-sdr
  dropped TUN and blocked transmit.
- RESET from the client went through ms-sdr; the meter answered "fault clear" and transmit was
  allowed again.
- Not tested: the HF / LF switch itself. I have no LF meter and no LF rig, so that needs your
  Maximus (or two meters and a Geminus).

## What's left for you

1. **Windows ms-sdr and Ubuntu ms-sdr:** the same changes in `swr_wifi_meter.c`:
   `SWR_METER_IP_HF` / `SWR_METER_IP_LF` with the band rule, names looked up in their own
   thread, the "not found" line logged once, and **`SWR_METER_TO_GUI` default 1**. The Pi file
   can be copied mostly as is; the Windows socket and thread calls differ as usual.
2. **Important for Windows users:** until the Windows ms-sdr defaults `SWR_METER_TO_GUI` to 1,
   WPF 12.1.1 with the Windows servers shows faults but **no meter readings** (nothing writes
   `SWR_METER_TO_GUI=1` into the Windows server's mscc.ini). So item 1 should come soon.
3. **Avalonia:** remove the SWR meter settings (the box, the port row and the HF / LF address
   boxes) and the client-side filter (`SwrMeterIpFilter`), the same as WPF. `WindowsSwrIniSync` can stop writing
   `SWR_METER_IP=` and `SWR_METER_TO_GUI=1` once the servers default to 1; the addresses belong
   in the server's mscc.ini (`SWR_METER_IP_HF` / `SWR_METER_IP_LF`).
4. **Your meters:** set them to broadcast (x.x.x.255), port 6999.

No new protocol commands were added.

73,
Ron

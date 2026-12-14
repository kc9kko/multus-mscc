# Note for Stew: SWR meter unticked, should MSCC still force RX? (2026-11-30)

Stew,

I went through your cmd-121 and cmd-121b changes and ported them to the WPF client, with one difference I want you to know about.

**cmd-121 item 1** makes Avalonia ignore the WiFi meter when the SWR meter box is unticked in Settings. A high-SWR fault then only gives a status line, and MSCC no longer forces the radio to RX. The brief counts on the meter's own fault relay to protect the radio.

My worry: that relay only protects anything if it is wired into the transmit path, as far as I know through the amplifier. A station with no amplifier probably has the relay switching nothing. ms-sdr still listens to the meter whether the box is ticked or not, so a real high SWR is still reported. With your change, nothing stops the transmitter in that case.

So in WPF I **kept the forced RX on a fault even with the box unticked**. Everything else from 121b is in:

- one SWR METER FAULT window per fault, and it does not block the main window
- the fault clears only after the meter says "no fault" for 3 seconds, or when the meter goes quiet
- readings are taken only from the active meter's IP (LF on Geminus, HF on Proficio) when that IP is set
- RESET stays on the meter face for the whole fault
- PTT shows red, and the meter shows FWD/SWR, when WSJT-X or CAT keys the radio

Your call whether Avalonia should do the same.

**If you don't want the meter to act at all, there's already a switch for it in the server's mscc.ini, no client change needed.** It's read when ms-sdr starts:

- `SWR_METER=0;` turns ms-sdr's meter link off completely: no listening on port 6999, no TX block on a fault, nothing sent to the client (no readings, no fault, no SWR METER FAULT popup). That's the way to get what you wanted on 2200 m. If no `SWR_METER=` line is there, ms-sdr defaults to on, which is what caught you.
- `SWR_METER_TO_GUI=0;` only stops the FWD/REF/SWR readings. ms-sdr still listens, still blocks TX, and still sends the fault and the popup message, so this one alone won't do it.
- `SWR_METER_IP=<meter IP>;` keeps the meter on but listens to that one meter only. That's the fix for the two-meter flapping.

So the meter box in Settings can stay a client choice. A station that doesn't want the meter to stop TX sets `SWR_METER=0;` on the server. I did not change the servers. With two meters powered, ms-sdr's own TX block still flips on and off until `SWR_METER_IP=` is set in its mscc.ini.

Ron

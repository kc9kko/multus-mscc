# Note for Ron — SWR meter follows the radio in use (2026-11-30)

From Stew.

Stew needs MSCC set up to listen to a particular SWR meter — the one for the radio in use. This matters even more once Maximus comes online (one radio, HF and LF live at the same time). He does not want to manually switch one meter on and the other off when moving between HF and LF.

## What Avalonia does today (cmd-124)

- Settings has two fields: HF (Proficio) meter IP or hostname, and LF (Geminus) meter IP or hostname.
- At Connect, the client picks the field for the radio in use, looks up a hostname if needed, and filters relayed packets to that meter's IP. Until the name is looked up (or if the lookup fails), there is no filter and every meter is accepted.
- The same resolved IP is written to the server mscc.ini as `SWR_METER_IP=` (or left empty if not resolved). The client also writes `SWR_METER_TO_GUI=1;`. It never writes `SWR_METER=`.
- On a computer that launches the servers, ms-sdr owns UDP 6999 and relays meter packets to the GUI. The Settings box "Enable external SWR meter" (same name in WPF) does not turn that relay on or off. It only starts or stops the client's own UDP listener, and only when the servers run on another computer.

So today the client can aim at one meter, but that choice is applied at Connect (ini write) and by filtering what the GUI accepts. Stew needs the active meter to follow the radio during a session, without a reconnect, and without powering meters on and off by hand.

## Questions for you

(a) Does ms-sdr itself filter to `SWR_METER_IP`, so only the active radio's meter can trip and be relayed? And can it switch meter automatically on an HF/LF band change without a reconnect — for example with `SWR_METER_IP_HF` / `SWR_METER_IP_LF` keys, or with the client telling ms-sdr which meter is active? Maximus will need that mid-session, because HF and LF will both be live.

(b) Are you OK with renaming or greying the "Enable external SWR meter" box in both WPF and Avalonia? After cmd-124 the name is misleading: the box does not enable the meter. A better name is something like "Also listen for the meter on this computer," and the box (and the UDP port row) should be greyed or hidden when the servers already run on this PC.

No new protocol commands unless you agree.

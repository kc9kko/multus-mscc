# Note for Stew: spectrum and waterfall on the Maximus screen (2026-11-29)

Stew,

If you want a spectrum and waterfall on the Maximus screen, the screen can simply act like another client. It takes the same spectrum data the server already sends to the PC client today, and draws the spectrum and the waterfall from it. The waterfall needs nothing extra, because the screen builds it from the same spectrum lines.

The question is how that data gets to the screen. There are two ways.

Way 1: over WiFi, straight from the server

The ESP32 already has WiFi. It joins the house network, and the server sends it the spectrum the same way it sends it to the PC client. The Black Pill isn't involved at all, and the serial wires stay just for the readings and the touch commands.

- The amount of data is small for WiFi, so an ordinary house signal is enough. It doesn't need to be next to the router.
- The cases aren't metal, so the antenna built into the screen board should be fine.
- The thing to test is whether the ESP32 keeps working while the rig is transmitting at full power on HF, since it sits right next to the transmitter. It's the same kind of RF-proofing as on the SWR meter.
- On my side, the server sends the spectrum to only one place today, the client that is connected. I'd add a second place so the PC client and the screen both get it.

Way 2: through the Black Pill and the serial wires

The server sends the spectrum down the USB cable to the Black Pill, and the Black Pill passes it on to the screen over the serial wires.

- It works, but the serial line has to run much faster than we planned, about 1 megabit instead of 115200. Both chips can do that over short wires.
- To keep it small, the server would send only what a 480-dot-wide screen can show, about 15 times a second.
- The risk is the Black Pill's USB sound, which has been touchy. Anything extra on that cable would need a long test for dropouts before I'd trust it.

My choice would be WiFi, if it stays steady while transmitting. It keeps the Black Pill out of it.

Questions:
1. Do you want a spectrum and waterfall on the Maximus screen at all?
2. If yes, WiFi or through the Black Pill?
3. If WiFi, can you test that the screen board keeps working while transmitting at full power?

73, Ron

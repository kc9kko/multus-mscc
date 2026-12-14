# Note for Stew: Maximus display power, you're right (2026-12-01)

Stew,

I agree with you. Pin 1 on the display's serial header is a 5 V output, switched by the P-channel
MOSFET. 5 V put in there would only get through the MOSFET's diode, with a voltage drop. Powering
the display through its USB-C jack, the same way you do the SWR meter, is the better way.

It also fixes a problem I mentioned: with 5 V on the serial header, plugging a PC into the USB
jack at the same time would have pushed power back into the PC. Now, to load a new program, you
unplug the rig's USB cable and plug in the PC's.

The data wiring stays as before, on the display's "I2C" header P4:

| P4 pin | Display | Goes to |
|---|---|---|
| 1 | 3.3 V out | not connected |
| 2 | IO32 (display receives) | pill PA15 (pill sends) |
| 3 | IO25 (display sends) | pill PA10 (pill receives) |
| 4 | GND | not connected; ground comes through the USB jack, as you said |

Keep the two data wires short, and the 22 to 47 ohm resistors near the pill are still a good idea.

Nothing else is needed from me for the board. The pill side waits until you've decided what the
display will show.

73,
Ron

Stew,

I'd like to get a display into the new Maximus. The screen itself is your area, so here is what the Black Pill can do for it, and a few questions.

The Black Pill can't drive a big colour screen itself. Its spare pins don't include a fast screen connection, and the small screens it could drive (about 2.4 inch) are too small. So my idea is to use the same kind of board as in the SWR meter: an ESP32 with a 3.5 inch colour touch screen built on. That board does all the drawing, and the Black Pill just tells it what to show.

The two would be joined by a plain serial line, with four short wires inside the rig: send, receive, ground and 5 volts to power the screen board. The Black Pill has two free pins for this, so no change to its board is needed. Both ends work at 3.3 volts, so they connect directly. To keep RF out, I'd put a small resistor (22 to 47 ohms, like the clock lines) in each signal wire and a ferrite on the bundle.

The Black Pill would send short text lines whenever something changes, for example the frequency, mode, band, transmit on or off, power and temperature. Later the touch screen could send commands back the same way, such as a band change. None of this would slow down the radio's audio.

Questions:

1. Do you like the idea of that ESP32 screen board inside the Maximus, or do you have a different screen in mind?
2. What should the screen show? Give me your list and I'll make the Black Pill send it.
3. Should the touch screen control the radio, or only show things, at least to begin with?
4. Will you write the screen board's program, or would you like me to start one from the SWR meter's display code?
5. Is there room and a 5 volt supply for it in the Maximus, and how far would the wires run from the Black Pill?

Nothing is built yet. I'll wait for your answers.

73, Ron

What I need the most is what pins I need to use on the pill so I can finish up the Maximus PCB.  I will use an esp32 display as you suggest, same as the one in our SWR meter.  Yes, I will connect to 5V on PCB.

---

Stew,

Here are the pins. Four wires from the Black Pill to the ESP32 display board:

1. Black Pill **B6** (PB6) to the display board's serial **receive** pin. This is the Black Pill sending to the display.
2. Black Pill **B7** (PB7) to the display board's serial **send** pin. This is the display sending to the Black Pill (touch commands, later).
3. **Ground** to ground.
4. **5 volts** from the board to the display board's 5 V input.

B6 and B7 are free on the Black Pill today and are its spare serial port, so nothing else moves. Both sides are 3.3 volt logic, so they connect directly, no level shifter. If there is room, put a 22 to 47 ohm resistor in series with each of the two signal lines, near the Black Pill, like the clock lines. On the ESP32 side I'll pick two free pins for its serial port once we know which ones your display board brings out to a connector; tell me which header you plan to use.

73, Ron


B6 and B7 are already used.  Power to display will be through USB jack.  I have 3 jacks on display. UART, SPI and I2C.  I think all I need is data(band, Mode, TX state and what every else is available) sent to display and diplay can handle it from there.

Stew
---

**Correction, 2026-11-29**

Stew,

Sorry, B6 and B7 were wrong. On the Maximus sheet they are the ATU lines, so please leave them as they are. Use these two instead, which are not connected to anything on the sheet and are not used by the Black Pill program:

1. Black Pill **A15** (PA15) to the display board's serial **receive** pin. This is the Black Pill sending to the display.
2. Black Pill **A10** (PA10) to the display board's serial **send** pin. This is the display sending to the Black Pill.
3. **Ground** to ground.
4. **5 volts** from the board to the display board's 5 V input.

Everything else stays as before: 3.3 volt logic both ends, a 22 to 47 ohm resistor in each of the two signal lines near the Black Pill if there is room, and tell me which header on the display board you plan to use.

73, Ron

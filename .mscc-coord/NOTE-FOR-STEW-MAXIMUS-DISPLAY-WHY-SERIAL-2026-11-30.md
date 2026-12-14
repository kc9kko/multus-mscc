# Note for Stew: Maximus screen link stays serial, not I2C (2026-11-30)

Stew,

I asked myself why the pill couldn't talk to the Maximus screen over I2C, since it only sends a
few short lines a second. I2C would carry that easily, but we are staying with the serial link
(pill PA15 to the screen's RX, pill PA10 from the screen's TX). Here is why:

1. **The screen could not speak first.** On I2C the pill is the master, so a touch on the screen
   would have to wait until the pill asks for it, and the pill would have to keep asking every
   20 to 50 ms. On serial the screen just sends the touch when it happens.
2. **The ESP32 is not good at being an I2C slave.** The Arduino ESP32 slave mode has known timing
   problems. Its serial ports are solid.
3. **The pill's I2C bus is busy with the radio.** Putting the screen on the same wires (PB8) would
   mix screen traffic with the radio's own parts, and a stuck bus would hit both. A separate I2C
   bus would need two more free pins anyway.
4. **Noise.** I2C uses pull-up resistors and is easier to upset with RF inside a rig than a serial
   line with the series resistors we already planned.

Serial uses two pins that are already free, works both ways at any time, and has room to grow if
the spectrum ever goes through the pill.

Nothing else changes: the messages are still the JSON lines from the screen-messages note, and the
field list is still yours to fill in when you're ready.

Ron

I don't care about protocal, I just need to know what header to plug into on display.  this it the display link.  https://www.lcdwiki.com/3.5inch_ESP32-32E_Display    
the serial port(UART) shows this "Serial port 	1.25mm 4P connector.It can be used for serial debugging, downloading, and communication. An external USB to serial port module is required."

Stew
# Maximus screen: which headers to plug into (2026-11-30)

Stew,

This answers your question in NOTE-FOR-STEW-MAXIMUS-DISPLAY-WHY-SERIAL-2026-11-30.md: which header on the
3.5inch ESP32-32E display (https://www.lcdwiki.com/3.5inch_ESP32-32E_Display) the Maximus plugs into.
I read the board's schematic (3.5inch_ESP32-32E_E32R35T_Schematic.pdf on that page).

## Don't use the "Serial port" header for the pill

The two data pins on the board's "Serial port" header (RXD0 / TXD0) are wired straight to the board's
USB chip (CH340C), which is always powered. The pill's transmit line would fight that chip. The ESP32 also
prints its start-up messages on that port and gets programmed through it.

## Use these instead

| Wire | Display header | Pin | ESP32 pin |
|---|---|---|---|
| Pill A15 (transmit) | I2C header | 2 | IO32 (receive) |
| Pill A10 (receive) | I2C header | 3 | IO25 (transmit) |
| Ground | I2C header | 4 | GND |
| 5 V from the Maximus board | Serial port header | 1 | 5 V in |
| Ground | Serial port header | 2 | GND |

- **The I2C header works for serial.** The ESP32 can put its second serial port (UART2) on any pins, so
  the "I2C" name doesn't matter. The 10k pull-ups on those pins are fine for serial, and both sides are
  3.3 V, so no level change is needed. I2C header pin 1 is the board's 3.3 V output: leave it unconnected.
- **The serial port header's two data pins (3 and 4) stay free,** so the screen can still be programmed
  and checked over USB.
- **Both headers are 1.25 mm 4-pin** (often sold as JST 1.25 or PicoBlade size).
- **One caution:** 5 V on the serial port header is tied to the USB-C 5 V line. Don't plug the display's
  USB into a PC while the rig is powering it, or the rig's 5 V feeds back into the PC.

The pill end is unchanged: A15 / A10 with the 22-47 ohm series resistors near the pill, 115200.

Ron

according to the display schematic serial port pin 1(5v) is an output not an input, or at least that is the way the P Chan mosfet is connected.  An external 5V source will leak through the mosfet diode.  and to prevent a ground loop, ground for display will be through USB jack along with 5V to power display just like I do for the SWR meter.

Stew

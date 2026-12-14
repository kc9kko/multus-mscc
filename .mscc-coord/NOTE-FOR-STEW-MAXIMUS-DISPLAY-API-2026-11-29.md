# Note for Stew: how the Black Pill and the Maximus screen talk (2026-11-29)

Stew,

Here is how I'd like the Black Pill and the ESP32 screen to talk, so you can lay out the screens and I can do the pill side at the same time. The idea is like the old data-entry terminals: the ESP32 holds all the screens and draws them, and the pill only sends the values that go in the fields. A tap on the screen sends a short message back.

What I need from you is the list of fields: for each one a name, what kind of value it is, how big it can get, and which way it goes. I've put a starting list in `maximus-display-fields.json` next to this note. Please change it, add to it, or throw out what you don't want. The entries in it are only examples.

How the messages look

Each message is one line of JSON, ending with a new line, at most 128 characters. The wire is the serial link we already agreed (pill A15 sends, A10 receives), 115200 baud.

The pill sends only what changed, for example:

    {"FREQ":14074000}
    {"TX":true}
    {"BAND":"20m","FREQ":14074000}

A tap on the screen sends a command back, for example:

    {"SET_BAND":"40m"}

When the screen starts up it says hello, and the pill answers by sending every field once, so the screen is never blank or out of date:

    {"HELLO":"screen","VER":1}

The pill says hello too when it starts, and the screen should ask for everything again if it hears that:

    {"HELLO":"pill","VER":1}

A few rules to keep both sides simple:

- Numbers are whole numbers only: frequency in Hz, temperature in tenths of a degree, SWR in tenths. No decimal points, so the pill never has to deal with fractions.
- Anything that isn't good JSON, or is too long, is thrown away. No reply and no retry, because the next change sends the value again anyway.
- A field name either side doesn't know is ignored, so either of us can add fields without breaking the other.

The pill knows the frequency, band, transmit or receive, PTT, the key and the temperatures today. Things like mode or SWR come from the servers, so if you want those on the screen we'd also have the servers pass them down to the pill. Tell me which ones you want and I'll work that out.

Questions:
1. Is one JSON line per message OK for you on the ESP32 side? (ArduinoJson reads it easily.)
2. Can you fill in the field list in `maximus-display-fields.json`?
3. Do you want any touch commands besides band? For example tune, or transmit on or off.

73, Ron

# Note for Stew: the Elecraft tuner lines on the Maximus (2026-11-29)

Stew,

While picking the display pins I saw the Maximus still has the two Elecraft tuner lines (ATU_0 and ATU_1) going to the Black Pill on B6 and B7, with R22, R23 and R25.

I don't think anyone has those old Elecraft tuners any more, and the Black Pill program has no code for them. So I'm wondering whether it's worth keeping them on the Maximus. Dropping them would save the three resistors and free up two pins on the pill. The PSoC radios have the tuner code in their firmware, and that can stay as it is if you like.

It's your call. If you want to keep them, that's fine, nothing changes on my side.

Questions:
1. Keep or drop the Elecraft tuner lines on the Maximus?
2. If you keep them, do you want the Black Pill to support the tuner one day, or are they just there for the board?

73, Ron

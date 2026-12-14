# Proficio carrier board: one board for three computers

Hi Stew,

I'd like your thoughts on a new version of the carrier board in the MII (the board that holds the Pi and its 5 V supply).

## The idea

One board with mounting holes for three computers: the **Pi 5**, the **Pi Zero 2 W** and the **Orange Pi Zero 3**. Only one is fitted at a time. That means one board spin instead of three, which keeps the cost down.

A picture of the test layout is attached: **proficio-carrier-test-layout.png**. The numbers below are in millimetres, using the same origin as the current board's EasyEDA file ("Proficio MKII RPi Mount"). The notched edge goes to the back of the rig, to clear the heat sink shroud. The edge with the board name is the front.

## What stays the same

- Board outline, notch, and the four corner holes that fix it in the MII.
- The Pi 5 holes (x -48 / +1, y 0 / 58).
- The buck converter area.

## New holes

| Computer | Hole spacing | Holes at (x, y) | Screws |
|---|---|---|---|
| Pi Zero 2 W + Waveshare ETH/USB HUB HAT (B) | 58 x 23 | (-44,-38), (14,-38), (-44,-15), (14,-15) | M2.5 |
| Orange Pi Zero 3 | about 45.4 x 49.8 | (-44,-38) shared with the Zero, (1.4,-38), (-44,11.8), (1.4,11.8) | M2.5 |

- That's 7 new holes. No two holes are closer than 8 mm, so 6 mm stand-offs fit.
- Both small boards sit near the front, a little left of centre, with their sockets facing the back.
- **The Orange Pi numbers are estimates.** I'll measure the board with calipers before anything is ordered.

## Power

- **Pi 5:** USB-C pigtail from the buck, as now.
- **Zero 2 W:** micro-USB pigtail into the Zero's PWR IN socket, as it runs today. The hat sits under the Zero, so the GPIO header can't be used for power. The hat gets its 5 V from the Zero through a pogo pin.
- **Orange Pi:** USB-C pigtail.

## Changes to the supply

1. **12 V input filter (new).** It goes just right of the buck: 12 V in, then a common-mode choke, a large electrolytic, a 1-2.2 µH inductor (or ferrite bead), a ceramic, and then the buck input. This keeps the buck's switching noise off the rig's 12 V line.
2. **J1 (12 V in) moves into that filter area,** with the wires coming in from the right.
3. **J4 (5 V out) moves to the right edge,** above the filter, with wires from the right. A trace carries the 5 V over from the buck. This keeps wires away from the Zero and Orange Pi. The catch is a longer 5 V lead back to the computer.
4. **The buck is 3 A (LMR33630).** That is short for a Pi 5, which wants 5 A. For now the Pi 5 is told by a setting that 5 A is there. A 4 A part (LMR33640) or a 5-6 A part would be better on the new board.

## Still open

- Exact Orange Pi hole spacing (my calipers).
- The microSD card on the Zero sits close to the buck. Is that OK, or should the small boards move a few mm left?
- Stand-off height for the hat's Ethernet and USB sockets.

What do you think? Anything you'd change before I go further?

73,
Ron

## Update (later the same day): input filter order

I changed the filter order, and the picture is updated. The electrolytic now goes **after** the inductor, on the regulator side, where it damps the filter (ringing at hot-plug, and the buck's negative input resistance):

13.8 V in (fuse and reverse-polarity protection first) → optional common-mode choke (0 Ω bypass links) → C1 10 µF 50 V ceramic, with 0.1 µF beside it → L1 8.2 µH Vishay IHLP2525CZER8R2M01 → C2 100 µF 35 V electrolytic, ESR about 0.3-1 Ω (not a low-ESR polymer) → the buck's own input ceramics at VIN.

I've confirmed the noise is the buck pushing hash back onto the 13.8 V line, so this filter is aimed at the right spot.

Ron

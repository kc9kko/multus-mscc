# Note for Ron: optional spectrum color keys in Avalonia .skin files (2026-11-30)

Ron,

Avalonia cmd-122 will store spectrum colors and the waterfall palette in a custom `.skin` file, so Save to Skin / Export / Import keep those colors with the skin. The file format is the same one you already ported to WPF. I am not changing WPF in this cmd.

New optional keys (same names as the Avalonia client ini):

```
SPECTRUM_BACKGROUND=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK|CUSTOM>
SPECTRUM_BACKGROUND_RGB=#RRGGBB
SPECTRUM_FILL=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK|SCOPE>
SPECTRUM_LINE=<RED|BLUE|GREEN|YELLOW|WHITE|BLACK>
WF_PALETTE=<Red/Yellow|Enhanced|Spectran|BlackWhite>
```

Colors only. No sliders or levels (no dB CAL, grid, baseline, zoom, or waterfall HIGH / LOW / GAIN / ZERO), so importing a skin will not overwrite an operator's level settings.

One `WF_PALETTE` in the file. When Avalonia applies a skin that has that key, it sets the live palette and both the HF and LF banks.

Old skins, and any file without these keys, leave spectrum and palette alone. Your WPF parser already ignores unknown keys (`SkinFile.cs`, "TAG and unknown keys are ignored."), so an Avalonia export with the new lines will still load in WPF as it does today (face / text / button / backlight only). When you want the same colors in WPF, you can read these keys the same way.

Stew

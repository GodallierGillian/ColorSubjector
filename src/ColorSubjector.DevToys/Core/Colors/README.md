# Colors

Color parsing, conversion and formatting.

## Files

| File | Role |
| --- | --- |
| `ColorFormatter.cs` | Produces the textual representations of a color in every usual format. |
| `ColorMath.cs` | Conversions between color spaces. |
| `ColorParser.cs` | Parses a color written in any common format: #rgb, #rgba, #rrggbb, #rrggbbaa (with or without #), 0xRRGGBB, 0xAARRGGBB rgb()/rgba(), hsl()/hsla(), hsv()/hsb(), hwb(), cmyk()/device-cmyk(), lab(), lch(), oklab(), oklch() (CSS syntaxes with commas or spaces, percentages, angle units, alpha after "/") the 148 CSS names (+ transparent) bare triplets: "255, 128, 0" or "255 128 0" |
| `CssNamedColors.cs` | The 148 named colors of CSS Color Module Level 4. |

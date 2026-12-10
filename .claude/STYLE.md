# Battery Meter: visual language

Taken from the Windows popup (`src/BatteryMeter/Popup/DevicesPopup.xaml`) and the tray icon (`TrayIconRenderer`).
The Mac popup follows it (`src/BatteryMeter.Mac/Popup/Palette.cs`).

## Palette
| token | colour | means |
| --- | --- | --- |
| Background | `#2B2B2B` | the popup; dark always (Windows 11 flyout look) |
| Border, Track | `#454545` | the popup's 1 px border, a bar's empty part, the footer's rule |
| Text | white | names, percentages |
| SecondaryText | `#A6A6A6` | title, status lines ("Charging", "Last seen 5 min ago"), icon buttons |
| Fill | `#4CC2FF` | a bar's level; the accent (Update button) |
| LowFill | `#FF6347` | a bar at 15% or less, not charging; the tray icon when low |
| DisconnectedFill | `#9A9A9A` | the bar of a device not connected (the whole row at 50% opacity) |
| Good | `#6CCB5F` | charging on the tray icon; "Up to date" |

## Type
Segoe UI 13 px for names and percentages; 12 px for the title and the footer; 11 px for status lines.
Icons are Segoe MDL2 Assets glyphs: 18 px for a device's kind, 12 px in icon buttons.

## Shapes
- Popup 320 px wide, margins 16/12/16/14, square corners, 1 px border.
- A row: 30 px icon column, the name with a 4 px bar under it (5 px gap), an optional status line (3 px gap),
  and a 50 px right-aligned percentage column. Rows 7 px apart.
- Icon buttons: transparent, `#3A3A3A` on hover, 4 px corners.

## Motion
One: a charging row's glint, a soft white band (75% at its centre, 30% of the fill wide) crossing the green fill in
2.2 s, in a loop, clipped to the fill. It runs only while the popup shows. Nothing else moves.

## Meaning
- `~` before a percentage: approximate (voltage estimate or coarse steps). `—`: no level known.
- Green means charging, red means needs charging soon; red wins on the tray icon. In a row, a green bar is charging or
  fully charged; the glint says it is still charging. "Charging" in words only when there is no level to fill.

# Mockup history

One entry per round of design options shown to Toni.

## Tray icon (before 2026-12-02)
- Picked: B, a battery glyph filled to the lowest level. Turned down: a number, a fixed icon.

## Charging on the tray icon, and the shortcut window (2026-12-02)
- Artifact: https://claude.ai/artifact/8HnkpwozQ9v4DWVY4HGjoa (sources were in the session scratchpad: icons rendered with the app's drawing code by a throwaway `render.cs`).
- Charging: picked **B, green fill** (#6CCB5F). Turned down: A bolt across the battery, C fill sweeping up to full, D corner bolt badge.
  Green shows when any connected device charges (his choice over "only the shown device"); red still wins when the lowest is low.
- Shortcut window: picked **X, saves on the spot**, with a refused combination explained in red. Turned down: Y, press then Save.

## Charging in the device list (2026-12-10)
- Artifact: https://claude.ai/artifact/2eBfQBvK7WbPmE8wg1iHbF (sources in the session scratchpad: `build.py` builds the page
  from Segoe MDL2 glyph outlines that `glyphs.ps1` extracts with WPF).
- Asked for by Toni: a small animated battery by the level instead of the "Charging" line.
- Options: A animated charging battery glyph (Windows' own BatteryCharging0-10) by the level, green (my pick, his idea);
  B the bar turns green with a running glint; C the same glyph as A, still. Today kept as the first board.
- Picked **B**, with the glint running only along the green fill (2026-12-10). Fully charged: green, no glint. With no
  level ("—") the bar is empty, so that row keeps "Charging" in words (my call). Turned down: A, C.

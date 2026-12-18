# Changelog

## 0.2.0-beta.4

- Restore wallpaper and color through native UI Toolkit root background properties only; no overlays, child style mutation or IMGUI handler replacement.
- GIF playback uses existing media cache. Opaque native child surfaces may still conceal wallpapers. Particles remain disabled. Unity testing pending.


## 0.2.0-beta.3 — native rendering recovery

- Disable all native window style mutation and IMGUI callback replacement after reports of blank Hierarchy and Project windows.
- Preserve settings and icon features. Native panel themes and wallpapers are unavailable in recovery mode.
- Restart Unity after updating. Actual Unity rendering remains unverified.


## 0.2.0-beta.2 — safety fix

- Removed absolute full-window wallpaper and particle overlays that could cover editor controls.
- Disabled unverified IMGUI full-panel background painting and HostView-level wrapping.
- Kept native structural backgrounds opaque, preserving Unity content, selections and input visibility.
- Preserved per-panel wallpaper/effect settings, icon assignments, themes, and color controls.
- Wallpaper/particle backgrounds in affected native Unity panels are temporarily unavailable until a truly behind-content adapter can be tested in Unity 2022.3.
- Package validation is not Unity compilation or a graphical test.

## 0.2.0-beta.1

- Added per-panel customization, icon rules and wallpaper/particle adapters (later found to overlap native editor content).

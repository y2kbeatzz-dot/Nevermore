# Nevermore — Gothic Editor

Original Unity Editor customization by **Ksyusha (Ксюша)**. Intended for Unity 2022.3 LTS VRChat projects on macOS Apple Silicon, Windows and Linux.

> **0.1.0 beta 2:** initial implementation. It has not yet been compiled inside Unity or installed in ALCOM on a real device. Native IMGUI styling is optional and experimental.

## Install through ALCOM

In ALCOM, open **Packages → Add Repository** and paste this URL (available after the first publish workflow succeeds):

    https://raw.githubusercontent.com/y2kbeatzz-dot/Nevermore/vpm/index.json

Alternatively, use the GitHub Pages site after enabling Pages from the `vpm` branch (root):

    https://y2kbeatzz-dot.github.io/Nevermore/

In Manage Project, enable prerelease packages if needed and install **Nevermore — Gothic Editor**. Open Unity and use **Tools → Nevermore → Theme Studio**. New versions appear in the package manager after refreshing the repository; explicitly install the desired version.

## Actual editor functionality

- 28 gothic, emo, grunge, winter and other color themes, plus custom JSON themes.
- 45 original vector motifs (skulls, roses, coffin, bat, broken hearts, skeleton hand, and more) × 8 tones = 360 icon/color combinations. SVG source is in Artwork~.
- Actual Unity hierarchy markings, custom icon and color for saved scene objects, favorites and notes, optional missing-script badges.
- Actual Unity project browser overlays with automatic asset-type glyphs and custom asset marks.
- Tools, Window, GameObject and Assets menus; quick theme selection and emergency disable.
- Theme Studio with palette editor, HEX and color picker, preview, import/export, custom presets and user wallpaper preview.
- Optional reversible built-in IMGUI skin styling for accessible buttons, toolbar styles, text, and fields. Disabled by default: original styles are restored when toggled off, on domain reload, and on editor quit.
- Optional reversible UI Toolkit adapter for editor panel roots and toolbar controls in supported editor windows. Disabled by default.
- Project-local preferences in Library/Nevermore, not scenes or game assets. No runtime code, SDK changes, or external services.

## Important limitations

Unity's public APIs do not provide reliable global customization of operating-system menus, native window chrome, all dock tabs, or all UI Toolkit and built-in editor panels. Nevermore uses supported overlay callbacks plus experimental IMGUI and UI Toolkit adapters. Native UI appearance differs by Unity version; not every menu, window, or tab will change. Wallpapers are currently limited to Nevermore previews. 45 distinct original motifs are included (360 colored variants, not 360 unique drawings). Custom icon file import, broad inspector styling, animation, more VRChat-specific diagnostics, and wider wallpaper placement are future work, not claimed as shipped.

## Recovery

Use **Tools → Nevermore → Emergency Disable Styling** to restore the unmodified editor. If Unity is unstable, remove Nevermore through ALCOM, or close Unity, delete the local Library/Nevermore/preferences.json file and reopen. Marks are cosmetic metadata only. Removing the package removes its editor callbacks and no project scenes are altered.

## Release pipeline

1. Edit Packages/com.ksyusha.nevermore/package.json and increment its SemVer version for new releases.
2. Push to main or manually run **Build and publish VPM**.
3. The workflow packages the editor-only Unity folder, publishes a versioned ZIP and manifest to GitHub Releases, and rebuilds the VPM listing on the vpm branch. Older releases are kept.
4. Optionally enable GitHub Pages from Settings → Pages → Deploy from a branch → vpm / root (raw VPM URL works independently of Pages).

## Development

Run `python3 scripts/build.py` to validate the manifest, editor-only assembly and ZIP structure. For compilation and integration, import the package into a clean Unity 2022.3 project and follow TESTING.md.

Licensing: original source and artwork; a formal redistribution license has not yet been selected by the owner.

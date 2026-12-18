# Nevermore — Make Unity Yours

Free, original Gothic / emo customization for actual Unity Editor workspaces. Created by **Ksyusha (Ксюша)**.

## 0.2.2 — Particle compiler fix and dedicated Nevermore menu

Editor styling remains experimental for Unity 2022.3.x on macOS Apple Silicon and Windows. The package build verifies the VPM archive, metadata, original artwork geometry, and the editor-only assembly. It **does not compile Unity or verify visual behavior**.

### Install or update in ALCOM

Add this VPM listing once:

    https://raw.githubusercontent.com/y2kbeatzz-dot/Nevermore/vpm/index.json

Close Unity, open Manage Project in ALCOM, and install or update Nevermore — Gothic Editor to **0.2.2**. Show Prerelease Packages is not required. Enable the Nevermore repository in Package Filters if it is hidden. Reopen Unity and wait for script compilation. Select **Nevermore → Theme Studio** directly in the main Unity menu bar (not under Tools or Window). The same menu offers shortcuts to each customization page.

If the menu is absent, confirm version 0.2.2 is installed in this exact project and check Unity's Console for red C# compiler errors. Unity cannot register new editor menus until the scripts compile and reload. Nevermore → Installation Status confirms the menu assembly is loaded.

### What changed

- Select an actual panel in Panel Customization or RGB Color Studio. Turn off Inherit Global Theme to give it independent colors; edits notify the editor immediately.
- Inspector and compatible UI Toolkit windows receive background textures on actual scroll viewports and structural elements. No injected foreground layers.
- Native Unity 2022.3 Hierarchy and Project tree controllers receive independent scroll-view background styles. Project grid and Console background styles receive reversible textures in every style state, including Retina. No native GUI handler replacement.
- 42 coordinated theme palettes, icon/accent combinations, optional original geometric backgrounds and effect presets.
- 240 distinct SVG geometry files: 80 base drawings and 160 two-symbol compositions. Colors can be assigned independently; import original PNG/JPG icons and folders of icons.
- Hierarchy and Project icon overlays, type rules, inherited folder rules, individual object/asset marks, inspector header badges and context-menu icon picker. Does not change actual scene object or asset icons.
- Per-panel PNG/JPEG/GIF wallpaper and image-sequence selection. Opacity, zoom, positioning, rotation, tint, fit, contrast, saturation, brightness, limited blur, sequence/GIF speed, slideshow interval.
- Per-panel particle/effect settings, optional motion reduction, adjustable FPS, inactive-window pause, play-mode/build pause and bounded texture caching.
- Complete workspace preset capture, duplication, rename, deletion, undo/redo for palette changes, JSON settings exchange and portable ZIP themes with associated artwork.
- Particles are composited into the same background texture as color and wallpaper. Inactive windows retain a frozen frame; turn off inactive-window pause for continuous animation. Cursor trails are not supported by this adapter. Diagnostics report actual native tree, style and UI Toolkit target counts.

### Quirks and unsupported features

Unity has mixed native/IMGUI and retained-mode surfaces. An attached layer or loaded image is **not proof** of visible recoloring or wallpaper. Test the actual Hierarchy, Inspector and Project window. Some native controls, drawn backgrounds, tab chrome, context menus, and editor-specific canvases may still ignore styles. The macOS menu bar, OS windows, actual Scene/Game camera pixels, and runtime game UI are outside scope. The Unity 2022.3 native tree/style adapter is experimental and may not attach on every patch version. In particular, the VRChat SDK may paint opaque content over its own root background. Component badge availability depends on the inspector header callback. MP4 is not supported; GIF frames are capped (512×512, 24 frames) and sequences are bounded. SVG sources are included but custom bitmap imports require PNG/JPG. No separate filled/neon icon geometry modes or font override shipped yet. Themes include generated geometric artwork, not photo wallpapers.

### Recovery

Close Unity before updating a package. Use **Nevermore → Emergency Disable Styling** to restore originals. If Unity cannot open normally, close Unity and create an empty file named **SAFE_MODE** inside your project’s Library/Nevermore/ folder; reopen and remove styling or uninstall Nevermore in ALCOM. The marker prevents automatic styling on startup. The Compatibility page can remove the marker. Preferences and imported artwork are local to Library/Nevermore, not scene assets. No changes are made to Unity installation files or the VRChat SDK.

### Release pipeline

Bump SemVer in Packages/com.ksyusha.nevermore/package.json, then push main. The GitHub Actions workflow publishes an immutable release ZIP and rebuilds the same VPM listing, keeping earlier versions. The raw VPM listing works independently of GitHub Pages. Stable-numbered builds remain available without prerelease filtering; manual Unity/VRChat validation is still required.

See TESTING.md. All source/art is original; no formal redistribution license has been selected by the owner.

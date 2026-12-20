# Nevermore — Make Unity Yours

Free, original Gothic / emo customization for actual Unity Editor workspaces. Created by **Ksyusha (Ксюша)**.

[Website](https://y2kbeatzz-dot.github.io/Nevermore/) · [Interactive panel preview](https://y2kbeatzz-dot.github.io/Nevermore/#preview) · [Try Winter Eclipse](https://y2kbeatzz-dot.github.io/Nevermore/?theme=winter#preview) · [Releases](https://github.com/y2kbeatzz-dot/Nevermore/releases)

## Different wallpapers in each panel

Open **Nevermore → Wallpaper Library → Individual panel wallpapers**. Click **Choose image** beside Hierarchy, Inspector, Project, Console, VRChat SDK, Package Manager, Animator or Animation. The chosen panel gets its own style automatically. Other panels keep their settings. Click **Edit** to select that panel for the controls farther down the page. Use **Undo** to revert an assignment.

Thumbnails show the first frame before cropping. In Unity, Project folders and assets share the Project setting. The browser demo models those areas separately.

### Manual setup and existing library images

1. In Unity, open **Nevermore → Wallpaper Library**.
2. Under **Target editor panel**, pick a specific panel such as Hierarchy. **Turn off Inherit global theme** to unlock the controls. The panel starts with a copy of the global style.
3. Set **Wallpaper arrangement** to **Independent panel wallpaper**.
4. Click **Import PNG, JPEG or GIF**. Check **Show in actual panel** and adjust **Panel wallpaper opacity**.
5. Choose another target such as Inspector or Console and repeat with a different image.

If you previously used Auto Cut, **Return all panels to independent wallpapers** switches every panel back to separate layouts. Check inheritance on each target. To span a single picture across the workspace again, use **Import wallpaper + auto-cut across panels**.

### Try a theme in your browser

Select Hierarchy, Project, Inspector, VRChat SDK, Console or Project folders. Pick a local image and a tab icon, then select another panel to compare them. **Winter Eclipse** previews icy blue colors, a crescent moon and snow. The preview uses sample artwork and simplified icons. Browser choices clear on refresh and do not change your Unity project.

In Unity, open **Nevermore → Theme Library** to choose **Nevermore — Winter Eclipse**. Use **Icon Assignments** for individual tab icons. Some VRChat SDK controls can cover the background. Scene and Game camera pixels stay unchanged.

## 0.3.4 — Unity Editor compatibility

Editor styling remains experimental for Unity 2022.3.x on macOS Apple Silicon and Windows. The package build verifies the VPM archive, metadata, original artwork geometry, editor-only assembly, and (when .NET SDK is present) C# syntax and the actual wallpaper coordinate math. It **does not compile against Unity assemblies or verify visual behavior**.

### Install or update in ALCOM

Add this VPM listing once:

    https://raw.githubusercontent.com/y2kbeatzz-dot/Nevermore/vpm/index.json

Close Unity, open Manage Project in ALCOM, and install or update Nevermore — Gothic Editor to **0.3.4**. Show Prerelease Packages is not required. Enable the Nevermore repository in Package Filters if it is hidden. Reopen Unity and wait for script compilation. Select **Nevermore → Theme Studio** directly in the main Unity menu bar (not under Tools or Window). The same menu offers shortcuts to each customization page.

If the menu is absent, confirm version 0.3.4 is installed in this exact project and check Unity's Console for red C# compiler errors. Unity cannot register new editor menus until the scripts compile and reload. Nevermore → Installation Status confirms the menu assembly is loaded.

### Automatic wallpaper cutter and icon placement

- Open **Nevermore → Wallpaper Library → Import wallpaper + auto-cut across panels**. One source image is cropped from the positions of visible docks in each Unity container, including separate Project folder and asset surfaces. A live docking map shows the layout. Changing the layout recalculates the samples. Use the independent arrangement to keep a different wallpaper in a panel.
- Auto-cut panels share global image, fit, zoom, rotation, image processing and animation time, while retaining their own palette and opacity. Scene/Game camera imagery is intentionally left untouched. Some native controls still paint their own opaque backgrounds, and shared native styles may not support different textures in two simultaneously open Project browsers.
- Project thumbnail and list captions use native label styles, with automatic contrast and an optional solid backing under grid captions. Choose Automatic, Theme Text, or Unity original in Panel Customization.
- Default icon placement is the original icon slot: Hierarchy uses reversible in-memory tree item icons; Project uses local repaint-only coverage of the native icon rectangle, not asset icon metadata. Folders keep their native folder shape (including open/empty state) with the chosen motif placed on the front. Adjust its size or turn decorations off in Panel Customization. Original photo and material thumbnails are kept unless overridden. Legacy side badges are optional.
- For a docked tab, choose a motif in Icon Assignments and select **Use chosen icon for [panel] tab**. Hierarchy, Inspector, Project, Console, VRChat SDK, Scene, Game, Animator and Animation tabs can each have separate icons. Tabs use transient titleContent images; Unity may override or omit images for some custom tabs.
- Emergency disable restores native item icons, title images and label styles without modifying scenes, imports, SDK files or Unity installation files.

### What changed

- Select an actual panel in Panel Customization or RGB Color Studio. Turn off Inherit Global Theme to give it independent colors; edits notify the editor immediately.
- Inspector and compatible UI Toolkit windows receive background textures on actual scroll viewports and structural elements. No injected foreground layers.
- Native Unity 2022.3 Hierarchy and Project tree controllers receive independent scroll-view background styles. Project grid and Console background styles receive reversible textures in every style state, including Retina. No native GUI handler replacement.
- 42 coordinated theme palettes, icon/accent combinations, optional original geometric backgrounds and effect presets.
- 240 distinct SVG geometry files: 80 base drawings and 160 two-symbol compositions. Colors can be assigned independently; import original PNG/JPG icons and folders of icons.
- Hierarchy native presentation icons, Project original-slot visual replacements, optional legacy badges, type rules, inherited folder rules, individual marks, and context-menu picker. Does not change scene or asset icon metadata.
- Per-panel PNG/JPEG/GIF wallpaper and image-sequence selection. Opacity, zoom, positioning, rotation, tint, fit, contrast, saturation, brightness, limited blur, sequence/GIF speed, slideshow interval.
- Per-panel particle/effect settings, optional motion reduction, adjustable FPS, inactive-window pause, play-mode/build pause and bounded texture caching.
- Complete workspace preset capture, duplication, rename, deletion, undo/redo for palette changes, JSON settings exchange and portable ZIP themes with associated artwork.
- Particles are composited into the same background texture as color and wallpaper. Inactive windows retain a frozen frame; turn off inactive-window pause for continuous animation. Cursor trails are not supported by this adapter. Diagnostics report actual native tree, style and UI Toolkit target counts.

### Quirks and unsupported features

Unity has mixed native/IMGUI and retained-mode surfaces. An attached layer or loaded image is **not proof** of visible recoloring or wallpaper. Test the actual Hierarchy, Inspector and Project window. Some native controls, drawn backgrounds, tab chrome, context menus, and editor-specific canvases may still ignore styles. The macOS menu bar, OS windows, actual Scene/Game camera pixels, and runtime game UI are outside scope. The Unity 2022.3 native tree/style adapter is experimental and may not attach on every patch version. In particular, the VRChat SDK may paint opaque content over its own root background. Component badge availability depends on the inspector header callback. MP4 is not supported; GIFs and image sequences are bounded. SVG sources are included but custom bitmap imports require PNG/JPG. No separate filled/neon icon geometry modes or font override shipped yet. Themes include generated geometric artwork, not photo wallpapers.

### Recovery

Close Unity before updating a package. Use **Nevermore → Emergency Disable Styling** to restore originals. If Unity cannot open normally, close Unity and create an empty file named **SAFE_MODE** inside your project’s Library/Nevermore/ folder; reopen and remove styling or uninstall Nevermore in ALCOM. The marker prevents automatic styling on startup. The Compatibility page can remove the marker. Preferences and imported artwork are local to Library/Nevermore, not scene assets. No changes are made to Unity installation files or the VRChat SDK.

### Release pipeline

Bump SemVer in Packages/com.ksyusha.nevermore/package.json, then push main. The GitHub Actions workflow publishes an immutable release ZIP and rebuilds the same VPM listing, keeping earlier versions. The raw VPM listing works independently of GitHub Pages. Stable-numbered builds remain available without prerelease filtering; manual Unity/VRChat validation is still required.

See TESTING.md. All source/art is original; no formal redistribution license has been selected by the owner.

### Import a .cmtheme theme

In Unity, choose **Nevermore → Import .cmtheme** (also available inside Theme Library and Make Your Own Theme). Pick a CMTheme v1 file, or use **Nevermore → Import .cmtheme Folder** to import up to 40 themes at once. Nevermore copies its embedded images, icons and compatible settings to the project's local `Library/Nevermore/Media` directory, saves it as a reusable workspace theme and applies it. Switch themes in **Theme Library → Saved workspace themes**. No companion package or drag-and-drop is required. Imported themes can be exported as native .nevermore packages; keep your original files as backups because Unity's Library can be cleared.

Compatibility is best-effort: CMTheme color tokens, per-panel wallpapers, common fit/size/position/rotation/flip/tint controls, GIF playback, common per-panel particles (including one extra imported image layer), tab icons, supported asset/component icons and named folder rules are translated. Folder art is decorated onto the native shell; image thumbnails stay intact. Toolbar/status/log icon replacements, unrecognized windows, all additional effect layers, advanced CM-specific filters/insets and exact style parity are not promised. Original theme creators and local artwork are preserved; nothing is uploaded. GIFs are downsampled and may display as a still in low-memory mode.

### Native Nevermore theme collection

Nevermore now has its own `.nevermore` format: a portable ZIP-based container with a versioned `manifest.json` (format ID `nevermore.theme`, schema 1), `workspace.json` with complete panel configuration, and embedded wallpaper/icon assets. It is not a renamed .cmtheme file. Export your current theme from the Theme Studio, or export individual saved presets / the saved collection. Use **Nevermore → Import .nevermore** or **Import .nevermore Folder**. Legacy Nevermore ZIP and CMTheme v1 imports remain supported. Imported source creator/title/format stay in the manifest and saved theme, separate from the editable theme title and creator metadata. Importing is for personal use; redistribution requires separate permission for third-party artwork. Original signature palettes Nocturne, Velvet Funeral and Winter Eclipse are included in the built-in library.

# Nevermore — Make Unity Yours

## 0.8.4 — Upload from Raven

In ALCOM, update Nevermore if you use its themes, or update Raven SDK if you use the standalone tools. Install only one. Open Raven SDK → Avatar Studio and check the signed-in account and platform. Raven checks linked avatar ownership automatically. Choose Upload private avatar, Finish upload or Replace platform build as appropriate. Recovery tools are optional.

VRChat packages are still required. Sign-in and agreement prompts may appear. Live uploads have not been verified in Unity. Check Content Manager before retrying an interrupted upload.


Free, original Gothic / emo customization for actual Unity Editor workspaces. Created by **Ksyusha (Ксюша)**.

[Website](https://y2kbeatzz-dot.github.io/Nevermore/) · [Interactive panel preview](https://y2kbeatzz-dot.github.io/Nevermore/#preview) · [Try Winter Eclipse](https://y2kbeatzz-dot.github.io/Nevermore/?theme=winter#preview) · [Releases](https://github.com/y2kbeatzz-dot/Nevermore/releases)

## 0.8.3 — Finish a pending avatar

Keep the blueprint attached. Save your scene and check Content Manager first. In **Publish**, select the same avatar and platform, click **Check upload status**, and select a thumbnail if prompted. When VRChat reports **Pending**, review the rights checkbox and choose **Repair pending upload**.

After confirmation, Raven builds the current scene avatar, checks the bundle size, verifies the staged files and sends them once using the SDK's bundle upload method. It polls the record for confirmation without resending. If the installed SDK lacks a compatible transfer method or cannot confirm the platform, use the official Builder and Content Manager to check the same ID. A 100% progress message alone does not confirm publication.

## 0.8.1 — On-demand builder

When the account is signed in, **Ready on demand** means Raven can start the VRChat builder as needed. A temporary panel can appear during sign-in, builds and publishing. Raven closes panels it opens for these actions and leaves existing panels alone. The official VRChat packages must remain installed.

After an upload error, check the platform in Content Manager and keep the blueprint ID. **Publish → Check upload status** verifies the linked record. For a pending record, follow the recovery instructions above. For completed records, use **Prepare separate upload** to build locally and run the SDK size checks. Review your rights and choose **Review and send verified file** only if the intended platform build is missing. Rebuild after scene changes. Both paths depend on VRChat’s transfer service and SDK support. No automatic retries.

## 0.8.0 — Standalone Raven SDK

**Made by Ksyusha (Ксюша)**

Add [the VPM repository](https://raw.githubusercontent.com/y2kbeatzz-dot/Nevermore/vpm/index.json) to VCC or ALCOM. Install **Raven SDK** for the creator tools alone or **Nevermore** for the same tools with editor themes. Install only one. If both are present, the standalone assembly defers to Nevermore 0.5.0 and newer, so update Nevermore to get the latest features. To switch, back up your project and replace Nevermore with Raven in the package manager. The standalone ZIP is also available on [Releases](https://github.com/y2kbeatzz-dot/Nevermore/releases).

Raven works independently of Nevermore in Unity 2022.3. Use a VRChat Avatars or Worlds project for the corresponding build APIs. Authentication, validation and transfer use the official SDK. The standalone assembly is Ksyusha.Raven.Editor and retains the Nevermore namespace for scripts.

- **Raven SDK → World Studio** checks the active scene for its descriptor, spawn assignments, lights and missing scripts. Save a single scene for local builds. Windows supports local client testing when the SDK exposes a compatible method. Complete world publishing and disclosures in the official Builder.
- **Raven SDK → Scene Content** searches loaded scenes, locates objects and copies blueprint IDs. Owners can review and confirm avatar name and description changes without rebuilding. For the full online library, open the official Content Manager.
- **Transfer recovery** appears when the SDK reports a successful local build with an accessible bundle path followed by a failed transfer. Keep Raven open. Check Content Manager before retrying. The retry requires the same account, object, blueprint, platform and file digest. It sends the previous build and excludes subsequent scene changes. If the SDK does not expose the file or its transfer method, use the normal publishing flow after checking the record.

## 0.7.0 — Raven SDK

![Moonlit Raven](Packages/com.ksyusha.nevermore/Editor/RavenBanner.jpg)

**Nevermore SDK · Raven · Made by Ksyusha (Ксюша)**

Open **Raven SDK → Avatar Studio** or **Nevermore → SDK — Raven**. Click **Connect**. Complete sign-in and two-factor verification in the official VRChat SDK panel if prompted. Raven checks for both a session and an available avatar builder and returns to the studio when ready. It does not store credentials. Select a scene avatar and check Unity’s active build target. **Checks** scans the source hierarchy. **Optimizer** manages optional d4rkAvatarOptimizer setup.

- **Publish a new avatar** with a name, description, PNG or JPEG thumbnail and applicable warnings. First uploads are private.
- **Update a linked avatar** after verifying ownership. Raven passes the current listing data and blueprint to the SDK. Review existing warnings and edit metadata in the official SDK before updating. Updating a public avatar retains public visibility.
- Review the account, platform and destination in the confirmation dialog. The VRChat SDK performs validation, build and upload. Save the scene after success. If the outcome is unclear, verify the remote listing and Pipeline Manager before retrying.
- The official SDK handles sign-in and world uploads. The avatar publisher requires compatible public SDK methods. Local Build & Test requires Windows.

### Checking a failed upload

Use **Check upload status** on a linked avatar to look up its record. If VRChat reports a pending upload, review the reserved ID and thumbnail. Otherwise check the platform in Content Manager before replacing a build. Leave the blueprint attached. A record alone does not confirm the latest build was published. For a new or pending avatar, Raven stages the preview as a PNG up to 800 × 600, preserving aspect ratio. Keep the draft open and review any error before retrying.

**Checks → Build linked avatar without upload** builds an owned linked avatar for the active target, then shows the local bundle size. The SDK can contact VRChat to check ownership. This action does not publish. **Copy last upload error** copies the last stage and available error text. Review it for private information before sharing.

### Editor scripting

Reference the Nevermore.Editor assembly from an editor-only script. Call the public API on the Unity main thread. Uploads still require interactive review.

```csharp
using Nevermore;
using UnityEditor;
using UnityEngine;

static class AvatarReview
{
    [MenuItem("Avatar Tools/Review in Raven")]
    static void Review()
    {
        var root = RavenSDK.AvatarRoot(Selection.activeGameObject);
        var issue = RavenSDK.CheckTarget(root);
        if (issue.Length > 0) Debug.LogWarning(issue);
        RavenSDK.Open();
        if (!RavenSDK.GetConnection().Ready) RavenSDK.Connect();
    }
}
```

## 0.5.0 — Raven

**Nevermore SDK · Made by Ksyusha (Ксюша)**

Open **Nevermore → SDK — Raven** or use **Raven SDK** on the dashboard. The window shares the VRChat SDK panel style. Select a scene avatar or its child and click **Use selection**. Scan before building and click individual findings to locate them. Counts include inactive mesh objects before build tools run. Android shader hints are name-based and cannot predict the final SDK rank.

**Optional [d4rkAvatarOptimizer](https://github.com/d4rkc0d3r/d4rkAvatarOptimizer) by d4rkpl4y3r** stays separate. Copy the repository URL in Raven, add it in VCC or ALCOM and install a compatible version in the avatar project. Raven checks inactive children too. Adding the component changes the scene and supports Undo. Inspect Apply On Upload and test the result before publishing.

On Windows with a Windows x64 target, open the official VRChat SDK panel and sign in before using local Build & Test. On macOS use the scan and optimizer controls, then open the SDK panel for supported build actions. Version 0.6.0 adds direct avatar publishing with confirmation.

## 0.4.0 — Midnight

- In **Wallpaper Library**, click a dock on the layout map or drop a PNG, JPEG or GIF onto it. In two-column Project windows, select **Project folders** for a separate folder tree. The asset grid uses **Project**. Disable inheritance to edit a specific panel manually.
- Drag the preview to adjust cropping, scroll to zoom, extract a palette, or add a centered upper image with its own opacity. The upper layer uses the first frame and travels with exported themes. Copy and paste a whole style between panels.
- Try edge lighting, inactive dimming, pointer parallax and translucent controls. Font assets, sizes, bold text and corner rounding apply where UI Toolkit allows them. Font files stay in your Unity project.
- Search the sidebar, install 17 named folder rules from Dashboard, or drop a trusted .nevermore theme onto Dashboard to apply it. Try 16 new palettes and nine new effects. Configure a second particle layer under **Particles & Effects**.
- **Nevermore → Creator Tools** includes a project-specific welcome after Unity loads, selection review, saved-file backup, and optional texture import resizing. On macOS, Music and Spotify controls run only when clicked and can prompt for Automation permission.
- **Performance → 8 GB / battery saver** limits backdrop detail, pauses particles and reduces refresh rate. Turn off low-memory mode and restore the desired FPS to reverse it.

### Before changing assets

Creator Tools reads the selected hierarchy, including inactive children. Repeated names and textures above 2K are review hints. The SDK remains authoritative for platform checks. Save scenes first. Backup includes Assets, Packages, ProjectSettings and Library/Nevermore, skips links and does not copy external dependencies. Keep backups private. Texture resizing caps the default importer at 1024 after confirmation and preserves source images. To undo it, close Unity and restore the corresponding .meta files from Library/Nevermore/Textures-*.

### Compatibility

The map reflects detected docks. The preview shows the background before native controls. The editor can cover some backgrounds, ignore fonts and suppress pointer events. The SDK retains ownership of its controls and status indicators. The welcome window opens after the editor loads. Audio preview and third-party menu shortcuts depend on installed versions. Back up before experimenting.

## Different wallpapers in each panel

Open **Nevermore → Wallpaper Library → Individual panel wallpapers**. Click **Choose image** beside Hierarchy, Inspector, Project, Console, VRChat SDK, Package Manager, Animator or Animation. The chosen panel gets its own style automatically. Other panels keep their settings. Click **Edit** to select that panel for the controls farther down the page. Use **Undo** to revert an assignment.

Thumbnails show the first frame before cropping. Use the two-column Project view to separate its folder tree from its asset grid.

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

## 0.4.0 — Unity Editor compatibility

Editor styling remains experimental for Unity 2022.3.x on macOS Apple Silicon and Windows. The package build verifies the VPM archive, metadata, original artwork geometry, editor-only assembly, and (when .NET SDK is present) C# syntax and the actual wallpaper coordinate math. It **does not compile against Unity assemblies or verify visual behavior**.

### Install or update in ALCOM

Add this VPM listing once:

    https://raw.githubusercontent.com/y2kbeatzz-dot/Nevermore/vpm/index.json

Close Unity, open Manage Project in ALCOM, and install or update Nevermore — Gothic Editor to **0.4.0**. Show Prerelease Packages is not required. Enable the Nevermore repository in Package Filters if it is hidden. Reopen Unity and wait for script compilation. Select **Nevermore → Theme Studio** directly in the main Unity menu bar (not under Tools or Window). The same menu offers shortcuts to each customization page.

If the menu is absent, confirm version 0.4.0 is installed in this exact project and check Unity's Console for red C# compiler errors. Unity cannot register new editor menus until the scripts compile and reload. Nevermore → Installation Status confirms the menu assembly is loaded.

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
- 61 coordinated theme palettes, icon/accent combinations, optional original geometric backgrounds and effect presets.
- 240 distinct SVG geometry files: 80 base drawings and 160 two-symbol compositions. Colors can be assigned independently; import original PNG/JPG icons and folders of icons.
- Hierarchy native presentation icons, Project original-slot visual replacements, optional legacy badges, type rules, inherited folder rules, individual marks, and context-menu picker. Does not change scene or asset icon metadata.
- Per-panel PNG/JPEG/GIF wallpaper and image-sequence selection. Opacity, zoom, positioning, rotation, tint, fit, contrast, saturation, brightness, limited blur, sequence/GIF speed, slideshow interval.
- Per-panel particle/effect settings, optional motion reduction, adjustable FPS, inactive-window pause, play-mode/build pause and bounded texture caching.
- Complete workspace preset capture, duplication, rename, deletion, undo/redo for palette changes, JSON settings exchange and portable ZIP themes with associated artwork.
- Particles are composited into the same background texture as color and wallpaper. Inactive windows retain a frozen frame; turn off inactive-window pause for continuous animation. Pointer effects depend on mouse events. Diagnostics report actual native tree, style and UI Toolkit target counts.

### Quirks and unsupported features

Unity has mixed native/IMGUI and retained-mode surfaces. An attached layer or loaded image is **not proof** of visible recoloring or wallpaper. Test the actual Hierarchy, Inspector and Project window. Some native controls, drawn backgrounds, tab chrome, context menus, and editor-specific canvases may still ignore styles. The macOS menu bar, OS windows, actual Scene/Game camera pixels, and runtime game UI are outside scope. The Unity 2022.3 native tree/style adapter is experimental and may not attach on every patch version. In particular, the VRChat SDK may paint opaque content over its own root background. Component badge availability depends on the inspector header callback. MP4 is not supported; GIFs and image sequences are bounded. SVG sources are included but custom bitmap imports require PNG/JPG. Font overrides apply to compatible inherited UI Toolkit styles only. Themes include generated geometric artwork, not photo wallpapers.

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

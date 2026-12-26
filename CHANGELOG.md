# Changelog

## 0.8.4 — Upload from Raven

In ALCOM, update Nevermore if you use its themes, or update Raven SDK if you use the standalone tools. Install only one. Open Raven SDK → Avatar Studio and check the signed-in account and platform. Raven checks linked avatar ownership automatically. Choose Upload private avatar, Finish upload or Replace platform build as appropriate. Recovery tools are optional.

VRChat packages are still required. Sign-in and agreement prompts may appear. Live uploads have not been verified in Unity. Check Content Manager before retrying an interrupted upload.


## 0.8.3 — Pending avatar recovery

- Route pending IDs through a fresh SDK build, size checks, verified temporary bundle and PNG, and one confirmed file transfer. Recheck the remote platform after transfer, including ambiguous errors.
- Match SDK overloads with thumbnail and progress arguments. Preserve existing blueprint IDs and reject changes to owner or target.

## 0.8.2 — Unity compilation fix

- Fully qualify CancellationToken in RavenPanel's transfer verification code. Check both package variants for missing threading imports before publishing.

## 0.8.1 — On-demand builder

- Start the SDK panel for builds and release Raven-created panels after the operation.
- Keep file progress separate from overall progress, check the remote record after failures and classify relevant transfer errors locally.
- Provide a separate build and confirmed transfer path for linked avatars, including pending records. Check ownership, target, file integrity, size and available platform revision.

## 0.8.0 — Standalone Raven SDK

- Separate editor-only Raven ZIP and VPM entry, plus integrated Nevermore build.
- World checks and local builds, scene content search, and confirmed owner listing edits.
- Show the last transfer step and allow a manually confirmed retry of an unchanged, verified bundle when the SDK exposes it.

## 0.7.0 — Raven SDK

- Added Raven SDK menu, public editor API, connection status and guided VRChat sign-in.
- Added local builds for owned linked avatars and build progress. Check for duplicate descriptors before publishing.
- Preserve the draft when the SDK assigns an ID, check for pending uploads, stage thumbnail copies as PNG, and surface SDK error details. No automatic retry.

## 0.6.1 — Raven dock redesign

- Load the banner directly from the packaged JPEG with an imported texture fallback. Keep the name and creator credit as live text.
- Added an opaque workspace, compact tab bar, styled controls, a thumbnail beside the form, and collapsible content warnings. Drag a scene avatar onto its name or use the picker. The upload confirmation and ownership checks are unchanged.

## 0.6.0 — Raven Publisher

- Added a moonlit banner with creator credit, avatar picker, thumbnail preview, publishing review, SDK upload progress when available, and separate Checks and Optimizer tabs.
- New avatars default to private. Linked builds verify the owner and reuse the existing listing.

## 0.5.1 — Raven panel visibility

- Moved Raven controls into a full-height child of the themed window. Only the parent receives the SDK backdrop. The official VRChat SDK panel keeps its own styling.

## 0.5.0 — Raven

- Added Nevermore SDK by Ksyusha (Ксюша), scene avatar review, optional d4rkAvatarOptimizer setup and Windows local Build & Test integration.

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

## 0.3.4 — Individual panel wallpapers

- Assign an image directly to one of eight editor panels in Wallpaper Library, including VRChat SDK.
- Preview source frames and check Global, Auto Cut, Independent or Hidden status.
- Preserve other panels, explicit tab icons and existing custom colors. Undo and redo assignments in the same section.

## 0.3.3 — Native Nevermore Theme format

- Introduce .nevermore theme packages with a versioned native manifest, full workspace configuration and embedded assets.
- Import native themes individually or in bulk, export the current workspace or any saved theme, and export a full collection.
- Preserve source provenance and creator credits separately from editable theme names; retain unassigned imported icon artwork through portable exports.
- Add three original signature palettes: Nocturne, Velvet Funeral and Winter Eclipse.
- Keep CMTheme v1 and earlier Nevermore ZIP imports compatible.

## 0.3.2 — CMTheme compatibility

- Import local CMTheme v1 archives through a dedicated menu or the Theme Library; retain creator and save each as a reusable workspace preset.
- Translate palettes, per-panel backgrounds, GIFs, pattern tiling, image positions, flips, common effects, named folder icons, supported type rules and docked-tab images. Keep native folders and photo thumbnails.
- Support larger animated GIF sources with bounded, downsampled frames. Preserve custom particle artwork and include assigned artwork in portable theme exports.
- Validate archive entry counts, sizes, duplicate paths and image signatures; never run archived code or upload theme assets.

## 0.3.1 — Decorated folder icons

- Keep native folder silhouettes and open/closed/empty states; place the selected motif on the front in both Project list/tree and grid instead of covering the entire folder.
- Add adjustable folder emblem size and an original-folder-only setting. Preserve individual overrides, inheritance, category rules and custom images. Other item icon rendering remains unchanged.
- Isolate Project icon callback errors to avoid breaking Unity's own GUI.

## 0.3.0 — Wallpaper Auto Cutter & original-slot icons

- Crop a shared wallpaper to each real docked panel's coordinates, including the Project tree and asset grid; recompute as editor layouts change. Keep per-panel wallpaper mode and synchronized shared animation.
- Apply reversible native Project caption text colors and optional contrast backing, fixing the dark grid-label style on dark wallpaper.
- Replace Hierarchy icon presentation through native in-memory tree items (normal and selected). Use original-slot repaint-only Project icon replacements; optional side badges and photo thumbnail preservation.
- Choose distinct icons for recognized Unity and SDK dock tabs using temporary editor title images; preserve original tab names and tooltips.
- Include actual layout-coordinate regression tests and C# syntax validation in packaging, where .NET is available. Actual Unity compilation, native adapter behavior and VRChat build verification still require testing.

## 0.2.2 — Unity script compilation fix

- Fix CS1654 in `Backdrop.cs`: pass scaled particle bounds to the compositor without modifying the read-only foreach struct variable.
- Preserve aspect-correct particle rendering and the standalone Nevermore menu introduced in 0.2.1.
- Update package and in-editor version; maintain stable VPM distribution. Unity smoke test still required.

## 0.2.1 — Dedicated Unity menu

- Move Nevermore out of Tools and Window into its own top-level Unity menu, with direct customization shortcuts, quick themes, diagnostics, and emergency disable.
- Keep object and asset context-menu actions.
- Correct stale beta labels; validate menu source, page names, and package version during ZIP packaging.
- Stable-numbered VPM update; Unity graphical and compilation verification still required.

## 0.2.0

- Publish the previous beta.8 code as a stable-numbered package for ALCOM prerelease filtering.

## 0.2.0-beta.8

- Dedicated SDK UI Toolkit surface palette and expanded SDK detection.
- Broader neutral chrome color coverage; avoid wallpaper on SDK root to preserve controls.

## 0.2.0-beta.7

- Scale particles in editor points before compositing to reduce stretching.
- Tint neutral UI Toolkit chrome without replacing controls or image assets.
- Expand VRChat SDK window detection and remove gray opacity fallback.


## 0.2.0-beta.6 — native backgrounds and particles

- Use actual `TreeViewController.scrollViewStyle` instances in Hierarchy and Project, with reversible original style references.
- Apply native Project grid/Console background textures to all GUI states and high-DPI variants; no GUI callback replacement.
- Style actual Inspector scroll viewports, preserving original inline styles.
- Composite colors, wallpaper transforms and particles into bounded CPU textures; no per-frame GPU readback or foreground overlays. Inactive animations freeze; cursor trails remain unsupported.
- Fix stale version labels and report native attachment counts. Unity 2022.3.22f1 graphical verification and VRChat/ALCOM smoke tests still required.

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

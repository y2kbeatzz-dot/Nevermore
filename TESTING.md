# Nevermore 0.3.3 — smoke test checklist

## Package validation (GitHub Actions)

- Verify SemVer and editor-only assembly, all required source/meta pairs, 240 distinct vector geometries, 42+ themes and ZIP integrity.
- Verify the particle compositor passes scaled bounds without mutating its foreach iteration variable (CS1654 regression).
- Run the .NET C# syntax and shared WallpaperSlice coordinate tests when the SDK is available. This is not Unity assembly compilation.
- Verify VPM listing includes the release URL and SHA256. This is **not Unity C# compilation**.

## Unity 2022.3.x on Mac Apple Silicon / Windows (manual; not yet verified)

1. Back up a disposable VRChat avatar/world project. Close Unity. In ALCOM Settings > Packages, leave prereleases disabled, refresh Manage Project and upgrade to 0.3.3.
2. Open Unity, inspect Console compilation errors, then confirm a standalone Nevermore menu in Unity's main menu bar. Open Nevermore > Installation Status (version 0.3.3), Theme Studio, and each direct page shortcut. Confirm it is not nested under Tools or Window. Do not proceed if scripts fail to compile.
3. Dashboard: enable workspace styling. Diagnostics: capture attached surfaces/IMGUI handlers. Apply Black Rose. Inspect actual Hierarchy, Inspector, and Project, not just the Studio.
4. In RGB Color Studio choose Hierarchy, disable inheritance, set background to bright purple; Project to dark red; Inspector to blue. Screenshot visible workspace, adjust opacity and RGB sliders; verify no restart needed. Confirm meaningful text contrast. If a panel ignores color, copy diagnostics and record exact Unity patch.
5. Assign a PNG/JPG to Project and a different image to Inspector. Verify real image visibility behind actual selectable controls. Try 256px GIF and PNG sequence; confirm frame playback, opacity and positioning. Ensure clicks, dragging, sorting, scrolling, and selection still work; no game/camera render pixels should change.
6. Right-click saved scene object / project folder and select Nevermore > Change Icon. Test imported PNG, category rule and folder inheritance, individual override, color/size/opacity. Test component context menu and inspector header badge where supported. Confirm no scene asset changed solely because of cosmetic styling.
7. Toggle effects, pause inactive windows, enable reduced motion and low-memory mode; watch Unity performance. Dock, undock, close, and reopen panels. Restart Unity and verify persistence; Play Mode and build should pause styling.
8. Save, duplicate, rename and export a theme containing a wallpaper and custom icon. Import in another disposable project. Check loaded artwork, colors, original assets, and selection.
9. Use Emergency Disable Styling, then uninstall through ALCOM; verify original styles and no scene/SDK source changes. Test SAFE_MODE marker recovery.
10. Build/avatar SDK validation and package upgrade in actual VRChat creator projects. Record Unity patch and platform. Do not describe a stable-numbered release as Unity-verified until these checks have passed.

## 0.3.3 manual regression checks

- On the real Project window, inspect unselected/selected thumbnail captions against light and dark wallpaper regions and test list mode. Switch Project caption readability to Unity to confirm restoration.
- Import a single asymmetric image using auto-cut. Verify the top/left/right/bottom dock fragments follow their screen positions rather than repeating the full image. Resize the Project divider, rearrange docks, undock and reopen a window, and verify each slice changes without covering controls. Scene/Game pixels must not change. Independent mode must keep per-panel wallpapers.
- Verify Hierarchy native cube and scene icons replace their original slots (including selection) without modified scene data or gizmos. Check Project folder/list/grid icons in original slots; actual texture/material previews are preserved by default. Test icon rules and individual assignments, custom images, and optional side badges.
- Set different tab icons for Inspector, VRChat SDK, Project, Console, Scene, Game, Hierarchy and Animation. Verify both inactive and selected tabs and switching between layouts. Check emergency disable, cache clearing and Unity restart restore original styles and icons.
- Report unsupported surfaces, exact Unity patch, and Diagnostics attachment counts. Do not treat ZIP/syntax checks as graphical or full C# Unity compilation verification.

## 0.3.3 folder decoration checks

- Assign Coffin, Skull, Rose, and a custom PNG to different folders; verify each still has its native folder shell with a smaller symbol on its front, not a full replacement or a side badge.
- Check folder grid, list and tree modes; expand and collapse a folder, select it, and verify its native visual states are retained. Adjust emblem size and switch Folder decoration to Original. Check emergency disable. Verify non-folder icons are unchanged.

## CMTheme import (manual Unity 2022.3 checks)

- Use Nevermore → Import .cmtheme on a CMTheme v1 archive containing PNG and GIF backgrounds and icons; check creator and preset in Theme Library.
- Verify independent Hierarchy/Project/Inspector wallpapers, animated (or intentionally frozen) GIFs, pattern tiling, folder labels, named folder decorations, and mapped dock tab icons. Inactive panels may pause animation per performance settings.
- Import two different themes and switch between saved presets, reopen Unity, export an imported preset as portable ZIP then import it again.
- Check imported custom particle image and large GIF source (up to 2048×2048 with limited cached resolution and frames). Test emergency disable. Do not infer Unity rendering success from ZIP or syntax tests.

## Native theme format

- Export a saved theme as .nevermore and inspect the ZIP container for manifest.json (format nevermore.theme, schema 1) and workspace.json. Reimport it into a separate project, including wallpapers, assigned and unassigned icons, particle images, and original source credits.
- Import a folder of native themes. Verify previously saved themes remain and collision names are unique. Legacy .zip import and compatibility .cmtheme import should still work.
- Native format round-trip tests run using Unity API stand-ins; actual editor visual parity must be checked in Unity.

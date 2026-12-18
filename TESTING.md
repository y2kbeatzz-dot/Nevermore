# Nevermore 0.2.2 — smoke test checklist

## Package validation (GitHub Actions)

- Verify SemVer and editor-only assembly, all required source/meta pairs, 240 distinct vector geometries, 42+ themes and ZIP integrity.
- Verify the particle compositor passes scaled bounds without mutating its foreach iteration variable (CS1654 regression).
- Verify VPM listing includes the release URL and SHA256. This is **not Unity C# compilation**.

## Unity 2022.3.x on Mac Apple Silicon / Windows (manual; not yet verified)

1. Back up a disposable VRChat avatar/world project. Close Unity. In ALCOM Settings > Packages, leave prereleases disabled, refresh Manage Project and upgrade to 0.2.2.
2. Open Unity, inspect Console compilation errors, then confirm a standalone Nevermore menu in Unity's main menu bar. Open Nevermore > Installation Status (version 0.2.2), Theme Studio, and each direct page shortcut. Confirm it is not nested under Tools or Window. Do not proceed if scripts fail to compile.
3. Dashboard: enable workspace styling. Diagnostics: capture attached surfaces/IMGUI handlers. Apply Black Rose. Inspect actual Hierarchy, Inspector, and Project, not just the Studio.
4. In RGB Color Studio choose Hierarchy, disable inheritance, set background to bright purple; Project to dark red; Inspector to blue. Screenshot visible workspace, adjust opacity and RGB sliders; verify no restart needed. Confirm meaningful text contrast. If a panel ignores color, copy diagnostics and record exact Unity patch.
5. Assign a PNG/JPG to Project and a different image to Inspector. Verify real image visibility behind actual selectable controls. Try 256px GIF and PNG sequence; confirm frame playback, opacity and positioning. Ensure clicks, dragging, sorting, scrolling, and selection still work; no game/camera render pixels should change.
6. Right-click saved scene object / project folder and select Nevermore > Change Icon. Test imported PNG, category rule and folder inheritance, individual override, color/size/opacity. Test component context menu and inspector header badge where supported. Confirm no scene asset changed solely because of cosmetic styling.
7. Toggle effects, pause inactive windows, enable reduced motion and low-memory mode; watch Unity performance. Dock, undock, close, and reopen panels. Restart Unity and verify persistence; Play Mode and build should pause styling.
8. Save, duplicate, rename and export a theme containing a wallpaper and custom icon. Import in another disposable project. Check loaded artwork, colors, original assets, and selection.
9. Use Emergency Disable Styling, then uninstall through ALCOM; verify original styles and no scene/SDK source changes. Test SAFE_MODE marker recovery.
10. Build/avatar SDK validation and package upgrade in actual VRChat creator projects. Record Unity patch and platform. Do not describe a stable-numbered release as Unity-verified until these checks have passed.

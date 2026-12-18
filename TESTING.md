# Unity 2022.3 beta smoke test

1. Open an empty Unity 2022.3 project; install the VPM listing via ALCOM and allow prereleases.
2. Verify the Console has no Nevermore compilation errors. Open Tools → Nevermore → Theme Studio.
3. Apply Black Rose; verify project browser badges, then save a scene and apply Skull to a hierarchy object. Reopen Unity and check annotation persistence.
4. Enable Experimental IMGUI styling, inspect editor buttons and toolbar, then disable and compare with the prior appearance. Repeat after domain reload.
5. Import/export a theme JSON and a small PNG; verify preview positioning and low-memory toggle.
6. Separately enable the experimental UI Toolkit adapter; inspect editor panel roots and supported toolbar controls, then disable and check restoration. Check emergency disable; remove package through ALCOM and confirm no scene or asset modifications.
7. Test on Mac Apple Silicon first; then test Windows and Linux. Report version and errors via Issues.

CI only verifies package structure, not Unity C# compilation or editor behavior.

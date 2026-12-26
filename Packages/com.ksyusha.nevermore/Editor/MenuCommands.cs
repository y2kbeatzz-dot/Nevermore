using UnityEditor;
using UnityEngine;

namespace Nevermore {
 // Unity discovers these static MenuItem declarations after a successful script reload.
 // Keep registration separate from styling initialization so disabled themes never hide the menu.
 public static class MenuCommands {
  internal const string Version = "0.8.4-beta.2";

  [MenuItem("Nevermore/Theme Studio", false, 0)]
  public static void OpenStudio() => Studio.OpenPage("Dashboard");

  [MenuItem("Nevermore/Theme Library", false, 10)]
  public static void OpenThemes() => Studio.OpenPage("Theme Library");
  [MenuItem("Nevermore/Make Your Own Theme", false, 11)]
  public static void OpenCreator() => Studio.OpenPage("Make Your Own Theme");
  [MenuItem("Nevermore/Import .nevermore", false, 12)]
  public static void ImportNevermore() => ThemeBundle.Choose();
  [MenuItem("Nevermore/Import .nevermore Folder", false, 12)]
  public static void ImportNevermoreFolder() => ThemeBundle.ChooseFolder();
  [MenuItem("Nevermore/Export Saved Themes", false, 12)]
  public static void ExportThemes() => ThemeBundle.ExportSavedFolder();
  [MenuItem("Nevermore/Import .cmtheme", false, 12)]
  public static void ImportCMTheme() => CmThemeImport.Choose();
  [MenuItem("Nevermore/Import .cmtheme Folder", false, 12)]
  public static void ImportCMThemeFolder() => CmThemeImport.ChooseFolder();
  [MenuItem("Nevermore/Panel Customization", false, 13)]
  public static void OpenPanels() => Studio.OpenPage("Panel Customization");
  [MenuItem("Nevermore/RGB Color Studio", false, 13)]
  public static void OpenColors() => Studio.OpenPage("RGB Color Studio");
  [MenuItem("Nevermore/Wallpaper Library", false, 14)]
  public static void OpenWallpapers() => Studio.OpenPage("Wallpaper Library");
  [MenuItem("Nevermore/Icon Library", false, 15)]
  public static void OpenIcons() => Studio.OpenPage("Icon Library");
  [MenuItem("Nevermore/Icon Assignments", false, 16)]
  public static void OpenAssignments() => Studio.OpenTarget(Selection.activeObject);
  [MenuItem("Nevermore/Particles and Effects", false, 17)]
  public static void OpenEffects() => Studio.OpenPage("Particles & Effects");

  static void ApplyTheme(string name) {
   foreach (var theme in Themes.All) {
    if (theme.name != name) continue;
    Workspace.ApplyTheme(theme);
    return;
   }
   Debug.LogWarning("Nevermore: built-in theme not found: " + name);
  }

  [MenuItem("Nevermore/Quick Theme/Black Rose", false, 30)]
  public static void Rose() => ApplyTheme("Black Rose");
  [MenuItem("Nevermore/Quick Theme/Blood Moon", false, 31)]
  public static void Blood() => ApplyTheme("Blood Moon");
  [MenuItem("Nevermore/Quick Theme/Emo Heartbreak", false, 32)]
  public static void Emo() => ApplyTheme("Emo Heartbreak");
  [MenuItem("Nevermore/Quick Theme/Pastel Goth", false, 33)]
  public static void Pastel() => ApplyTheme("Pastel Goth");
  [MenuItem("Nevermore/Quick Theme/Russian Winter", false, 34)]
  public static void Winter() => ApplyTheme("Russian Winter");
  [MenuItem("Nevermore/Quick Theme/OLED Black", false, 35)]
  public static void Oled() => ApplyTheme("OLED Black");

  [MenuItem("Nevermore/Performance", false, 50)]
  public static void OpenPerformance() => Studio.OpenPage("Performance");
  [MenuItem("Nevermore/Compatibility", false, 51)]
  public static void OpenCompatibility() => Studio.OpenPage("Compatibility");
  [MenuItem("Nevermore/Diagnostics", false, 52)]
  public static void OpenDiagnostics() => Studio.OpenPage("Diagnostics");
  [MenuItem("Nevermore/Updates", false, 53)]
  public static void OpenUpdates() => Studio.OpenPage("Updates");
  [MenuItem("Nevermore/About", false, 54)]
  public static void OpenAbout() => Studio.OpenPage("About");
  [MenuItem("Nevermore/Installation Status", false, 55)]
  public static void InstallationStatus() {
   EditorUtility.DisplayDialog("Nevermore",
    "Nevermore " + Version + " menu assembly is loaded.\nUnity " + Application.unityVersion,
    "OK");
  }

  [MenuItem("Nevermore/Emergency Disable Styling", false, 100)]
  public static void Disable() => Studio.Disable();

  // Keep object and asset context actions in addition to the dedicated main menu.
  [MenuItem("GameObject/Nevermore/Change Icon", false, 49)]
  public static void MarkGameObject(MenuCommand command) => Studio.OpenTarget(command.context ?? Selection.activeObject);
  [MenuItem("Assets/Nevermore/Change Icon", false, 49)]
  public static void MarkAsset() => Studio.OpenTarget(Selection.activeObject);
  [MenuItem("CONTEXT/Component/Nevermore/Change Icon")]
  public static void MarkComponent(MenuCommand command) => Studio.OpenTarget(command.context);
 }
}

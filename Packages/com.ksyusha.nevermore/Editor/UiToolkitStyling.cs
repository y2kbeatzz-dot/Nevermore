using System;
using System.Text;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 [InitializeOnLoad] internal static class UiToolkitStyling {
  internal static bool Compatible=>Application.unityVersion.StartsWith("2022.3.",StringComparison.Ordinal);
  internal static string Status=>"Recovery mode: native window styling and wallpapers disabled; no native draw handlers replaced.";
  static UiToolkitStyling(){Store.Changed+=Restore;AssemblyReloadEvents.beforeAssemblyReload+=Restore;}
  internal static string Details(){
   var report=new StringBuilder(Status);
   foreach(var window in Resources.FindObjectsOfTypeAll<EditorWindow>()){
    if(!window)continue;var kind=Workspace.WindowKind(window.GetType());
    if(kind!=null)report.Append("\n").Append(kind).Append(": native rendering unchanged; wallpaper unsupported.");
   }
   return report.ToString();
  }
  internal static void Restore(){ScopedIMGUI.Clear();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();}
 }
}

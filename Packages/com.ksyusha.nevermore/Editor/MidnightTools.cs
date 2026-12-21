using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace Nevermore {
 internal sealed class MidnightTools : EditorWindow {
  Vector2 scroll;
  GameObject subject;
  string report="",message="",track="";
  AudioClip sound;
  Texture2D splash;
  int provider;
  static string Key=> "Nevermore."+Application.dataPath+".";
  [MenuItem("Nevermore/Creator Tools",false,40)]
  internal static void Open()=>GetWindow<MidnightTools>("Creator Tools").Show();
  [InitializeOnLoadMethod]
  static void Launch(){
   if(Application.isBatchMode||SessionState.GetBool(Key+"started",false))return;
   SessionState.SetBool(Key+"started",true);
   EditorApplication.delayCall+=()=>{
    if(Store.Data.enabled&&EditorPrefs.GetBool(Key+"welcome",false)&&!File.Exists(Store.SafeModePath)){
     Open();
     var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(EditorPrefs.GetString(Key+"sound",""));
     if(clip){
      var util=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AudioUtil");
      var method=util?.GetMethod("PlayPreviewClip",new[]{typeof(AudioClip),typeof(int),typeof(bool)});
      try{method?.Invoke(null,new object[]{clip,0,false});}catch(Exception e){Debug.LogWarning(e.Message);}
     }
    }
   };
  }
  void OnEnable(){
   subject=Selection.activeGameObject;
   message=EditorPrefs.GetString(Key+"message","Welcome back to "+PlayerSettings.productName);
   splash=AssetDatabase.LoadAssetAtPath<Texture2D>(EditorPrefs.GetString(Key+"art",""));
   sound=AssetDatabase.LoadAssetAtPath<AudioClip>(EditorPrefs.GetString(Key+"sound",""));
  }
  void OnGUI(){
   scroll=EditorGUILayout.BeginScrollView(scroll);
   int hour=DateTime.Now.Hour;
   GUILayout.Label(hour<12?"Good morning":hour<18?"Good afternoon":"Good evening",EditorStyles.boldLabel);
   GUILayout.Label(message,EditorStyles.wordWrappedLabel);
   if(splash)GUI.DrawTexture(GUILayoutUtility.GetRect(100,170,GUILayout.ExpandWidth(true)),splash,ScaleMode.ScaleToFit);
   EditorGUI.BeginChangeCheck();
   bool welcome=EditorGUILayout.ToggleLeft("Open after this project loads",EditorPrefs.GetBool(Key+"welcome",false));
   message=EditorGUILayout.TextField("Greeting",message);
   splash=(Texture2D)EditorGUILayout.ObjectField("Welcome art",splash,typeof(Texture2D),false);
   sound=(AudioClip)EditorGUILayout.ObjectField("Welcome sound",sound,typeof(AudioClip),false);
   if(EditorGUI.EndChangeCheck()){
    EditorPrefs.SetBool(Key+"welcome",welcome);EditorPrefs.SetString(Key+"message",message);
    EditorPrefs.SetString(Key+"art",splash?AssetDatabase.GetAssetPath(splash):"");
    EditorPrefs.SetString(Key+"sound",sound?AssetDatabase.GetAssetPath(sound):"");
   }
   GUILayout.Space(12);
   GUILayout.Label("Avatar and world inspection",EditorStyles.boldLabel);
   subject=(GameObject)EditorGUILayout.ObjectField("Root",subject,typeof(GameObject),true);
   using(new EditorGUI.DisabledScope(!subject)){
    if(GUILayout.Button("Inspect hierarchy"))report=Inspect(subject);
   }
   EditorGUILayout.HelpBox("Texture memory is a local estimate. Use the VRChat SDK for platform validation.",MessageType.Info);
   if(report.Length>0)EditorGUILayout.TextArea(report);
   if(GUILayout.Button("Back up saved project files…"))Backup();
   if(GUILayout.Button("Resize selected textures with importer backup…"))Resize();
   if(GUILayout.Button("Open texture backup folder")){Directory.CreateDirectory(Store.Root);EditorUtility.RevealInFinder(Store.Root);}
   GUILayout.Space(12);
   GUILayout.Label("Installed editor menus",EditorStyles.boldLabel);
   foreach(var name in new[]{"VRChat SDK/Show Control Panel","Tools/VRCFury","Tools/Modular Avatar","Poi/Settings"}){
    if(GUILayout.Button(name)&&!EditorApplication.ExecuteMenuItem(name))ShowNotification(new GUIContent("Menu unavailable in this version"));
   }
#if UNITY_EDITOR_OSX
   GUILayout.Label("Now playing • macOS",EditorStyles.boldLabel);
   provider=GUILayout.Toolbar(provider,new[]{"Music","Spotify"});
   using(new EditorGUILayout.HorizontalScope()){
    if(GUILayout.Button("Previous"))Music("previous track");
    if(GUILayout.Button("Play / pause"))Music("playpause");
    if(GUILayout.Button("Next"))Music("next track");
    if(GUILayout.Button("Refresh"))Music("");
   }
   GUILayout.Label(track,EditorStyles.wordWrappedLabel);
#endif
   EditorGUILayout.EndScrollView();
  }
  static string Inspect(GameObject root){
   var transforms=root.GetComponentsInChildren<Transform>(true);
   var renderers=root.GetComponentsInChildren<Renderer>(true);
   var materials=renderers.SelectMany(r=>r.sharedMaterials).ToArray();
   var textures=new HashSet<Texture>();var issues=new List<string>();
   long tris=0;
   foreach(var t in transforms){
    if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)issues.Add("Missing script on "+t.name);
    var sk=t.GetComponent<SkinnedMeshRenderer>();var mf=t.GetComponent<MeshFilter>();
    Mesh mesh=sk?sk.sharedMesh:mf?mf.sharedMesh:null;
    if(mesh)for(int i=0;i<mesh.subMeshCount;i++)if(mesh.GetTopology(i)==MeshTopology.Triangles)tris+=mesh.GetIndexCount(i)/3;
   }
   var unique=materials.Where(m=>m).Distinct().ToArray();
   foreach(var mat in unique){
    if(!mat.shader||mat.shader.name=="Hidden/InternalErrorShader"){issues.Add("Missing shader on "+mat.name);continue;}
    foreach(string prop in mat.GetTexturePropertyNames()){var tex=mat.GetTexture(prop);if(tex)textures.Add(tex);}
    var saved=new SerializedObject(mat);
    var item=saved.FindProperty("m_SavedProperties.m_TexEnvs");
    if(item!=null)for(int i=0;i<item.arraySize;i++){
     var field=item.GetArrayElementAtIndex(i).FindPropertyRelative("second.m_Texture");
     if(field!=null&&!field.objectReferenceValue&&field.objectReferenceInstanceIDValue!=0)issues.Add("Broken texture reference on "+mat.name);
    }
   }
   foreach(var group in unique.GroupBy(m=>m.name).Where(g=>g.Count()>1))issues.Add("Repeated material name: "+group.Key);
   foreach(var tex in textures)if(Math.Max(tex.width,tex.height)>2048)issues.Add("Review for Quest (>2K): "+tex.name);
   long bytes=textures.Sum(t=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
   return root.name+" • "+tris+" triangles • "+renderers.Length+" renderers\n"+unique.Length+" materials • "+materials.Count(m=>!m)+" empty slots\n"+textures.Count+" textures • "+(bytes/1048576)+" MB estimated\n"+string.Join("\n",issues);
  }
  static void Resize(){
   var paths=Selection.objects.OfType<Texture2D>().Select(t=>AssetDatabase.GetAssetPath(t)).Where(p=>p.StartsWith("Assets/")&&File.Exists(p+".meta")).Distinct().ToArray();
   if(paths.Length==0){EditorUtility.DisplayDialog("Textures","Select imported textures under Assets.","OK");return;}
   if(!EditorUtility.DisplayDialog("Resize imports","Cap default import size at 1024 for "+paths.Length+" textures? Source files and platform overrides stay unchanged. Metadata backups go to Library/Nevermore.","Apply","Cancel"))return;
   string dest=Path.Combine(Store.Root,"Textures-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
   foreach(var path in paths){
    var imp=AssetImporter.GetAtPath(path) as TextureImporter;if(!imp||imp.maxTextureSize<=1024)continue;
    var backup=Path.Combine(dest,path+".meta");Directory.CreateDirectory(Path.GetDirectoryName(backup));
    File.Copy(path+".meta",backup);imp.maxTextureSize=1024;imp.SaveAndReimport();
   }
  }
  static void Backup(){
   string path=EditorUtility.SaveFilePanel("Save project archive outside project","","Nevermore-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),"zip");
   if(string.IsNullOrEmpty(path))return;
   if(Path.GetFullPath(path).StartsWith(Path.GetFullPath(".").TrimEnd('/','\\')+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||File.Exists(path)){
    EditorUtility.DisplayDialog("Backup","Choose a new file outside your project.","OK");return;
   }
   try{
    using(var stream=File.Open(path,FileMode.CreateNew,FileAccess.Write))
    using(var zip=new System.IO.Compression.ZipArchive(stream,System.IO.Compression.ZipArchiveMode.Create)){
     foreach(var root in new[]{"Assets","Packages","ProjectSettings","Library/Nevermore"})if(Directory.Exists(root))AddFolder(zip,root);
    }
    EditorUtility.RevealInFinder(path);
   }catch(Exception ex){EditorUtility.DisplayDialog("Backup incomplete",ex.Message,"OK");}
  }
  static void AddFolder(System.IO.Compression.ZipArchive zip,string dir){
   if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return;
   foreach(string child in Directory.GetDirectories(dir))AddFolder(zip,child);
   foreach(string file in Directory.GetFiles(dir)){
    if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)continue;
    using(var input=File.OpenRead(file))using(var output=zip.CreateEntry(file.Replace('\\','/')).Open())input.CopyTo(output);
   }
  }
#if UNITY_EDITOR_OSX
  async void Music(string action){
   string app=provider==0?"Music":"Spotify";
   try{
    string result=await System.Threading.Tasks.Task.Run(()=>{
     var info=new System.Diagnostics.ProcessStartInfo("/usr/bin/osascript"){
      UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,CreateNoWindow=true};
     using(var proc=System.Diagnostics.Process.Start(info)){
      proc.StandardInput.WriteLine("tell application \""+app+"\"\n"+action+"\nreturn (name of current track) & \" — \" & (artist of current track)\nend tell");
      proc.StandardInput.Close();string value=proc.StandardOutput.ReadToEnd();proc.WaitForExit();return value;
     }
    });
    if(this){track=string.IsNullOrEmpty(result)?"Open the player and allow Automation in System Settings.":result;Repaint();}
   }catch(Exception e){if(this)track=e.Message;}
  }
#endif
 }
}

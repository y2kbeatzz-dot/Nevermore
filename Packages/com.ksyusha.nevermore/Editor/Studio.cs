using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 internal sealed class Studio:EditorWindow {
  static readonly string[] Pages={"Dashboard","Theme Library","Theme Creator","Icon Library","Wallpapers","Hierarchy & Project","Settings","About"};
  int page, tone, iconIndex; string search="",customName="My Gothic Theme",markNote="";
  bool markFavorite;string currentKey="";Color markColor=Color.white;
  Theme draft;Vector2 scroll;Texture2D wallpaper;string loadedWallpaper="";
  GUIStyle title,headline,muted,nav,swatch;
  [MenuItem("Window/Nevermore Theme Studio",false,2100)] internal static void Open(){var w=GetWindow<Studio>("Nevermore");w.minSize=new Vector2(630,430);w.Show();}
  internal static void OpenMarks(){Open();var w=GetWindow<Studio>();w.page=5;w.scroll=Vector2.zero;w.Repaint();}
  void OnEnable(){draft=Store.Data.theme.Clone();Store.Changed+=Repaint;}
  void OnDisable(){Store.Changed-=Repaint;DisposeWallpaper();}
  void OnSelectionChange(){Repaint();}
  void DisposeWallpaper(){if(wallpaper)DestroyImmediate(wallpaper);wallpaper=null;loadedWallpaper="";}
  void MakeStyles(){
   var t=Store.Data.theme; title=new GUIStyle(EditorStyles.boldLabel){fontSize=26,normal={textColor=t.Text},fixedHeight=35};
   headline=new GUIStyle(EditorStyles.boldLabel){fontSize=14,normal={textColor=t.Text},wordWrap=true};
   muted=new GUIStyle(EditorStyles.wordWrappedLabel){fontSize=11,normal={textColor=Color.Lerp(t.Text,t.Background,.25f)}};
   nav=new GUIStyle(EditorStyles.miniButton){alignment=TextAnchor.MiddleLeft,fontSize=12,fixedHeight=30,padding=new RectOffset(9,5,3,3)};
   swatch=new GUIStyle(EditorStyles.boldLabel){alignment=TextAnchor.MiddleCenter,fontSize=11,normal={textColor=t.Text},wordWrap=true};
  }
  void OnGUI(){
   var prefs=Store.Data;var theme=prefs.theme;MakeStyles();
   EditorGUI.DrawRect(new Rect(0,0,position.width,position.height),theme.Background);
   GUILayout.BeginHorizontal();
   GUILayout.BeginVertical(GUILayout.Width(166));
   GUILayout.Space(14);
   GUILayout.BeginHorizontal();GUILayout.Space(10);GUILayout.Label(IconArt.Get("Black Rose",theme.Accent),GUILayout.Width(32),GUILayout.Height(32));GUILayout.Label("NEVERMORE",headline,GUILayout.Height(32));GUILayout.EndHorizontal();
   GUILayout.Space(20);
   for(int i=0;i<Pages.Length;i++){
    var old=GUI.backgroundColor;GUI.backgroundColor=i==page?theme.Accent:theme.Panel;
    GUILayout.BeginHorizontal();GUILayout.Space(8);
    if(GUILayout.Button(Pages[i],nav)){page=i;scroll=Vector2.zero;if(page==2)draft=theme.Clone();}
    GUILayout.Space(8);GUILayout.EndHorizontal();GUI.backgroundColor=old;
   }
   GUILayout.FlexibleSpace();
   GUILayout.BeginHorizontal();GUILayout.Space(10);GUILayout.Label("Ksyusha (Ксюша)\n0.1.0 beta 2",muted);GUILayout.EndHorizontal();GUILayout.Space(12);GUILayout.EndVertical();
   var divider=GUILayoutUtility.GetRect(1,position.height,GUILayout.Width(1));EditorGUI.DrawRect(divider,theme.Accent*.6f);
   GUILayout.BeginVertical();
   scroll=EditorGUILayout.BeginScrollView(scroll);
   GUILayout.BeginVertical(GUILayout.ExpandWidth(true));GUILayout.Space(13);GUILayout.Label(Pages[page],title);GUILayout.Space(10);
   switch(page){case 0:Dashboard();break;case 1:Library();break;case 2:Creator();break;case 3:Icons();break;case 4:Wallpapers();break;case 5:Marks();break;case 6:Settings();break;case 7:About();break;}
   GUILayout.Space(20);GUILayout.EndVertical();
   EditorGUILayout.EndScrollView();GUILayout.EndVertical();GUILayout.EndHorizontal();
  }
  void Dashboard(){
   var prefs=Store.Data;GUILayout.Label("Style your actual Unity workspace.",headline);
   GUILayout.Label("Theme: "+prefs.theme.name+" • "+(prefs.enabled?"Styling active":"Styling disabled"),muted);
   Preview(prefs.theme);
   EditorGUILayout.HelpBox("Hierarchy and Project badges use Unity's supported editor callbacks. Experimental IMGUI and UI Toolkit adapters recolor supported editor controls and toolbar elements. Native OS menus and some internal Unity surfaces cannot be reliably recolored.",MessageType.Info);
   if(GUILayout.Button("Browse all 28 themes",GUILayout.Height(30))){page=1;scroll=Vector2.zero;}
   if(GUILayout.Button(prefs.enabled?"Disable editor styling":"Enable editor styling",GUILayout.Height(30))){prefs.enabled=!prefs.enabled;Store.Save();}
  }
  void Preview(Theme theme){
   Rect r=GUILayoutUtility.GetRect(360,155,GUILayout.ExpandWidth(true));EditorGUI.DrawRect(r,theme.Panel);var inner=new Rect(r.x+5,r.y+5,r.width-10,r.height-10);EditorGUI.DrawRect(inner,theme.Background);
   DrawWallpaper(inner);
   var header=new Rect(inner.x+10,inner.y+10,inner.width-20,32);EditorGUI.DrawRect(header,theme.Panel);
   GUI.DrawTexture(new Rect(header.x+6,header.y+4,24,24),IconArt.Get("Skull",theme.Accent));
   GUI.Label(new Rect(header.x+36,header.y+4,header.width-40,24),"Hierarchy     Inspector     Project",new GUIStyle(EditorStyles.boldLabel){normal={textColor=theme.Text}});
   string[] names={"Black Rose","Coffin","Bat","Broken Heart"};
   for(int i=0;i<4;i++){
    var row=new Rect(inner.x+10,header.yMax+7+i*20,inner.width-20,18);if(i==1)EditorGUI.DrawRect(row,new Color(theme.Accent.r,theme.Accent.g,theme.Accent.b,.24f));
    GUI.DrawTexture(new Rect(row.x+3,row.y,17,17),IconArt.Get(names[i],theme.Accent));
    GUI.Label(new Rect(row.x+25,row.y,row.width-28,18),names[i],new GUIStyle(EditorStyles.label){normal={textColor=theme.Text}});
   }
  }
  void Library(){
   search=EditorGUILayout.TextField("Search",search);
   int cols=Mathf.Max(1,Mathf.FloorToInt((position.width-195)/148));int col=0;bool row=false;
   foreach(var item in MergeThemes()){
    if(!string.IsNullOrEmpty(search)&&item.name.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0)continue;
    if(col==0){GUILayout.BeginHorizontal();row=true;}
    GUILayout.BeginVertical(GUILayout.Width(138));
    var r=GUILayoutUtility.GetRect(135,75,GUILayout.Width(135));EditorGUI.DrawRect(r,item.Background);EditorGUI.DrawRect(new Rect(r.x+5,r.y+5,r.width-10,r.height-10),item.Panel);
    GUI.DrawTexture(new Rect(r.x+53,r.y+8,30,30),IconArt.Get("Black Rose",item.Accent));
    for(int j=0;j<3;j++)EditorGUI.DrawRect(new Rect(r.x+15+j*36,r.y+50,32,12),j==0?item.Background:j==1?item.Accent:item.Text);
    GUILayout.Label(item.name,swatch,GUILayout.Height(32));if(GUILayout.Button("Apply",GUILayout.Height(24))){Store.Data.theme=item.Clone();Store.Data.enabled=true;Store.Save();draft=item.Clone();}
    GUILayout.EndVertical();col++;if(col==cols){GUILayout.EndHorizontal();row=false;col=0;}
   }
   if(row)GUILayout.EndHorizontal();
  }
  System.Collections.Generic.IEnumerable<Theme> MergeThemes(){foreach(var t in Themes.All)yield return t;foreach(var t in Store.Data.customs)if(t!=null)yield return t;}
  string EditColor(string caption,string raw,Color fallback){
   GUILayout.BeginHorizontal();GUILayout.Label(caption,GUILayout.Width(92));string next=EditorGUILayout.TextField(raw??"",GUILayout.MinWidth(75));var color=Theme.Read(next,fallback);var changed=EditorGUILayout.ColorField(GUIContent.none,color,true,false,false,GUILayout.Width(65));GUILayout.EndHorizontal();
   return changed!=color?Theme.Hex(changed):next;
  }
  void Creator(){
   if(draft==null)draft=Store.Data.theme.Clone();
   draft.name=EditorGUILayout.TextField("Theme name",draft.name);
   draft.background=EditColor("Background",draft.background,draft.Background);draft.panel=EditColor("Panels",draft.panel,draft.Panel);
   draft.accent=EditColor("Accent",draft.accent,draft.Accent);draft.text=EditColor("Text",draft.text,draft.Text);
   Preview(draft);
   if(GUILayout.Button("Apply preview to editor",GUILayout.Height(30))){Store.Data.theme=draft.Clone();Store.Data.enabled=true;Store.Save();}
   customName=EditorGUILayout.TextField("Save preset as",customName);
   if(GUILayout.Button("Save custom preset")&&!string.IsNullOrWhiteSpace(customName)){
    var saved=draft.Clone();saved.name=customName.Trim();Store.Data.customs.RemoveAll(x=>x!=null&&x.name==saved.name);Store.Data.customs.Add(saved);Store.Save();
   }
   GUILayout.BeginHorizontal();
   if(GUILayout.Button("Import theme JSON")){
    var path=EditorUtility.OpenFilePanel("Import Nevermore theme","","json");
    if(!string.IsNullOrEmpty(path))try{
     if(new FileInfo(path).Length>1024*1024)throw new Exception("Theme file too large.");
     var candidate=JsonUtility.FromJson<Theme>(File.ReadAllText(path));if(candidate==null||string.IsNullOrWhiteSpace(candidate.name))throw new Exception("Invalid theme.");
     draft=candidate;customName=candidate.name;
    }catch(Exception e){EditorUtility.DisplayDialog("Import failed",e.Message,"OK");}
   }
   if(GUILayout.Button("Export theme JSON")){
    var path=EditorUtility.SaveFilePanel("Export Nevermore theme","",draft.name,"json");
    if(!string.IsNullOrEmpty(path))try{File.WriteAllText(path,JsonUtility.ToJson(draft,true));}catch(Exception e){EditorUtility.DisplayDialog("Export failed",e.Message,"OK");}
   }
   GUILayout.EndHorizontal();
   if(GUILayout.Button("Delete saved preset named above")&&EditorUtility.DisplayDialog("Remove preset?","Remove matching custom preset from your library?","Remove","Cancel")){Store.Data.customs.RemoveAll(x=>x!=null&&x.name==customName);Store.Save();}
  }
  void Icons(){
   GUILayout.Label("45 original motifs • eight color variants • 360 motif/color combinations",muted);
   tone=Mathf.Clamp(EditorGUILayout.IntSlider("Color variant",tone,0,IconArt.Tones.Length-1),0,IconArt.Tones.Length-1);
   int count=Mathf.Max(2,Mathf.FloorToInt((position.width-195)/94));int col=0;bool row=false;
   foreach(var name in IconArt.Names){
    if(col==0){GUILayout.BeginHorizontal();row=true;}
    GUILayout.BeginVertical(GUILayout.Width(88));var r=GUILayoutUtility.GetRect(52,45,GUILayout.Width(88));
    EditorGUI.DrawRect(r,Store.Data.theme.Panel);GUI.DrawTexture(new Rect(r.x+22,r.y+2,43,43),IconArt.Get(name,IconArt.Tones[tone]));
    GUILayout.Label(name,swatch,GUILayout.Height(27));
    if(GUILayout.Button("Use")){iconIndex=Array.IndexOf(IconArt.Names,name);markColor=IconArt.Tones[tone];page=5;currentKey=Store.ObjectKey(Selection.activeObject);var selectedMark=Store.Find(currentKey);markNote=selectedMark?.note??"";markFavorite=selectedMark?.favorite??false;scroll=Vector2.zero;}
    GUILayout.EndVertical();if(++col==count){GUILayout.EndHorizontal();col=0;row=false;}
   }
   if(row)GUILayout.EndHorizontal();
  }
  void EnsureWallpaper(){
   var prefs=Store.Data;
   if(prefs.lowMemory||string.IsNullOrEmpty(prefs.wallpaper)){DisposeWallpaper();return;}
   if(wallpaper&&loadedWallpaper==prefs.wallpaper)return;DisposeWallpaper();
   try{
    if(!File.Exists(prefs.wallpaper))return;
    if(new FileInfo(prefs.wallpaper).Length>24*1024*1024)return;
    wallpaper=new Texture2D(2,2){hideFlags=HideFlags.HideAndDontSave};
    if(!wallpaper.LoadImage(File.ReadAllBytes(prefs.wallpaper),true)){DisposeWallpaper();return;}
    if(wallpaper.width>4096||wallpaper.height>4096){DisposeWallpaper();return;}loadedWallpaper=prefs.wallpaper;
   }catch{DisposeWallpaper();}
  }
  void DrawWallpaper(Rect target){
   EnsureWallpaper();if(!wallpaper)return;
   var prefs=Store.Data;var old=GUI.color;
   GUI.BeginGroup(target);
   var dest=new Rect(0,0,target.width,target.height);
   float zoom=prefs.wallpaperZoom;dest.width*=zoom;dest.height*=zoom;dest.x=(target.width-dest.width)*prefs.wallX;dest.y=(target.height-dest.height)*prefs.wallY;
   GUI.color=new Color(1,1,1,prefs.wallpaperOpacity);GUI.DrawTexture(dest,wallpaper,prefs.wallFit=="Fit"?ScaleMode.ScaleToFit:prefs.wallFit=="Stretch"?ScaleMode.StretchToFill:ScaleMode.ScaleAndCrop,true);
   GUI.color=old;GUI.EndGroup();
  }
  void Wallpapers(){
   var prefs=Store.Data;GUILayout.Label("Custom artwork in Nevermore previews (not Unity's global native window backgrounds).",muted);
   if(GUILayout.Button("Import a PNG or JPG wallpaper",GUILayout.Height(28))){
    var src=EditorUtility.OpenFilePanel("Choose wallpaper","","png,jpg,jpeg");
    if(!string.IsNullOrEmpty(src))try{
     if(new FileInfo(src).Length>24*1024*1024)throw new Exception("Maximum file size is 24 MB.");
     var probe=new Texture2D(2,2);try{if(!probe.LoadImage(File.ReadAllBytes(src),true)||probe.width>4096||probe.height>4096)throw new Exception("Use a valid PNG or JPG up to 4096×4096.");}finally{DestroyImmediate(probe);}
     Directory.CreateDirectory(Store.Root);var dest=Path.Combine(Store.Root,"wallpaper"+Path.GetExtension(src));if(Path.GetFullPath(src)!=Path.GetFullPath(dest))File.Copy(src,dest,true);
     prefs.wallpaper=dest;DisposeWallpaper();Store.Save();
    }catch(Exception e){EditorUtility.DisplayDialog("Wallpaper import failed",e.Message,"OK");}
   }
   EditorGUI.BeginChangeCheck();prefs.wallpaperOpacity=EditorGUILayout.Slider("Opacity",prefs.wallpaperOpacity,0,1);prefs.wallpaperZoom=EditorGUILayout.Slider("Zoom",prefs.wallpaperZoom,1,2);
   prefs.wallX=EditorGUILayout.Slider("Position X",prefs.wallX,0,1);prefs.wallY=EditorGUILayout.Slider("Position Y",prefs.wallY,0,1);
   string[] modes={"Crop","Fit","Stretch"};prefs.wallFit=modes[EditorGUILayout.Popup("Fit",Mathf.Max(0,Array.IndexOf(modes,prefs.wallFit)),modes)];
   if(EditorGUI.EndChangeCheck())Store.Save();Preview(prefs.theme);
   if(GUILayout.Button("Remove wallpaper")){prefs.wallpaper="";DisposeWallpaper();Store.Save();}
  }
  void Marks(){
   var prefs=Store.Data;
   GUILayout.Label("Select a saved scene GameObject or project asset to give it a custom icon, color, note, or favorite star.",muted);
   var obj=Selection.activeObject;var key=Store.ObjectKey(obj);
   GUILayout.Label(obj?obj.name:"Nothing selected",headline);
   if(key!=currentKey){
    currentKey=key;var saved=Store.Find(key);iconIndex=saved==null?0:Mathf.Max(0,Array.IndexOf(IconArt.Names,saved.icon));markNote=saved?.note??"";markFavorite=saved?.favorite??false;markColor=Theme.Read(saved?.color,prefs.theme.Accent);
   }
   if(string.IsNullOrEmpty(key)){EditorGUILayout.HelpBox("Select a project asset or save your scene before assigning a persistent mark.",MessageType.Info);return;}
   iconIndex=EditorGUILayout.Popup("Icon",Mathf.Clamp(iconIndex,0,IconArt.Names.Length-1),IconArt.Names);
   var r=GUILayoutUtility.GetRect(64,64,GUILayout.Width(64));EditorGUI.DrawRect(r,prefs.theme.Panel);GUI.DrawTexture(r,IconArt.Get(IconArt.Names[iconIndex],markColor));
   markColor=EditorGUILayout.ColorField("Badge color",markColor);markFavorite=EditorGUILayout.Toggle("Favorite",markFavorite);
   GUILayout.Label("Note",headline);markNote=EditorGUILayout.TextArea(markNote??"",GUILayout.MinHeight(55));
   if(GUILayout.Button("Apply icon to selection",GUILayout.Height(30)))Store.SetMark(new Mark{id=key,icon=IconArt.Names[iconIndex],color=Theme.Hex(markColor),note=markNote,favorite=markFavorite});
   if(GUILayout.Button("Remove mark")){prefs.marks.RemoveAll(m=>m.id==key);currentKey="";Store.Save();}
   GUILayout.Space(15);GUILayout.Label("Saved marks: "+prefs.marks.Count,headline);foreach(var m in prefs.marks){if(m.favorite)GUILayout.Label("★ "+m.icon+" · "+m.note,muted);}
  }
  void Settings(){
   var p=Store.Data;
   EditorGUI.BeginChangeCheck();
   p.enabled=EditorGUILayout.ToggleLeft("Enable Nevermore editor styling",p.enabled);
   p.hierarchy=EditorGUILayout.ToggleLeft("Hierarchy icons and colors",p.hierarchy);
   p.project=EditorGUILayout.ToggleLeft("Project browser asset icons",p.project);
   p.missingScripts=EditorGUILayout.ToggleLeft("Missing-script badges",p.missingScripts);
   p.lowMemory=EditorGUILayout.ToggleLeft("Low-memory mode (no wallpaper or missing-script scan)",p.lowMemory);
   if(EditorGUI.EndChangeCheck())Store.Save();
   GUILayout.Space(12);
   EditorGUILayout.HelpBox("Experimental: recolors publicly accessible built-in IMGUI skin styles such as buttons and toolbar styles. Unity versions differ; some menus, docks, tabs and UI Toolkit surfaces cannot be modified by this feature. Defaults off.",MessageType.Warning);
   bool requested=EditorGUILayout.ToggleLeft("Enable experimental native IMGUI styling",p.nativeSkin);
   if(requested!=p.nativeSkin){
    if(!requested||EditorUtility.DisplayDialog("Experimental skin","Apply reversible IMGUI color overrides? Use Tools > Nevermore > Emergency Disable Styling to recover.","Enable","Cancel")){p.nativeSkin=requested;Store.Save();}
   }
   GUILayout.Space(12);
   EditorGUILayout.HelpBox("Experimental UI Toolkit: applies reversible inline colors to supported Unity editor window roots and toolbars (Inspector, Project, Hierarchy, Console, Scene, and selected animation windows). Native dropdown menus and some built-in elements may retain their default style.",MessageType.Warning);
   bool uiRequested=EditorGUILayout.ToggleLeft("Enable experimental UI Toolkit panel styling",p.uiToolkitSkin);
   if(uiRequested!=p.uiToolkitSkin){
    if(!uiRequested||EditorUtility.DisplayDialog("Experimental UI Toolkit skin","Apply reversible editor window and toolbar colors? Use Emergency Disable Styling to recover.","Enable","Cancel")){p.uiToolkitSkin=uiRequested;Store.Save();}
   }
   GUILayout.Space(15);
   if(GUILayout.Button("Emergency: restore Unity appearance")){p.enabled=false;p.nativeSkin=false;p.uiToolkitSkin=false;Store.Save();}
   if(GUILayout.Button("Restore last preferences backup")&&EditorUtility.DisplayDialog("Restore backup?","Replace the current preferences with the prior saved copy?","Restore","Cancel")){if(!Store.Recover())EditorUtility.DisplayDialog("No backup","No readable backup was found.","OK");draft=Store.Data.theme.Clone();}
   if(GUILayout.Button("Reset all Nevermore preferences")&&EditorUtility.DisplayDialog("Reset everything?","Remove theme and mark settings. This does not modify assets or scenes.","Reset","Cancel")){Store.Restore();draft=Store.Data.theme.Clone();}
  }
  void About(){
   GUILayout.Label("Nevermore",title);GUILayout.Label("By Ksyusha (Ксюша)",headline);
   GUILayout.Label("An original editor-only customization toolkit. Designed for Unity 2022.3 and VRChat creator projects. No SDK patches, scene modifications, or runtime components.",muted);
   if(GUILayout.Button("GitHub repository"))Application.OpenURL("https://github.com/y2kbeatzz-dot/Nevermore");
   if(GUILayout.Button("Report an issue"))Application.OpenURL("https://github.com/y2kbeatzz-dot/Nevermore/issues");
   GUILayout.Label("Beta: Unity Editor compilation and end-to-end ALCOM installation need testing on a real Unity installation.",muted);
  }
 }
}

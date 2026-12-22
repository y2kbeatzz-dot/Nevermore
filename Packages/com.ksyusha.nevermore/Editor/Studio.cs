using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 internal sealed class Studio:EditorWindow {
  static readonly string[] Pages={"Dashboard","Theme Library","Make Your Own Theme","Panel Customization","RGB Color Studio","Wallpaper Library","Icon Library","Icon Assignments","Particles & Effects","Performance","Compatibility","Diagnostics","Updates","About"};
  int page,panelIndex,categoryIndex,iconPage,tabPanelIndex;Vector2 scroll;string pendingIcon="",renameTo="",search="",iconSearch="",presetName="My Nevermore Theme",description="",creator="Ksyusha (Ксюша)",chosenIcon="Skull",note="",targetKey="";bool favoritesOnly,markFavorite,markGlow,ruleGlow;float markSize=16,markOpacity=1,ruleSize=16,ruleOpacity=1;Color markColor=Color.white,ruleColor=Color.white;UnityEngine.Object target;
  GUIStyle title,heading,muted,nav;WorkspacePreset last;readonly List<WorkspacePreset> undo=new List<WorkspacePreset>(),redo=new List<WorkspacePreset>();
  internal static void Open(){var w=GetWindow<Studio>("Nevermore");w.minSize=new Vector2(670,440);w.Show();}
  internal static void OpenPage(string pageName){Open();var w=GetWindow<Studio>();int index=Array.IndexOf(Pages,pageName);if(index>=0)w.Go(index);w.Focus();w.Repaint();}
  internal static void OpenTarget(UnityEngine.Object obj){Open();var w=GetWindow<Studio>();w.target=obj;w.page=7;w.targetKey="";w.scroll=Vector2.zero;w.Repaint();}
  void OnEnable(){last=Workspace.Capture("Undo","","");Store.Changed+=Repaint;Store.Changed+=ClearPreview;}
  void ClearPreview(){preview?.Dispose();preview=null;Repaint();}
  void OnDisable(){Store.Changed-=ClearPreview;ClearPreview();Store.Changed-=Repaint;}
  void OnSelectionChange(){if(page==7){target=Selection.activeObject;targetKey="";}Repaint();}
  void Styles(){
   var p=Store.Data.globalStyle;Color t=Theme.Read(p.text,Color.white);
   title=new GUIStyle(EditorStyles.boldLabel){fontSize=25,normal={textColor=t},fixedHeight=34};heading=new GUIStyle(EditorStyles.boldLabel){fontSize=13,normal={textColor=t},wordWrap=true};
   muted=new GUIStyle(EditorStyles.wordWrappedLabel){fontSize=11,normal={textColor=Color.Lerp(t,Theme.Read(p.background,Color.black),.25f)}};
   nav=new GUIStyle(EditorStyles.miniButton){alignment=TextAnchor.MiddleLeft,fontSize=11,fixedHeight=26,padding=new RectOffset(8,5,2,2)};
  }
  void Go(int index){page=index;scroll=Vector2.zero;}
  void OnGUI(){
   var data=Store.Data;var profile=data.globalStyle;Styles();Color bg=Theme.Read(profile.background,Color.black),accent=Theme.Read(profile.accent,Color.magenta),panel=Theme.Read(profile.header,bg);
   EditorGUI.DrawRect(new Rect(0,0,position.width,position.height),bg);
   GUILayout.BeginHorizontal();GUILayout.BeginVertical(GUILayout.Width(collapsed?45:173));GUILayout.Space(12);
   GUILayout.BeginHorizontal();GUILayout.Space(8);GUILayout.Label(IconArt.Get("Skull",accent),GUILayout.Width(28),GUILayout.Height(28));if(!collapsed)GUILayout.Label("NEVERMORE",heading,GUILayout.Height(28));GUILayout.EndHorizontal();
   GUILayout.Space(12);
   if(GUILayout.Button(collapsed?">":"Collapse"))collapsed=!collapsed;
   if(!collapsed)filter=EditorGUILayout.TextField(filter,EditorStyles.toolbarSearchField);
   sidebar=EditorGUILayout.BeginScrollView(sidebar);
   for(int i=0;i<Pages.Length;i++){
    if(!collapsed&&Pages[i].IndexOf(filter,StringComparison.OrdinalIgnoreCase)<0)continue;GUILayout.BeginHorizontal();GUILayout.Space(7);var old=GUI.backgroundColor;GUI.backgroundColor=page==i?accent:panel;if(GUILayout.Button(new GUIContent(collapsed?(i+1).ToString():Pages[i],Pages[i]),nav))Go(i);GUI.backgroundColor=old;GUILayout.Space(7);GUILayout.EndHorizontal();}
   EditorGUILayout.EndScrollView();GUILayout.FlexibleSpace();GUILayout.BeginHorizontal();GUILayout.Space(9);if(!collapsed)GUILayout.Label("Ksyusha (Ксюша)\n"+MenuCommands.Version,muted);GUILayout.EndHorizontal();GUILayout.Space(9);GUILayout.EndVertical();
   Rect divider=GUILayoutUtility.GetRect(1,position.height,GUILayout.Width(1));EditorGUI.DrawRect(divider,panel);
   GUILayout.BeginVertical();scroll=EditorGUILayout.BeginScrollView(scroll);GUILayout.BeginVertical();GUILayout.Space(12);GUILayout.Label(Pages[page],title);
   switch(page){case 0:Dashboard();break;case 1:ThemeLibrary();break;case 2:Creator();break;case 3:PanelCustomization();break;case 4:ColorStudio();break;case 5:Wallpapers();break;case 6:Icons();break;case 7:Assignments();break;case 8:Effects();break;case 9:Performance();break;case 10:Compatibility();break;case 11:Diagnostics();break;case 12:Updates();break;case 13:About();break;}
   GUILayout.Space(18);GUILayout.EndVertical();EditorGUILayout.EndScrollView();GUILayout.EndVertical();GUILayout.EndHorizontal();
  }
  void Remember(){
   if(last!=null){undo.Add(last);if(undo.Count>25)undo.RemoveAt(0);}
   redo.Clear();last=Workspace.Capture("Undo","","");Store.Live();
  }
  void Undo(){
   if(undo.Count==0)return;redo.Add(Workspace.Capture("Redo","",""));var state=undo[undo.Count-1];undo.RemoveAt(undo.Count-1);Workspace.Apply(state);last=Workspace.Capture("Undo","","");
  }
  void Redo(){
   if(redo.Count==0)return;undo.Add(Workspace.Capture("Undo","",""));var state=redo[redo.Count-1];redo.RemoveAt(redo.Count-1);Workspace.Apply(state);last=Workspace.Capture("Undo","","");
  }
  void History(){GUILayout.BeginHorizontal();using(new EditorGUI.DisabledScope(undo.Count==0)){if(GUILayout.Button("Undo"))Undo();}using(new EditorGUI.DisabledScope(redo.Count==0)){if(GUILayout.Button("Redo"))Redo();}GUILayout.EndHorizontal();}
  Backdrop preview;
  PanelStyle clipboard;
  bool before,collapsed;
  string filter="";
  Vector2 sidebar;
  void DropImage(Rect r,string targetName){
   Event e=Event.current;
   if(!r.Contains(e.mousePosition)||(e.type!=EventType.DragUpdated&&e.type!=EventType.DragPerform))return;
   var path=DragAndDrop.paths.FirstOrDefault(x=>File.Exists(x)&&new[]{".png",".jpg",".jpeg",".gif"}.Contains(Path.GetExtension(x).ToLowerInvariant()));
   if(path==null)return;
   DragAndDrop.visualMode=DragAndDropVisualMode.Copy;
   if(e.type==EventType.DragPerform){DragAndDrop.AcceptDrag();AssignPanelImage(targetName,path);}
   e.Use();
  }
  void Compose(PanelStyle p){
   using(new EditorGUILayout.HorizontalScope()){
    bool hide=GUILayout.Toggle(before,"Hide images in preview","Button");if(hide!=before){before=hide;ClearPreview();}
    if(GUILayout.Button("Copy style"))clipboard=p.Clone();
    using(new EditorGUI.DisabledScope(clipboard==null||panelIndex==0)){
     if(GUILayout.Button("Paste style")){
      var copy=clipboard.Clone();copy.panel=p.panel;copy.inherit=false;
      Store.Data.panels.RemoveAll(x=>x!=null&&x.panel==p.panel);
      Store.Data.panels.Add(copy);Remember();GUIUtility.ExitGUI();
     }
    }
   }
   var rect=GUILayoutUtility.GetRect(100,175,GUILayout.ExpandWidth(true),GUILayout.Height(175));
   var e=Event.current;
   if(e.type==EventType.Repaint){
    if(preview==null)preview=new Backdrop("Preview");
    var sample=p.Clone();
    if(before)sample.wallpaperEnabled=false;
    sample.dimInactive=0;
    preview.Update(sample,this,EditorApplication.timeSinceStartup,false,rect,rect,0);
    GUI.DrawTexture(rect,preview.Texture,ScaleMode.StretchToFill);
   }
   if(rect.Contains(e.mousePosition)&&!before){
    if(e.type==EventType.MouseDrag&&e.button==0){
     p.wallX=Mathf.Clamp01(p.wallX-e.delta.x/rect.width);
     p.wallY=Mathf.Clamp01(p.wallY-e.delta.y/rect.height);Remember();e.Use();
    }else if(e.type==EventType.ScrollWheel){
     p.wallZoom=Mathf.Clamp(p.wallZoom-e.delta.y*.05f,.1f,3);Remember();e.Use();
    }
   }
   GUILayout.Label("Drag to adjust crop • Scroll to zoom • The upper layer stays centered",muted);
   using(new EditorGUILayout.HorizontalScope()){
    if(GUILayout.Button("Add or replace upper layer")){
     var path=EditorUtility.OpenFilePanel("Choose upper layer","","");
     if(path!="")Try(()=>{p.overlay=MediaAssets.ImportWallpaper(path);p.wallpaperEnabled=true;Remember();});
    }
    if(GUILayout.Button("Remove upper layer")){p.overlay="";Remember();}
    if(GUILayout.Button("Reset crop")){p.wallX=p.wallY=.5f;p.wallZoom=1;p.rotation=0;p.wallFlipX=p.wallFlipY=false;Remember();}
   }
   EditorGUI.BeginChangeCheck();
   if(!string.IsNullOrEmpty(p.overlay))p.overlayOpacity=EditorGUILayout.Slider("Upper layer opacity",p.overlayOpacity,0,1);
   p.dimInactive=EditorGUILayout.Slider("Dim inactive",p.dimInactive,0,.8f);
   p.glass=EditorGUILayout.Slider("Chrome transparency",p.glass,0,.8f);
   p.rounding=EditorGUILayout.Slider("Control corner radius",p.rounding,0,16);
   var currentFont=string.IsNullOrEmpty(p.fontGuid)?null:AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(p.fontGuid));
   var nextFont=(Font)EditorGUILayout.ObjectField("Panel font asset",currentFont,typeof(Font),false);
   if(nextFont!=currentFont)p.fontGuid=nextFont?AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(nextFont)):"";
   p.textSize=EditorGUILayout.IntSlider("Font size (0 = inherit)",p.textSize,0,24);
   p.boldLabels=EditorGUILayout.ToggleLeft("Bold inherited text",p.boldLabels);
   p.edgeGlow=EditorGUILayout.Slider("Accent edge glow",p.edgeGlow,0,1);
   p.parallax=EditorGUILayout.ToggleLeft("Pointer parallax on supported panels",p.parallax);
   if(EditorGUI.EndChangeCheck())Remember();
   if(GUILayout.Button("Extract palette from base image")){
    var tex=MediaAssets.Frame(p,0,false);
    if(tex){
     var pixels=tex.GetPixels32();Color avg=Color.clear,best=Color.gray;float score=-1;int count=0;
     for(int i=0;i<pixels.Length;i+=17){
      Color c=pixels[i];if(c.a<.3f)continue;
      avg+=c;count++;Color.RGBToHSV(c,out float h,out float s,out float v);
      if(s*v>score){score=s*v;best=c;}
     }
     if(count>0){avg/=count;p.background=Theme.Hex(avg*.45f);p.accent=Theme.Hex(Color.Lerp(best,Color.white,.25f));p.text="#FFFFFF";Remember();}
    }
   }
  }
  void Extras(){
   var drop=GUILayoutUtility.GetRect(100,34,GUILayout.ExpandWidth(true));
   GUI.Box(drop,"Drop a .nevermore theme to import and apply");
   var evt=Event.current;
   if(drop.Contains(evt.mousePosition)&&(evt.type==EventType.DragUpdated||evt.type==EventType.DragPerform)){
    var file=DragAndDrop.paths.FirstOrDefault(f=>f.EndsWith(".nevermore",StringComparison.OrdinalIgnoreCase));
    if(file!=null){
     DragAndDrop.visualMode=DragAndDropVisualMode.Copy;
     if(evt.type==EventType.DragPerform){DragAndDrop.AcceptDrag();Try(()=>{var bundle=ThemeBundle.Import(file);ThemeBundle.SaveImported(bundle);Workspace.Apply(bundle);});}
     evt.Use();
    }
   }
   if(GUILayout.Button("Install missing folder name rules")){
    string[] names={"Materials","Textures","Animations","Shaders","Avatars","Clothing","Hair","Audio","Scripts","Prefabs","VRChat","PhysBones","Expressions","Accessories","Scenes","NSFW","Editor"};
    string[] icons={"Crystal","Texture","Animation","Star","Avatar","Gothic Bow","Feather","Headphones","Script","Prefab","World","PhysBone","Emo Face","Crown","Scene","Lock","Component"};
    for(int i=0;i<names.Length;i++)if(!Store.Data.iconRules.Any(x=>x!=null&&string.Equals(x.folderName,names[i],StringComparison.OrdinalIgnoreCase)))
     Store.Data.iconRules.Add(new IconRule{folderName=names[i],icon=icons[i],category="Folder"});
    Remember();
   }
   if(GUILayout.Button("Random palette")){
    float h=UnityEngine.Random.value;
    ApplyTheme(new Theme{name="Moonrise",background=Theme.Hex(Color.HSVToRGB(h,.48f,.09f)),panel=Theme.Hex(Color.HSVToRGB(h,.4f,.2f)),accent=Theme.Hex(Color.HSVToRGB(h,.45f,1)),text="#FFFFFF"});
   }
   using(new EditorGUILayout.HorizontalScope()){
    if(GUILayout.Button("VRChat SDK wallpaper")){panelIndex=Array.IndexOf(Workspace.Panels,"VRChat SDK");Go(5);}
    if(GUILayout.Button("Raven SDK"))RavenWindow.Open();
    if(GUILayout.Button("Creator tools"))MidnightTools.Open();
    if(GUILayout.Button("Theme gallery"))Application.OpenURL("https://y2kbeatzz-dot.github.io/Nevermore/#gallery");
   }
  }
  void Dashboard(){
   Extras();
   var d=Store.Data;GUILayout.Label("Your actual Unity workspace",heading);GUILayout.Label("Current palette: "+d.theme.name,muted);GUILayout.Label(UiToolkitStyling.Status,muted);
   EditorGUI.BeginChangeCheck();d.enabled=EditorGUILayout.ToggleLeft("Enable Nevermore",d.enabled);d.workspaceStyling=EditorGUILayout.ToggleLeft("Apply palettes and wallpapers to supported editor panels",d.workspaceStyling);if(EditorGUI.EndChangeCheck())Store.Save();
   if(GUILayout.Button("Customize a real panel",GUILayout.Height(30)))Go(3);
   if(GUILayout.Button("Choose a gothic theme",GUILayout.Height(30)))Go(1);
   if(GUILayout.Button("Change selected asset or object icon",GUILayout.Height(30))){target=Selection.activeObject;targetKey="";Go(7);}
   EditorGUILayout.HelpBox("Experimental: panel attachment is shown in Diagnostics. Dedicated native IMGUI and UI Toolkit adapters render actual editor controls where supported; opaque internal rendering may limit some surfaces. Scene/Game camera pixels and native macOS menus are not modified.",MessageType.Info);
   if(GUILayout.Button("Emergency restore Unity defaults",GUILayout.Height(28)))Disable();
  }
  void ApplyTheme(Theme t){if(last!=null){undo.Add(last);if(undo.Count>25)undo.RemoveAt(0);}redo.Clear();Workspace.ApplyTheme(t);last=Workspace.Capture("Undo","","");}
  void ThemeLibrary(){
   GUILayout.Label("Nevermore theme files",heading);
   GUILayout.BeginHorizontal();if(GUILayout.Button("Import .nevermore")){ThemeBundle.Choose();last=Workspace.Capture("Undo","","");}if(GUILayout.Button("Import collection folder")){ThemeBundle.ChooseFolder();last=Workspace.Capture("Undo","","");}GUILayout.EndHorizontal();
   if(Store.Data.presets.Count>0&&GUILayout.Button("Export saved themes as .nevermore"))ThemeBundle.ExportSavedFolder();
   if(GUILayout.Button("Import .cmtheme (ChickenMaaster themes)")){CmThemeImport.Choose();last=Workspace.Capture("Undo","","");}
   if(GUILayout.Button("Import entire .cmtheme folder")){CmThemeImport.ChooseFolder();last=Workspace.Capture("Undo","","");}
   search=EditorGUILayout.TextField("Search",search);
   var list=Themes.All.Concat(Store.Data.customs).Where(x=>x!=null&&(string.IsNullOrWhiteSpace(search)||x.name.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
   GUILayout.Label(list.Length+" palettes matching your search",muted);int columns=Mathf.Max(1,Mathf.FloorToInt((position.width-205)/142));int col=0;
   foreach(var t in list){if(col==0)GUILayout.BeginHorizontal();GUILayout.BeginVertical(GUILayout.Width(132));Rect r=GUILayoutUtility.GetRect(126,66,GUILayout.Width(126));EditorGUI.DrawRect(r,t.Background);EditorGUI.DrawRect(new Rect(r.x+4,r.y+4,r.width-8,r.height-8),t.Panel);GUI.DrawTexture(new Rect(r.x+47,r.y+5,31,31),IconArt.Get(t.icon,t.Accent));EditorGUI.DrawRect(new Rect(r.x+10,r.y+48,31,9),t.Background);EditorGUI.DrawRect(new Rect(r.x+47,r.y+48,31,9),t.Accent);EditorGUI.DrawRect(new Rect(r.x+84,r.y+48,31,9),t.Text);GUILayout.Label(t.name,muted,GUILayout.Height(30));if(GUILayout.Button("Apply palette"))ApplyTheme(t);GUILayout.EndVertical();if(++col==columns){GUILayout.EndHorizontal();col=0;}}
   if(col!=0)GUILayout.EndHorizontal();
   if(Store.Data.presets.Count>0){GUILayout.Space(12);GUILayout.Label("Saved workspace themes",heading);foreach(var preset in Store.Data.presets.ToArray()){if(preset==null)continue;GUILayout.BeginHorizontal();GUILayout.BeginVertical();GUILayout.Label(preset.name,heading);if(!string.IsNullOrEmpty(preset.theme?.sourceCreator))GUILayout.Label("Original creator: "+preset.theme.sourceCreator,muted);else if(!string.IsNullOrEmpty(preset.creator))GUILayout.Label("Creator: "+preset.creator,muted);GUILayout.EndVertical();if(GUILayout.Button("Export",GUILayout.Width(60)))ThemeBundle.ChooseExport(preset);if(GUILayout.Button("Apply",GUILayout.Width(55))){Workspace.Apply(preset);last=Workspace.Capture("Undo","","");}if(GUILayout.Button("Duplicate",GUILayout.Width(75))){var copy=JsonUtility.FromJson<WorkspacePreset>(JsonUtility.ToJson(preset));copy.name+=" copy";Store.Data.presets.Add(copy);Store.Save();}if(GUILayout.Button("Delete",GUILayout.Width(55))&&EditorUtility.DisplayDialog("Delete preset?",preset.name,"Delete","Cancel")){Store.Data.presets.Remove(preset);Store.Save();}GUILayout.EndHorizontal();}}
  }
  void Creator(){
   GUILayout.Label("Edit your current live workspace, then save it as a complete theme.",muted);History();
   presetName=EditorGUILayout.TextField("Name",presetName);creator=EditorGUILayout.TextField("Creator",creator);GUILayout.Label("Description",heading);description=EditorGUILayout.TextArea(description,GUILayout.MinHeight(48));
   if(GUILayout.Button("Save / update workspace theme",GUILayout.Height(29))&&!string.IsNullOrWhiteSpace(presetName)){var p=Workspace.Capture(presetName.Trim(),description,creator);Store.Data.presets.RemoveAll(x=>x!=null&&x.name==p.name);Store.Data.presets.Add(p);Store.Save();}
   renameTo=EditorGUILayout.TextField("Rename saved theme to",renameTo);if(GUILayout.Button("Rename saved theme")){var preset=Store.Data.presets.Find(x=>x!=null&&x.name==presetName);if(preset==null||string.IsNullOrWhiteSpace(renameTo)||Store.Data.presets.Any(x=>x!=null&&x.name==renameTo))EditorUtility.DisplayDialog("Rename","Enter an existing name above and a new unique name below.","OK");else{preset.name=renameTo.Trim();presetName=preset.name;renameTo="";Store.Save();}}
   if(GUILayout.Button("Edit individual panels"))Go(3);if(GUILayout.Button("Edit icon assignments"))Go(7);if(GUILayout.Button("Edit wallpapers"))Go(5);
   GUILayout.Space(8);
   if(!string.IsNullOrEmpty(Store.Data.theme?.sourceCreator))GUILayout.Label("Original theme artist: "+Store.Data.theme.sourceCreator,muted);
   if(GUILayout.Button("Export .nevermore theme"))ThemeBundle.ChooseExport(Workspace.Capture(presetName,description,creator));
   if(GUILayout.Button("Import .nevermore")){ThemeBundle.Choose();last=Workspace.Capture("Undo","","");}
   if(GUILayout.Button("Import .cmtheme")){CmThemeImport.Choose();last=Workspace.Capture("Undo","","");}
   if(GUILayout.Button("Import legacy Nevermore .zip")){string file=EditorUtility.OpenFilePanel("Import Nevermore theme","","zip");if(!string.IsNullOrEmpty(file))Try(()=>{var preset=ThemeBundle.Import(file);Store.Data.presets.Add(preset);Workspace.Apply(preset);last=Workspace.Capture("Undo","","");});}
   GUILayout.BeginHorizontal();if(GUILayout.Button("Export settings JSON")){string file=EditorUtility.SaveFilePanel("Export settings","",presetName,"json");if(!string.IsNullOrEmpty(file))Try(()=>File.WriteAllText(file,JsonUtility.ToJson(Workspace.Capture(presetName,description,creator),true)));}
   if(GUILayout.Button("Import settings JSON")){string file=EditorUtility.OpenFilePanel("Import settings","","json");if(!string.IsNullOrEmpty(file))Try(()=>{if(new FileInfo(file).Length>1024*1024)throw new Exception("Theme too large.");var pre=JsonUtility.FromJson<WorkspacePreset>(File.ReadAllText(file));if(pre==null||pre.global==null)throw new Exception("Invalid workspace theme.");Workspace.Apply(pre);last=Workspace.Capture("Undo","","");});}GUILayout.EndHorizontal();
  }
  PanelStyle PickPanel(){
   panelIndex=EditorGUILayout.Popup("Target editor panel",Mathf.Clamp(panelIndex,0,Workspace.Panels.Length-1),Workspace.Panels);
   var profile=Workspace.Editable(Workspace.Panels[panelIndex]);
   if(panelIndex!=0){EditorGUI.BeginChangeCheck();bool inherit=EditorGUILayout.ToggleLeft("Inherit global theme",profile.inherit);if(EditorGUI.EndChangeCheck()){if(!inherit&&profile.inherit){var copy=Store.Data.globalStyle.Clone();copy.panel=Workspace.Panels[panelIndex];copy.inherit=false;Store.Data.panels.RemoveAll(x=>x.panel==copy.panel);Store.Data.panels.Add(copy);profile=copy;}else profile.inherit=inherit;Remember();}}
   return profile;
  }
  void PanelCustomization(){
   var panel=PickPanel();History();using(new EditorGUI.DisabledScope(panel.inherit)){
    EditorGUI.BeginChangeCheck();panel.enabled=EditorGUILayout.ToggleLeft("Style this panel",panel.enabled);panel.wallpaperEnabled=EditorGUILayout.ToggleLeft("Wallpaper in this panel",panel.wallpaperEnabled);panel.effectsEnabled=EditorGUILayout.ToggleLeft("Effects in this panel",panel.effectsEnabled);
    panel.background=ColorControl("Background",panel.background,false);panel.header=ColorControl("Headers",panel.header,false);panel.text=ColorControl("Text",panel.text,false);panel.accent=ColorControl("Accent",panel.accent,false);panel.icon=ColorControl("Icon color",panel.icon,false);
    panel.opacity=EditorGUILayout.Slider("Panel opacity",panel.opacity,0.1f,1);panel.gradient=ColorControl("Gradient tint",panel.gradient,false);panel.gradientOpacity=EditorGUILayout.Slider("Gradient strength",panel.gradientOpacity,0,1);
    IconAppearance(panel);
    if(EditorGUI.EndChangeCheck())Remember();
    if(GUILayout.Button("Open complete RGB controls"))Go(4);if(GUILayout.Button("Assign wallpaper"))Go(5);
    if(GUILayout.Button("Reset this panel to theme")){var copy=PanelStyle.FromTheme(Store.Data.theme);copy.panel=panel.panel;if(panelIndex==0)Store.Data.globalStyle=copy;else{Store.Data.panels.RemoveAll(x=>x.panel==copy.panel);Store.Data.panels.Add(copy);}Remember();}
   }
  }
  static string ChooseOption(string label,string current,string[] keys,string[] names){
   int index=Array.IndexOf(keys,current);if(index<0)index=0;
   return keys[EditorGUILayout.Popup(label,index,names)];
  }
  void IconAppearance(PanelStyle p){
   GUILayout.Space(10);GUILayout.Label("Icons and captions",heading);
   string kind=Workspace.Panels[panelIndex];
   string[] icons=MediaAssets.Names();
   string[] tabKeys=new[]{"Default","Unity"}.Concat(icons).ToArray();
   string[] tabLabels=new[]{"Themed panel icon","Original Unity icon"}.Concat(icons).ToArray();
   string old=p.tabIcon;string choice=ChooseOption("Panel tab icon",old,tabKeys,tabLabels);
   if(choice!=old){p.tabIcon=choice;if(panelIndex!=0)p.tabIconOverride=true;}
   if(kind=="All Panels"||kind=="Hierarchy"||kind=="Project"){
    p.iconPlacement=ChooseOption("Item icon placement",p.iconPlacement,new[]{"Replace","Badges","Off"},new[]{"Original icon slot","Side badges","Original Unity icons"});
    p.defaultIcon=ChooseOption("Default object / folder icon",p.defaultIcon,icons,icons);
   }
   if(kind=="All Panels"||kind=="Project"){
    p.projectLabelMode=ChooseOption("Project caption readability",p.projectLabelMode,new[]{"Auto","Theme Text","Unity"},new[]{"Automatic contrast + backing","Use theme text only","Unity original"});
    p.assetThumbnailMode=ChooseOption("Photo/material thumbnails",p.assetThumbnailMode,new[]{"Keep Previews","Replace Previews"},new[]{"Keep photo previews","Replace with icons"});
    p.folderDecoration=ChooseOption("Folder decoration",p.folderDecoration,new[]{"Decorated","Original"},new[]{"Folder with emblem","Original folder only"});
    if(p.folderDecoration!="Original")p.folderEmblemSize=EditorGUILayout.Slider("Folder emblem size",p.folderEmblemSize>0?p.folderEmblemSize:.48f,.32f,.62f);
    GUILayout.Label("Folders keep the Unity folder shape. Your chosen icon is drawn on the front.",muted);
   }
  }
  string ColorControl(string name,string raw,bool advanced){
   var color=Theme.Read(raw,Color.white);GUILayout.BeginHorizontal();GUILayout.Label(name,GUILayout.Width(105));
   string next=EditorGUILayout.TextField(raw??"#FFFFFF",GUILayout.MinWidth(85));var parsed=Theme.Read(next,color);
   var picker=EditorGUILayout.ColorField(GUIContent.none,parsed,true,true,false,GUILayout.Width(58));GUILayout.EndHorizontal();
   if(picker!=parsed)return "#"+ColorUtility.ToHtmlStringRGBA(picker);
   if(advanced){EditorGUI.indentLevel++;float r=EditorGUILayout.Slider("R",parsed.r,0,1),g=EditorGUILayout.Slider("G",parsed.g,0,1),b=EditorGUILayout.Slider("B",parsed.b,0,1);float a=EditorGUILayout.Slider("Opacity",parsed.a,0,1);Color rgb=new Color(r,g,b,a);Color.RGBToHSV(rgb,out float h,out float s,out float v);float hn=EditorGUILayout.Slider("Hue",h,0,1),sn=EditorGUILayout.Slider("Saturation",s,0,1),vn=EditorGUILayout.Slider("Value",v,0,1);EditorGUI.indentLevel--;if(hn!=h||sn!=s||vn!=v){rgb=Color.HSVToRGB(hn,sn,vn);rgb.a=a;}if(rgb!=parsed)return "#"+ColorUtility.ToHtmlStringRGBA(rgb);}
   return next;
  }
  bool expandedRGB=true;int rgbField;
  static readonly string[] ColorFields={"Background","Header","Text","Selected object","Hover","Button","Border","Scrollbar","Search field","Folder / asset icon","Active tab","Inactive tab","Accent","Separator","Gradient"};
  void ColorStudio(){
   var p=PickPanel();History();GUILayout.Label("Choose a surface, tune RGB / HSV or paste a HEX value. Changes apply live.",muted);
   using(new EditorGUI.DisabledScope(p.inherit)){
    rgbField=EditorGUILayout.Popup("Surface",rgbField,ColorFields);expandedRGB=EditorGUILayout.ToggleLeft("Show RGB / HSV sliders",expandedRGB);
    string[] values={p.background,p.header,p.text,p.selection,p.hover,p.button,p.border,p.scrollbar,p.search,p.icon,p.activeTab,p.inactiveTab,p.accent,p.separator,p.gradient};
    EditorGUI.BeginChangeCheck();values[rgbField]=ColorControl(ColorFields[rgbField],values[rgbField],expandedRGB);if(EditorGUI.EndChangeCheck()){p.background=values[0];p.header=values[1];p.text=values[2];p.selection=values[3];p.hover=values[4];p.button=values[5];p.border=values[6];p.scrollbar=values[7];p.search=values[8];p.icon=values[9];p.activeTab=values[10];p.inactiveTab=values[11];p.accent=values[12];p.separator=values[13];p.gradient=values[14];Remember();}
    GUILayout.Label("Live palette",heading);for(int i=0;i<values.Length;i++){GUILayout.BeginHorizontal();Rect r=GUILayoutUtility.GetRect(35,16,GUILayout.Width(35));EditorGUI.DrawRect(r,Theme.Read(values[i],Color.white));GUILayout.Label(ColorFields[i],muted);GUILayout.Label(values[i],muted);GUILayout.EndHorizontal();}
   }
  }
  void ApplyAutoCutter(){
   var d=Store.Data;d.globalStyle.wallLayout="Auto Cut";d.globalStyle.wallpaperEnabled=true;
   foreach(var panel in d.panels)if(panel!=null){panel.wallLayout="Auto Cut";panel.wallpaperEnabled=true;}
   d.workspaceStyling=true;Remember();
  }
  void DockMap(){
   var layout=UiToolkitStyling.LayoutPreview();if(layout.Count==0)return;
   GUILayout.Label("Select a dock or drop an image here",heading);
   Rect map=GUILayoutUtility.GetRect(120,130,GUILayout.ExpandWidth(true),GUILayout.Height(130));
   EditorGUI.DrawRect(map,Theme.Read(Store.Data.globalStyle.background,Color.black));
   foreach(var entry in layout){
    var n=entry.Value;var r=new Rect(map.x+n.x*map.width,map.y+n.y*map.height,n.width*map.width,n.height*map.height);
    if(r.width<=2||r.height<=2)continue;
    r=new Rect(r.x+1,r.y+1,r.width-2,r.height-2);
    var p=Workspace.For(entry.Key);bool supported=entry.Key!="Scene"&&entry.Key!="Game Controls";
    var c=Theme.Read(supported?p.header:p.background,Color.black);EditorGUI.DrawRect(r,c);
    if(WallpaperTargets.Contains(entry.Key)){
     DropImage(r,entry.Key);
     var img=MediaAssets.Frame(p.wallLayout=="Auto Cut"?Store.Data.globalStyle:p,0,false);
     if(img&&p.wallpaperEnabled)GUI.DrawTexture(r,img,ScaleMode.ScaleAndCrop);
     if(GUI.Button(r,entry.Key)){panelIndex=Array.IndexOf(Workspace.Panels,entry.Key);GUI.FocusControl(null);}
    }else GUI.Label(r,entry.Key,EditorStyles.miniLabel);
   }
  }
  static readonly string[] WallpaperTargets={
   "Hierarchy","Inspector","Project","Project folders","Console","VRChat SDK","Package Manager","Animator","Animation"
  };
  bool showPanelImages=true;

  void AssignPanelImage(string panel,string dropped=null){
   string file=dropped??EditorUtility.OpenFilePanel("Choose wallpaper for "+panel,"","");
   if(string.IsNullOrEmpty(file))return;
   Try(()=>{
    // Finish import before changing any workspace settings.
    string path=MediaAssets.ImportWallpaper(file);
    var data=Store.Data;
    var prior=data.panels.Find(x=>x!=null&&x.panel==panel);
    var next=Workspace.For(panel).Clone();
    if(prior!=null&&prior.tabIconOverride){
     next.tabIconOverride=true;
     next.tabIcon=prior.tabIcon;
    }
    next.panel=panel;
    next.inherit=false;
    next.enabled=true;
    next.wallLayout="Per Panel";
    next.wallpaperEnabled=true;
    next.wallpaper=path;
    if(next.wallOpacity<=0)next.wallOpacity=.45f;
    data.panels.RemoveAll(x=>x!=null&&x.panel==panel);
    data.panels.Add(next);
    panelIndex=Array.IndexOf(Workspace.Panels,panel);
    Remember();
    Repaint();
   });
  }

  void PanelImages(){
   showPanelImages=EditorGUILayout.Foldout(showPanelImages,"Individual panel wallpapers",true);
   if(!showPanelImages)return;
   GUILayout.Label("Choose an image to give only that panel its own style. Edit opens its crop and opacity controls below.",muted);
   History();
   foreach(string panel in WallpaperTargets){
    var style=Workspace.For(panel);
    bool shared=style.wallLayout=="Auto Cut";
    var source=shared?Store.Data.globalStyle:style;
    bool visible=style.enabled&&style.wallpaperEnabled&&source.wallpaperEnabled;
    string status=!visible?"Hidden":shared?"Auto Cut":ReferenceEquals(style,Store.Data.globalStyle)?"Global":"Independent";
    using(new EditorGUILayout.HorizontalScope(EditorStyles.helpBox)){
     Rect rect=GUILayoutUtility.GetRect(60,36,GUILayout.Width(60),GUILayout.Height(36));
     if(Event.current.type==EventType.Repaint){
      EditorGUI.DrawRect(rect,Theme.Read(style.background,Color.black));
      if(visible){
       var frame=MediaAssets.Frame(source,0,false);
       if(frame)GUI.DrawTexture(rect,frame,ScaleMode.ScaleToFit);
      }
     }
     using(new EditorGUILayout.VerticalScope()){
      GUILayout.Label(panel,EditorStyles.boldLabel);
      GUILayout.Label(status,EditorStyles.miniLabel);
     }
     if(GUILayout.Button("Choose image",GUILayout.Width(104),GUILayout.Height(30)))AssignPanelImage(panel);
     if(GUILayout.Button("Edit",GUILayout.Width(44),GUILayout.Height(30))){
      panelIndex=Array.IndexOf(Workspace.Panels,panel);
      GUI.FocusControl(null);
      Repaint();
     }
    }
   }
   GUILayout.Label("Project folders can differ in two-column mode. SDK controls may hide parts of the background. Thumbnails show the source image before cropping.",muted);
   GUILayout.Space(10);
  }
  void Wallpapers(){
   DockMap();PanelImages();
   GUILayout.Label("Automatic wallpaper cutter",heading);
   GUILayout.Label("A shared wallpaper is cropped to the actual positions of supported docked panels. Moving or resizing docks recalculates the slices; Scene/Game camera content is unchanged.",muted);
   if(GUILayout.Button("Import wallpaper + auto-cut across panels",GUILayout.Height(30))){
    var file=EditorUtility.OpenFilePanel("Choose shared workspace wallpaper","","");
    if(!string.IsNullOrEmpty(file))Try(()=>{Store.Data.globalStyle.wallpaper=MediaAssets.ImportWallpaper(file);panelIndex=0;ApplyAutoCutter();});
   }
   if(GUILayout.Button("Auto-cut current global wallpaper across panels")){panelIndex=0;ApplyAutoCutter();}
   if(GUILayout.Button("Return all panels to independent wallpapers")){Store.Data.globalStyle.wallLayout="Per Panel";foreach(var panel in Store.Data.panels)if(panel!=null)panel.wallLayout="Per Panel";Remember();}
   GUILayout.Space(9);
   var p=PickPanel();using(new EditorGUI.DisabledScope(p.inherit)){
    EditorGUI.BeginChangeCheck();
    p.wallLayout=ChooseOption("Wallpaper arrangement",p.wallLayout,new[]{"Per Panel","Auto Cut"},new[]{"Independent panel wallpaper","Auto cutter (shared image)"});
    p.wallpaperEnabled=EditorGUILayout.ToggleLeft("Show in actual panel",p.wallpaperEnabled);
    p.wallOpacity=EditorGUILayout.Slider("Panel wallpaper opacity",p.wallOpacity,0,1);
    if(EditorGUI.EndChangeCheck())Remember();
    bool shared=p.wallLayout=="Auto Cut"&&panelIndex!=0;
    if(shared){
     GUILayout.Label("This panel uses the shared image and global transform. Its own opacity and palette are still independent.",muted);
     if(GUILayout.Button("Edit shared wallpaper / crop")){panelIndex=0;GUI.FocusControl(null);}
     return;
    }
    Compose(p);
    if(GUILayout.Button("Import PNG, JPEG or GIF",GUILayout.Height(28))){
     var file=EditorUtility.OpenFilePanel("Choose wallpaper","","");
     if(!string.IsNullOrEmpty(file))Try(()=>{p.wallpaper=MediaAssets.ImportWallpaper(file);p.wallpaperEnabled=true;Remember();});
    }
    if(GUILayout.Button("Import animated image sequence folder")){var folder=EditorUtility.OpenFolderPanel("Choose a folder of PNG/JPG frames","","");if(!string.IsNullOrEmpty(folder))Try(()=>{p.wallpaper=MediaAssets.ImportSequence(folder);p.wallpaperEnabled=true;Remember();});}
    if(GUILayout.Button("Use built-in theme wallpaper")){p.wallpaper="builtin:"+Store.Data.theme.name;p.wallpaperEnabled=true;Remember();}
    if(Directory.Exists(MediaAssets.WallDir)){var files=Directory.GetFileSystemEntries(MediaAssets.WallDir).Take(80).ToArray();int index=Array.IndexOf(files,p.wallpaper);int choice=EditorGUILayout.Popup("Wallpaper library",Mathf.Max(0,index+1),new[]{"None"}.Concat(files.Select(Path.GetFileName)).ToArray());if(choice!=Mathf.Max(0,index+1)){p.wallpaper=choice==0?"":files[choice-1];Remember();}}
    EditorGUI.BeginChangeCheck();
    p.wallZoom=EditorGUILayout.Slider("Zoom",p.wallZoom,.1f,3);p.wallX=EditorGUILayout.Slider("Horizontal position",p.wallX,0,1);p.wallY=EditorGUILayout.Slider("Vertical position",p.wallY,0,1);p.rotation=EditorGUILayout.Slider("Rotation",p.rotation,-180,180);
    string[] fit={"Crop","Fit","Stretch","Tile"};p.fit=fit[EditorGUILayout.Popup("Fit",Mathf.Max(0,Array.IndexOf(fit,p.fit)),fit)];p.blur=EditorGUILayout.Slider("Blur",p.blur,0,4);p.brightness=EditorGUILayout.Slider("Brightness",p.brightness,0,2);p.contrast=EditorGUILayout.Slider("Contrast",p.contrast,0,2);p.saturation=EditorGUILayout.Slider("Saturation",p.saturation,0,2);p.wallTint=ColorControl("Tint",p.wallTint,false);p.wallSpeed=EditorGUILayout.Slider("Animation speed",p.wallSpeed,.1f,3);p.wallFreeze=!EditorGUILayout.Toggle("Animate wallpaper",!p.wallFreeze);p.wallFlipX=EditorGUILayout.Toggle("Flip horizontally",p.wallFlipX);p.wallFlipY=EditorGUILayout.Toggle("Flip vertically",p.wallFlipY);p.wallRotate=EditorGUILayout.Toggle("Slideshow rotation",p.wallRotate);if(p.wallRotate)p.wallInterval=EditorGUILayout.Slider("Seconds / picture",p.wallInterval,1,90);
    if(EditorGUI.EndChangeCheck())Remember();if(GUILayout.Button("Remove wallpaper from panel")){p.wallpaper="";p.overlay="";Remember();}
    GUILayout.Label(string.IsNullOrEmpty(p.wallpaper)?"No wallpaper assigned":p.wallpaper.StartsWith("builtin:")?p.wallpaper.Substring(8):Path.GetFileName(p.wallpaper),muted);
   }
  }
  void Icons(){
   GUILayout.Label("240 geometric designs (80 base symbols and 160 distinct two-symbol compositions), plus imported PNG/JPG designs.",muted);
   iconSearch=EditorGUILayout.TextField("Search",iconSearch);favoritesOnly=EditorGUILayout.ToggleLeft("Favorites only",favoritesOnly);
   if(GUILayout.Button("Import custom icon")){string file=EditorUtility.OpenFilePanel("Choose icon","","");if(!string.IsNullOrEmpty(file))Try(()=>{chosenIcon=MediaAssets.ImportIcon(file);Store.Save();});}
   if(GUILayout.Button("Import icon pack folder")){string dir=EditorUtility.OpenFolderPanel("Choose PNG/JPG folder","","");if(!string.IsNullOrEmpty(dir))Try(()=>{foreach(var file in Directory.GetFiles(dir).Where(x=>new[]{".png",".jpg",".jpeg"}.Contains(Path.GetExtension(x).ToLowerInvariant())).Take(100))MediaAssets.ImportIcon(file);Store.Save();});}
   var arr=MediaAssets.Names().Where(x=>(!favoritesOnly||Store.Data.favoriteIcons.Contains(x))&&(string.IsNullOrWhiteSpace(iconSearch)||x.IndexOf(iconSearch,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();int columns=Mathf.Max(2,Mathf.FloorToInt((position.width-200)/93));int pageSize=columns*7;int maxPage=Mathf.Max(0,(arr.Length-1)/pageSize);iconPage=Mathf.Clamp(iconPage,0,maxPage);
   GUILayout.BeginHorizontal();if(GUILayout.Button("Previous"))iconPage=Mathf.Max(0,iconPage-1);GUILayout.Label((iconPage+1)+"/"+(maxPage+1),muted);if(GUILayout.Button("Next"))iconPage=Mathf.Min(maxPage,iconPage+1);GUILayout.EndHorizontal();
   int col=0;foreach(var icon in arr.Skip(iconPage*pageSize).Take(pageSize)){if(col==0)GUILayout.BeginHorizontal();GUILayout.BeginVertical(GUILayout.Width(85));var tex=IconArt.Get(icon,Theme.Read(Store.Data.globalStyle.icon,Color.white));if(GUILayout.Button(tex,GUILayout.Width(82),GUILayout.Height(43))){pendingIcon=icon;Go(7);}GUILayout.Label(icon.Replace("Custom:",""),muted,GUILayout.Height(29));bool isFav=Store.Data.favoriteIcons.Contains(icon);if(GUILayout.Button(isFav?"★":"☆")){if(isFav)Store.Data.favoriteIcons.Remove(icon);else Store.Data.favoriteIcons.Add(icon);Store.Save();}GUILayout.EndVertical();if(++col==columns){GUILayout.EndHorizontal();col=0;}}
   if(col!=0)GUILayout.EndHorizontal();
  }
  void IconPicker(){
   var all=MediaAssets.Names();iconSearch=EditorGUILayout.TextField("Filter icons",iconSearch);var names=all.Where(x=>string.IsNullOrWhiteSpace(iconSearch)||x.IndexOf(iconSearch,StringComparison.OrdinalIgnoreCase)>=0).ToList();if(!names.Contains(chosenIcon))names.Insert(0,chosenIcon);if(names.Count==0)names.Add("Skull");chosenIcon=names[EditorGUILayout.Popup("Choose icon",Mathf.Max(0,names.IndexOf(chosenIcon)),names.ToArray())];GUILayout.Label(IconArt.Get(chosenIcon,markColor),GUILayout.Width(48),GUILayout.Height(48));
  }
  void Assignments(){
   var d=Store.Data;target=EditorGUILayout.ObjectField("Target",target??Selection.activeObject,typeof(UnityEngine.Object),true);
   string key=Store.ObjectKey(target);
   if(key!=targetKey){targetKey=key;var previous=Store.Find(key);if(previous!=null){chosenIcon=previous.icon;markColor=Theme.Read(previous.color,Color.white);note=previous.note;markFavorite=previous.favorite;markSize=Mathf.Clamp(previous.size,10,28);markOpacity=Mathf.Clamp01(previous.opacity);markGlow=previous.glow;}else{markColor=Theme.Read(d.globalStyle.icon,Color.white);note="";markFavorite=false;markGlow=false;markSize=16;markOpacity=1;}}
   if(!string.IsNullOrEmpty(pendingIcon)){chosenIcon=pendingIcon;pendingIcon="";}IconPicker();GUILayout.Label("Individual assignment",heading);markColor=EditorGUILayout.ColorField("Color",markColor);markSize=EditorGUILayout.Slider("Side badge size",markSize,10,28);markOpacity=EditorGUILayout.Slider("Opacity",markOpacity,0,1);markFavorite=EditorGUILayout.Toggle("Favorite object",markFavorite);markGlow=EditorGUILayout.Toggle("Glow",markGlow);note=EditorGUILayout.TextField("Note",note);
   using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(key))){if(GUILayout.Button("Apply icon to selected object")){Store.SetMark(new Mark{id=key,icon=chosenIcon,color="#"+ColorUtility.ToHtmlStringRGBA(markColor),note=note,favorite=markFavorite,size=markSize,opacity=markOpacity,glow=markGlow});}if(GUILayout.Button("Remove individual override")){d.marks.RemoveAll(x=>x.id==key);Store.Save();}}
   GUILayout.Space(15);GUILayout.Label("Global asset and component rules",heading);categoryIndex=EditorGUILayout.Popup("Category",categoryIndex,Workspace.IconCategories);ruleColor=EditorGUILayout.ColorField("Rule color",ruleColor);ruleSize=EditorGUILayout.Slider("Rule size",ruleSize,10,28);ruleOpacity=EditorGUILayout.Slider("Rule opacity",ruleOpacity,0,1);ruleGlow=EditorGUILayout.Toggle("Rule glow",ruleGlow);
   string category=Workspace.IconCategories[categoryIndex];
   if(GUILayout.Button("Assign selected icon to every "+category)){d.iconRules.RemoveAll(x=>string.IsNullOrEmpty(x.folderGuid)&&string.IsNullOrEmpty(x.folderName)&&string.IsNullOrEmpty(x.typeName)&&x.category==category);d.iconRules.Add(NewRule(category,""));Remember();}
   if(GUILayout.Button("Remove "+category+" rule")){d.iconRules.RemoveAll(x=>string.IsNullOrEmpty(x.folderGuid)&&string.IsNullOrEmpty(x.folderName)&&string.IsNullOrEmpty(x.typeName)&&x.category==category);Remember();}
   string path=target?AssetDatabase.GetAssetPath(target):"";bool folder=AssetDatabase.IsValidFolder(path);
   using(new EditorGUI.DisabledScope(!folder)){if(GUILayout.Button("Inherit this icon throughout selected folder")){string guid=AssetDatabase.AssetPathToGUID(path);d.iconRules.RemoveAll(x=>x.folderGuid==guid&&string.IsNullOrEmpty(x.category));d.iconRules.Add(NewRule("",guid));Remember();}if(GUILayout.Button("Remove folder inheritance")){string guid=AssetDatabase.AssetPathToGUID(path);d.iconRules.RemoveAll(x=>x.folderGuid==guid);Remember();}}
   GUILayout.Space(12);GUILayout.Label("Docked panel tab icon",heading);
   string[] tabPanels=Workspace.Panels.Where(x=>x!="All Panels"&&x!="Toolbar"&&x!="Project folders").ToArray();
   tabPanelIndex=EditorGUILayout.Popup("Panel tab",Mathf.Clamp(tabPanelIndex,0,tabPanels.Length-1),tabPanels);
   string tabPanel=tabPanels[tabPanelIndex];
   if(GUILayout.Button("Use chosen icon for "+tabPanel+" tab")){var profile=Workspace.Editable(tabPanel);profile.tabIconOverride=true;profile.tabIcon=chosenIcon;Remember();}
   if(GUILayout.Button("Restore Unity icon for "+tabPanel+" tab")){var profile=Workspace.Editable(tabPanel);profile.tabIconOverride=true;profile.tabIcon="Unity";Remember();}
   if(GUILayout.Button("Inherit theme's panel tab icon")){var profile=Workspace.Editable(tabPanel);profile.tabIconOverride=false;profile.tabIcon="Default";Remember();}
   GUILayout.Label("Saved individual marks: "+d.marks.Count+" • rules: "+d.iconRules.Count,muted);
  }
  IconRule NewRule(string category,string guid)=>new IconRule{category=category,folderGuid=guid,icon=chosenIcon,color="#"+ColorUtility.ToHtmlStringRGBA(ruleColor),size=ruleSize,opacity=ruleOpacity,glow=ruleGlow};
  void Effects(){
   var p=PickPanel();using(new EditorGUI.DisabledScope(p.inherit)){EditorGUI.BeginChangeCheck();p.effectsEnabled=EditorGUILayout.ToggleLeft("Enable effects in this panel",p.effectsEnabled);
    if(GUILayout.Button("Use chosen library icon as particle")){p.effectIcon=chosenIcon;Remember();}
    if(GUILayout.Button("Use default particle shape")){p.effectIcon="";Remember();}
    if(p.secondaryEffect==null&&GUILayout.Button("Add second particle layer")){p.secondaryEffect=new ParticleLayer{effect="Snow",density=10};Remember();}
    if(p.secondaryEffect!=null){
     var layer=p.secondaryEffect;
     layer.effect=Workspace.Effects[EditorGUILayout.Popup("Second effect",Mathf.Max(0,Array.IndexOf(Workspace.Effects,layer.effect)),Workspace.Effects)];
     layer.color=ColorControl("Second color",layer.color,false);
     layer.opacity=EditorGUILayout.Slider("Second opacity",layer.opacity,0,1);
     layer.speed=EditorGUILayout.Slider("Second speed",layer.speed,.1f,3);
     layer.density=EditorGUILayout.IntSlider("Second count",layer.density,1,50);
    }
    if(p.secondaryEffect!=null&&GUILayout.Button("Remove extra particle layer")){p.secondaryEffect=null;Remember();}
    p.effect=Workspace.Effects[EditorGUILayout.Popup("Effect",Mathf.Max(0,Array.IndexOf(Workspace.Effects,p.effect)),Workspace.Effects)];p.effectColor=ColorControl("Effect color",p.effectColor,false);p.effectSpeed=EditorGUILayout.Slider("Speed",p.effectSpeed,.1f,3);p.effectSize=EditorGUILayout.Slider("Size",p.effectSize,.4f,3);p.effectOpacity=EditorGUILayout.Slider("Opacity",p.effectOpacity,0,1);p.effectDirection=EditorGUILayout.Slider("Direction",p.effectDirection,-180,180);p.density=EditorGUILayout.IntSlider("Density",p.density,1,50);if(EditorGUI.EndChangeCheck())Remember();
    GUILayout.Label("Effects are baked into supported real background textures; low-memory/reduced-motion disable particles. Inactive panels freeze rather than disappear. Uncheck Pause inactive panel animation for continuous motion. Pointer effects need a panel that forwards mouse movement.",muted);}
  }
  void Performance(){
   GUILayout.Label("Allocated memory: "+(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MB",heading);
   if(GUILayout.Button("8 GB / battery saver")){
    var prefs=Store.Data;prefs.lowMemory=true;prefs.animationFPS=5;prefs.pauseInactive=true;prefs.pausePlay=true;MediaAssets.Clear();Store.Save();
   }
   var d=Store.Data;EditorGUI.BeginChangeCheck();d.lowMemory=EditorGUILayout.ToggleLeft("Low-memory mode",d.lowMemory);d.reducedMotion=EditorGUILayout.ToggleLeft("Reduced motion",d.reducedMotion);d.pauseInactive=EditorGUILayout.ToggleLeft("Pause inactive panel animation",d.pauseInactive);d.pausePlay=EditorGUILayout.ToggleLeft("Pause workspace styling during Play Mode",d.pausePlay);d.animationFPS=EditorGUILayout.IntSlider("Animation FPS",d.animationFPS,1,30);d.missingScripts=EditorGUILayout.ToggleLeft("Missing-script scans",d.missingScripts);if(EditorGUI.EndChangeCheck()){UiToolkitStyling.Restore();MediaAssets.Clear();Store.Save();}
   if(GUILayout.Button("Clear generated texture caches")){UiToolkitStyling.Restore();IconArt.Clear();MediaAssets.Clear();Store.Save();}
   GUILayout.Label("Unity allocated memory: "+(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MB (entire editor, not solely Nevermore)",muted);
  }
  void Compatibility(){
   var d=Store.Data;EditorGUILayout.HelpBox("Unity 2022.3 native Hierarchy and Project tree backgrounds, Project grid and Console styles, plus Inspector UI Toolkit viewports. No GUI callback replacement. Opaque custom controls, Scene/Game pixels and native OS menus are not guaranteed.",MessageType.Warning);
   GUILayout.Label("Unity "+Application.unityVersion+" • "+SystemInfo.operatingSystem,muted);
   EditorGUI.BeginChangeCheck();d.workspaceStyling=EditorGUILayout.ToggleLeft("Real workspace styling",d.workspaceStyling);d.scopedIMGUI=EditorGUILayout.ToggleLeft("Native Hierarchy / Project / Console background adapter",d.scopedIMGUI);d.hierarchy=EditorGUILayout.ToggleLeft("Hierarchy item icons",d.hierarchy);d.project=EditorGUILayout.ToggleLeft("Project item icons",d.project);if(EditorGUI.EndChangeCheck())Store.Save();
   if(GUILayout.Button("Emergency disable"))Disable();if(GUILayout.Button(File.Exists(Store.SafeModePath)?"Remove safe-start marker":"Enable safe startup for next launch")){Try(()=>{if(File.Exists(Store.SafeModePath))File.Delete(Store.SafeModePath);else{Directory.CreateDirectory(Store.Root);File.WriteAllText(Store.SafeModePath,"Nevermore safe startup");Disable();}});}if(GUILayout.Button("Reset all preferences")&&EditorUtility.DisplayDialog("Reset Nevermore?","Remove local preferences? Assets and scenes will not change.","Reset","Cancel"))Store.Restore();
   if(GUILayout.Button("Restore last preferences backup")){if(!Store.Recover())EditorUtility.DisplayDialog("No backup","No readable backup found.","OK");}
  }
  internal static void Disable(){Store.Data.enabled=false;Store.Data.workspaceStyling=false;Store.Data.nativeSkin=false;Store.Data.uiToolkitSkin=false;Store.Save();UiToolkitStyling.Restore();NativeIcons.Restore();}
  void Diagnostics(){GUILayout.Label(UiToolkitStyling.Details()+"\n"+NativeIcons.Details,muted);GUILayout.Label("An attached layer is not proof that every native pixel is visible. Inspect Hierarchy, Inspector and Project directly. Report any surfaces hidden by opaque native rendering.",muted);if(GUILayout.Button("Copy diagnostics"))EditorGUIUtility.systemCopyBuffer="Nevermore "+MenuCommands.Version+"\nUnity "+Application.unityVersion+"\n"+SystemInfo.operatingSystem+"\n"+UiToolkitStyling.Details()+"\n"+NativeIcons.Details;}
  void Updates(){GUILayout.Label("Installed build: "+MenuCommands.Version,heading);GUILayout.Label("Updates are delivered via the existing ALCOM repository. Stable-numbered releases do not require Show Prerelease Packages. Open Nevermore from its own Unity menu after scripts finish compiling.",muted);if(GUILayout.Button("Open releases"))Application.OpenURL("https://github.com/y2kbeatzz-dot/Nevermore/releases");if(GUILayout.Button("Copy VPM repository URL"))EditorGUIUtility.systemCopyBuffer="https://raw.githubusercontent.com/y2kbeatzz-dot/Nevermore/vpm/index.json";}
  void About(){GUILayout.Label("Nevermore — Make Unity Yours.",heading);GUILayout.Label("Created by Ksyusha (Ксюша). Free, original editor-only customization. No subscriptions or runtime components.",muted);if(GUILayout.Button("GitHub"))Application.OpenURL("https://github.com/y2kbeatzz-dot/Nevermore");if(GUILayout.Button("Report an issue"))Application.OpenURL("https://github.com/y2kbeatzz-dot/Nevermore/issues");}
  static void Try(Action action){try{action();}catch(Exception e){EditorUtility.DisplayDialog("Nevermore",e.Message,"OK");}}
 }
}

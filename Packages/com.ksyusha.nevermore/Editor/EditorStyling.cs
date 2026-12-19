using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
namespace Nevermore {
 [InitializeOnLoad] internal static class EditorStyling {
  static readonly Dictionary<int,Mark> Objects=new Dictionary<int,Mark>();
  static readonly Dictionary<int,IconRule> SceneRules=new Dictionary<int,IconRule>();
  static readonly Dictionary<int,string> SceneCategories=new Dictionary<int,string>();
  static readonly Dictionary<string,string> AssetCategories=new Dictionary<string,string>();
  static readonly Dictionary<string,IconRule> AssetRules=new Dictionary<string,IconRule>();
  static readonly Dictionary<string,Mark> AssetMarks=new Dictionary<string,Mark>();
  static readonly HashSet<int> Missing=new HashSet<int>();
  static EditorStyling(){
   EditorApplication.hierarchyWindowItemOnGUI+=Hierarchy;
   EditorApplication.projectWindowItemOnGUI+=Project;
   Editor.finishedDefaultHeaderGUI+=InspectorHeader;
   EditorApplication.hierarchyChanged+=Rebuild;
   EditorApplication.projectChanged+=Rebuild;
   Store.Changed+=Refresh;EditorApplication.delayCall+=Refresh;
  }
  static void Rebuild(){
   Objects.Clear();SceneRules.Clear();SceneCategories.Clear();AssetCategories.Clear();AssetRules.Clear();AssetMarks.Clear();Missing.Clear();
   foreach(var mark in Store.Data.marks){if(mark==null||string.IsNullOrEmpty(mark.id))continue;if(mark.id.StartsWith("asset:")){AssetMarks[mark.id.Substring(6)]=mark;continue;}
    if(mark.id.StartsWith("scene:")&&GlobalObjectId.TryParse(mark.id.Substring(6),out var id)){var obj=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);if(obj)Objects[obj.GetInstanceID()]=mark;}
   }
   if(Store.Data.enabled&&Store.Data.missingScripts&&!Store.Data.lowMemory){
    foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>()){
     if(!go||!go.scene.IsValid()||!go.scene.isLoaded||EditorUtility.IsPersistent(go))continue;
     if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0)Missing.Add(go.GetInstanceID());
    }
   }
  }
  static void Refresh(){IconArt.Clear();Rebuild();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();}
  internal static string TypeCategory(Type type){
   if(type==null)return "Other";string n=type.Name.ToLowerInvariant();
   if(n.Contains("avatar")||n.Contains("avtr"))return "Avatar";if(n.Contains("scene")||n.Contains("world"))return "World";
   if(n.Contains("physbone"))return "PhysBone";if(n.Contains("contact"))return "Contact";if(n.Contains("constraint"))return "Constraint";if(n.Contains("udon"))return "Udon";
   if(typeof(Camera).IsAssignableFrom(type))return "Camera";if(typeof(Light).IsAssignableFrom(type))return "Light";if(typeof(AudioSource).IsAssignableFrom(type)||typeof(AudioClip).IsAssignableFrom(type))return "Audio";if(typeof(ParticleSystem).IsAssignableFrom(type))return "Particle";
   if(typeof(Animator).IsAssignableFrom(type)||typeof(Animation).IsAssignableFrom(type)||typeof(AnimationClip).IsAssignableFrom(type))return "Animation";
   if(typeof(Shader).IsAssignableFrom(type))return "Shader";if(typeof(Material).IsAssignableFrom(type))return "Material";if(typeof(Texture).IsAssignableFrom(type))return "Texture";if(typeof(MonoScript).IsAssignableFrom(type))return "Script";if(typeof(GameObject).IsAssignableFrom(type))return "GameObject";if(typeof(Component).IsAssignableFrom(type))return "Component";return "Other";
  }
  static string SceneCategory(int id){
   if(SceneCategories.TryGetValue(id,out var category))return category;var go=EditorUtility.InstanceIDToObject(id) as GameObject;category="GameObject";
   if(go){foreach(var component in go.GetComponents<Component>()){if(!component)continue;var type=TypeCategory(component.GetType());if(type!="Component"&&type!="Other"){category=type;break;}}}
   SceneCategories[id]=category;return category;
  }
  static string AssetCategory(string guid,string path){
   if(AssetCategories.TryGetValue(guid,out var category))return category;
   if(AssetDatabase.IsValidFolder(path))category="Folder";
   else {switch(System.IO.Path.GetExtension(path).ToLowerInvariant()){case ".unity":category="Scene";break;case ".prefab":category="Prefab";break;case ".shader":case ".shadergraph":category="Shader";break;case ".cs":case ".asmdef":category="Script";break;case ".mat":category="Material";break;case ".anim":case ".controller":category="Animation";break;case ".wav":case ".mp3":case ".ogg":category="Audio";break;case ".png":case ".jpg":case ".jpeg":case ".tga":case ".exr":case ".psd":category="Texture";break;default:category=TypeCategory(AssetDatabase.GetMainAssetTypeAtPath(path));break;}}
   AssetCategories[guid]=category;return category;
  }
  internal static IconRule CategoryRule(string category)=>Store.Data.iconRules.Find(x=>x!=null&&string.IsNullOrEmpty(x.folderGuid)&&string.IsNullOrEmpty(x.folderName)&&string.IsNullOrEmpty(x.typeName)&&x.category==category);
  static IconRule TypeRule(Type t){
   for(;t!=null&&t!=typeof(UnityEngine.Object);t=t.BaseType){var rule=Store.Data.iconRules.Find(x=>x!=null&&!string.IsNullOrEmpty(x.typeName)&&x.typeName==t.Name);if(rule!=null)return rule;}return null;
  }
  static IconRule SceneRule(int id,string category){
   if(SceneRules.TryGetValue(id,out var saved))return saved;
   var go=EditorUtility.InstanceIDToObject(id) as GameObject;
   if(go&&Store.Data.iconRules.Exists(x=>x!=null&&!string.IsNullOrEmpty(x.typeName))){foreach(var component in go.GetComponents<Component>()){if(!component||component is Transform)continue;var concrete=TypeRule(component.GetType());if(concrete!=null){SceneRules[id]=concrete;return concrete;}}}
   var rule=CategoryRule(category);SceneRules[id]=rule;return rule;
  }
  static IconRule InheritedRule(string guid,string path,string category){
   if(AssetRules.TryGetValue(guid,out var cached))return cached;
   var list=Store.Data.iconRules;string current=AssetDatabase.IsValidFolder(path)?path:System.IO.Path.GetDirectoryName(path);
   IconRule rule=null;
   while(!string.IsNullOrEmpty(current)){string folder=AssetDatabase.AssetPathToGUID(current.Replace("\\","/"));rule=list.Find(x=>x!=null&&!string.IsNullOrEmpty(x.folderGuid)&&x.folderGuid==folder&&(string.IsNullOrEmpty(x.category)||x.category==category));if(rule!=null)break;current=System.IO.Path.GetDirectoryName(current);}
   if(rule==null&&category=="Folder"){
    string name=System.IO.Path.GetFileName(path.TrimEnd('/'));
    rule=list.Find(x=>x!=null&&!string.IsNullOrEmpty(x.folderName)&&string.Equals(x.folderName,name,StringComparison.OrdinalIgnoreCase));
   }
   if(rule==null&&category!="Folder")rule=TypeRule(AssetDatabase.GetMainAssetTypeAtPath(path));
   rule=rule??CategoryRule(category);AssetRules[guid]=rule;return rule;
  }
  static string DefaultIcon(string category){switch(category){case "GameObject":return Workspace.For("Hierarchy").defaultIcon??"Skull";case "Other":return "Ornament";default:return category;}}
  internal static Texture2D HierarchyTexture(int id,bool sceneHeader){
   if(!Store.Data.enabled||!Store.Data.hierarchy)return null;
   var profile=Workspace.For("Hierarchy");if(!profile.enabled||profile.iconPlacement=="Badges"||profile.iconPlacement=="Off")return null;
   Objects.TryGetValue(id,out var mark);string category=sceneHeader?"Scene":SceneCategory(id);var rule=sceneHeader?CategoryRule(category):SceneRule(id,category);
   if(profile.onlyAssignedIcons&&mark==null&&rule==null)return null;
   Color tint=Theme.Read(mark?.color??rule?.color,Theme.Read(profile.icon,Store.Data.theme.Accent));
   tint.a*=Mathf.Clamp01(mark?.opacity??rule?.opacity??1);
   return IconArt.Get(mark?.icon??rule?.icon??DefaultIcon(category),tint);
  }
  internal static Texture2D ProjectTexture(string guid,bool grid,out bool folder){
   folder=false;
   if(!Store.Data.enabled||!Store.Data.project||string.IsNullOrEmpty(guid))return null;
   var profile=Workspace.For("Project");if(!profile.enabled||profile.iconPlacement=="Badges"||profile.iconPlacement=="Off")return null;
   string path=AssetDatabase.GUIDToAssetPath(guid);if(string.IsNullOrEmpty(path))return null;
   AssetMarks.TryGetValue(guid,out var mark);var category=AssetCategory(guid,path);var rule=InheritedRule(guid,path,category);
   folder=category=="Folder";
   if(profile.onlyAssignedIcons&&mark==null&&rule==null)return null;
   if(folder&&profile.folderDecoration=="Original")return null;
   // Preserve photo/material thumbnails unless the user opts into replacing previews or sets a rule.
   if(grid&&profile.assetThumbnailMode!="Replace Previews"&&mark==null&&(rule==null||profile.onlyAssignedIcons)&&(category=="Texture"||category=="Material"))return null;
   Color tint=Theme.Read(mark?.color??rule?.color,Theme.Read(profile.icon,Store.Data.theme.Accent));
   tint.a*=Mathf.Clamp01(mark?.opacity??rule?.opacity??1);
   string fallback=folder?(profile.defaultIcon??"Folder"):DefaultIcon(category);
   string motif=mark?.icon??rule?.icon??fallback;
   if(folder&&motif=="Folder")return null; // An undecorated folder already has its native icon.
   return IconArt.Get(motif,tint);
  }
  static void Hierarchy(int id,Rect rect){
   var prefs=Store.Data;if(!prefs.enabled||!prefs.hierarchy||Event.current.type!=EventType.Repaint)return;
   Objects.TryGetValue(id,out var mark);var profile=Workspace.For("Hierarchy");if(!profile.enabled)return;
   var category=SceneCategory(id);var rule=SceneRule(id,category);var color=Theme.Read(mark?.color??rule?.color,Theme.Read(profile.icon,prefs.theme.Accent));
   float right=rect.xMax-3;bool missing=Missing.Contains(id);
   if(missing){right-=17;DrawBadge(new Rect(right,rect.y,16,rect.height),"Warning",new Color(1,.55f,.38f),"Missing script",false);}
   if(profile.iconPlacement!="Badges"||(profile.onlyAssignedIcons&&rule==null&&mark==null))return;
   // Optional legacy badge mode; the default uses the original icon position.
   float size=Mathf.Clamp(mark?.size??rule?.size??16,10,Mathf.Min(24,rect.height));right-=size;
   color.a*=Mathf.Clamp01(mark?.opacity??rule?.opacity??1);
   DrawBadge(new Rect(right,rect.y+(rect.height-size)/2,size,size),mark?.icon??rule?.icon??DefaultIcon(category),color,mark?.note??category,mark?.glow??rule?.glow??false);
   if(mark!=null){EditorGUI.DrawRect(new Rect(rect.x,rect.y+2,2,Mathf.Max(0,rect.height-4)),color);if(mark.favorite){right-=15;DrawBadge(new Rect(right,rect.y,14,rect.height),"Star",new Color(1,.82f,.42f),mark.note,false);}}
  }
  static void Project(string guid,Rect rect){
   var prefs=Store.Data;if(!prefs.enabled||!prefs.project||Event.current.type!=EventType.Repaint)return;
   var profile=Workspace.For("Project");if(!profile.enabled||profile.iconPlacement!="Badges"||string.IsNullOrEmpty(guid))return;
   AssetMarks.TryGetValue(guid,out var mark);string path=AssetDatabase.GUIDToAssetPath(guid);if(string.IsNullOrEmpty(path))return;
   var category=AssetCategory(guid,path);var rule=InheritedRule(guid,path,category);
   if(profile.onlyAssignedIcons&&mark==null&&rule==null)return;
   float size=Mathf.Clamp(mark?.size??rule?.size??16,10,rect.height>24?Mathf.Min(28,rect.width/2):Mathf.Min(22,rect.height));
   var tint=Theme.Read(mark?.color??rule?.color,Theme.Read(profile.icon,prefs.theme.Accent));tint.a*=Mathf.Clamp01(mark?.opacity??rule?.opacity??1);
   DrawBadge(new Rect(rect.xMax-size-2,rect.height>24?rect.y+1:rect.y+(rect.height-size)/2,size,size),mark?.icon??rule?.icon??DefaultIcon(category),tint,mark?.note??category,mark?.glow??rule?.glow??false);
  }
  static void InspectorHeader(Editor editor){
   if(!Store.Data.enabled||!editor||!editor.target)return;
   var profile=Workspace.For("Inspector");if(!profile.enabled)return;
   var target=editor.target;Mark mark=null;if(EditorUtility.IsPersistent(target)){string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(target));AssetMarks.TryGetValue(guid,out mark);}else Objects.TryGetValue(target.GetInstanceID(),out mark);
   string category=TypeCategory(target.GetType());var rule=TypeRule(target.GetType())??CategoryRule(category);
   if(profile.onlyAssignedIcons&&mark==null&&rule==null)return;
   GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
   var texture=IconArt.Get(mark?.icon??rule?.icon??DefaultIcon(category),Theme.Read(mark?.color??rule?.color,Theme.Read(profile.icon,Color.white)));
   if(GUILayout.Button(new GUIContent(texture,"Nevermore: change icon for this inspected object"),EditorStyles.miniButton,GUILayout.Width(25),GUILayout.Height(20)))Studio.OpenTarget(target);
   GUILayout.EndHorizontal();
  }
  static void DrawBadge(Rect rect,string motif,Color color,string tip,bool glow){
   if(rect.width<=0||rect.height<=0)return;var old=GUI.color;
   try{if(glow){var c=color;c.a*=.18f;EditorGUI.DrawRect(new Rect(rect.x-1,rect.y-1,rect.width+2,rect.height+2),c);}
    var tex=IconArt.Get(motif,Color.white);GUI.color=color;GUI.DrawTexture(rect,tex,ScaleMode.ScaleToFit,true);GUI.color=old;GUI.Label(rect,new GUIContent("",tip??""));
   }finally{GUI.color=old;}
  }
 }
}

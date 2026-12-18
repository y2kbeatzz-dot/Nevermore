using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Nevermore {
 // Exact Unity 2022.3 native drawing surfaces, not an injected foreground layer.
 [InitializeOnLoad] internal static class UiToolkitStyling {
  const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
  static readonly Dictionary<string,Backdrop> Backdrops=new Dictionary<string,Backdrop>();
  static readonly Dictionary<object,TreeBinding> Trees=new Dictionary<object,TreeBinding>();
  static readonly Dictionary<GUIStyle,NativeBinding> Native=new Dictionary<GUIStyle,NativeBinding>();
  static readonly Dictionary<VisualElement,ElementBinding> Elements=new Dictionary<VisualElement,ElementBinding>();
  static readonly Dictionary<string,EditorWindow> Visible=new Dictionary<string,EditorWindow>();
  static readonly HashSet<object> SeenTrees=new HashSet<object>();
  static readonly HashSet<GUIStyle> SeenNative=new HashSet<GUIStyle>();
  static readonly HashSet<VisualElement> SeenElements=new HashSet<VisualElement>();
  static readonly List<string> Reports=new List<string>();
  static double next,scanAt;
  static bool applied;
  internal static bool Compatible=>Application.unityVersion.StartsWith("2022.3.",StringComparison.Ordinal);
  internal static string Status{get;private set;}="Waiting for Unity editor panels.";
  static UiToolkitStyling(){
   Store.Changed+=Restore;
   AssemblyReloadEvents.beforeAssemblyReload+=Restore;
   EditorApplication.quitting+=Restore;
   EditorApplication.update+=Tick;
  }
  internal static string Details()=>Status+"\n"+string.Join("\n",Reports)+"\nNative surfaces use their existing draw order. No foreground layers or replaced GUI callbacks. Scene/Game render pixels and native OS menus are not modified.";
  static object Member(object instance,string name){
   if(instance==null)return null;
   for(Type t=instance.GetType();t!=null;t=t.BaseType){
    var field=t.GetField(name,Flags|BindingFlags.DeclaredOnly);if(field!=null)return field.GetValue(instance);
    var prop=t.GetProperty(name,Flags|BindingFlags.DeclaredOnly);if(prop!=null&&prop.GetIndexParameters().Length==0)return prop.GetValue(instance,null);
   }
   return null;
  }
  static GUIStyle StaticStyle(string owner,string nested,string field){
   var type=typeof(EditorWindow).Assembly.GetType(owner);
   var styles=type?.GetNestedType(nested,Flags);
   return styles?.GetField(field,Flags)?.GetValue(null) as GUIStyle;
  }
  static void Tick(){
   if(!Compatible||!Store.Data.enabled||!Store.Data.workspaceStyling||BuildPipeline.isBuildingPlayer||(Store.Data.pausePlay&&EditorApplication.isPlayingOrWillChangePlaymode)){
    if(applied||Backdrops.Count>0||Trees.Count>0||Native.Count>0||Elements.Count>0)Restore();Status=Compatible?"Workspace styling paused or disabled.":"Requires Unity 2022.3 LTS.";return;
   }
   double now=EditorApplication.timeSinceStartup;if(now<next)return;
   next=now+1.0/Mathf.Clamp(Store.Data.animationFPS,1,15);
   try{
    if(now>=scanAt){scanAt=now+.5;Scan(now);}
    foreach(var pair in Visible){
     if(!pair.Value)continue;
     if(!Backdrops.TryGetValue(pair.Key,out var backdrop))continue;
     var p=Workspace.For(pair.Key);
     if(p==null||!p.enabled)continue;
     bool awake=Animating(pair.Key);
     // Updating a texture in place leaves native layout and event handlers intact.
     if(backdrop.Update(p,pair.Value,now,awake)) {
      foreach(var element in Elements.Keys)if(element.style.backgroundImage.value.texture==backdrop.Texture)element.MarkDirtyRepaint();
      foreach(var w in Resources.FindObjectsOfTypeAll<EditorWindow>()){
       if(w&&Workspace.WindowKind(w.GetType())==pair.Key&&IsVisible(w))w.Repaint();
      }
     }
    }
   }catch(Exception e){Restore();Status="Adapter suspended: "+e.GetType().Name+": "+e.Message;next=now+2;}
  }
  static bool IsVisible(EditorWindow w){
   try{var host=Member(w,"m_Parent");return host!=null&&ReferenceEquals(Member(host,"actualView"),w);}
   catch{return false;}
  }
  static bool Animating(string kind){
   if(Store.Data.lowMemory||Store.Data.reducedMotion)return false;
   if(!Store.Data.pauseInactive)return true;
   var focus=EditorWindow.focusedWindow;var mouse=EditorWindow.mouseOverWindow;
   return (focus&&Workspace.WindowKind(focus.GetType())==kind)||(mouse&&Workspace.WindowKind(mouse.GetType())==kind);
  }
  static Backdrop Get(string kind,EditorWindow w,double now){
   if(!Backdrops.TryGetValue(kind,out var b)){b=new Backdrop(kind);Backdrops.Add(kind,b);}
   b.Update(Workspace.For(kind),w,now,Animating(kind));return b;
  }
  static void Scan(double now){
   Reports.Clear();Visible.Clear();SeenTrees.Clear();SeenNative.Clear();SeenElements.Clear();
   foreach(var w in Resources.FindObjectsOfTypeAll<EditorWindow>()){
    if(!w||!IsVisible(w))continue;
    string kind=Workspace.WindowKind(w.GetType());if(kind==null||kind=="Scene"||kind=="Game Controls")continue;
    var p=Workspace.For(kind);if(p==null||!p.enabled)continue;
    Visible[kind]=w;
    try{
     bool fresh=!Backdrops.ContainsKey(kind);var b=Get(kind,w,now);int attached=0;
     if(Store.Data.scopedIMGUI){
      if(kind=="Hierarchy")attached+=BindTree(Member(Member(w,"m_SceneHierarchy"),"m_TreeView"),b);
      if(kind=="Project"){
       attached+=BindTree(Member(w,"m_FolderTree"),b);
       attached+=BindTree(Member(w,"m_AssetTree"),b);
       attached+=BindNative(StaticStyle("UnityEditor.ObjectListArea","Styles","iconAreaBg"),b);
      }
      if(kind=="Console")attached+=BindNative(StaticStyle("UnityEditor.ConsoleWindow","Constants","Box"),b);
     }
     // Inspector's actual scroll viewport and other real UI Toolkit content surfaces.
     // Do not insert VisualElements or walk into opaque IMGUI and replace its draw order.
     if(kind=="Inspector"||kind=="Package Manager"||kind=="VRChat SDK"||kind=="Animator"||kind=="Animation"||kind=="Hierarchy"||kind=="Project"||kind=="Console")
      attached+=BindToolkit(w,kind,b,p);
     if(kind=="VRChat SDK")attached+=BindSdk(w,b,p);
     if(fresh&&attached>0)w.Repaint();
     Reports.Add(kind+": "+attached+" backdrop target(s)"+(attached==0?" — no compatible visible background surface found.":"; native visibility needs in-editor verification."));
    }catch(Exception e){Reports.Add(kind+": "+e.GetType().Name+": "+e.Message);}
   }
   Prune();
   applied=Trees.Count+Native.Count+Elements.Count>0;
   Status="Native tree backgrounds: "+Trees.Count+" • Native style backgrounds: "+Native.Count+" • UI Toolkit surfaces: "+Elements.Count;
  }
  static int BindTree(object tree,Backdrop b){
   if(tree==null)return 0;
   var prop=tree.GetType().GetProperty("scrollViewStyle",Flags);
   if(prop==null||prop.PropertyType!=typeof(GUIStyle)||!prop.CanWrite)return 0;
   SeenTrees.Add(tree);
   if(!Trees.TryGetValue(tree,out var saved)){
    var original=prop.GetValue(tree,null) as GUIStyle;
    var baseStyle=original??(typeof(EditorStyles).GetProperty("scrollViewAlt",Flags)?.GetValue(null,null) as GUIStyle)??EditorGUIUtility.GetBuiltinSkin(EditorSkin.Inspector)?.FindStyle("ScrollViewAlt");if(baseStyle==null)return 0;
    var clone=new GUIStyle(baseStyle){border=new RectOffset(0,0,0,0)};
    SetStates(clone,b.Texture);saved=new TreeBinding(tree,prop,original,clone);prop.SetValue(tree,clone,null);Trees.Add(tree,saved);
   }
   // A tree may be reinitialized by Unity; never replace an unrelated newer style.
   if(!ReferenceEquals(prop.GetValue(tree,null),saved.Clone)){Trees.Remove(tree);return 0;}
   SetStates(saved.Clone,b.Texture);return 1;
  }
  static int BindNative(GUIStyle style,Backdrop b){
   if(style==null)return 0;
   SeenNative.Add(style);
   if(!Native.TryGetValue(style,out var saved)){saved=new NativeBinding(style);Native.Add(style,saved);}
   SetStates(style,b.Texture);return 1;
  }
  static GUIStyleState[] States(GUIStyle style)=>new[]{style.normal,style.hover,style.active,style.focused,style.onNormal,style.onHover,style.onActive,style.onFocused};
  static void SetStates(GUIStyle style,Texture2D texture){
   foreach(var state in States(style)){
    if(state.background!=texture)state.background=texture;
    // High-DPI style variants must use the same texture; otherwise Retina may keep the gray original.
    var scaled=state.scaledBackgrounds;
    if(scaled==null||scaled.Length!=1||scaled[0]!=texture)state.scaledBackgrounds=new[]{texture};
   }
  }
  static int BindToolkit(EditorWindow w,string kind,Backdrop b,PanelStyle p){
   var root=w.rootVisualElement;if(root==null||root.panel==null)return 0;
   var scrolls=root.Query<ScrollView>().ToList();
   int n=0;
   if(kind=="Inspector"){
    var scroll=Member(w,"m_ScrollView") as ScrollView;
    if(scroll!=null&&!scrolls.Contains(scroll))scrolls.Add(scroll);
    var main=root.Q(className:"unity-inspector-main-container");
    if(main!=null)n+=BindElement(main,b,p,false);
    var list=root.Q(className:"unity-inspector-editors-list");
    if(list!=null)n+=BindElement(list,b,p,false);
   }
   foreach(var scroll in scrolls){
    if(scroll==null||scroll.contentViewport==null)continue;
    // Do not theme tiny nested property arrays, dropdowns or side menus.
    if(scroll.resolvedStyle.width<root.resolvedStyle.width*.60f||scroll.resolvedStyle.height<root.resolvedStyle.height*.25f)continue;
    n+=BindElement(scroll,b,p,false);
    n+=BindElement(scroll.contentViewport,b,p,true);
    n+=BindElement(scroll.contentContainer,b,p,false);
   }
   // This is a real root background (not a new layer), and can only be visible
   // in areas not occupied by opaque custom controls. Report separately.
   if(kind=="VRChat SDK")n+=BindElement(root,b,p,false);
   else if(kind=="Inspector"||n>0||root.childCount>0)n+=BindElement(root,b,p,true);
   if(kind=="VRChat SDK"){root.style.backgroundColor=Theme.Read(p.background,Color.black);root.style.color=Theme.Read(p.text,Color.white);}
   n+=TintChrome(root,p);
   return n;
  }
  static int BindSdk(EditorWindow w,Backdrop b,PanelStyle p){
   var root=w.rootVisualElement;if(root==null)return 0;
   int n=0;
   foreach(var e in root.Query<VisualElement>().ToList()){
    if(e is IMGUIContainer||e is Image||SeenElements.Contains(e))continue;
    var name=((e.name??"")+" "+string.Join(" ",e.GetClasses())).ToLowerInvariant();
    if(name.Contains("preview")||name.Contains("swatch")||name.Contains("progress")||name.Contains("selection"))continue;
    var bg=e.resolvedStyle.backgroundColor;
    if(bg.a<.1f&&!Elements.ContainsKey(e))continue;
    if(e.resolvedStyle.backgroundImage.texture!=null||e.resolvedStyle.backgroundImage.vectorImage!=null)continue;
    SeenElements.Add(e);if(!Elements.ContainsKey(e))Elements.Add(e,new ElementBinding(e));
    e.style.backgroundColor=Theme.Read(e is Button?p.button:name.Contains("tab")||name.Contains("header")?p.header:p.background,Color.black);
    n++;
   }
   return n;
  }
  static int TintChrome(VisualElement root,PanelStyle p){
   int count=0;
   foreach(var e in root.Query<VisualElement>().ToList()){
    if(e==root||SeenElements.Contains(e)||e is IMGUIContainer||e is Image)continue;
    var color=e.resolvedStyle.backgroundColor;
    if(!Elements.ContainsKey(e)&&(color.a<.85f||Mathf.Max(color.r,Mathf.Max(color.g,color.b))-Mathf.Min(color.r,Mathf.Min(color.g,color.b))>.035f))continue;
    if(!Elements.ContainsKey(e)&&(color.r<.05f||color.r>.85f))continue;
    if(e.resolvedStyle.backgroundImage.texture!=null||e.resolvedStyle.backgroundImage.vectorImage!=null)continue;
    string name=(e.name??"")+" "+string.Join(" ",e.GetClasses());
    name=name.ToLowerInvariant();
    if(name.Contains("preview")||name.Contains("swatch")||name.Contains("color-field")||name.Contains("progress")||name.Contains("selection"))continue;
    SeenElements.Add(e);if(!Elements.ContainsKey(e))Elements.Add(e,new ElementBinding(e));
    string palette=e is Button?p.button:name.Contains("scrollbar")||name.Contains("scroller")?p.scrollbar:name.Contains("input")||name.Contains("search")?p.search:name.Contains("toolbar")||name.Contains("header")||name.Contains("tab")?p.header:p.background;
    e.style.backgroundColor=Theme.Read(palette,Color.black);count++;
   }return count;
  }
  static int BindElement(VisualElement element,Backdrop b,PanelStyle p,bool painted){
   if(element==null)return 0;SeenElements.Add(element);
   if(!Elements.ContainsKey(element))Elements.Add(element,new ElementBinding(element));
   element.style.backgroundColor=painted?Theme.Read(p.background,Color.black):Color.clear;
   element.style.backgroundImage=painted?new StyleBackground(b.Texture):new StyleBackground(StyleKeyword.None);
   element.style.unityBackgroundImageTintColor=Color.white;
   element.style.unityBackgroundScaleMode=ScaleMode.StretchToFill;
   // Inherit text color where controls allow it; preserve local control styles.
   if(painted)element.style.color=Theme.Read(p.text,Color.white);
   return 1;
  }
  static void Prune(){
   foreach(var key in new List<object>(Trees.Keys))if(!SeenTrees.Contains(key)){Trees[key].Restore();Trees.Remove(key);}
   foreach(var key in new List<GUIStyle>(Native.Keys))if(!SeenNative.Contains(key)){Native[key].Restore();Native.Remove(key);}
   foreach(var key in new List<VisualElement>(Elements.Keys))if(!SeenElements.Contains(key)){Elements[key].Restore();Elements.Remove(key);}
   foreach(var key in new List<string>(Backdrops.Keys))if(!Visible.ContainsKey(key)){Backdrops[key].Dispose();Backdrops.Remove(key);}
  }
  internal static void Restore(){
   foreach(var b in Trees.Values)b.Restore();Trees.Clear();
   foreach(var b in Native.Values)b.Restore();Native.Clear();
   foreach(var b in Elements.Values)b.Restore();Elements.Clear();
   foreach(var b in Backdrops.Values)b.Dispose();Backdrops.Clear();
   Visible.Clear();Reports.Clear();applied=false;next=scanAt=0;
   UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
  }
  sealed class TreeBinding{
   readonly object tree;readonly PropertyInfo property;readonly GUIStyle original;internal readonly GUIStyle Clone;
   internal TreeBinding(object t,PropertyInfo p,GUIStyle o,GUIStyle clone){tree=t;property=p;original=o;Clone=clone;}
   internal void Restore(){try{if(ReferenceEquals(property.GetValue(tree,null),Clone))property.SetValue(tree,original,null);}catch{}}
  }
  sealed class NativeBinding{
   readonly GUIStyle style;readonly RectOffset border;readonly GUIStyleState[] states;readonly Texture2D[] original;readonly Texture2D[][] scaled;
   internal NativeBinding(GUIStyle style){this.style=style;border=new RectOffset(style.border.left,style.border.right,style.border.top,style.border.bottom);states=States(style);original=new Texture2D[states.Length];scaled=new Texture2D[states.Length][];for(int i=0;i<states.Length;i++){original[i]=states[i].background;scaled[i]=states[i].scaledBackgrounds;}style.border=new RectOffset(0,0,0,0);}
   internal void Restore(){try{style.border=border;}catch{}for(int i=0;i<states.Length;i++)try{states[i].background=original[i];states[i].scaledBackgrounds=scaled[i]??Array.Empty<Texture2D>();}catch{}}
  }
  sealed class ElementBinding{
   readonly VisualElement e;readonly StyleColor bg,tint,color;readonly StyleBackground image;readonly StyleEnum<ScaleMode> scale;
   internal ElementBinding(VisualElement element){e=element;bg=e.style.backgroundColor;tint=e.style.unityBackgroundImageTintColor;color=e.style.color;image=e.style.backgroundImage;scale=e.style.unityBackgroundScaleMode;}
   internal void Restore(){try{e.style.backgroundColor=bg;e.style.backgroundImage=image;e.style.unityBackgroundImageTintColor=tint;e.style.unityBackgroundScaleMode=scale;e.style.color=color;}catch{}}
  }
 }
}

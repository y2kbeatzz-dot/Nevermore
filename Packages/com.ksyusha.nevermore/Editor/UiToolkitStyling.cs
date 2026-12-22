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
  sealed class Surface {
   internal EditorWindow window; internal string kind; internal Rect region,canvas;
  }
  static readonly Dictionary<string,Surface> Surfaces=new Dictionary<string,Surface>();
  static readonly Dictionary<EditorWindow,Rect> WindowRects=new Dictionary<EditorWindow,Rect>();
  static readonly Dictionary<EditorWindow,Rect> Canvases=new Dictionary<EditorWindow,Rect>();
  static double sharedClock,lastClockTick;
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
    double elapsed=lastClockTick==0?0:Math.Max(0,Math.Min(.25,now-lastClockTick));lastClockTick=now;
    bool anyActive=false;foreach(var surface in Surfaces.Values)if(surface.window&&Animating(surface.kind)){anyActive=true;break;}
    if(anyActive)sharedClock+=elapsed;
    var dirtyWindows=new HashSet<EditorWindow>();
    foreach(var pair in Surfaces){
     var s=pair.Value;if(!s.window||!Backdrops.TryGetValue(pair.Key,out var backdrop))continue;
     var p=Workspace.For(s.kind);if(p==null||!p.enabled)continue;
     if(backdrop.Update(p,s.window,now,Animating(s.kind),s.region,s.canvas,sharedClock)){
      foreach(var element in Elements.Keys)if(element.style.backgroundImage.value.texture==backdrop.Texture)element.MarkDirtyRepaint();
      dirtyWindows.Add(s.window);
     }
    }
    foreach(var window in dirtyWindows)if(window)window.Repaint();
   }catch(Exception e){Restore();Status="Adapter suspended: "+e.GetType().Name+": "+e.Message;next=now+2;}
  }
  static bool IsVisible(EditorWindow w){
   try{var host=Member(w,"m_Parent");return host!=null&&ReferenceEquals(Member(host,"actualView"),w);}
   catch{return false;}
  }
  static bool Animating(string kind){
   if(EditorApplication.isCompiling||BuildPipeline.isBuildingPlayer)return false;
   if(kind=="Project folders")kind="Project";
   if(Store.Data.lowMemory||Store.Data.reducedMotion)return false;
   if(!Store.Data.pauseInactive)return true;
   var focus=EditorWindow.focusedWindow;var mouse=EditorWindow.mouseOverWindow;
   return (focus&&Workspace.WindowKind(focus.GetType())==kind)||(mouse&&Workspace.WindowKind(mouse.GetType())==kind);
  }
  static Rect Union(Rect a,Rect b)=>Rect.MinMaxRect(Mathf.Min(a.xMin,b.xMin),Mathf.Min(a.yMin,b.yMin),Mathf.Max(a.xMax,b.xMax),Mathf.Max(a.yMax,b.yMax));
  static object Container(EditorWindow w){
   try{return Member(Member(w,"m_Parent"),"window")??w;}catch{return w;}
  }
  static Rect ScreenRect(EditorWindow w){
   try{if(Member(Member(w,"m_Parent"),"screenPosition") is Rect r&&r.width>1&&r.height>1)return r;}catch{}
   return w.position;
  }
  static void CollectLayout(EditorWindow[] windows){
   WindowRects.Clear();Canvases.Clear();
   var groups=new Dictionary<object,Rect>();var owners=new Dictionary<EditorWindow,object>();
   foreach(var w in windows){
    if(!w||!IsVisible(w)||Workspace.WindowKind(w.GetType())==null)continue;
    var r=ScreenRect(w);if(r.width<=1||r.height<=1)continue;
    object owner=Container(w);owners[w]=owner;WindowRects[w]=r;
    groups[owner]=groups.TryGetValue(owner,out var bounds)?Union(bounds,r):r;
   }
   foreach(var pair in owners)Canvases[pair.Key]=groups[pair.Value];
  }
  static Rect LocalRegion(EditorWindow w,Rect local){
   var full=WindowRects.TryGetValue(w,out var r)?r:ScreenRect(w);
   if(local.width<=1||local.height<=1)return full;
   float x0=Mathf.Clamp(local.xMin,0,full.width),x1=Mathf.Clamp(local.xMax,0,full.width);
   float y0=Mathf.Clamp(local.yMin,0,full.height),y1=Mathf.Clamp(local.yMax,0,full.height);
   return x1-x0>1&&y1-y0>1?new Rect(full.x+x0,full.y+y0,x1-x0,y1-y0):full;
  }
  static Rect ProjectRegion(EditorWindow w,string field){
   try{if(Member(w,field) is Rect local)return LocalRegion(w,local);}catch{}
   return WindowRects.TryGetValue(w,out var r)?r:ScreenRect(w);
  }
  static Rect ElementRegion(EditorWindow w,VisualElement e,VisualElement root){
   var r=e.worldBound;var parent=root.worldBound;
   return LocalRegion(w,new Rect(r.x-parent.x,r.y-parent.y,r.width,r.height));
  }
  static Backdrop Get(string surface,string kind,EditorWindow w,Rect region,double now){
   string key=w.GetInstanceID()+"/"+surface;var full=WindowRects.TryGetValue(w,out var r)?r:ScreenRect(w);
   var p=Workspace.For(kind);
   var canvas=p.wallLayout=="Auto Cut"&&Canvases.TryGetValue(w,out var span)?span:full;
   Surfaces[key]=new Surface{window=w,kind=kind,region=region,canvas=canvas};
   if(!Backdrops.TryGetValue(key,out var b)){b=new Backdrop(kind+" "+surface);Backdrops.Add(key,b);}
   if(b.Update(p,w,now,Animating(kind),region,canvas,sharedClock))w.Repaint();
   return b;
  }
  internal static List<KeyValuePair<string,Rect>> LayoutPreview(){
   var result=new List<KeyValuePair<string,Rect>>();
   if(WindowRects.Count==0)return result;
   EditorWindow anchor=null;foreach(var w in WindowRects.Keys){if(!w)continue;if(anchor==null)anchor=w;if(Workspace.WindowKind(w.GetType())=="Project"){anchor=w;break;}}
   if(!anchor||!Canvases.TryGetValue(anchor,out var canvas))return result;
   foreach(var pair in WindowRects){
    if(!pair.Key||!Canvases.TryGetValue(pair.Key,out var bounds)||bounds!=canvas)continue;
    var r=pair.Value;
    result.Add(new KeyValuePair<string,Rect>(Workspace.WindowKind(pair.Key.GetType()),new Rect((r.x-canvas.x)/canvas.width,(r.y-canvas.y)/canvas.height,r.width/canvas.width,r.height/canvas.height)));
   }
   return result;
  }
  static void Scan(double now){
   Reports.Clear();Surfaces.Clear();SeenTrees.Clear();SeenNative.Clear();SeenElements.Clear();
   var windows=Resources.FindObjectsOfTypeAll<EditorWindow>();CollectLayout(windows);ProjectLabels.BeginScan();
   foreach(var w in windows){
    if(!w||!WindowRects.TryGetValue(w,out var region))continue;
    string kind=Workspace.WindowKind(w.GetType());if(kind==null||kind=="Scene"||kind=="Game Controls")continue;
    var p=Workspace.For(kind);if(p==null||!p.enabled)continue;
    try{
     bool fresh=!Backdrops.ContainsKey(w.GetInstanceID()+"/panel");var b=Get("panel",kind,w,region,now);int attached=0;
     if(Store.Data.scopedIMGUI){
      if(kind=="Hierarchy")attached+=BindTree(Member(Member(w,"m_SceneHierarchy"),"m_TreeView"),b);
      if(kind=="Project"){
       var folderTree=Member(w,"m_FolderTree");var assetTree=Member(w,"m_AssetTree");
       if(folderTree!=null||assetTree!=null){
        var treeBackground=Get("project-tree",folderTree!=null?"Project folders":kind,w,ProjectRegion(w,"m_TreeViewRect"),now);
        attached+=BindTree(folderTree,treeBackground);attached+=BindTree(assetTree,treeBackground);
       }
       var listBackground=Get("project-assets",kind,w,ProjectRegion(w,"m_ListAreaRect"),now);
       attached+=BindNative(StaticStyle("UnityEditor.ObjectListArea","Styles","iconAreaBg"),listBackground);
      }
      if(kind=="Console")attached+=BindNative(StaticStyle("UnityEditor.ConsoleWindow","Constants","Box"),b);
     }
     if(kind=="Project")ProjectLabels.Bind(p);
     if(kind=="Inspector"||kind=="Package Manager"||kind=="VRChat SDK"||kind=="Animator"||kind=="Animation"||kind=="Hierarchy"||kind=="Project"||kind=="Console")
      attached+=BindToolkit(w,kind,b,p,now);
     if(kind=="VRChat SDK" && !(w is RavenWindow))attached+=BindSdk(w,b,p);
     if(attached>0&&fresh)w.Repaint();
     Reports.Add(kind+": "+attached+" backdrop target(s) • "+(p.wallLayout=="Auto Cut"?"Auto Cut":"Per panel")+(attached==0?" — no compatible visible background surface found.":""));
    }catch(Exception ex){Reports.Add(kind+": "+ex.GetType().Name+": "+ex.Message);}
   }
   ProjectLabels.EndScan();Prune();
   applied=Trees.Count+Native.Count+Elements.Count>0;
   Status="Native trees: "+Trees.Count+" • Native backgrounds: "+Native.Count+" • UI Toolkit surfaces: "+Elements.Count+" • Project label styles: "+ProjectLabels.Count+" • Wallpaper slices: "+Surfaces.Count;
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
   if(style==null||SeenNative.Contains(style))return 0;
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
  static int BindToolkit(EditorWindow w,string kind,Backdrop b,PanelStyle p,double now){
   var root=w.rootVisualElement;if(root==null||root.panel==null)return 0;
   if(!Elements.ContainsKey(root))Elements.Add(root,new ElementBinding(root));
   Elements[root].Track(w);
   // Raven owns its IMGUI child. Only paint the parent behind it.
   if(w is RavenWindow)return BindElement(root,b,p,true);
   if(p.textSize>0)root.style.fontSize=Mathf.Clamp(p.textSize,9,24);
   if(p.boldLabels)root.style.unityFontStyleAndWeight=FontStyle.Bold;
   if(!string.IsNullOrEmpty(p.fontGuid)){
    var font=AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(p.fontGuid));
    if(font)root.style.unityFont=font;
   }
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
   int viewportIndex=0;
   foreach(var scroll in scrolls){
    if(scroll==null||scroll.contentViewport==null)continue;
    // Do not theme tiny nested property arrays, dropdowns or side menus.
    if(scroll.resolvedStyle.width<root.resolvedStyle.width*.60f||scroll.resolvedStyle.height<root.resolvedStyle.height*.25f)continue;
    n+=BindElement(scroll,b,p,false);
    var viewport=viewportIndex<3?Get("viewport-"+(viewportIndex++),kind,w,ElementRegion(w,scroll.contentViewport,root),now):b;
    n+=BindElement(scroll.contentViewport,viewport,p,true);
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
    if(name.Contains("error")||name.Contains("warning")||name.Contains("help-box"))continue;
    Chrome(e,p,e is Button?p.button:name.Contains("tab")||name.Contains("header")?p.header:p.background);
    n++;
   }
   return n;
  }
  static void Chrome(VisualElement e,PanelStyle p,string palette){
   var tint=Theme.Read(palette,Color.black);
   tint.a=1-Mathf.Clamp(p.glass,0,.8f);
   e.style.backgroundColor=tint;
   if(p.rounding>0&&e is Button){
    float r=Mathf.Clamp(p.rounding,0,16);
    e.style.borderTopLeftRadius=r;e.style.borderTopRightRadius=r;
    e.style.borderBottomLeftRadius=r;e.style.borderBottomRightRadius=r;
   }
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
    Chrome(e,p,palette);count++;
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
   foreach(var key in new List<string>(Backdrops.Keys))if(!Surfaces.ContainsKey(key)){Backdrops[key].Dispose();Backdrops.Remove(key);}
  }
  internal static void Restore(){
   ProjectLabels.Restore();
   foreach(var b in Trees.Values)b.Restore();Trees.Clear();
   foreach(var b in Native.Values)b.Restore();Native.Clear();
   foreach(var b in Elements.Values)b.Restore();Elements.Clear();
   foreach(var b in Backdrops.Values)b.Dispose();Backdrops.Clear();
   Surfaces.Clear();WindowRects.Clear();Canvases.Clear();Reports.Clear();applied=false;next=scanAt=lastClockTick=0;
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
   readonly StyleFont oldFont;
   readonly StyleEnum<FontStyle> weight;
   readonly StyleLength size,tl,tr,bl,br;
   EditorWindow owner;
   void Move(MouseMoveEvent evt){if(owner)PanelEffects.Pointer(owner,evt.mousePosition);}
   internal void Track(EditorWindow w){
    if(owner)return;
    owner=w;e.RegisterCallback<MouseMoveEvent>(Move,TrickleDown.TrickleDown);
   }
   internal ElementBinding(VisualElement element){e=element;
    oldFont=e.style.unityFont;weight=e.style.unityFontStyleAndWeight;size=e.style.fontSize;
    tl=e.style.borderTopLeftRadius;tr=e.style.borderTopRightRadius;
    bl=e.style.borderBottomLeftRadius;br=e.style.borderBottomRightRadius;
    bg=e.style.backgroundColor;tint=e.style.unityBackgroundImageTintColor;color=e.style.color;image=e.style.backgroundImage;scale=e.style.unityBackgroundScaleMode;}
   internal void Restore(){try{
    if(!ReferenceEquals(owner,null)){e.UnregisterCallback<MouseMoveEvent>(Move,TrickleDown.TrickleDown);PanelEffects.Forget(owner);}
    e.style.unityFont=oldFont;e.style.unityFontStyleAndWeight=weight;e.style.fontSize=size;
    e.style.borderTopLeftRadius=tl;e.style.borderTopRightRadius=tr;
    e.style.borderBottomLeftRadius=bl;e.style.borderBottomRightRadius=br;
    e.style.backgroundColor=bg;e.style.backgroundImage=image;e.style.unityBackgroundImageTintColor=tint;e.style.unityBackgroundScaleMode=scale;e.style.color=color;}catch{}}
  }
 }
}

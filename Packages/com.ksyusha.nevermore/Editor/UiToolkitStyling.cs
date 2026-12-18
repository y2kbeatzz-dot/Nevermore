using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
namespace Nevermore {
 // UI Toolkit panel adapter. Changes actual child surfaces, not only the editor root.
 // IMGUI uses a separate, scoped handler. No installed Unity files are changed.
 [InitializeOnLoad] internal static class UiToolkitStyling {
  sealed class Snapshot {
   internal readonly VisualElement element;
   readonly StyleColor background,color,bottom,top,left,right,tint;readonly StyleBackground image;readonly StyleFloat bottomWidth;internal EventCallback<MouseEnterEvent> enter;internal EventCallback<MouseLeaveEvent> leave;
   internal Snapshot(VisualElement e){element=e;var s=e.style;background=s.backgroundColor;color=s.color;bottom=s.borderBottomColor;top=s.borderTopColor;left=s.borderLeftColor;right=s.borderRightColor;image=s.backgroundImage;tint=s.unityBackgroundImageTintColor;bottomWidth=s.borderBottomWidth;}
   internal void Restore(){if(enter!=null)element.UnregisterCallback(enter);if(leave!=null)element.UnregisterCallback(leave);var s=element.style;s.backgroundColor=background;s.color=color;s.borderBottomColor=bottom;s.borderTopColor=top;s.borderLeftColor=left;s.borderRightColor=right;s.backgroundImage=image;s.unityBackgroundImageTintColor=tint;s.borderBottomWidth=bottomWidth;}
  }
  sealed class WindowState {
   internal EditorWindow window;internal VisualElement root,backdrop,effects;internal PanelStyle style;internal string kind;
   internal Dictionary<VisualElement,Snapshot> touched=new Dictionary<VisualElement,Snapshot>();
   internal Dictionary<IMGUIContainer,Action> wraps=new Dictionary<IMGUIContainer,Action>();
   internal Dictionary<IMGUIContainer,Action> installed=new Dictionary<IMGUIContainer,Action>();
   internal EventCallback<MouseMoveEvent> pointer;
   internal int surfaces,controls;internal bool hasIMGUI;internal Texture2D currentWall;
  }
  static readonly Dictionary<int,WindowState> Windows=new Dictionary<int,WindowState>();
  static readonly string[] Structural={"content-container","content-viewport","scroll-view","tree-view","treeview","list-view","listview","background","inspector","viewport","panel","root","hierarchy","project-browser","console","split-view","splitview","editor-window","content"};
  static double nextScan,nextFrame;static bool enabled;
  internal static string Status{get;private set;}="Waiting for workspace scan.";
  internal static string Details(){
   var b=new System.Text.StringBuilder(Status);foreach(var w in Windows.Values)b.Append("\n").Append(w.kind).Append(": ").Append(w.surfaces).Append(" structural surfaces, ").Append(w.controls).Append(" controls, ").Append(w.wraps.Count).Append(" IMGUI handlers; background ").Append(w.currentWall?"loaded":"not loaded");return b.ToString();
  }
  static UiToolkitStyling(){Store.Changed+=Refresh;AssemblyReloadEvents.beforeAssemblyReload+=Shutdown;EditorApplication.quitting+=Shutdown;EditorApplication.update+=Tick;}
  internal static bool Compatible=>Application.unityVersion.StartsWith("2022.3.",StringComparison.Ordinal);
  static bool Active=>Store.Data.enabled&&Store.Data.workspaceStyling;
  static bool Animate=>!Store.Data.lowMemory&&!Store.Data.reducedMotion&&(!Store.Data.pausePlay||!EditorApplication.isPlayingOrWillChangePlaymode)&&!BuildPipeline.isBuildingPlayer;
  static void Refresh(){Restore();nextScan=0;EditorApplication.delayCall+=()=>{if(Active)Tick();};}
  static void Tick(){
   if(!Active||BuildPipeline.isBuildingPlayer||(Store.Data.pausePlay&&EditorApplication.isPlayingOrWillChangePlaymode)){if(enabled)Restore();return;}
   enabled=true;double now=EditorApplication.timeSinceStartup;
   if(now>=nextScan){nextScan=now+1.2;try{Scan();}catch(Exception e){Status="Workspace scan failed: "+e.Message;Debug.LogWarning("Nevermore "+Status);}}
   int fps=Mathf.Clamp(Store.Data.animationFPS,1,30);if(now<nextFrame)return;nextFrame=now+1.0/fps;
   foreach(var state in Windows.Values){
    if(!state.window||state.root.panel==null)continue;
    bool animate=Animate&&(!Store.Data.pauseInactive||EditorWindow.focusedWindow==state.window||EditorWindow.mouseOverWindow==state.window);
    UpdateWallpaper(state,now,animate);
    bool moving=animate&&state.style.effectsEnabled&&state.style.effect!="None";
    if(moving&&state.effects!=null)state.effects.MarkDirtyRepaint();
    if((moving||(animate&&state.currentWall))&&state.wraps.Count>0)state.window.Repaint();
   }
  }
  static void Scan(){
   int surfaces=0,controls=0,handlers=0;
   var alive=new HashSet<int>();
   foreach(var window in Resources.FindObjectsOfTypeAll<EditorWindow>()){
    if(!window)continue;string kind=Workspace.WindowKind(window.GetType());if(kind==null)continue;
    var profile=Workspace.For(kind);var root=window.rootVisualElement;if(profile==null||!profile.enabled||root==null||root.panel==null||root.resolvedStyle.display==DisplayStyle.None)continue;
    int id=window.GetInstanceID();alive.Add(id);
    if(!Windows.TryGetValue(id,out var state)||state.root!=root){
     if(state!=null)RestoreWindow(state);
     state=new WindowState{window=window,root=root,style=profile,kind=kind};Windows[id]=state;
     CreateBackdrop(state);
    }
    state.style=profile;ScanSurface(state);WrapIMGUI(state);
    surfaces+=state.surfaces;controls+=state.controls;handlers+=state.wraps.Count;
   }
   var dead=new List<int>();foreach(var pair in Windows)if(!alive.Contains(pair.Key)){RestoreWindow(pair.Value);dead.Add(pair.Key);}foreach(int id in dead)Windows.Remove(id);
   Status="Attached to "+Windows.Count+" actual editor windows; "+surfaces+" structural surfaces, "+controls+" controls; "+handlers+" scoped IMGUI handlers.";
  }
  static void CreateBackdrop(WindowState state){
   var layer=new VisualElement{name="nevermore-wallpaper",pickingMode=PickingMode.Ignore};layer.style.position=Position.Absolute;layer.style.left=0;layer.style.right=0;layer.style.top=0;layer.style.bottom=0;layer.style.overflow=Overflow.Hidden;
   state.root.Insert(0,layer);state.backdrop=layer;
   var fx=new VisualElement{name="nevermore-effects",pickingMode=PickingMode.Ignore};fx.style.position=Position.Absolute;fx.style.left=0;fx.style.right=0;fx.style.top=0;fx.style.bottom=0;fx.generateVisualContent+=ctx=>PanelEffects.DrawToolkit(ctx,fx,state.style,state.window);
   // Keep effects below controls, above wallpaper. They do not receive clicks.
   state.root.Insert(1,fx);state.effects=fx;
   state.pointer=e=>PanelEffects.Pointer(state.window,e.localMousePosition);state.root.RegisterCallback(state.pointer,TrickleDown.TrickleDown);
  }
  static void SnapshotOnce(WindowState state,VisualElement e){if(!state.touched.ContainsKey(e))state.touched.Add(e,new Snapshot(e));}
  static Color Read(string raw,Color fallback)=>Theme.Read(raw,fallback);
  static string Identification(VisualElement e){return (e.name+" "+e.GetType().Name+" "+string.Join(" ",e.GetClasses())).ToLowerInvariant();}
  static bool HasAny(string s,string[] match){foreach(var m in match)if(s.Contains(m))return true;return false;}
  static void ScanSurface(WindowState state){
   var style=state.style;var root=state.root;var bg=Read(style.background,new Color(.08f,.06f,.1f));var text=Read(style.text,Color.white);
   bg.a=Mathf.Clamp01(style.opacity);
   bool wallpaper=style.wallpaperEnabled&&!string.IsNullOrEmpty(style.wallpaper);
   bool behind=wallpaper||style.gradientOpacity>0||(style.effectsEnabled&&style.effect!="None");
   SnapshotOnce(state,root);root.style.backgroundColor=bg;root.style.color=text;state.surfaces=1;state.controls=0;
   var elements=root.Query<VisualElement>().ToList();
   int count=0;foreach(var e in elements){
    if(e==root||e==state.backdrop||e==state.effects||(e.name??"").StartsWith("nevermore-",StringComparison.Ordinal))continue;
    if(++count>5000)break;
    if(e.panel==null||e.resolvedStyle.display==DisplayStyle.None)continue;
    string name=Identification(e);var bounds=e.worldBound;
    bool tool=e is Toolbar||e is ToolbarButton||e is ToolbarMenu||name.Contains("toolbar");
    bool input=e is TextField||name.Contains("text-input")||name.Contains("search-field")||name.Contains("searchfield");
    bool tab=name.Contains("tab")&&(name.Contains("label")||name.Contains("button")||name.Contains("tab__"));
    bool isButton=e is Button||e is ToolbarMenu||name.Contains("button");
    bool row=name.Contains("item")&&(name.Contains("tree")||name.Contains("list"));bool selected=name.Contains("selected")||name.Contains("checked");
    bool header=name.Contains("header")||name.Contains("titlebar")||name.Contains("foldout__toggle");bool separator=name.Contains("separator")||name.Contains("divider");
    bool scroll=name.Contains("scroller")||name.Contains("scrollbar")||name.Contains("unity-slider__dragger");
    bool structural=HasAny(name,Structural)&&bounds.width>=Mathf.Max(80,root.worldBound.width*.35f)&&bounds.height>=Mathf.Max(35,root.worldBound.height*.12f);
    bool nonChrome=state.kind=="Scene"||state.kind=="Game Controls"; // never paint camera/game pixels
    if(e is IMGUIContainer)continue;
    if(tool||input||tab||isButton||row||header||scroll||separator){
     SnapshotOnce(state,e);e.style.color=text;
     var toolStyle=tool?Workspace.For("Toolbar"):style;var c=separator?Read(style.separator,bg):tool?Read(toolStyle.header,bg):header?Read(style.header,bg):input?Read(style.search,bg):tab?Read(selected?style.activeTab:style.inactiveTab,bg):scroll?Read(style.scrollbar,bg):row?Read(selected?style.selection:style.hover,bg):Read(style.button,bg);
     if(row&&!selected)c.a=behind? .20f:.80f;e.style.backgroundColor=c;
     if((row||isButton||tool)&&!selected){var snapshot=state.touched[e];if(snapshot.enter==null){var normal=c;var hoverColor=Read(style.hover,bg);snapshot.enter=evt=>e.style.backgroundColor=hoverColor;snapshot.leave=evt=>e.style.backgroundColor=normal;e.RegisterCallback(snapshot.enter);e.RegisterCallback(snapshot.leave);}}
     e.style.borderBottomColor=Read(style.border,bg);e.style.borderTopColor=Read(style.border,bg);e.style.borderLeftColor=Read(style.border,bg);e.style.borderRightColor=Read(style.border,bg);state.controls++;
    }else if(structural&&!nonChrome){
     SnapshotOnce(state,e);e.style.backgroundColor=behind?Color.clear:bg;e.style.backgroundImage=new StyleBackground(StyleKeyword.None);e.style.color=text;state.surfaces++;
    }else if(e is Label||e is TextElement){SnapshotOnce(state,e);e.style.color=text;state.controls++;}
   }
   // UI Toolkit may recreate rows. Release snapshots for discarded elements.
   var removed=new List<VisualElement>();foreach(var pair in state.touched)if(pair.Key!=root&&pair.Key.panel==null){pair.Value.Restore();removed.Add(pair.Key);}foreach(var e in removed)state.touched.Remove(e);
  }
  static void UpdateWallpaper(WindowState state,double now,bool animate){
   if(state.backdrop==null)return;var p=state.style;
   if(state.kind=="Scene"||state.kind=="Game Controls"){state.backdrop.style.display=DisplayStyle.None;state.effects.style.display=DisplayStyle.None;return;}
   state.backdrop.style.display=DisplayStyle.Flex;
   Color baseColor=Read(p.background,Color.black),gradient=Read(p.gradient,baseColor);state.backdrop.style.backgroundColor=Color.Lerp(baseColor,gradient,Mathf.Clamp01(p.gradientOpacity));
   // An Image is inserted under actual window contents. Structural opaque children above it are made transparent.
   var image=state.backdrop.Q<Image>("nevermore-image");
   if(image==null){image=new Image{name="nevermore-image",pickingMode=PickingMode.Ignore};image.style.position=Position.Absolute;state.backdrop.Add(image);}
   var frame=MediaAssets.Frame(p,now,animate);
   if(frame!=state.currentWall){state.currentWall=frame;image.image=frame;}
   image.style.display=frame?DisplayStyle.Flex:DisplayStyle.None;
   image.scaleMode=p.fit=="Fit"?ScaleMode.ScaleToFit:p.fit=="Stretch"?ScaleMode.StretchToFill:ScaleMode.ScaleAndCrop;
   float zoom=Mathf.Clamp(p.wallZoom,1,3);image.style.width=Length.Percent(zoom*100);image.style.height=Length.Percent(zoom*100);image.style.left=Length.Percent((1-zoom)*Mathf.Clamp01(p.wallX)*100);image.style.top=Length.Percent((1-zoom)*Mathf.Clamp01(p.wallY)*100);image.style.opacity=Mathf.Clamp01(p.wallOpacity);
   image.style.rotate=new Rotate(new Angle(p.rotation,AngleUnit.Degree));
   state.effects.style.display=p.effectsEnabled&&p.effect!="None"?DisplayStyle.Flex:DisplayStyle.None;
  }
  static void WrapIMGUI(WindowState state){
   if(!Store.Data.scopedIMGUI||!Compatible)return;
   var containers=state.root.Query<IMGUIContainer>().ToList();containers.RemoveAll(c=>c.worldBound.width<state.root.worldBound.width*.55f||c.worldBound.height<state.root.worldBound.height*.2f);
   // Older native windows may place their IMGUI host beside the editor root. Restrict the
   // host lookup to the same window's actual HostView delegate, never a different tab.
   try{
    var parentField=typeof(EditorWindow).GetField("m_Parent",BindingFlags.Instance|BindingFlags.NonPublic);
    object host=parentField?.GetValue(state.window);
    if(host!=null){var actual=host.GetType().GetProperty("actualView",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
     if(actual!=null&&ReferenceEquals(actual.GetValue(host,null),state.window)&&state.root.panel!=null){
      foreach(var other in state.root.panel.visualTree.Query<IMGUIContainer>().ToList()){
       var handler=other.onGUIHandler;if(handler!=null&&ReferenceEquals(handler.Target,host)&&!containers.Contains(other))containers.Add(other);
      }
     }
    }
   }catch{}
   foreach(var c in containers){
    if(state.wraps.ContainsKey(c)||c.onGUIHandler==null)continue;
    Action original=c.onGUIHandler;
    Action wrapper=()=>ScopedIMGUI.Draw(original,state.style,state.kind,state.window);
    state.wraps[c]=original;state.installed[c]=wrapper;c.onGUIHandler=wrapper;
   }
  }
  static void RestoreWindow(WindowState state){
   foreach(var item in state.wraps)try{if(item.Key.onGUIHandler==state.installed[item.Key])item.Key.onGUIHandler=item.Value;}catch{}
   foreach(var item in state.touched.Values)try{item.Restore();}catch{}
   try{if(state.pointer!=null)state.root.UnregisterCallback(state.pointer,TrickleDown.TrickleDown);state.backdrop?.RemoveFromHierarchy();state.effects?.RemoveFromHierarchy();PanelEffects.Forget(state.window);}catch{}
   state.wraps.Clear();state.installed.Clear();state.touched.Clear();
  }
  static void Shutdown(){Restore();MediaAssets.Clear();}
  internal static void Restore(){
   foreach(var w in Windows.Values)RestoreWindow(w);Windows.Clear();enabled=false;ScopedIMGUI.Clear();Status="Workspace styles restored.";
  }
 }
}

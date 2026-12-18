using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace Nevermore {
 internal static class PanelEffects {
  internal struct Particle {internal Rect rect;internal string icon;internal Color tint;}
  static readonly Dictionary<int,List<Vector2>> Pointers=new Dictionary<int,List<Vector2>>();
  internal static void Pointer(EditorWindow window,Vector2 point){
   if(!window)return;int id=window.GetInstanceID();if(!Pointers.TryGetValue(id,out var path)){path=new List<Vector2>(16);Pointers[id]=path;}if(path.Count==0||Vector2.Distance(path[path.Count-1],point)>3){path.Add(point);if(path.Count>16)path.RemoveAt(0);}
  }
  internal static void Forget(EditorWindow w){if(w)Pointers.Remove(w.GetInstanceID());}
  static string Motif(string effect){
   switch(effect){case "Snow":return "Snowflake";case "Floating Hearts":return "Broken Heart";case "Rose Petals":return "Black Rose";case "Falling Skulls":return "Skull";case "Flying Bats":return "Bat";case "Floating Stars":case "Sparkles":return "Star";case "Floating Feathers":return "Feather";case "Purple Embers":return "Blood Drop";case "Cursor Trail":return "Star";default:return "";}
  }
  static bool Active(PanelStyle p,EditorWindow w)=>p.effectsEnabled&&p.effect!="None"&&!Store.Data.lowMemory&&!Store.Data.reducedMotion&&(!Store.Data.pauseInactive||EditorWindow.focusedWindow==w||EditorWindow.mouseOverWindow==w)&&(!Store.Data.pausePlay||!EditorApplication.isPlayingOrWillChangePlaymode)&&!BuildPipeline.isBuildingPlayer;
  internal static IEnumerable<Particle> Particles(Rect bounds,PanelStyle p,EditorWindow window,double? sampleTime=null,bool allowFrozen=false){
   if(!allowFrozen&&!Active(p,window))yield break;float time=(float)((sampleTime??EditorApplication.timeSinceStartup)%10000)*Mathf.Max(.1f,p.effectSpeed);Color tint=Theme.Read(p.effectColor,Theme.Read(p.accent,Color.magenta));tint.a=Mathf.Clamp01(p.effectOpacity);
   if(p.effect=="Cursor Trail"){if(window&&Pointers.TryGetValue(window.GetInstanceID(),out var path))for(int i=0;i<path.Count;i++){var c=tint;c.a*=i/(float)path.Count;float size=8*p.effectSize;yield return new Particle{rect=new Rect(path[i].x-size/2,path[i].y-size/2,size,size),icon="Star",tint=c};}yield break;}
   if(p.effect=="Animated Gradient"||p.effect=="RGB Lighting"||p.effect=="Glowing Border"){
    if(p.effect=="RGB Lighting")tint=Color.HSVToRGB(Mathf.Repeat(time*.12f,1),.8f,.9f);tint.a=Mathf.Clamp01(p.effectOpacity)*.45f;
    if(p.effect=="Glowing Border"||p.effect=="RGB Lighting"){float size=Mathf.Clamp(p.effectSize*2,1,12);yield return new Particle{rect=new Rect(bounds.x,bounds.y,bounds.width,size),tint=tint};yield return new Particle{rect=new Rect(bounds.x,bounds.yMax-size,bounds.width,size),tint=tint};yield return new Particle{rect=new Rect(bounds.x,bounds.y,size,bounds.height),tint=tint};yield return new Particle{rect=new Rect(bounds.xMax-size,bounds.y,size,bounds.height),tint=tint};}
    else {for(int i=0;i<12;i++){var c=tint;c.a*=.5f+.5f*Mathf.Sin(time+i*.5f);yield return new Particle{rect=new Rect(bounds.x,bounds.y+i*bounds.height/12,bounds.width,bounds.height/12+1),tint=c};}}yield break;
   }
   int density=Mathf.Clamp(p.density,1,50);string motif=Motif(p.effect);
   for(int i=0;i<density;i++){
    float seed=Mathf.Repeat(Mathf.Sin(i*91.73f+1.7f)*43758.55f,1),seed2=Mathf.Repeat(Mathf.Sin(i*17.13f+7)*9127.31f,1);
    bool rise=p.effect=="Fireflies"||p.effect=="Purple Embers"||p.effect=="Smoke"||p.effect=="Floating Hearts";
    float size=Mathf.Clamp((5+seed*8)*p.effectSize,2,30),speed=p.effect=="Rain"? .25f:p.effect=="Smoke"? .018f:.06f;
    float y=Mathf.Repeat(seed2+time*speed*(rise?-1:1)*(0.6f+seed),1)*bounds.height;
    float x=Mathf.Repeat(seed+Mathf.Sin(time*.8f+i)*.035f+time*Mathf.Sin(p.effectDirection*Mathf.Deg2Rad)*.035f,1)*bounds.width;
    if(p.effect=="Flying Bats"){x=Mathf.Repeat(seed+time*.09f,1)*bounds.width;y=(.25f+.12f*Mathf.Sin(time*2+i)+seed2*.45f)*bounds.height;}
    var c=tint;c.a*=.45f+seed*.55f;
    if(p.effect=="Rain")yield return new Particle{rect=new Rect(bounds.x+x,bounds.y+y,1.5f*Mathf.Max(1,p.effectSize),size*2.5f),tint=c};
    else if(p.effect=="Smoke"){c.a*=.18f;yield return new Particle{rect=new Rect(bounds.x+x,bounds.y+y,size*2,size*2),tint=c};}
    else yield return new Particle{rect=new Rect(bounds.x+x,bounds.y+y,size,size),icon=motif,tint=c};
   }
  }
  internal static void DrawIMGUI(Rect bounds,PanelStyle p,EditorWindow w){foreach(var item in Particles(bounds,p,w)){if(string.IsNullOrEmpty(item.icon))EditorGUI.DrawRect(item.rect,item.tint);else GUI.DrawTexture(item.rect,IconArt.Get(item.icon,item.tint),ScaleMode.ScaleToFit,true);}}
  internal static void DrawToolkit(MeshGenerationContext ctx,VisualElement element,PanelStyle p,EditorWindow w){
   foreach(var item in Particles(new Rect(0,0,element.contentRect.width,element.contentRect.height),p,w)){
    Texture2D tex=string.IsNullOrEmpty(item.icon)?null:IconArt.Get(item.icon,Color.white);var mesh=ctx.Allocate(4,6,tex);var uv=mesh.uvRegion;var r=item.rect;Color32 c=item.tint;
    mesh.SetNextVertex(new Vertex{position=new Vector3(r.x,r.y,Vertex.nearZ),tint=c,uv=new Vector2(uv.xMin,uv.yMax)});
    mesh.SetNextVertex(new Vertex{position=new Vector3(r.xMax,r.y,Vertex.nearZ),tint=c,uv=new Vector2(uv.xMax,uv.yMax)});
    mesh.SetNextVertex(new Vertex{position=new Vector3(r.xMax,r.yMax,Vertex.nearZ),tint=c,uv=new Vector2(uv.xMax,uv.yMin)});
    mesh.SetNextVertex(new Vertex{position=new Vector3(r.x,r.yMax,Vertex.nearZ),tint=c,uv=new Vector2(uv.xMin,uv.yMin)});
    mesh.SetNextIndex(0);mesh.SetNextIndex(1);mesh.SetNextIndex(2);mesh.SetNextIndex(2);mesh.SetNextIndex(3);mesh.SetNextIndex(0);
   }
  }
 }
}

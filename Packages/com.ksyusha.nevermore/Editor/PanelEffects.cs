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
  internal static Vector2 Offset(EditorWindow w){
   if(!Pointers.TryGetValue(w.GetInstanceID(),out var points)||points.Count==0)return Vector2.zero;
   var v=points[points.Count-1];var r=w.position;
   return new Vector2(Mathf.Clamp01(v.x/Mathf.Max(1,r.width))-.5f,.5f-Mathf.Clamp01(v.y/Mathf.Max(1,r.height)))*.04f;
  }
  internal static void Forget(EditorWindow w){if(w)Pointers.Remove(w.GetInstanceID());}
  static string Motif(string effect){
   switch(effect){case "Cherry Blossoms":return "Cherry Blossom";case "Falling Crosses":return "Gothic Cross";case "Blood Drops":return "Blood Drop";case "Ravens":return "Raven";case "Butterflies":return "Butterfly";case "Shooting Stars":return "Star";case "Music Notes":return "Audio";case "Snow":return "Snowflake";case "Floating Hearts":return "Broken Heart";case "Rose Petals":return "Black Rose";case "Falling Skulls":return "Skull";case "Flying Bats":return "Bat";case "Floating Stars":case "Sparkles":return "Star";case "Floating Feathers":return "Feather";case "Purple Embers":return "Blood Drop";case "Cursor Trail":return "Star";default:return "";}
  }
  static bool Active(PanelStyle p,EditorWindow w)=>p.effectsEnabled&&(p.effect!="None"||p.secondaryEffect!=null)&&!Store.Data.lowMemory&&!Store.Data.reducedMotion&&(!Store.Data.pauseInactive||EditorWindow.focusedWindow==w||EditorWindow.mouseOverWindow==w)&&(!Store.Data.pausePlay||!EditorApplication.isPlayingOrWillChangePlaymode)&&!BuildPipeline.isBuildingPlayer;
  internal static IEnumerable<Particle> Particles(Rect bounds,PanelStyle p,EditorWindow window,double? sampleTime=null,bool allowFrozen=false){
   if(!allowFrozen&&!Active(p,window))yield break;
   foreach(var part in Layer(bounds,window,sampleTime,p.effect,p.effectIcon,p.effectColor,p.accent,p.effectTintImage,p.density,p.effectSpeed,p.effectSize,p.effectOpacity,p.effectDirection))yield return part;
   var extra=p.secondaryEffect;
   if(extra!=null&&extra.effect!="None")foreach(var part in Layer(bounds,window,sampleTime,extra.effect,extra.icon,extra.color,p.accent,extra.tintImage,extra.density,extra.speed,extra.size,extra.opacity,extra.direction))yield return part;
  }
  static IEnumerable<Particle> Layer(Rect bounds,EditorWindow window,double? sampleTime,string effect,string effectIcon,string effectColor,string accent,bool tintImage,int densityValue,float speedMultiplier,float sizeMultiplier,float opacity,float direction){
   if(effect=="None")yield break;float time=(float)((sampleTime??EditorApplication.timeSinceStartup)%10000)*Mathf.Max(.1f,speedMultiplier);Color tint=Theme.Read(effectColor,Theme.Read(accent,Color.magenta));if(!string.IsNullOrEmpty(effectIcon)&&!tintImage)tint=Color.white;tint.a=Mathf.Clamp01(opacity);
   if(effect=="Cursor Trail"){if(window&&Pointers.TryGetValue(window.GetInstanceID(),out var path))for(int i=0;i<path.Count;i++){var c=tint;c.a*=i/(float)path.Count;float size=8*sizeMultiplier;yield return new Particle{rect=new Rect(path[i].x-size/2,path[i].y-size/2,size,size),icon="Star",tint=c};}yield break;}
   if(effect=="Animated Gradient"||effect=="RGB Lighting"||effect=="Glowing Border"){
    if(effect=="RGB Lighting")tint=Color.HSVToRGB(Mathf.Repeat(time*.12f,1),.8f,.9f);tint.a=Mathf.Clamp01(opacity)*.45f;
    if(effect=="Glowing Border"||effect=="RGB Lighting"){float size=Mathf.Clamp(sizeMultiplier*2,1,12);yield return new Particle{rect=new Rect(bounds.x,bounds.y,bounds.width,size),tint=tint};yield return new Particle{rect=new Rect(bounds.x,bounds.yMax-size,bounds.width,size),tint=tint};yield return new Particle{rect=new Rect(bounds.x,bounds.y,size,bounds.height),tint=tint};yield return new Particle{rect=new Rect(bounds.xMax-size,bounds.y,size,bounds.height),tint=tint};}
    else {for(int i=0;i<12;i++){var c=tint;c.a*=.5f+.5f*Mathf.Sin(time+i*.5f);yield return new Particle{rect=new Rect(bounds.x,bounds.y+i*bounds.height/12,bounds.width,bounds.height/12+1),tint=c};}}yield break;
   }
   int density=Mathf.Clamp(densityValue,1,50);string motif=string.IsNullOrEmpty(effectIcon)?Motif(effect):effectIcon;
   for(int i=0;i<density;i++){
    float seed=Mathf.Repeat(Mathf.Sin(i*91.73f+1.7f)*43758.55f,1),seed2=Mathf.Repeat(Mathf.Sin(i*17.13f+7)*9127.31f,1);
    bool rise=effect=="Fireflies"||effect=="Purple Embers"||effect=="Smoke"||effect=="Floating Hearts";
    float size=Mathf.Clamp((5+seed*8)*sizeMultiplier,2,30),speed=(effect=="Rain"||effect=="Rain Splash")? .25f:effect=="Smoke"? .018f:.06f;
    float y=Mathf.Repeat(seed2+time*speed*(rise?-1:1)*(0.6f+seed),1)*bounds.height;
    float x=Mathf.Repeat(seed+Mathf.Sin(time*.8f+i)*.035f+time*Mathf.Sin(direction*Mathf.Deg2Rad)*.035f,1)*bounds.width;
    if(effect=="Flying Bats"||effect=="Ravens"||effect=="Butterflies"){x=Mathf.Repeat(seed+time*.09f,1)*bounds.width;y=(.25f+.12f*Mathf.Sin(time*2+i)+seed2*.45f)*bounds.height;}
    var c=tint;c.a*=.45f+seed*.55f;
    if(effect=="Shooting Stars"){x=Mathf.Repeat(seed+time*.25f,1)*bounds.width;y=Mathf.Repeat(seed2+time*.25f,1)*bounds.height;}
    if(effect=="Rain Splash"&&y>bounds.height*.94f){
     yield return new Particle{rect=new Rect(x,bounds.height-3,size*1.5f,2),tint=c};continue;
    }
    if(effect=="Rain"||effect=="Rain Splash")yield return new Particle{rect=new Rect(bounds.x+x,bounds.y+y,1.5f*Mathf.Max(1,sizeMultiplier),size*2.5f),tint=c};
    else if(effect=="Smoke"||effect=="Fog"){c.a*=.18f;yield return new Particle{rect=new Rect(bounds.x+x,bounds.y+y,size*2,size*2),tint=c};}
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

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 // Bounded CPU compositing: no GPU readbacks, GUI events, camera changes or foreground quads.
 internal sealed class Backdrop {
  readonly int size;
  readonly Color32[] background,pixels;
  readonly Dictionary<string,Color32[]> masks=new Dictionary<string,Color32[]>();
  Texture2D frame;
  bool initialized;
  float aspectAt;
  WallpaperSlice.Region sampleAt;
  double clock,lastTick,paintAt;
  internal Texture2D Texture{get;}
  internal Backdrop(string kind){
   size=Store.Data.lowMemory?128:256;
   background=new Color32[size*size];pixels=new Color32[size*size];
   Texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Nevermore "+kind+" backdrop",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  }
  internal bool Update(PanelStyle p,EditorWindow window,double now,bool animate,Rect region,Rect canvas,double sharedClock){
   if(p==null)return false;
   double delta=lastTick==0?0:Math.Max(0,Math.Min(.25,now-lastTick));lastTick=now;
   if(animate)clock+=delta;
   bool auto=p.wallLayout=="Auto Cut";
   var wall=auto?Store.Data.globalStyle:p;
   var current=p.wallpaperEnabled?MediaAssets.Frame(wall,auto?sharedClock:clock,!Store.Data.lowMemory&&!Store.Data.reducedMotion):null;
   float cw=Mathf.Max(1,canvas.width),ch=Mathf.Max(1,canvas.height);
   float aspect=Mathf.Max(.1f,cw/ch);
   // Screen coordinates start at the top, but texture V coordinates start at the bottom.
   var sample=WallpaperSlice.Normalize(region.x,region.y,region.width,region.height,canvas.x,canvas.y,cw,ch);
   bool changed=!initialized||current!=frame||Mathf.Abs(aspect-aspectAt)>.004f||
    Mathf.Abs(sample.x-sampleAt.x)>.002f||Mathf.Abs(sample.y-sampleAt.y)>.002f||
    Mathf.Abs(sample.width-sampleAt.width)>.002f||Mathf.Abs(sample.height-sampleAt.height)>.002f;
   aspectAt=aspect;sampleAt=sample;
   bool particles=p.effectsEnabled&&p.effect!="None"&&p.effect!="Cursor Trail"&&!Store.Data.lowMemory&&!Store.Data.reducedMotion;
   if(!changed&&(!particles||!animate||now<paintAt))return false;
   paintAt=now+1.0/Mathf.Clamp(Store.Data.animationFPS,1,15);
   if(changed){frame=current;BuildBase(p,wall,sample,aspect);initialized=true;}
   Array.Copy(background,pixels,pixels.Length);
   if(particles)foreach(var part in PanelEffects.Particles(new Rect(0,0,Mathf.Max(1,region.width),Mathf.Max(1,region.height)),p,window,clock,true)){
    var r=part.rect;float sx=size/Mathf.Max(1,region.width),sy=size/Mathf.Max(1,region.height);
    // The foreach particle is a read-only value type; pass the scaled bounds separately.
    Paint(part,new Rect(r.x*sx,r.y*sy,r.width*sx,r.height*sy));
   }
   Texture.SetPixels32(pixels);Texture.Apply(false,false);return true;
  }
  void BuildBase(PanelStyle p,PanelStyle wall,WallpaperSlice.Region sample,float aspect){
   Color bg=Theme.Read(p.background,Color.black),gradient=Theme.Read(p.gradient,bg);
   // A background color remains opaque so Unity's native gray cannot show through the texture.
   bg=Color.Lerp(Theme.Read(p.header,bg),bg,Mathf.Clamp01(p.opacity));bg.a=1;gradient.a=1;
   Color32[] source=frame?MediaAssets.Pixels(frame):null;
   int sw=frame?frame.width:1,sh=frame?frame.height:1;
   float imageAspect=(float)sw/sh;
   float sx=1,sy=1;
   if(wall.fit=="Fit"){if(imageAspect>aspect)sy=imageAspect/aspect;else sx=aspect/imageAspect;}
   else if(wall.fit!="Stretch"){if(imageAspect>aspect)sx=aspect/imageAspect;else sy=imageAspect/aspect;}
   float zoom=Mathf.Clamp(wall.wallZoom,1,3),angle=-wall.rotation*Mathf.Deg2Rad,cs=Mathf.Cos(angle),sn=Mathf.Sin(angle);
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    float u=(x+.5f)/size,v=(y+.5f)/size;
    Color c=Color.Lerp(bg,gradient,(1-v)*Mathf.Clamp01(p.gradientOpacity));
    if(source!=null){
     float canvasU=WallpaperSlice.U(sample,u),canvasV=WallpaperSlice.V(sample,v);
     float ax=(canvasU-.5f)*aspect,ay=canvasV-.5f;
     float rx=(ax*cs-ay*sn)/aspect,ry=ax*sn+ay*cs;
     float fx=(rx+(Mathf.Clamp01(wall.wallX)-.5f)*(zoom-1))*sx/zoom+.5f;
     float fy=(ry+(.5f-Mathf.Clamp01(wall.wallY))*(zoom-1))*sy/zoom+.5f;
     if(fx>=0&&fx<=1&&fy>=0&&fy<=1){
      Color wallpaper=source[Mathf.Clamp((int)(fy*sh),0,sh-1)*sw+Mathf.Clamp((int)(fx*sw),0,sw-1)];
      c=Color.Lerp(c,wallpaper,wallpaper.a*Mathf.Clamp01(p.wallOpacity));
     }
    }
    c.a=1;background[y*size+x]=c;
   }
  }
  void Paint(PanelEffects.Particle part,Rect r){
   int x0=Mathf.Max(0,Mathf.FloorToInt(r.xMin)),x1=Mathf.Min(size,Mathf.CeilToInt(r.xMax));
   int y0=Mathf.Max(0,Mathf.FloorToInt(r.yMin)),y1=Mathf.Min(size,Mathf.CeilToInt(r.yMax));
   Color32[] mask=null;int width=0;
   if(!string.IsNullOrEmpty(part.icon)){
    if(!masks.TryGetValue(part.icon,out mask)){
     var tex=IconArt.Get(part.icon,Color.white);
     if(tex){mask=tex.GetPixels32();masks[part.icon]=mask;}
    }
    if(mask!=null)width=Mathf.RoundToInt(Mathf.Sqrt(mask.Length));
   }
   if(r.width<=0||r.height<=0)return;
   for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
    float alpha=part.tint.a;
    if(width>0){int ix=Mathf.Clamp((int)((x-r.xMin)/r.width*width),0,width-1),iy=Mathf.Clamp((int)((1-(y-r.yMin)/r.height)*width),0,width-1);alpha*=mask[iy*width+ix].a/255f;}
    int index=(size-1-y)*size+x;Color c=Color.Lerp(pixels[index],part.tint,Mathf.Clamp01(alpha));c.a=1;pixels[index]=c;
   }
  }
  internal void Dispose(){if(Texture)UnityEngine.Object.DestroyImmediate(Texture);masks.Clear();}
 }
}

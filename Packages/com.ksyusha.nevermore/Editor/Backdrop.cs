using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 // Bounded CPU compositing: no GPU readbacks, GUI events, camera changes or foreground quads.
 internal sealed class Backdrop {
  readonly int size;
  readonly Color32[] background,pixels;
  sealed class Mask {internal Color32[] pixels;internal int width,height;}
  readonly Dictionary<string,Mask> masks=new Dictionary<string,Mask>();
  Texture2D frame,overlay;
  PanelStyle overlayStyle;
  Vector2 offset;
  bool focused;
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
   if(!string.IsNullOrEmpty(wall.overlay)&&overlayStyle==null)
    overlayStyle=new PanelStyle{wallpaper=wall.overlay,wallpaperEnabled=true};
   Texture2D layer=p.wallpaperEnabled&&overlayStyle!=null?MediaAssets.Frame(overlayStyle,clock,false):null;
   bool active=EditorWindow.focusedWindow==window||EditorWindow.mouseOverWindow==window;
   Vector2 shift=Vector2.zero;
   if(wall.parallax&&!auto&&animate&&window&&EditorWindow.mouseOverWindow==window){

    // Use the latest pointer sample captured by this window.
    shift=PanelEffects.Offset(window);
   }
   bool changed=layer!=overlay||shift!=offset||(focused!=active&&p.dimInactive>0)||!initialized||current!=frame||Mathf.Abs(aspect-aspectAt)>.004f||
    Mathf.Abs(sample.x-sampleAt.x)>.002f||Mathf.Abs(sample.y-sampleAt.y)>.002f||
    Mathf.Abs(sample.width-sampleAt.width)>.002f||Mathf.Abs(sample.height-sampleAt.height)>.002f;
   focused=active;offset=shift;overlay=layer;aspectAt=aspect;sampleAt=sample;
   bool particles=p.effectsEnabled&&(p.effect!="None"||p.secondaryEffect!=null)&&!Store.Data.lowMemory&&!Store.Data.reducedMotion;
   if(!changed&&(!particles||!animate||now<paintAt))return false;
   paintAt=now+1.0/Mathf.Clamp(Store.Data.animationFPS,1,15);
   if(changed){frame=current;BuildBase(p,wall,sample,aspect,cw,ch);initialized=true;}
   Array.Copy(background,pixels,pixels.Length);
   if(particles)foreach(var part in PanelEffects.Particles(new Rect(0,0,Mathf.Max(1,region.width),Mathf.Max(1,region.height)),p,window,clock,true)){
    var r=part.rect;float sx=size/Mathf.Max(1,region.width),sy=size/Mathf.Max(1,region.height);
    // The foreach particle is a read-only value type; pass the scaled bounds separately.
    Paint(part,new Rect(r.x*sx,r.y*sy,r.width*sx,r.height*sy));
   }
   Texture.SetPixels32(pixels);Texture.Apply(false,false);return true;
  }
  void BuildBase(PanelStyle p,PanelStyle wall,WallpaperSlice.Region sample,float aspect,float cw,float ch){
   Color bg=Theme.Read(p.background,Color.black),gradient=Theme.Read(p.gradient,bg);
   // A background color remains opaque so Unity's native gray cannot show through the texture.
   bg=Color.Lerp(Theme.Read(p.header,bg),bg,Mathf.Clamp01(p.opacity));bg.a=1;gradient.a=1;
   Color32[] source=frame?MediaAssets.Pixels(frame):null;
   int sw=frame?frame.width:1,sh=frame?frame.height:1;
   var top=overlay?overlay.GetPixels32():null;
   int tw=overlay?overlay.width:1,th=overlay?overlay.height:1;
   float ratio=(float)tw/th/aspect;
   Color glow=Theme.Read(p.accent,Color.white);
   float imageAspect=(float)sw/sh;
   float sx=1,sy=1;
   if(wall.fit=="Fit"){if(imageAspect>aspect)sy=imageAspect/aspect;else sx=aspect/imageAspect;}
   else if(wall.fit!="Stretch"){if(imageAspect>aspect)sx=aspect/imageAspect;else sy=imageAspect/aspect;}
   float zoom=Mathf.Clamp(wall.wallZoom,.1f,3),angle=-wall.rotation*Mathf.Deg2Rad,cs=Mathf.Cos(angle),sn=Mathf.Sin(angle);
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    float u=(x+.5f)/size,v=(y+.5f)/size;
    Color c=Color.Lerp(bg,gradient,(1-v)*Mathf.Clamp01(p.gradientOpacity));
    if(source!=null){
     float canvasU=WallpaperSlice.U(sample,u),canvasV=WallpaperSlice.V(sample,v);
     float ax=(canvasU-.5f)*aspect,ay=canvasV-.5f;
     float rx=(ax*cs-ay*sn)/aspect,ry=ax*sn+ay*cs;
     float fx=rx*sx/zoom+.5f+(Mathf.Clamp01(wall.wallX)-.5f)*(1-sx/zoom);
     float fy=ry*sy/zoom+.5f+(.5f-Mathf.Clamp01(wall.wallY))*(1-sy/zoom);
     if(wall.fit=="Tile"){
      float tileW=Mathf.Max(24,Mathf.Min(sw,256)*zoom),tileH=Mathf.Max(24,tileW/imageAspect);
      fx=Mathf.Repeat(rx*cw/tileW+wall.wallX,1);fy=Mathf.Repeat(ry*ch/tileH+1-wall.wallY,1);
     }
     fx+=offset.x;fy+=offset.y;if(wall.wallFlipX)fx=1-fx;if(wall.wallFlipY)fy=1-fy;
     if(fx>=0&&fx<=1&&fy>=0&&fy<=1){
      Color wallpaper=source[Mathf.Clamp((int)(fy*sh),0,sh-1)*sw+Mathf.Clamp((int)(fx*sw),0,sw-1)];
      c=Color.Lerp(c,wallpaper,wallpaper.a*Mathf.Clamp01(p.wallOpacity));
     }
    }
    if(top!=null){
     float tx=(WallpaperSlice.U(sample,u)-.5f)/Mathf.Max(1,ratio)+.5f;
     float ty=(WallpaperSlice.V(sample,v)-.5f)*Mathf.Min(1,ratio)+.5f;
     Color over=top[Mathf.Clamp((int)(ty*th),0,th-1)*tw+Mathf.Clamp((int)(tx*tw),0,tw-1)];
     c=Color.Lerp(c,over,over.a*wall.overlayOpacity);
    }
    if(p.edgeGlow>0){
     float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
     c=Color.Lerp(c,glow,p.edgeGlow*Mathf.Exp(-edge*45));
    }
    if(!focused)c=Color.Lerp(c,Color.black,p.dimInactive);
    c.a=1;background[y*size+x]=c;
   }
  }
  void Paint(PanelEffects.Particle part,Rect r){
   int x0=Mathf.Max(0,Mathf.FloorToInt(r.xMin)),x1=Mathf.Min(size,Mathf.CeilToInt(r.xMax));
   int y0=Mathf.Max(0,Mathf.FloorToInt(r.yMin)),y1=Mathf.Min(size,Mathf.CeilToInt(r.yMax));
   Mask mask=null;
   if(!string.IsNullOrEmpty(part.icon)){
    if(!masks.TryGetValue(part.icon,out mask)){
     var tex=IconArt.Get(part.icon,Color.white);
     if(tex){mask=new Mask{pixels=tex.GetPixels32(),width=tex.width,height=tex.height};masks[part.icon]=mask;}
    }
   }
   if(r.width<=0||r.height<=0)return;
   for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
    float alpha=part.tint.a;Color tint=part.tint;
    if(mask!=null){int ix=Mathf.Clamp((int)((x-r.xMin)/r.width*mask.width),0,mask.width-1),iy=Mathf.Clamp((int)((1-(y-r.yMin)/r.height)*mask.height),0,mask.height-1);Color sampleColor=mask.pixels[iy*mask.width+ix];alpha*=sampleColor.a;tint*=sampleColor;}
    int index=(size-1-y)*size+x;Color c=Color.Lerp(pixels[index],tint,Mathf.Clamp01(alpha));c.a=1;pixels[index]=c;
   }
  }
  internal void Dispose(){if(Texture)UnityEngine.Object.DestroyImmediate(Texture);masks.Clear();}
 }
}

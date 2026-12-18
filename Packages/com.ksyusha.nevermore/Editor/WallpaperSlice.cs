using System;

namespace Nevermore {
 // Pure layout math, shared by the actual texture compositor and packaging regression tests.
 internal static class WallpaperSlice {
  internal struct Region {
   internal float x,y,width,height;
  }
  internal static Region Normalize(float x,float y,float width,float height,float canvasX,float canvasY,float canvasWidth,float canvasHeight){
   float w=Math.Max(1f,canvasWidth),h=Math.Max(1f,canvasHeight);
   // Unity editor coordinates are top-origin; Texture2D UVs are bottom-origin.
   return new Region{x=(x-canvasX)/w,y=1f-(y+height-canvasY)/h,width=width/w,height=height/h};
  }
  internal static float U(Region r,float localU)=>r.x+localU*r.width;
  internal static float V(Region r,float localV)=>r.y+localV*r.height;
 }
}

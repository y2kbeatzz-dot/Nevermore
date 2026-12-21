using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Nevermore {
 internal static class MediaAssets {
  static readonly Dictionary<string,Texture2D> Icons=new Dictionary<string,Texture2D>();
  static readonly Dictionary<string,Clip> Clips=new Dictionary<string,Clip>();
  static Texture2D sampledFrame; static Color32[] sampledPixels;
  internal static Color32[] Pixels(Texture2D frame){if(sampledFrame!=frame||sampledPixels==null){sampledFrame=frame;sampledPixels=frame.GetPixels32();}return sampledPixels;}
  internal static string Root=>Path.Combine(Store.Root,"Media");
  internal static string IconDir=>Path.Combine(Root,"Icons");
  internal static string WallDir=>Path.Combine(Root,"Wallpapers");
  internal static string[] IconNames(){
   if(!Directory.Exists(IconDir))return Array.Empty<string>();
   return Directory.GetFiles(IconDir).Where(Image).Select(x=>"Custom:"+Path.GetFileName(x)).OrderBy(x=>x).ToArray();
  }
  static bool Image(string path){string ext=Path.GetExtension(path).ToLowerInvariant();return ext==".png"||ext==".jpg"||ext==".jpeg";}
  static bool Allowed(string path)=>Image(path)||Path.GetExtension(path).Equals(".gif",StringComparison.OrdinalIgnoreCase);
  internal static string ImportIcon(string source){
   if(!Image(source))throw new Exception("Use a PNG or JPG icon.");
   Directory.CreateDirectory(IconDir);
   var dest=UniquePath(IconDir,source);CopyValidated(source,dest,8*1024*1024);return "Custom:"+Path.GetFileName(dest);
  }
  internal static string ImportWallpaper(string source){
   if(!Allowed(source))throw new Exception("Choose PNG, JPG or GIF.");
   Directory.CreateDirectory(WallDir);
   var dest=UniquePath(WallDir,source);CopyValidated(source,dest,24*1024*1024);return dest;
  }
  internal static string ImportSequence(string source){
   string[] paths=Directory.GetFiles(source).Where(Image).OrderBy(x=>x,StringComparer.Ordinal).Take(32).ToArray();
   if(paths.Length==0)throw new Exception("A sequence folder needs PNG or JPG images.");
   Directory.CreateDirectory(WallDir);string dest=Path.Combine(WallDir,"Sequence-"+Guid.NewGuid().ToString("N").Substring(0,8));Directory.CreateDirectory(dest);
   try{long total=0;foreach(var path in paths){total+=new FileInfo(path).Length;if(total>96L*1024*1024)throw new Exception("Image sequence too large (96 MB limit).");CopyValidated(path,Path.Combine(dest,Path.GetFileName(path)),24*1024*1024);}return dest;}catch{Directory.Delete(dest,true);throw;}
  }
  static string UniquePath(string folder,string source)=>Path.Combine(folder,Path.GetFileNameWithoutExtension(source)+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+Path.GetExtension(source).ToLowerInvariant());
  static void CopyValidated(string source,string dest,long max){if(new FileInfo(source).Length>max)throw new Exception("File exceeds the size limit.");File.Copy(source,dest,false);}
  internal static Texture2D Icon(string name){
   if(Icons.TryGetValue(name,out var t)&&t)return t;
   try{string file=Path.GetFileName(name.Substring("Custom:".Length));var path=Path.Combine(IconDir,file);if(!File.Exists(path))return null;t=ReadImage(path,128);Icons[name]=t;return t;}catch{return null;}
  }
  internal static Texture2D Frame(PanelStyle style,double time,bool animate){
   if(!style.wallpaperEnabled||string.IsNullOrWhiteSpace(style.wallpaper))return null;
   string key=style.wallRotate+"|"+style.wallInterval+"|"+style.wallpaper+"|"+style.background+"|"+style.gradient+"|"+style.accent+"|"+style.brightness+"|"+style.contrast+"|"+style.saturation+"|"+style.blur+"|"+style.wallTint+"|"+Store.Data.lowMemory;
   if(!Clips.TryGetValue(key,out var clip)){
    if(Clips.Count>=32)ClearClips();
    try{clip=Load(style);Clips[key]=clip;}catch(Exception e){Debug.LogWarning("Nevermore wallpaper: "+e.Message);Clips[key]=new Clip();return null;}
   }
   if(clip.Frames.Count==0)return null;if(!animate||style.wallFreeze||clip.Frames.Count==1)return clip.Frames[0];
   double period=clip.Duration;double position=(Math.Max(0,time)*Mathf.Max(.1f,style.wallSpeed))%Math.Max(.1,period);
   for(int i=0;i<clip.Frames.Count;i++){position-=clip.Delays[i];if(position<0)return clip.Frames[i];}return clip.Frames[0];
  }
  sealed class Clip {
   public List<Texture2D> Frames=new List<Texture2D>();public List<float> Delays=new List<float>();
   public float Duration=>Delays.Sum();
  }
  static Clip Load(PanelStyle s){
   var clip=new Clip();string path=s.wallpaper;
   if(path.StartsWith("builtin:",StringComparison.Ordinal)){var texture=Builtin(s);Process(texture,s);clip.Frames.Add(texture);clip.Delays.Add(1);}
   else if(Directory.Exists(path)){
    foreach(var file in Directory.GetFiles(path).Where(Image).OrderBy(x=>x,StringComparer.Ordinal).Take(Store.Data.lowMemory?1:24)){
     var tex=ReadImage(file,Store.Data.lowMemory?256:512);Process(tex,s);clip.Frames.Add(tex);clip.Delays.Add(s.wallRotate?Mathf.Max(1,s.wallInterval):.15f);
    }
   }else if(File.Exists(path)&&Path.GetExtension(path).Equals(".gif",StringComparison.OrdinalIgnoreCase)){
    foreach(var frame in GifReader.Decode(File.ReadAllBytes(path),Store.Data.lowMemory?1:96,Store.Data.lowMemory?128:256)){Process(frame.texture,s);clip.Frames.Add(frame.texture);clip.Delays.Add(frame.delay);}
   }else if(File.Exists(path)&&Image(path)){
    var tex=ReadImage(path,Store.Data.lowMemory?512:1024);Process(tex,s);clip.Frames.Add(tex);clip.Delays.Add(1);
   }
   return clip;
  }
  static Texture2D Builtin(PanelStyle p){
   // Original geometric wallpaper derived from the theme palette.
   const int w=640,h=360;var colors=new Color32[w*h];Color bg=Theme.Read(p.background,Color.black),accent=Theme.Read(p.accent,Color.magenta),gradient=Theme.Read(p.gradient,bg);int seed=17;foreach(char c in p.wallpaper)seed=unchecked(seed*31+c);var random=new System.Random(seed);
   float phase=(float)random.NextDouble()*6.28f;
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){float nx=(float)x/w-.5f,ny=(float)y/h-.5f;float radius=Mathf.Sqrt(nx*nx+ny*ny);float grid=Mathf.Abs(Mathf.Sin((nx+ny)*30+phase))*Mathf.Abs(Mathf.Sin((nx-ny)*30-phase));float halo=Mathf.Pow(Mathf.Max(0,1-radius*1.7f),3);float pattern=grid>.92f? .2f:0;
    colors[y*w+x]=Color.Lerp(Color.Lerp(bg,gradient,halo*.65f),accent,Mathf.Clamp01(halo*.16f+pattern));}
   var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};texture.SetPixels32(colors);texture.Apply();return texture;
  }
  static Texture2D ReadImage(string path,int max){
   if(new FileInfo(path).Length>24*1024*1024)throw new Exception("Image exceeds 24 MB.");
   var src=new Texture2D(2,2,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
   try{
    if(!src.LoadImage(File.ReadAllBytes(path),false)||src.width>8192||src.height>8192)throw new Exception("Image not supported or too large.");
    int longest=Mathf.Max(src.width,src.height);if(longest<=max)return src;
    float scale=(float)max/longest;int w=Mathf.Max(1,Mathf.RoundToInt(src.width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(src.height*scale));
    var temp=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;
    try{Graphics.Blit(src,temp);RenderTexture.active=temp;var resized=new Texture2D(w,h,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};resized.ReadPixels(new Rect(0,0,w,h),0,0);resized.Apply();UnityEngine.Object.DestroyImmediate(src);return resized;}
    finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(temp);}
   }catch{if(src)UnityEngine.Object.DestroyImmediate(src);throw;}
  }
  static void Process(Texture2D tex,PanelStyle s){
   var pixels=tex.GetPixels32();Color tint=Theme.Read(s.wallTint,Color.white);int w=tex.width,h=tex.height;
   for(int i=0;i<pixels.Length;i++){
    Color c=pixels[i];float a=c.a;float gray=c.r*.299f+c.g*.587f+c.b*.114f;
    c=Color.LerpUnclamped(new Color(gray,gray,gray,a),c,Mathf.Clamp(s.saturation,0,2));
    c=(c-new Color(.5f,.5f,.5f,0))*Mathf.Clamp(s.contrast,0,2)+new Color(.5f,.5f,.5f,0);c*=Mathf.Clamp(s.brightness,0,2);c*=tint;c.a=a;pixels[i]=c;
   }
   int radius=Mathf.Clamp(Mathf.RoundToInt(s.blur),0,4);
   if(radius>0){var copy=(Color32[])pixels.Clone();for(int y=0;y<h;y++)for(int x=0;x<w;x++){
    Color sum=Color.clear;int count=0;for(int dy=-radius;dy<=radius;dy+=radius)for(int dx=-radius;dx<=radius;dx+=radius){sum+=(Color)copy[Mathf.Clamp(y+dy,0,h-1)*w+Mathf.Clamp(x+dx,0,w-1)];count++;}
    pixels[y*w+x]=sum/count;}}
   tex.SetPixels32(pixels);tex.Apply(false,false);tex.filterMode=FilterMode.Bilinear;
  }
  internal static void ClearClips(){sampledFrame=null;sampledPixels=null;foreach(var c in Clips.Values)foreach(var t in c.Frames)if(t)UnityEngine.Object.DestroyImmediate(t);Clips.Clear();}
  internal static void Clear(){NativeIcons.Restore();ClearClips();foreach(var t in Icons.Values)if(t)UnityEngine.Object.DestroyImmediate(t);Icons.Clear();}
  internal static string[] Names()=>IconArt.Names.Concat(IconNames()).ToArray();
 }
 // Bounded GIF87a/GIF89a reader: palette tables, transparency, disposal, LZW and interlace.
 internal static class GifReader {
  internal struct Frame {internal Texture2D texture;internal float delay;}
  internal static List<Frame> Decode(byte[] data,int frameLimit,int maxTextureSize){
   if(data.Length>24*1024*1024)throw new Exception("GIF exceeds 24 MB.");
   var output=new List<Frame>();
   try{
    using(var r=new BinaryReader(new MemoryStream(data))){
     string signature=new string(r.ReadChars(6));if(signature!="GIF87a"&&signature!="GIF89a")throw new Exception("Invalid GIF.");
     int w=r.ReadUInt16(),h=r.ReadUInt16();if(w<=0||h<=0||w>2048||h>2048)throw new Exception("Animated GIF dimensions must be 2048×2048 or smaller.");
     int packed=r.ReadByte();r.ReadByte();r.ReadByte();var global=(packed&128)!=0?Palette(r,2<<(packed&7)):null;var canvas=new Color32[w*h];int delay=10,transparent=-1,disposal=0;
     float scale=Mathf.Min(1f,(float)maxTextureSize/Mathf.Max(w,h));int tw=Mathf.Max(1,Mathf.RoundToInt(w*scale)),th=Mathf.Max(1,Mathf.RoundToInt(h*scale));
     frameLimit=Math.Min(frameLimit,Math.Max(1,100000000/(w*h)));var resized=new Color32[tw*th];
     while(r.BaseStream.Position<r.BaseStream.Length&&output.Count<frameLimit){
      int marker=r.ReadByte();if(marker==0x3b)break;
      if(marker==0x21){int label=r.ReadByte();if(label==0xf9){int n=r.ReadByte();if(n!=4)throw new Exception("Invalid GIF control block.");int flags=r.ReadByte();disposal=(flags>>2)&7;delay=r.ReadUInt16();int tr=r.ReadByte();transparent=(flags&1)!=0?tr:-1;r.ReadByte();}else Blocks(r);continue;}
      if(marker!=0x2c)throw new Exception("Invalid GIF image block.");
      int left=r.ReadUInt16(),top=r.ReadUInt16(),fw=r.ReadUInt16(),fh=r.ReadUInt16(),flagsImage=r.ReadByte();if(fw<=0||fh<=0||left+fw>w||top+fh>h)throw new Exception("Invalid GIF frame dimensions.");
      var colors=(flagsImage&128)!=0?Palette(r,2<<(flagsImage&7)):global;if(colors==null)throw new Exception("GIF lacks a palette.");
      int codeSize=r.ReadByte();var compressed=Blocks(r);var indices=Lzw(compressed,codeSize,fw*fh);
      var previous=disposal==3?(Color32[])canvas.Clone():null;var rows=new List<int>(fh);
      if((flagsImage&64)!=0){int[] starts={0,4,2,1},steps={8,8,4,2};for(int pass=0;pass<4;pass++)for(int y=starts[pass];y<fh;y+=steps[pass])rows.Add(y);}else for(int y=0;y<fh;y++)rows.Add(y);
      for(int y=0;y<fh;y++)for(int x=0;x<fw;x++){int ci=indices[y*fw+x];if(ci!=transparent&&ci<colors.Length)canvas[(h-1-(top+rows[y]))*w+left+x]=colors[ci];}
      for(int y=0;y<th;y++)for(int x=0;x<tw;x++)resized[y*tw+x]=canvas[(y*h/th)*w+x*w/tw];
      var tex=new Texture2D(tw,th,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};tex.SetPixels32(resized);tex.Apply();output.Add(new Frame{texture=tex,delay=Mathf.Max(.04f,delay/100f)});
      if(disposal==2)for(int y=top;y<top+fh;y++)for(int x=left;x<left+fw;x++)canvas[(h-1-y)*w+x]=new Color32(0,0,0,0);else if(disposal==3&&previous!=null)canvas=previous;
      delay=10;transparent=-1;disposal=0;
     }
    }
    return output;
   }catch{foreach(var frame in output)if(frame.texture)UnityEngine.Object.DestroyImmediate(frame.texture);throw;}
  }
  static Color32[] Palette(BinaryReader r,int size){var p=new Color32[size];for(int i=0;i<size;i++)p[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);return p;}
  static byte[] Blocks(BinaryReader r){using(var stream=new MemoryStream()){while(true){int n=r.ReadByte();if(n==0)break;var b=r.ReadBytes(n);if(b.Length!=n)throw new Exception("Truncated GIF.");stream.Write(b,0,b.Length);}return stream.ToArray();}}
  static byte[] Lzw(byte[] data,int minimum,int expected){
   if(minimum<2||minimum>8)throw new Exception("Unsupported GIF LZW code size.");
   int clear=1<<minimum,end=clear+1,available=end+1,size=minimum+1,bit=0,old=-1,first=0,count=0;
   var prefix=new int[4096];var suffix=new byte[4096];var stack=new byte[4097];var result=new byte[expected];for(int i=0;i<clear;i++)suffix[i]=(byte)i;
   while(count<expected&&bit+size<=data.Length*8){
    int code=0;for(int k=0;k<size;k++)code|=((data[(bit+k)>>3]>>((bit+k)&7))&1)<<k;bit+=size;
    if(code==clear){available=end+1;size=minimum+1;old=-1;continue;}if(code==end)break;
    if(old<0){if(code>=clear)throw new Exception("Invalid GIF LZW stream.");result[count++]=(byte)code;first=code;old=code;continue;}
    int input=code,top=0;if(code==available){stack[top++]=(byte)first;code=old;}else if(code>available)throw new Exception("Invalid GIF LZW dictionary.");
    while(code>=clear){if(code>=available||top>=4096)throw new Exception("Invalid GIF LZW sequence.");stack[top++]=suffix[code];code=prefix[code];}
    first=suffix[code];stack[top++]=(byte)first;while(top>0&&count<expected)result[count++]=stack[--top];
    if(available<4096){prefix[available]=old;suffix[available]=(byte)first;available++;if(available==(1<<size)&&size<12)size++;}
    old=input;
   }
   if(count!=expected)throw new Exception("Truncated GIF frame.");return result;
  }
 }
}

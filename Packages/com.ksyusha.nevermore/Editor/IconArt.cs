using System;
using System.Collections.Generic;
using UnityEngine;
namespace Nevermore {
 internal static class IconArt {
  internal static readonly string[] Names={"Skull","Crossbones","Broken Heart","Black Rose","Tombstone","Coffin","Skeleton Hand","Gothic Cross","Spider","Web","Bat","Raven","Black Cat","Ghost","Candle","Blood Drop","Crescent Moon","Dagger","Chain","Safety Pin","Thorn Heart","Horns","Angel Wings","Broken Halo","Butterfly","Crown","Star","Piercing","Emo Face","Ornament","Script","Prefab","Scene","Material","Audio","Texture","Animation","Folder","Camera","Light","Particle","Warning","Avatar","World","Component"};
  internal static readonly Color[] Tones={new Color(.85f,.75f,.96f),new Color(1,.41f,.61f),new Color(.96f,.28f,.36f),new Color(.61f,.83f,1),new Color(.65f,.95f,.75f),new Color(.98f,.81f,.53f),Color.white,new Color(.65f,.62f,.7f)};
  static readonly Dictionary<string,float[][]> Patterns=new Dictionary<string,float[][]>{
   {"Skull",new float[][]{new float[]{8,23,5,19,5,12,8,6,13,4,19,4,24,6,27,12,27,19,24,23,22,23,22,28,10,28,10,23,8,23},new float[]{10,13,14,13,14,17,10,17,10,13},new float[]{18,13,22,13,22,17,18,17,18,13},new float[]{16,18,14,21,18,21,16,18},new float[]{13,25,13,28},new float[]{16,25,16,28},new float[]{19,25,19,28}}},
   {"Crossbones",new float[][]{new float[]{5,6,9,5,11,8,10,10,22,22,24,21,27,23,27,27,23,27,21,24,22,22,10,10,8,11,5,9,5,6},new float[]{27,6,23,5,21,8,22,10,10,22,8,21,5,23,5,27,9,27,11,24,10,22,22,10,24,11,27,9,27,6}}},
   {"Broken Heart",new float[][]{new float[]{16,29,5,18,4,11,8,6,13,6,16,10,19,6,24,6,28,11,27,18,16,29},new float[]{16,10,13,15,19,18,15,22}}},
   {"Black Rose",new float[][]{new float[]{16,28,16,13},new float[]{16,24,8,20,4,20,9,26,16,26},new float[]{16,20,23,16,28,16,25,22,16,24},new float[]{16,14,8,14,5,9,7,5,12,4,16,7,20,4,25,5,27,9,24,14,16,14},new float[]{10,8,16,12,22,8},new float[]{16,7,16,12}}},
   {"Tombstone",new float[][]{new float[]{5,28,5,11,9,5,16,3,23,5,27,11,27,28,5,28},new float[]{2,28,30,28},new float[]{16,8,16,20},new float[]{11,12,21,12},new float[]{10,24,22,24}}},
   {"Coffin",new float[][]{new float[]{11,3,21,3,27,12,22,29,10,29,5,12,11,3},new float[]{16,8,16,24},new float[]{11,13,21,13}}},
   {"Skeleton Hand",new float[][]{new float[]{10,29,9,21,4,14,5,11,10,16,10,6,12,4,14,6,14,14,15,2,18,2,19,14,21,5,24,5,23,17,26,10,29,12,25,23,21,29,10,29},new float[]{11,21,22,23},new float[]{13,18,22,19}}},
   {"Gothic Cross",new float[][]{new float[]{13,3,19,3,19,10,27,10,27,16,19,16,19,29,13,29,13,16,5,16,5,10,13,10,13,3},new float[]{16,5,16,27},new float[]{7,13,25,13}}},
   {"Spider",new float[][]{new float[]{12,9,20,9,23,15,20,22,12,22,9,15,12,9},new float[]{13,9,12,5,16,3,20,5,19,9},new float[]{10,12,5,8,2,11},new float[]{9,15,4,14,2,16},new float[]{10,19,5,22,3,26},new float[]{22,12,27,8,30,11},new float[]{23,15,28,14,30,16},new float[]{22,19,27,22,29,26}}},
   {"Web",new float[][]{new float[]{16,2,16,30},new float[]{2,16,30,16},new float[]{6,6,26,26},new float[]{6,26,26,6},new float[]{16,8,22,10,24,16,22,22,16,24,10,22,8,16,10,10,16,8},new float[]{16,3,25,7,29,16,25,25,16,29,7,25,3,16,7,7,16,3}}},
   {"Bat",new float[][]{new float[]{2,7,8,8,12,13,14,9,16,12,18,9,20,13,24,8,30,7,28,20,24,16,20,22,16,29,12,22,8,16,4,20,2,7},new float[]{14,16,14,17},new float[]{18,16,18,17}}},
   {"Raven",new float[][]{new float[]{4,26,11,17,12,10,17,5,24,6,28,10,23,12,21,22,16,26,4,26},new float[]{7,24,20,12,17,22,7,24},new float[]{22,8,23,8},new float[]{11,26,9,29},new float[]{18,26,20,29}}},
   {"Black Cat",new float[][]{new float[]{5,5,12,10,20,10,27,5,27,22,23,28,9,28,5,22,5,5},new float[]{9,16,13,18,9,20},new float[]{23,16,19,18,23,20},new float[]{14,22,16,24,18,22},new float[]{4,20,1,19},new float[]{28,20,31,19}}},
   {"Ghost",new float[][]{new float[]{5,27,5,13,8,6,16,3,24,6,27,13,27,27,22,23,18,28,13,23,9,28,5,27},new float[]{10,13,13,13,13,17,10,17,10,13},new float[]{19,13,22,13,22,17,19,17,19,13},new float[]{14,21,18,21}}},
   {"Candle",new float[][]{new float[]{10,13,22,13,22,29,10,29,10,13},new float[]{16,13,12,9,16,2,20,8,16,13},new float[]{13,14,13,23,16,23,16,18},new float[]{7,29,25,29}}},
   {"Blood Drop",new float[][]{new float[]{16,3,7,17,7,23,11,28,21,28,25,23,25,17,16,3},new float[]{11,21,12,25,15,26}}},
   {"Crescent Moon",new float[][]{new float[]{23,5,15,3,8,6,4,13,5,23,12,29,22,28,27,22,19,24,13,18,14,10,23,5},new float[]{25,5,25,11},new float[]{22,8,28,8}}},
   {"Dagger",new float[][]{new float[]{16,2,20,16,18,20,14,20,12,16,16,2},new float[]{8,20,24,20},new float[]{14,20,14,28,18,28,18,20},new float[]{11,29,21,29},new float[]{16,5,16,18}}},
   {"Chain",new float[][]{new float[]{4,13,4,8,8,4,13,4,18,9,18,13,14,17,9,17,4,13},new float[]{14,19,14,23,19,28,24,28,28,24,28,19,23,14,19,14,14,19},new float[]{11,21,21,11}}},
   {"Safety Pin",new float[][]{new float[]{7,25,5,22,5,19,26,4,29,7,27,10,25,8,11,22,10,25,7,27,4,26,3,23},new float[]{12,25,28,11,29,7}}},
   {"Thorn Heart",new float[][]{new float[]{16,28,4,16,4,10,9,5,14,6,16,10,18,6,23,5,28,10,28,16,16,28},new float[]{5,20,26,11},new float[]{8,18,7,13},new float[]{13,16,15,20},new float[]{21,13,20,9},new float[]{25,12,27,16}}},
   {"Horns",new float[][]{new float[]{4,3,13,12,13,20,8,26,6,18,4,3},new float[]{28,3,19,12,19,20,24,26,26,18,28,3},new float[]{12,25,20,25}}},
   {"Angel Wings",new float[][]{new float[]{16,24,10,29,6,25,5,19,1,10,2,4,10,10,13,16,16,24},new float[]{16,24,22,29,26,25,27,19,31,10,30,4,22,10,19,16,16,24},new float[]{4,10,10,17},new float[]{28,10,22,17},new float[]{7,20,13,24},new float[]{25,20,19,24}}},
   {"Broken Halo",new float[][]{new float[]{14,5,6,7,3,12,6,17,13,19},new float[]{18,19,26,17,29,12,26,7,19,5},new float[]{18,4,15,10,20,13,17,18},new float[]{13,22,16,28,19,22}}},
   {"Butterfly",new float[][]{new float[]{16,13,9,4,3,5,2,12,6,19,3,24,8,29,16,20,24,29,29,24,26,19,30,12,29,5,23,4,16,13},new float[]{16,10,16,25},new float[]{16,10,12,4},new float[]{16,10,20,4}}},
   {"Crown",new float[][]{new float[]{3,9,10,16,16,5,22,16,29,9,26,26,6,26,3,9},new float[]{7,22,25,22},new float[]{16,13,16,18}}},
   {"Star",new float[][]{new float[]{16,2,20,12,30,12,22,19,25,29,16,23,7,29,10,19,2,12,12,12,16,2}}},
   {"Piercing",new float[][]{new float[]{11,7,8,10,8,22,13,27,19,27,24,22,24,11,21,8},new float[]{8,4,13,4,13,9,8,9,8,4},new float[]{19,4,24,4,24,9,19,9,19,4}}},
   {"Emo Face",new float[][]{new float[]{6,5,26,5,29,12,27,24,22,28,10,28,5,24,3,12,6,5},new float[]{7,7,18,17,25,7},new float[]{10,18,12,20},new float[]{20,18,22,20},new float[]{12,24,16,22,20,24}}},
   {"Ornament",new float[][]{new float[]{16,3,21,10,29,16,21,22,16,29,11,22,3,16,11,10,16,3},new float[]{16,8,16,24},new float[]{8,16,24,16},new float[]{12,12,20,20},new float[]{12,20,20,12}}},
   {"Script",new float[][]{new float[]{8,3,20,3,26,9,26,29,8,29,8,3},new float[]{20,3,20,9,26,9},new float[]{14,13,10,18,14,23},new float[]{20,13,24,18,20,23}}},
   {"Prefab",new float[][]{new float[]{16,3,28,10,28,23,16,30,4,23,4,10,16,3},new float[]{4,10,16,17,28,10},new float[]{16,17,16,30}}},
   {"Scene",new float[][]{new float[]{3,28,3,5,29,5,29,28,3,28},new float[]{5,23,12,13,17,19,22,10,28,23},new float[]{7,10,10,10,10,13,7,13,7,10}}},
   {"Material",new float[][]{new float[]{16,3,25,7,29,16,25,25,16,29,7,25,3,16,7,7,16,3},new float[]{16,3,11,16,16,29},new float[]{16,3,21,16,16,29},new float[]{3,16,29,16}}},
   {"Audio",new float[][]{new float[]{5,12,11,12,20,5,20,27,11,20,5,20,5,12},new float[]{23,10,27,14,27,18,23,22},new float[]{26,6,31,12,31,20,26,26}}},
   {"Texture",new float[][]{new float[]{4,4,28,4,28,28,4,28,4,4},new float[]{4,12,28,12},new float[]{4,20,28,20},new float[]{12,4,12,28},new float[]{20,4,20,28}}},
   {"Animation",new float[][]{new float[]{4,5,28,5,28,27,4,27,4,5},new float[]{9,5,9,27},new float[]{23,5,23,27},new float[]{12,10,21,16,12,22,12,10}}},
   {"Folder",new float[][]{new float[]{3,9,13,9,16,13,29,13,29,27,3,27,3,9},new float[]{3,14,29,14}}},
   {"Camera",new float[][]{new float[]{3,9,9,9,12,5,21,5,24,9,29,9,29,26,3,26,3,9},new float[]{16,12,21,14,23,18,21,23,16,25,11,23,9,18,11,14,16,12}}},
   {"Light",new float[][]{new float[]{11,20,7,15,7,9,11,4,21,4,25,9,25,15,21,20,19,24,13,24,11,20},new float[]{12,27,20,27},new float[]{14,30,18,30},new float[]{16,20,16,11},new float[]{12,12,20,12}}},
   {"Particle",new float[][]{new float[]{16,2,16,30},new float[]{2,16,30,16},new float[]{5,5,27,27},new float[]{5,27,27,5},new float[]{10,10,22,10,22,22,10,22,10,10}}},
   {"Warning",new float[][]{new float[]{16,3,30,28,2,28,16,3},new float[]{16,11,16,19},new float[]{16,23,16,25}}},
   {"Avatar",new float[][]{new float[]{16,3,22,6,24,12,21,17,11,17,8,12,10,6,16,3},new float[]{16,17,16,25},new float[]{5,29,7,23,16,20,25,23,27,29,5,29}}},
   {"World",new float[][]{new float[]{16,3,25,7,29,16,25,25,16,29,7,25,3,16,7,7,16,3},new float[]{3,16,29,16},new float[]{16,3,10,10,10,22,16,29},new float[]{16,3,22,10,22,22,16,29}}},
   {"Component",new float[][]{new float[]{4,4,13,4,13,13,4,13,4,4},new float[]{19,4,28,4,28,13,19,13,19,4},new float[]{4,19,13,19,13,28,4,28,4,19},new float[]{19,19,28,19,28,28,19,28,19,19}}},
  };
  static readonly Dictionary<string,Texture2D> Cache=new Dictionary<string,Texture2D>();
  internal static Texture2D Get(string motif,Color tint){
   if(!Patterns.TryGetValue(motif??"",out var paths)){motif="Ornament";paths=Patterns[motif];}
   string key=motif+ColorUtility.ToHtmlStringRGBA(tint);
   if(Cache.TryGetValue(key,out var cached) && cached)return cached;
   if(Cache.Count>512)Clear();
   const int size=48;var pixels=new Color32[size*size];float radius=.9f;
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    var point=new Vector2((x+.5f)*32/size,32-(y+.5f)*32/size);float d=100;
    foreach(var path in paths)for(int i=0;i+3<path.Length;i+=2){
     var a=new Vector2(path[i],path[i+1]);var b=new Vector2(path[i+2],path[i+3]);var delta=b-a;
     float t=Mathf.Clamp01(Vector2.Dot(point-a,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
     d=Mathf.Min(d,Vector2.Distance(point,a+delta*t));
    }
    float alpha=Mathf.Clamp01((radius+.42f-d)/.84f)*tint.a;
    pixels[y*size+x]=new Color(tint.r,tint.g,tint.b,alpha);
   }
   var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Nevermore "+motif,hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};
   tex.SetPixels32(pixels);tex.Apply(false,true);Cache[key]=tex;return tex;
  }
  internal static void Clear(){foreach(var tex in Cache.Values)if(tex)UnityEngine.Object.DestroyImmediate(tex);Cache.Clear();}
 }
}

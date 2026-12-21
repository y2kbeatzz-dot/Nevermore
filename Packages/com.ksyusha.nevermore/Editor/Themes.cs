using System;
using System.Collections.Generic;
using UnityEngine;
namespace Nevermore {
 [Serializable] internal class Theme {
  public string name="Custom", background="#100D16", panel="#21172B", accent="#AA91CE", text="#EEDDF5";
  public Color Background => Read(background,new Color(.06f,.05f,.08f));
  public Color Panel => Read(panel,new Color(.12f,.09f,.15f));
  public Color Accent => Read(accent,new Color(.65f,.56f,.8f));
  public Color Text => Read(text,Color.white);
  public static Color Read(string value,Color fallback){ Color result; return !string.IsNullOrEmpty(value)&&ColorUtility.TryParseHtmlString(value,out result)?result:fallback; }
  public static string Hex(Color c)=>"#"+ColorUtility.ToHtmlStringRGB(c);
  public string icon="Black Rose", effect="None", description="", creator="Ksyusha (Ксюша)";
  // Source credit is independent of the editable workspace name and creator.
  public string sourceFormat="",sourceName="",sourceCreator="";
  public List<string> galleryIcons=new List<string>();
  public Theme Clone()=>JsonUtility.FromJson<Theme>(JsonUtility.ToJson(this));
 }
 internal static class Themes {
  public static readonly Theme[] All={
   new Theme {name="Nevermore",background="#0C0913",panel="#221B2E",accent="#CBA4F9",text="#F9F6FF",icon="Raven",effect="Floating Feathers",description="Midnight collection • Raven"},
   new Theme {name="Crimson Ritual",background="#18070F",panel="#330E18",accent="#FF465E",text="#F9F6FF",icon="Ritual Ring",effect="Blood Drops",description="Midnight collection • Ritual Ring"},
   new Theme {name="Sakura Dreams",background="#231223",panel="#3D2539",accent="#FFB4DE",text="#F9F6FF",icon="Cherry Blossom",effect="Cherry Blossoms",description="Midnight collection • Cherry Blossom"},
   new Theme {name="Vampire's Kiss",background="#190D16",panel="#321825",accent="#F17097",text="#F9F6FF",icon="Vampire Fangs",effect="Flying Bats",description="Midnight collection • Vampire Fangs"},
   new Theme {name="Broken Promises",background="#171719",panel="#2C2C2F",accent="#CCCCD4",text="#F9F6FF",icon="Chain",effect="Falling Crosses",description="Midnight collection • Chain"},
   new Theme {name="Purple Haze",background="#180D32",panel="#2B1C4A",accent="#BB8DFF",text="#F9F6FF",icon="Crystal",effect="Purple Embers",description="Midnight collection • Crystal"},
   new Theme {name="Astral Dreams",background="#090D29",panel="#1A2042",accent="#9BAFFF",text="#F9F6FF",icon="Star",effect="Shooting Stars",description="Midnight collection • Star"},
   new Theme {name="Ocean Tears",background="#081824",panel="#142F3B",accent="#6DDCE6",text="#F9F6FF",icon="Crescent Moon",effect="Rain Splash",description="Midnight collection • Crescent Moon"},
   new Theme {name="Inferno",background="#1F0C08",panel="#391C0F",accent="#FF974A",text="#F9F6FF",icon="Blood Drop",effect="Purple Embers",description="Midnight collection • Blood Drop"},
   new Theme {name="Cathedral",background="#1C1514",panel="#352921",accent="#F4C187",text="#F9F6FF",icon="Cathedral",effect="Fog",description="Midnight collection • Cathedral"},
   new Theme {name="Snowy Cat",background="#111E2D",panel="#263646",accent="#C7E8FF",text="#F9F6FF",icon="Black Cat",effect="Snow",description="Midnight collection • Black Cat"},
   new Theme {name="Aloe",background="#0D1E1A",panel="#1B372D",accent="#88F0BD",text="#F9F6FF",icon="Feather",effect="Fireflies",description="Midnight collection • Feather"},
   new Theme {name="OLED",background="#000000",panel="#18181E",accent="#CCCCFF",text="#F9F6FF",icon="Crescent Moon",effect="None",description="Midnight collection • Crescent Moon"},
   new Theme {name="Lovesick",background="#220F1B",panel="#3C1C2E",accent="#FF82BA",text="#F9F6FF",icon="Broken Heart",effect="Floating Hearts",description="Midnight collection • Broken Heart"},
   new Theme {name="Silent December",background="#0A1B19",panel="#262A28",accent="#FB9D9B",text="#F9F6FF",icon="Snowflake",effect="Snow",description="Midnight collection • Snowflake"},
   new Theme {name="Heaven's Gate",background="#242236",panel="#3E3943",accent="#FFE5A8",text="#F9F6FF",icon="Angel Wings",effect="Floating Feathers",description="Midnight collection • Angel Wings"},

   new Theme {name="Nevermore — Nocturne", background="#0B0912",panel="#231630",accent="#CC91E6",text="#F5E7FF",icon="Raven",effect="Floating Feathers",description="Signature Nevermore palette: ink-black lilac, raven feathers and violet light."},
   new Theme {name="Nevermore — Velvet Funeral", background="#140C13",panel="#321B29",accent="#E090A8",text="#FDEAF2",icon="Black Rose",effect="Rose Petals",description="Signature Nevermore palette: velvet rose and muted burgundy."},
   new Theme {name="Nevermore — Winter Eclipse", background="#0C131B",panel="#1C2638",accent="#8BC8D8",text="#E4F8FF",icon="Crescent Moon",effect="Snow",description="Signature Nevermore palette: icy blue shadows and a quiet snowfall."},
   new Theme {name="Gothic Cathedral", background="#100D16",panel="#21172B",accent="#AA91CE",text="#EEDDF5",icon="Cathedral",effect="Purple Embers"},
   new Theme {name="Black Rose", background="#120D12",panel="#30151E",accent="#B74568",text="#FFE0EA",icon="Black Rose",effect="Rose Petals"},
   new Theme {name="Blood Moon", background="#130C0F",panel="#35131A",accent="#F35C64",text="#FFE8E8",icon="Blood Drop",effect="Purple Embers"},
   new Theme {name="Emo Heartbreak", background="#100D15",panel="#291A2A",accent="#EE72AE",text="#FCE7F2",icon="Broken Heart",effect="Floating Hearts"},
   new Theme {name="Cemetery Night", background="#111713",panel="#202B23",accent="#9BB5A4",text="#E1F3E7",icon="Tombstone",effect="Fireflies"},
   new Theme {name="Russian Winter", background="#111A24",panel="#233344",accent="#93C5E9",text="#E7F4FF",icon="Snowflake",effect="Snow"},
   new Theme {name="Vampire Royalty", background="#160D1C",panel="#381329",accent="#B22558",text="#F4DFE9",icon="Vampire Fangs",effect="Flying Bats"},
   new Theme {name="Haunted Mansion", background="#171520",panel="#2D2939",accent="#AD8CB2",text="#F4E8F6",icon="Ghost",effect="Smoke"},
   new Theme {name="Fallen Angel", background="#17151A",panel="#292735",accent="#8F9EBB",text="#EEEFF7",icon="Angel Wings",effect="Floating Feathers"},
   new Theme {name="Dark Angel", background="#0E1119",panel="#20273B",accent="#7B97E7",text="#EDF0FF",icon="Broken Halo",effect="Floating Feathers"},
   new Theme {name="Ghost Town", background="#19191B",panel="#303136",accent="#B3B7BC",text="#F2F3F4",icon="Ghost",effect="Smoke"},
   new Theme {name="Skeleton Neon", background="#101219",panel="#212936",accent="#B5F96A",text="#EFFFE0",icon="Skull",effect="RGB Lighting"},
   new Theme {name="Crimson Nightmare", background="#150B0B",panel="#321719",accent="#E77779",text="#FFEAEA",icon="Dagger",effect="Purple Embers"},
   new Theme {name="Black Metal", background="#101010",panel="#232323",accent="#E4E4E4",text="#F4F4F4",icon="Crossbones",effect="None"},
   new Theme {name="Punk Rock", background="#18130D",panel="#3C2818",accent="#F2B147",text="#FFF1D7",icon="Safety Pin",effect="Sparkles"},
   new Theme {name="Grunge", background="#1B1914",panel="#352C23",accent="#BC9871",text="#F4E9D9",icon="Ripped Stitch",effect="Rain"},
   new Theme {name="Dark Academia", background="#1C170F",panel="#382D20",accent="#B9A16C",text="#F6E8CB",icon="Hourglass",effect="None"},
   new Theme {name="Cyber Goth", background="#101519",panel="#172C33",accent="#74E8C0",text="#E7FFF7",icon="Onyx Gem",effect="RGB Lighting"},
   new Theme {name="Pastel Goth", background="#251E30",panel="#40324E",accent="#D7ADF5",text="#FBEFFF",icon="Gothic Bow",effect="Floating Stars"},
   new Theme {name="Emo Princess", background="#231621",panel="#45273D",accent="#FFA8D3",text="#FFEAF5",icon="Broken Heart",effect="Floating Hearts"},
   new Theme {name="Purple Poison", background="#1A1025",panel="#3C2149",accent="#C96AF0",text="#FCE6FF",icon="Vial",effect="Purple Embers"},
   new Theme {name="Broken Halo", background="#1C1716",panel="#3B332A",accent="#EEBD79",text="#FFF1D9",icon="Broken Halo",effect="Floating Feathers"},
   new Theme {name="Midnight Rain", background="#101720",panel="#1B2E42",accent="#82B8DC",text="#EDF6FF",icon="Crescent Moon",effect="Rain"},
   new Theme {name="Black and Pink", background="#131116",panel="#302131",accent="#FC80BD",text="#FFE7F2",icon="Black Rose",effect="Floating Hearts"},
   new Theme {name="Dark Cherry", background="#190D13",panel="#351724",accent="#DB587C",text="#FFE3EB",icon="Cherry Blossom",effect="Rose Petals"},
   new Theme {name="Victorian Mourning", background="#1B151B",panel="#332B34",accent="#C4A7BE",text="#F4EAF2",icon="Gothic Window",effect="None"},
   new Theme {name="OLED Black", background="#000000",panel="#191919",accent="#BF9DEC",text="#F5F1FB",icon="Skull",effect="None"},
   new Theme {name="Silver Moonlight", background="#161B21",panel="#2B353E",accent="#BACDDB",text="#F0F6FA",icon="Crescent Moon",effect="Floating Stars"},
   new Theme {name="Japanese Gothic", background="#130F19",panel="#35243F",accent="#EC9ACD",text="#F8E6F2",icon="Cherry Blossom",effect="Rose Petals"},
   new Theme {name="Tokyo Midnight", background="#0D1220",panel="#202442",accent="#739DFF",text="#E8E9FE",icon="Torii Gate",effect="Rain"},
   new Theme {name="Liquid Glass", background="#111923",panel="#30404E",accent="#98D9F0",text="#F0F8FF",icon="Crystal",effect="Floating Stars"},
   new Theme {name="Frosted Glass", background="#152331",panel="#385062",accent="#B2DBEE",text="#F4F8FF",icon="Snowflake",effect="Snow"},
   new Theme {name="Neon Skeleton", background="#0C1017",panel="#242E35",accent="#C8FF3A",text="#F4FFCE",icon="Skull",effect="RGB Lighting"},
   new Theme {name="Dead Romance", background="#1A0E14",panel="#44202D",accent="#F97C9B",text="#FFE5EE",icon="Broken Heart",effect="Floating Hearts"},
   new Theme {name="Velvet Coffin", background="#180F1D",panel="#3E253C",accent="#B683CC",text="#F0DDF5",icon="Coffin",effect="Purple Embers"},
   new Theme {name="Gothic Doll", background="#201921",panel="#3F2B3F",accent="#D8A6C7",text="#F9EFF6",icon="Gothic Bow",effect="Sparkles"},
   new Theme {name="Cathedral Noir", background="#111316",panel="#272A32",accent="#A5ACD1",text="#E4E7EE",icon="Cathedral",effect="Floating Feathers"},
   new Theme {name="Raven's Dream", background="#101720",panel="#2B3240",accent="#A8A8EE",text="#E7E9FD",icon="Raven",effect="Flying Bats"},
   new Theme {name="Scarlet Thorns", background="#160E10",panel="#452028",accent="#EC5268",text="#F9E2E4",icon="Thorn Heart",effect="Rose Petals"},
   new Theme {name="Icebound Grave", background="#0B171C",panel="#243943",accent="#A5DBEF",text="#E0F7FD",icon="Tombstone",effect="Snow"},
   new Theme {name="Dusk Witch", background="#1C141F",panel="#37253D",accent="#AC90E4",text="#F5E8FE",icon="Witch Hat",effect="Fireflies"},
   new Theme {name="Moonlit Sakura", background="#201827",panel="#402F42",accent="#FFC6DA",text="#FFF0F6",icon="Cherry Blossom",effect="Rose Petals"},
  };
 }
}

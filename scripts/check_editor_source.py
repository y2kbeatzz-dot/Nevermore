"""Parse Unity editor C# files (C# 9) and test the real pure C# crop math.
Does not reference a Unity installation, so this is not a Unity compilation.
"""
from pathlib import Path
import os
import subprocess
import tempfile
from xml.sax.saxutils import escape

editor = Path("Packages/com.ksyusha.nevermore/Editor").resolve()
sdk = subprocess.check_output(["dotnet", "--version"], text=True).strip()
major = int(sdk.split(".")[0])
if major < 6:
    raise RuntimeError("Syntax checker requires .NET SDK 6+")
program = r'''
using System;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Nevermore;

static class Program {
 static void Near(float got,float want,string message) {
  if (Math.Abs(got-want)>0.00001f) throw new Exception(message+": "+got+" vs "+want);
 }
 static int Main(string[] args) {
  int errors=0, files=0;
  foreach (string path in Directory.GetFiles(args[0],"*.cs",SearchOption.AllDirectories)) {
   files++;
   var tree=CSharpSyntaxTree.ParseText(File.ReadAllText(path),new CSharpParseOptions(LanguageVersion.CSharp9),path);
   foreach(var d in tree.GetDiagnostics())if(d.Severity==DiagnosticSeverity.Error){Console.Error.WriteLine(d);errors++;}
  }
  if(errors>0)return 1;
  var left=WallpaperSlice.Normalize(120,80,300,600,120,80,1200,600);
  var right=WallpaperSlice.Normalize(420,80,900,600,120,80,1200,600);
  Near(WallpaperSlice.U(left,0),0,"left starts at shared origin");
  Near(WallpaperSlice.U(left,1),WallpaperSlice.U(right,0),"horizontal dock seam");
  Near(WallpaperSlice.U(right,1),1,"right ends at shared boundary");
  var top=WallpaperSlice.Normalize(-500,20,800,150,-500,20,800,600);
  var bottom=WallpaperSlice.Normalize(-500,170,800,450,-500,20,800,600);
  Near(WallpaperSlice.V(top,1),1,"screen top maps to texture top");
  Near(WallpaperSlice.V(top,0),WallpaperSlice.V(bottom,1),"vertical dock seam");
  Near(WallpaperSlice.V(bottom,0),0,"screen bottom maps to texture bottom");
  var full=WallpaperSlice.Normalize(600,200,300,500,600,200,300,500);
  Near(WallpaperSlice.U(full,0),0,"floating independent canvas");
  Near(WallpaperSlice.V(full,1),1,"floating independent canvas height");
  var resized=WallpaperSlice.Normalize(120,80,600,600,120,80,1200,600);
  Near(WallpaperSlice.U(resized,1),0.5f,"dock resize recalculates image slice");
  Console.WriteLine("Parsed "+files+" C# sources; wallpaper coordinate regression checks passed. Unity assemblies were not compiled.");
  return 0;
 }
}
'''
with tempfile.TemporaryDirectory(prefix="nevermore-csharp-") as tmp:
    root = Path(tmp)
    (root / "NuGet.Config").write_text('<configuration><packageSources><clear /></packageSources></configuration>')
    (root / "Program.cs").write_text(program)
    (root / "Check.csproj").write_text(f'''<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net{major}.0</TargetFramework><LangVersion>9.0</LangVersion><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
<ItemGroup>
<Reference Include="Microsoft.CodeAnalysis"><HintPath>$(MSBuildSDKsPath)/../Roslyn/bincore/Microsoft.CodeAnalysis.dll</HintPath></Reference>
<Reference Include="Microsoft.CodeAnalysis.CSharp"><HintPath>$(MSBuildSDKsPath)/../Roslyn/bincore/Microsoft.CodeAnalysis.CSharp.dll</HintPath></Reference>
<Compile Include="{escape(str(editor / "WallpaperSlice.cs"))}" Link="WallpaperSlice.cs" />
</ItemGroup></Project>''')
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
    subprocess.run(["dotnet","run","--project",str(root / "Check.csproj"),"--",str(editor)], check=True, timeout=120, env=env)

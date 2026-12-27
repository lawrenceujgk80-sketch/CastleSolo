param([string]$LoaderRoot="$PSScriptRoot\loader")
$ErrorActionPreference='Stop'
$core=Join-Path $LoaderRoot 'BepInEx\core'
$interop=Join-Path $LoaderRoot 'BepInEx\interop'
$net=Join-Path $LoaderRoot 'dotnet'
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out=Join-Path $PSScriptRoot 'out'
$src=Join-Path $PSScriptRoot 'src'
New-Item -ItemType Directory -Force -Path $out|Out-Null
$refs=@()
foreach($name in @('mscorlib','System.Runtime','System.Private.CoreLib','netstandard','System.Linq','System.Collections','System.Text.RegularExpressions','System.Security.Cryptography.Algorithms','System.Diagnostics.Process','System.Security.Cryptography.Primitives','System.ComponentModel.Primitives','System.IO.FileSystem','System.Console','System.Threading','System.Runtime.InteropServices')){$refs+="/r:$net\$name.dll"}
foreach($name in @('BepInEx.Core','BepInEx.Unity.IL2CPP','Il2CppInterop.Runtime','Il2CppInterop.Common')){$refs+="/r:$core\$name.dll"}
foreach($name in @('UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','Unity.InputSystem','Il2Cppmscorlib','Il2CppSystem','Unity.Netcode.Runtime','LC2.Core','Sirenix.Serialization','Hunter.Common','Hunter.Unity.Netcode','Hunter.HunterMono','ACTk.Runtime','Hunter.Attribute','Hunter.Input')){$refs+="/r:$interop\$name.dll"}
$args1=@('/nologo','/codepage:65001','/optimize+','/platform:x64','/checked+')
$files=@(Get-ChildItem -LiteralPath $src -Filter '*.cs' -File |Where-Object {$_.Name -ne 'Restore.cs'}|ForEach-Object FullName)
& $csc @args1 /noconfig /utf8output /target:library /nostdlib /nowarn:1701,1702 "/out:$out\CastleSolo.dll" @refs @files
if($LASTEXITCODE){throw 'Plugin build failed'}
if(Test-Path "$src\Restore.cs"){
    & $csc @args1 /target:winexe "/out:$out\CastleSoloRestore.exe" "$src\Archive.cs" "$src\Restore.cs"
    if($LASTEXITCODE){throw 'Restore utility build failed'}
}




from pathlib import Path
import subprocess
root=Path(__file__).resolve().parent
src=root/'src'
tests=root/'tests'
out=root/'test-out'
out.mkdir(exist_ok=True)
def read(p):return p.read_text('utf-8-sig')
mock=read(tests/'Renderer.cs.in')
mock=mock.replace('static Color C(int n){','static Color C(int n){n=Tone(n);')
sim=read(tests/'Sim.cs.in').replace('// renderer',mock)
save=read(src/'Plugin.cs')
save=save[:save.index('using BepInEx;')]+'''using UnityEngine;
using LC2;
namespace CastleSolo {
'''+save[save.index('    internal static class Rules'):]
save=save.replace('static void ListBackups(){snapshots=Archive.List(Archive.Folder);backupPage=0;}','static void ListBackups(){backupPage=0;}')
(out/'Game.cs').write_text(save,'utf8')
(out/'Sim.cs').write_text(sim,'utf8')
native=read(src/'GameItems.cs')
(out/'GameItems.cs').write_text(native,'utf8')
cc=r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
subprocess.run([cc,'/nologo','/utf8output','/checked+','/define:SIM','/codepage:65001','/out:Test.exe','Sim.cs','Game.cs','GameItems.cs',str(tests/'Items.cs.in'),str(src/'Collections.cs'),str(src/'Atlas.cs'),str(src/'Workshop.cs'),str(src/'Builds.cs'),str(src/'Boosts.cs'),str(src/'Shell.cs'),str(src/'Plans.cs'),str(src/'Gems.cs'),str(src/'GemPage.cs'),str(src/'Loot.cs'),str(src/'Pages.cs'),str(src/'Widgets.cs'),str(src/'Archive.cs'),str(src/'Treasury.cs'),str(src/'Forge.cs'),str(src/'Jewels.cs'),str(src/'Encounter.cs'),str(src/'Supply.cs'),str(src/'Meter.cs'),str(src/'GemSet.cs'),str(tests/'Extra.cs.in')],cwd=out,check=True)
subprocess.run([str(out/'Test.exe')],cwd=out,check=True)


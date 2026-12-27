from pathlib import Path
from hashlib import sha256
import zipfile,base64,shutil
w=Path(__file__).resolve().parent
dest=w/'dist'
dest.mkdir(exist_ok=True)
labels=['全部消耗品','战场控制','实时统计','统计悬浮窗','道具补给','整套灵魂石','定制工坊','穿戴加成','宝藏管理','背包管理','单颗编辑','流派','战斗增强','装备工坊','装备对比','我的方案','外观设置','悬浮窗','灵魂石','词条选择','复制模板','确认入包','未进营地','宝藏','武器','防具','原石','掉落确认','营地图鉴','战斗','背包','营地','存档','等待读档','营地确认']
indices=[35,30,31,32,33,34,26,27,25,28,29,18,19,24,20,23,21,22,13,14,15,16,17,7,11,12,9,8,10,0,1,2,3,4,6]
css='''*{box-sizing:border-box}body{background:#100f1d;color:#f3eef9;font:15px "Microsoft YaHei UI",sans-serif;margin:0}main{max-width:806px;margin:auto;padding:24px}header{display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap}h1{font-size:23px}small{color:#c5bad6}nav{display:flex;gap:7px;margin:15px 0;flex-wrap:wrap}label{padding:10px 16px;background:#302b46;flex:1 0 15%;text-align:center;cursor:pointer;white-space:nowrap;border-radius:6px}label:hover{background:#46395c}input{position:absolute;left:-999px}img{display:none;max-width:100%;margin:auto;box-shadow:0 12px 45px #0005}p{font-size:14px;color:#c3bad3;line-height:1.7}'''
inp=nav=imgs=''
for i,label in enumerate(labels):
    raw=(w/'test-out'/f'panel{indices[i]}.png').read_bytes()
    inp+=f'<input id="t{i}" name="tabs" type="radio" aria-label="{label}"'+(' checked' if i==0 else '')+'>'
    nav+=f'<label for="t{i}">{label}</label>'
    imgs+=f'<img id="s{i}" alt="{label}" src="data:image/png;base64,{base64.b64encode(raw).decode()}">'
    css+=f'#t{i}:checked~nav [for=t{i}]{{background:#f7cb76;color:#24162c}}#t{i}:checked~#s{i}{{display:block}}'
html=f'''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Castle Solo 0.8.0 Beta</title><style>{css}</style><main><header><h1>失落城堡 2　/　Castle Solo</h1><small>v0.8.0 Beta　·　离线示意图</small></header>{inp}<nav>{nav}</nav>{imgs}<p>点击上方标签切换预览。预览使用模拟数据与分类图标，实际清单从游戏读取，页面不会连接游戏或读取存档。</p></main></html>'''
preview=dest/'CastleSolo_v0.8.0-beta_preview.html'
preview.write_text(html,'utf8')
for i,name in [(30,'battle'),(31,'stats'),(34,'gems'),(35,'supplies')]:
    shutil.copyfile(w/'test-out'/f'panel{i}.png',w/'docs'/(name+'.png'))
payload={'DISCLAIMER.md':w/'DISCLAIMER.md',
         'BepInEx/plugins/CastleSolo.dll':w/'out/CastleSolo.dll',
         'CastleSolo/CastleSoloRestore.exe':w/'out/CastleSoloRestore.exe',
         'CastleSolo/README.md':w/'docs/GUIDE.md',
         'CastleSolo/CHANGELOG.md':w/'CHANGELOG.md',
         'CastleSolo/preview.html':preview}
def digest(f):return sha256(f.read_bytes()).hexdigest()
manifest=''.join(digest(path)+'  '+name+'\n' for name,path in payload.items())
package=dest/'CastleSolo_v0.8.0-beta-r1.zip'
with zipfile.ZipFile(package,'w',zipfile.ZIP_DEFLATED) as z:
    for name,path in payload.items():z.write(path,name)
    z.writestr('SHA256SUMS.txt',manifest)
with zipfile.ZipFile(package) as z:
    assert z.testzip() is None and set(z.namelist())==set(payload)|{'SHA256SUMS.txt'}
    for name,path in payload.items():assert z.read(name)==path.read_bytes()
    assert z.read('SHA256SUMS.txt').decode()==manifest
(dest/'SHA256SUMS-r1.txt').write_bytes((digest(package)+'  '+package.name+'\n').encode())
print(digest(package),package.name)

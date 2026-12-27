using System;
using System.Collections.Generic;
using UnityEngine;
using LC2;

namespace CastleSolo {
    internal static partial class Panel {
        sealed class Pickable {
            internal ItemType type;
            internal string id, name, family="",intro;
            internal int baseLevel,mask;
            internal string[] moves=new string[7];
            internal string[] stats=new string[7];
            internal List<string> tags=new List<string>();
            internal List<Enchant>[] perks={new List<Enchant>(),new List<Enchant>(),new List<Enchant>()};
            internal bool perksRead;
            internal Pickable(ItemType t,string k,string title){type=t;id=k;name=title;}
        }
        static readonly ItemType[] kinds={ItemType.PassiveProps,ItemType.Weapon,ItemType.Armor,ItemType.UnKnownGem};
        static readonly string[] labels={"宝藏","武器","防具","灵魂石原石"};
        static readonly List<Pickable> book=new List<Pickable>(), found=new List<Pickable>();
        static string query="";
        static bool editing,loaded,hasQuality;
        static int group,page;
        static float nextDrop;
        static void ClearLoot() {
            ResetBook();supplies=false;treasury=forging=false;held.Clear();holdIndex=0;loaded=false;editing=false;page=0;query="";book.Clear();found.Clear();
        }
        static string PlainName(string text) {
            if(string.IsNullOrEmpty(text))return "";
            string s=System.Text.RegularExpressions.Regex.Replace(text,"<[^>]*>","").Replace('\n',' ').Replace('\r',' ').Trim();
            return s.Length>48?s.Substring(0,48):s;
        }
        static void Filter(string input) {
            query=(input??"").Trim();
            if(query.Length>32)query=query.Substring(0,32);
            page=0;found.Clear();
            foreach(var row in book)if(Fits(row) && (Match(row.name,query)||Match(row.id,query)||Match(row.family,query)||row.tags.Exists(t=>Match(t,query))))found.Add(row);
            bool wasEditing=editing;Focus(found.Count==0?null:found[0]);editing=wasEditing;
        }
        static bool Eligible(ItemData d,ItemType t,Player p) {
            return d!=null && d.ItemType==t && (t==ItemType.PassiveProps || t==ItemType.Weapon || t==ItemType.Armor || Array.IndexOf(supplyKinds,t)>=0)
                && d.IsFinished && d.IsCanDrop && DropItemMgr.IsDropItemUnlocked(d,p) && CanClaim(d,p);
        }
        static void ReadBook() {
            loaded=true;book.Clear();found.Clear();page=0;hasQuality=false;
            if(view==null || group==3 || !view.Same(Session.Read()))return;
            int skipped;
            book.AddRange(Catalog(kinds[group],out skipped));
            hasQuality=book.Exists(r=>r.mask!=0);
            CatalogFilters();
            Filter(query);
            status="已载入 "+book.Count+" 件"+labels[group]+(skipped>0?"  ·  跳过 "+skipped+" 条异常记录":"  ·  只显示已解锁且可掉落的物品");
        }
        static List<Pickable> Catalog(ItemType type,out int warnings){
            var book=new List<Pickable>();warnings=0;
            if(view==null || !view.Same(Session.Read()))return book;
            var db=GlobalManager.EntityDataAssetMgr;
            var p=GlobalManager.PlayerMgr.LocalPlayer;
            if(db==null || p==null){status="物品表尚未就绪，请稍后刷新";return book;}
            
            var rows=db.GetItemDataListByType(type);
            if(rows==null){status="当前没有可用物品，请稍后刷新";return book;}
            var seen=new HashSet<string>(StringComparer.Ordinal);
            int skipped=0,withPerks=0;
            int count=rows.Count;
            for(int i=0;i<count;i++) {
                try {
                    ItemData d=rows[i];
                    if(!Eligible(d,type,p))continue;
                    string key=d.ID;
                    if(string.IsNullOrWhiteSpace(key) || !seen.Add(key))continue;
                    string title=PlainName(d.NameText);
                    if(title.Length==0)title=PlainName(d.EffectNameText);
                    var item=new Pickable(type,key,title.Length==0?key:title);
                    book.Add(item);
                    Describe(item,d);
                    
                    if(type==ItemType.Weapon)for(int slot=0;slot<3;slot++){
                        var pool=Pool(d,slot);
                        if(pool!=null && pool.Count>0){item.tags.Add("可附魔");withPerks++;break;}
                    }
                }catch(Exception e){if(++skipped==1)Plugin.Journal.LogWarning(e);}
            }
            book.Sort((a,b)=>StringComparer.CurrentCultureIgnoreCase.Compare(a.name,b.name));
            Plugin.Journal.LogInfo("Catalog "+type+" "+book.Count+" available, "+skipped+" warnings");
            if(type!=ItemType.PassiveProps)Plugin.Journal.LogInfo("Selectable rarities: "+book.FindAll(r=>r.mask!=0).Count);
            if(type==ItemType.Weapon)Plugin.Journal.LogInfo("Weapons with perk options: "+withPerks);
            if(type==ItemType.Weapon)Plugin.Journal.LogInfo("Weapons with skills: "+book.FindAll(r=>Array.Exists(r.moves,m=>!string.IsNullOrEmpty(m))).Count);
            warnings=skipped;
            return book;
        }
        static bool Valid(float f){return !float.IsInfinity(f) && !float.IsNaN(f);}
        static void Drop(Session s,Pickable choice,IntPtr room) {
            var stage=GlobalManager.StageMgr;
            var mgr=GlobalManager.ItemMgr;
            if(s==null || s.camp || !s.Same(Session.Read()) || room==IntPtr.Zero || stage.CurRoom.Pointer!=room || mgr==null || Time.timeScale<=0)
                throw new InvalidOperationException("请在原战斗房间内解除暂停后重试");
            if(Time.unscaledTime<nextDrop)throw new InvalidOperationException("掉落间隔为 1 秒");
            var p=GlobalManager.PlayerMgr.LocalPlayer;
            Vector3 at=p.OwnerHero.position;
            if(!Valid(at.x)||!Valid(at.y)||!Valid(at.z))throw new InvalidOperationException("无法确定角色位置");
            nextDrop=Time.unscaledTime+1f;
            if(choice!=null) {
                var db=GlobalManager.EntityDataAssetMgr;
                ItemData d=db==null?null:db.GetItemDataByID(choice.type,choice.id);
                if(!Eligible(d,choice.type,p) || d.ID!=choice.id)throw new InvalidOperationException("物品已不可用，请刷新列表");
                var item=mgr.CreateItemObjectAndDrop(d,at,ItemNetworkCtrl.ItemOwnerType.All,0UL,new Vector3(),0f,0f);
                if(item==null)throw new InvalidOperationException("游戏未返回物品，请先检查地面");
                status="已掉落  ·  "+choice.name+"  × 1";
                return;
            }
            var gems=GlobalManager.InscriptionMgr;
            Il2CppSystem.Collections.Generic.List<UnKnownGemRuntimeData> batch;
            if(gems==null || !gems.TryGetDropGemList(p.ID,out batch) || batch==null || batch.Count==0) {
                status="本次未获得灵魂石，请确认当前冒险和关卡允许原石掉落";return;
            }
            int total=batch.Count,done=0;
            for(int i=0;i<total;i++) {
                var gem=batch[i];
                if(gem==null || gem.Data==null || gem.Data.ItemType!=ItemType.UnKnownGem)continue;
                if(!s.Same(Session.Read()) || stage.CurRoom.Pointer!=room)break;
                var item=mgr.CreateItemObjectAndDrop(gem,at,ItemNetworkCtrl.ItemOwnerType.All,0UL,new Vector3(),0f,0f);
                if(item!=null)done++;
            }
            status="灵魂石原石  ·  已掉落 "+done+" / "+total+" 颗，请检查地面";
        }
        static void RequestDrop(Pickable row) {
            editing=false;
            if(!RunReady || !view.Same(Session.Read())){status="请等待单人战斗就绪";return;}
            var room=GlobalManager.StageMgr.CurRoom.Pointer;
            Ask(row==null?"请求一批灵魂石原石？数量和词条由游戏决定，可能计入本局掉落次数。":
                "在脚边掉落「"+row.name+"」× 1？可自行拾取，当前装备保持不变。",s=>Drop(s,row,room));
        }
        static void Loot() {
            for(int j=0;j<4;j++) {
                if(Btn(20+120*j,146,114,36,labels[j],j==group&&!supplies&&!treasury?Marked:Plain)) {
                    group=j;ClearLoot();
                }
            }
            if(Btn(500,146,114,36,"宝藏管理",treasury?Marked:Plain,view!=null)){
                group=0;ClearLoot();treasury=true;ReadBook();ScanHoldings();
            }
            if(Btn(620,146,114,36,"道具补给",supplies?Marked:Plain,view!=null))LoadSupply(0);
            if(view!=null && treasury){Treasury();return;}
            if(view!=null && forging && focus!=null){Forge();return;}
            if(view==null || (group==3 && !RunReady)) {
                Tile(20,202,714,338,Surface,Rim);
                Glyph(349,270,56,group==3?12:2,Gold);
                Txt(42,348,670,40,"进入单人冒险的战斗房间后可用",19,Text,1,true);
                Txt(42,396,670,34,"掉落在角色脚边，自行拾取。营地和多人模式下无法生成物品。",15,Muted,1);
                return;
            }
            bool active=Time.timeScale>0 && Time.unscaledTime>=nextDrop;
            if(group==3) {
                Tile(20,202,714,342,Surface,Rim);
                Tile(48,231,58,58,0x183B41,0x386D6D);Glyph(60,243,34,12,Sea);
                Txt(125,230,560,32,"灵魂石原石",20,Text,0,true);
                Txt(125,265,560,25,"按当前冒险的掉落规则生成",14,Sea);
                Tile(48,309,658,1,Rim);
                Txt(48,328,644,32,"数量、等级和词条由游戏决定。",16,Text);
                Txt(48,360,644,32,"请在地面拾取，鉴定和结算沿用游戏流程。",16,Text);
                Txt(48,403,650,38,"可能消耗本局掉落次数。当前关卡不满足条件时可能没有掉落。",14,Gold);
                if(Btn(48,462,658,52,"请求掉落一批原石",Go,active))RequestDrop(null);
                return;
            }
            Atlas();
        }
    }
}

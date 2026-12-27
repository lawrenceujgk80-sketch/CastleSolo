using System;
using System.Collections.Generic;
using UnityEngine;
using LC2;
namespace CastleSolo {
    internal static partial class Panel {
        sealed class Enchant {internal string key,caption,detail;}
        sealed class Loadout {
            internal int level=-1,rare=-1;
            internal string[] enchant={"","",""};
            internal bool HasPerk {get{return Array.Exists(enchant,x=>x!="");}}
            internal string Serialize(string id) {return id+"|"+level+"|"+rare+"|"+string.Join("|",enchant);}
            internal Loadout Copy(){return new Loadout{level=level,rare=rare,enchant=(string[])enchant.Clone()};}
        }
        static readonly string[] rarities={"粗糙","普通","精良","稀有","史诗","传说"};
        static string Rarity(int n){return n>=0 && n<rarities.Length?rarities[n]:"默认";}
        static string StarList {get{return "favorite"+group;}}
        static string StarKey(Pickable row){
            if(!supplies)return StarList;
            return row.family=="药水"?"supplies2":"supplies"+supplyTab;
        }
        static string SetKey {get{return "plan"+setIndex+"-"+group;}}
        static string SetName {get{return "方案 "+(setIndex+1);}}
        static int setIndex,quality=-1,typeIndex;
        static bool onlyStars;
        static Pickable focus;
        static Loadout setup=new Loadout();
        static readonly List<string> categories=new List<string>();
        static void ResetBook(){
            onlyStars=false;quality=-1;typeIndex=0;categories.Clear();categories.Add("全部类型");
            focus=null;setup=new Loadout();
        }
        static void CatalogFilters(){
            categories.Clear();categories.Add(group==0?"全部流派":"全部类型");typeIndex=0;
            foreach(var r in book) {
                if(r.family!="" && !categories.Contains(r.family))categories.Add(r.family);
                if(group==1 && r.tags.Contains("可附魔") && !categories.Contains("可附魔"))categories.Insert(1,"可附魔");
                if(group==0)foreach(var tag in r.tags)if(!categories.Contains(tag))categories.Add(tag);
            }
        }
        static void Focus(Pickable r) {
            comparing=false;
            focus=r;editing=false;setup=new Loadout();
            if(r!=null && group==1)ReadPerks(r);
        }
        static bool Fits(Pickable r){
            if(onlyStars && !Lists.Get(StarKey(r)).Contains(r.id))return false;
            if(quality>=0 && (group==0?r.baseLevel!=quality:(r.mask & (1<<quality))==0))return false;
            return typeIndex==0 || r.family==categories[typeIndex] || r.tags.Contains(categories[typeIndex]);
        }
        static void NextLevel() {
            for(int k=0;k<8;k++){
                setup.level=setup.level>=6?-1:setup.level+1;
                if(setup.level<0 || focus.stats[setup.level]!=null)return;
            }
        }
        static void NextRare() {
            for(int k=0;k<7;k++){
                setup.rare=setup.rare>=5?-1:setup.rare+1;
                if(setup.rare<0 || (focus.mask & (1<<setup.rare))!=0)return;
            }
        }
        static string PerkLabel(int i){
            var value=focus.perks[i].Find(x=>x.key==setup.enchant[i]);
            return value==null?"默认":value.caption;
        }
        static void NextPerk(int i){
            var pool=focus.perks[i];
            int k=pool.FindIndex(x=>x.key==setup.enchant[i])+1;
            while(k<pool.Count && Array.IndexOf(setup.enchant,pool[k].key)>=0)k++;
            setup.enchant[i]=k==pool.Count?"":pool[k].key;
        }
        static void SavePart(){
            if(group==0) {
                status=Lists.Toggle(SetKey,focus.id,8)?"已加入"+SetName:"已移出"+SetName;
            }else{
                Lists.Put(SetKey,new List<string>{setup.Serialize(focus.id)});
                status=SetName+" 已保存"+labels[group]+"  ·  "+focus.name;
            }
        }
        static Loadout Decode(string code,out string id) {
            var parts=code.Split('|');id=parts[0];var value=new Loadout();
            if(parts.Length!=6 || !int.TryParse(parts[1],out value.level)|| !int.TryParse(parts[2],out value.rare) ||
                value.level< -1||value.level>6||value.rare< -1||value.rare>5)throw new InvalidOperationException("请重新保存搭配");
            Array.Copy(parts,3,value.enchant,0,3);return value;
        }
        static void Recall(){
            var list=Lists.Get(SetKey);
            if(list.Count==0){status="此方案尚未保存"+labels[group];return;}
            if(group==0){Focus(book.Find(x=>list.Contains(x.id)));return;}
            string id;var plan=Decode(list[0],out id);
            var item=book.Find(x=>x.id==id);
            if(item==null){status="方案中的物品当前不可用";return;}
            Focus(item);setup=plan;status="已载入"+SetName+"  ·  "+item.name;
        }
        static void RequireRoom(Session s,IntPtr room) {
            if(s==null || s.camp || !s.Same(Session.Read()) || room==IntPtr.Zero || GlobalManager.StageMgr.CurRoom.Pointer!=room || Time.timeScale<=0)
                throw new InvalidOperationException("请在原战斗房间内解除暂停后重试");
        }
        sealed class Intent {
            internal ItemType type;
            internal string id;
            internal Loadout plan;
            internal Intent(ItemType t,string key,Loadout v){type=t;id=key;plan=v;}
        }
        static List<Intent> SetParts() {
            var set=new List<Intent>();
            if(group==0){
                foreach(string id in Lists.Get(SetKey))set.Add(new Intent(ItemType.PassiveProps,id,null));
            }else for(int i=1;i<3;i++){
                var rows=Lists.Get("plan"+setIndex+"-"+i);
                if(rows.Count==0)continue;
                string id;var plan=Decode(rows[0],out id);
                set.Add(new Intent(kinds[i],id,plan));
            }
            return set;
        }
        static void Deliver(Session s,List<Intent> requests,IntPtr room) {
            RequireRoom(s,room);
            if(Time.unscaledTime<nextDrop || queue.Count!=0 || requests.Count<1 || requests.Count>10 || requests.FindAll(i=>i.type==ItemType.PassiveProps).Count>8)
                throw new InvalidOperationException("请等待上次拾取结束，单次最多 8 件宝藏和 2 件装备");
            var p=GlobalManager.PlayerMgr.LocalPlayer;
            var mgr=GlobalManager.ItemMgr;
            if(mgr==null)throw new InvalidOperationException("物品管理器尚未就绪");
            var data=new List<ItemData>();
            foreach(var op in requests){
                var d=Lookup(op.type,op.id);
                if(!Eligible(d,op.type,p)||d.ID!=op.id)throw new InvalidOperationException("有物品不可用，请重新选择");
                if(op.plan!=null && op.plan.rare>=0 && ((int)d.ItemRareTypeFlag & (1<<op.plan.rare))==0)
                    throw new InvalidOperationException("所选品质不可用，请重新选择");
                data.Add(d);
            }
            Vector3 at=p.OwnerHero.position;
            if(!Valid(at.x)||!Valid(at.y)||!Valid(at.z))throw new InvalidOperationException("角色位置无效");
            nextDrop=Time.unscaledTime+1;
            int done=0;
            try {
                foreach(var op in requests){
                    RequireRoom(s,room);
                    var d=data[done];
                    var obj=op.plan==null?mgr.CreateItemObjectAndDrop(d,at,ItemNetworkCtrl.ItemOwnerType.All,0UL,new Vector3(),0f,0f):
                        mgr.CreateItemObjectAndDrop(PrepareGear(d,op.plan),at,ItemNetworkCtrl.ItemOwnerType.All,0UL,new Vector3(),0f,0f);
                    if(obj==null)throw new InvalidOperationException("游戏未返回物品，请检查地面");
                    done++;
                    if(op.type==ItemType.PassiveProps)Schedule(obj,room,PlainName(d.NameText));
                }
            }catch(Exception e){if(done==0)throw;Plugin.Journal.LogWarning(e);status="已生成 "+done+" / "+requests.Count+" 件，已停止，请检查地面";return;}
            status=queue.Count>0?"已生成 "+done+" 件，等待游戏允许拾取":"已掉落 "+done+" 件物品，请自行拾取";
        }
        static void RequestItems(bool whole) {
            if(!RunReady || !view.Same(Session.Read()))return;
            editing=false;
            var items=whole?SetParts():new List<Intent>{new Intent(focus.type,focus.id,group==0?null:setup.Copy())};
            if(items.Count==0){status="请先保存方案";return;}
            var room=GlobalManager.StageMgr.CurRoom.Pointer;
            string title=whole?SetName+" 共 "+items.Count+" 件":focus.name;
            Ask(title+(group==0?"，生成后尝试自动拾取。空间不足时留在地面。":"，生成在脚边，不会自动替换装备。"),s=>Deliver(s,items,room));
        }
    }
}

using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
using Entry=LC2.Power.PowerEntry;
using Entries=Il2CppSystem.Collections.Generic.List<LC2.Power.PowerEntry>;
namespace CastleSolo {
    internal static partial class Panel {
        static void PaintIcon(Pickable row,int x,int y,int size) {
            int symbol=row.type==kinds[1]?20:row.type==kinds[2]?0:row.family=="祝福"?6:row.family=="诅咒"?14:row.family=="赝品"?19:18;
            int color=row.type==kinds[1]?Gold:row.type==kinds[2]?Sea:row.tags.Contains("红色")?Rose:row.tags.Contains("绿色")?Sea:row.tags.Contains("蓝色")?0x89B9FF:Gold;
            Glyph(x+5,y+5,size-10,symbol,color);
        }
        static ItemData Lookup(ItemType type,string id) {
            var db=GlobalManager.EntityDataAssetMgr;
            if(db==null)return null;
            var d=db.GetItemDataByID(type,id);
            if(d!=null && d.ID==id && d.ItemType==type)return d;
            var rows=db.GetItemDataListByType(type);
            if(rows!=null)for(int j=0;j<rows.Count;j++){var x=rows[j];if(x!=null && x.ID==id && x.ItemType==type)return x;}
            return null;
        }
        static bool CanClaim(ItemData d,Player p){return GlobalManager.DLCMgr!=null && GlobalManager.DLCMgr.CanClaimItem(d,p);}
        static Entries Pool(ItemData d,int slot) {
            return slot==0?d.Slot1RandomWeaponPerkList:slot==1?d.Slot2RandomWeaponPerkList:d.Slot3RandomWeaponPerkList;
        }
        static string Stat(EquipmentStatValueType type,float v){
            if(type==EquipmentStatValueType.None || v==0)return "";
            string name;
            bool pct=false;
            switch(type){
                case EquipmentStatValueType.InterAtk:name="攻击";break;
                case EquipmentStatValueType.InterMaxHp:name="生命";break;
                case EquipmentStatValueType.InterMaxHpRate:name="生命上限";pct=true;break;
                case EquipmentStatValueType.InterMaxMp:name="魔法";break;
                case EquipmentStatValueType.InterSpdRate:name="移速";pct=true;break;
                case EquipmentStatValueType.InterSkillAtkRate:name="技能伤害";pct=true;break;
                case EquipmentStatValueType.InterCrit:name="暴击率";pct=true;break;
                case EquipmentStatValueType.InterCritDamageRate:name="暴击伤害";pct=true;break;
                case EquipmentStatValueType.InterAtkSpdRate:name="攻速";pct=true;break;
                case EquipmentStatValueType.InterSummonAtkRate:name="召唤伤害";pct=true;break;
                case EquipmentStatValueType.InterDef:name="防御";break;
                case EquipmentStatValueType.InterHeavyAtkRate:name="重击伤害";pct=true;break;
                case EquipmentStatValueType.InterFireAtk:name="火攻";break;
                case EquipmentStatValueType.InterIceAtk:name="冰攻";break;
                case EquipmentStatValueType.InterPoisonAtk:name="毒攻";break;
                case EquipmentStatValueType.InterElectricAtk:name="电攻";break;
                default:name=type.ToString();break;
            }
            return name+" "+(pct?v*100:v).ToString("0.##")+(pct?"%":"")+"  ";
        }
        static string Stats(EquipmentUpgradeableData data){
            return data==null?"":Stat(data.MainStatType,data.MainStatValue)+Stat(data.SubStatType,data.SubStatValue);
        }
        static void Describe(Pickable row,ItemData d) {
            if(Array.IndexOf(supplyKinds,row.type)>=0){
                var consumable=row.type==ItemType.ExhaustProps?d.TryCast<ExhaustPropsData>():null;
                row.family=row.type==ItemType.Food?"食物":row.type==ItemType.ActiveProps?"主动道具":consumable!=null && consumable.IsPotion?"药水":"消耗品";
                return;
            }
            row.baseLevel=(int)d.ItemBaseLevel;row.mask=(int)d.ItemRareTypeFlag;
            if(row.type==ItemType.Weapon) {
                var w=d.TryCast<WeaponData>();if(w==null)return;
                row.family=PlainName(WeaponTypeExtensions.GetLocNameText(w.WeaponType));
                if(row.family=="")row.family=w.WeaponType.ToString();
                var levels=w.EquipmentUpgradeableDataDic;
                for(int j=0;j<=6;j++)if(levels!=null && levels.ContainsKey((ItemLevel)j))
                {
                    var data=levels[(ItemLevel)j];row.stats[j]=Stats(data);
                    if(data!=null && !string.IsNullOrWhiteSpace(data.SkillTypeStr)){
                        string label=MoveName(data.SkillTypeStr);row.moves[j]=label;
                        if(!row.tags.Contains(label))row.tags.Add(label);
                    }
                }
            }else if(row.type==ItemType.Armor){
                var a=d.TryCast<ArmorData>();if(a==null)return;
                row.family=a.ArmorType==ArmorType.Light?"轻甲":a.ArmorType==ArmorType.Heavy?"重甲":a.ArmorType==ArmorType.Cloth?"布甲":"通用防具";
                var levels=a.EquipmentUpgradeableDataDic;
                for(int j=0;j<=6;j++)if(levels!=null && levels.ContainsKey((ItemLevel)j))
                    row.stats[j]=Stats(levels[(ItemLevel)j]);
            }else{
                var t=d.TryCast<PassivePropsData>();if(t==null)return;
                row.family=t.IsCurse?"诅咒":t.IsBless?"祝福":t.IsFake?"赝品":"普通";
                if(t.Red>0)row.tags.Add("红色");if(t.Blue>0)row.tags.Add("蓝色");if(t.Green>0)row.tags.Add("绿色");
                var list=d.ClassificationDataList;
                if(list!=null)for(int j=0;j<list.Count;j++){
                    var tag=list[j];if(tag==null)continue;
                    string title=PlainName(PassivePropsClassificationExtensions.NameText(tag.mClassification));
                    if(title!="" && !row.tags.Contains(title))row.tags.Add(title);
                }
            }
        }
        static string ItemIntro(Pickable row) {
            if(row.intro!=null)return row.intro;
            row.intro="";
            try{
                var d=Lookup(row.type,row.id);if(d==null)return "";
                if(row.type==ItemType.PassiveProps){
                    var treasure=d.TryCast<PassivePropsData>();
                    var entry=treasure==null?null:treasure.PowerEntry;
                    if(entry!=null)row.intro=Clean(entry.GetIntroText(GlobalManager.PlayerMgr.LocalPlayer));
                }
                if(row.type==ItemType.ExhaustProps){
                    var prop=d.TryCast<ExhaustPropsData>();
                    if(prop!=null)try{row.intro=Clean(prop.EffectIntroText(GlobalManager.PlayerMgr.LocalPlayer));}catch(Exception){}
                }
                if(row.intro=="")row.intro=Clean(d.IntroText);
                if(row.intro=="")row.intro=Clean(d.GetIntroText(GlobalManager.PlayerMgr.LocalPlayer));
            }catch(Exception){}
            return row.intro;
        }
        static void ReadPerks(Pickable row) {
            if(row.perksRead || row.type!=ItemType.Weapon)return;
            row.perksRead=true;
            var d=Lookup(row.type,row.id);if(d==null)return;
            for(int i=0;i<3;i++){
                var pool=Pool(d,i);
                if(pool==null)continue;
                for(int j=0;j<pool.Count;j++){
                    var entry=pool[j];if(entry==null || string.IsNullOrEmpty(entry.mPowerType))continue;
                    var title=PlainName(entry.GetNameText());
                    string caption=title.Length==0?entry.mPowerType:title;
                    string detail="";
                    try{detail=Clean(entry.GetIntroText(GlobalManager.PlayerMgr.LocalPlayer));}catch(Exception){}
                    row.perks[i].Add(new Enchant{key=entry.mPowerType,caption=caption+(entry.mLevel>0?" Lv"+entry.mLevel:""),detail=detail});
                }
            }
        }
        static ItemRuntimeData PrepareGear(ItemData d,Loadout plan) {
            var runtime=d.CreateItemRuntimeData();
            if(runtime==null)throw new InvalidOperationException("游戏无法创建这件装备");
            if(plan.level>=0){
                if(plan.level>(int)runtime.MaxItemLevel)throw new InvalidOperationException("等级超出装备上限");
                runtime.SetCurItemLevel((ItemLevel)plan.level);
                if((int)runtime.CurItemLevel!=plan.level)throw new InvalidOperationException("游戏未接受等级");
            }
            if(plan.rare>=0){
                runtime.SetCurRareType((ItemRareType)plan.rare);
                if((int)runtime.CurItemRare!=plan.rare)throw new InvalidOperationException("游戏未接受品质");
            }
            if(!plan.HasPerk)return runtime;
            var wr=runtime.TryCast<WeaponRuntimeData>();
            if(wr==null)throw new InvalidOperationException("该装备没有武器附魔槽");
            var current=wr.PerkEntryList;
            for(int i=0;i<3;i++) {
                if(plan.enchant[i]=="")continue;
                var pool=Pool(d,i);
                Entry picked=null;
                if(pool!=null)for(int j=0;j<pool.Count;j++){
                    var entry=pool[j];if(entry!=null && entry.mPowerType==plan.enchant[i]){picked=entry;break;}
                }
                if(picked==null || current==null || i>=current.Count || !wr.IsSlotRandomPerkValid(picked,i,true))
                    throw new InvalidOperationException("此品质或槽位不支持所选附魔，请改用默认");
                wr.SetPerk(i,new Entry(picked));
            }
            return runtime;
        }
        static void UpgradeLive(bool weapon,bool apply,IntPtr expected) {
            var hero=GlobalManager.PlayerMgr.LocalPlayer.OwnerHero;
            var w=hero.Weapon;var a=hero.Armor;
            Item item=weapon?(Item)w:(Item)a;
            if(item==null || item.RuntimeData==null)throw new InvalidOperationException("当前没有可强化的装备");
            IntPtr id=item.Pointer;
            if(apply && expected!=id)throw new InvalidOperationException("当前装备已变化");
            if(!(weapon?w.IsCanUpgradeLevel():a.IsCanUpgradeLevel()))throw new InvalidOperationException("该装备目前不能升级");
            int before=(int)item.RuntimeData.CurItemLevel;
            if(!apply){
                var room=GlobalManager.StageMgr.CurRoom.Pointer;
                Ask("当前"+(weapon?"武器":"防具")+" Lv"+before+" 强化一级？将直接作用于本局已穿戴装备。",s=>{
                    RequireRoom(s,room);UpgradeLive(weapon,true,id);
                });return;
            }
            if(weapon)w.EquipmentUpgrade(1);else a.EquipmentUpgrade(1);
            int after=(int)item.RuntimeData.CurItemLevel;
            status=after>before?"已强化  Lv"+before+" → Lv"+after:"游戏未确认升级，请检查装备";
        }
        sealed class Waiting {internal Item item;internal IntPtr room;internal float until;internal string title;}
        static readonly List<Waiting> queue=new List<Waiting>();
        static void Schedule(Item item,IntPtr room,string title){
            queue.Add(new Waiting{item=item,room=room,title=title,until=Time.unscaledTime+4f});
        }
        static void ProcessPickups() {
            if(queue.Count==0)return;
            var s=Session.Read();
            if(!RunReady || !view.Same(s)){queue.Clear();return;}
            var task=queue[0];
            if(task.room!=GlobalManager.StageMgr.CurRoom.Pointer){queue.Clear();return;}
            if(task.item==null){queue.RemoveAt(0);return;}
            var check=s.bag.GetPickUpType(task.item);
            if(check==BagSystem.CheckPickUpType.WaitDropping && Time.unscaledTime<task.until)return;
            queue.RemoveAt(0);
            // The IL2CPP wrapper has an optional native array that the legacy compiler cannot bind.
            var take=typeof(BagSystem).GetMethod("TryPickUp");
            bool ok=check==BagSystem.CheckPickUpType.Succeed && take!=null && take.GetParameters().Length==5 &&
                (bool)take.Invoke(s.bag,new object[]{task.item,null,true,false,null});
            status=task.title+(ok?"  ·  已拾取":"  ·  未能自动拾取，请检查地面");
        }
    }
}

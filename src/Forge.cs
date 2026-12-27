using System;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static bool forging,tuning;
        static int forgeSlot,perkPage;
        static readonly string[] tuneNames={"攻击力","暴击率","暴击伤害","防御力","移动速度","攻击速度"};
        static readonly StatValueType[] tuneType={StatValueType.Atk_Add_0,StatValueType.Crit_Add_final,StatValueType.CritDmg_Add_0,StatValueType.Def_Add_final,StatValueType.Spd_Mul_0,StatValueType.AtkSpd_Mul_0};
        static readonly int[] tuneStep={5,5,10,2,5,5},tuneCap={100,100,200,40,50,100},tuneDraft=new int[6],tuneLive=new int[6];
        static readonly IntPtr[] bound=new IntPtr[2];
        static readonly HeroRuntimeData[] tuneOwner=new HeroRuntimeData[2];
        static bool HasTuning{get{return bound[0]!=IntPtr.Zero || bound[1]!=IntPtr.Zero;}}
        static Item CurrentGear(int k){
            var h=GlobalManager.PlayerMgr.LocalPlayer.OwnerHero;
            return h==null?null:k==0?(Item)h.Weapon:(Item)h.Armor;
        }
        static string TuneKey(int i){return "CastleSolo.Equipped."+i;}
        static void ClearTune(int k){
            for(int i=k*3;i<k*3+3;i++){
                try{if(tuneLive[i]!=0 && tuneOwner[k]!=null)tuneOwner[k].RemoveAttributeChange(tuneType[i],TuneKey(i),true,false);}
                catch(Exception ex){Plugin.Journal.LogWarning(ex);}
                tuneLive[i]=0;
            }
            bound[k]=IntPtr.Zero;tuneOwner[k]=null;
        }
        static void CheckTune(){
            for(int k=0;k<2;k++)if(bound[k]!=IntPtr.Zero){
                var gear=CurrentGear(k);
                if(gear==null || gear.Pointer!=bound[k])ClearTune(k);
            }
        }
        static string TuneAmount(int i,int n){return "+"+n+(i%3==0?"":"%");}
        static void ApplyTune(Session s,int k,IntPtr room,IntPtr ptr,int[] values){
            RequireRoom(s,room);
            var gear=CurrentGear(k);
            if(gear==null || ptr==IntPtr.Zero || gear.Pointer!=ptr)throw new InvalidOperationException("已换装，请重新确认");
            for(int i=k*3;i<k*3+3;i++)if(values[i]<0 || values[i]>tuneCap[i])throw new InvalidOperationException("加成超出范围");
            ClearTune(k);
            try{
                for(int i=k*3;i<k*3+3;i++){
                    if(values[i]==0)continue;
                    tuneOwner[k]=s.hero;bound[k]=ptr;tuneLive[i]=values[i];
                    s.hero.AddAttributeChange(tuneType[i],i%3==0?values[i]:values[i]/100f,10000f,TuneKey(i),false,false);
                }
            }catch{ClearTune(k);throw;}
            status=bound[k]==IntPtr.Zero?"已撤销加成":"已应用本局穿戴加成，换装或停止增强时撤销";
        }
        static void TunePage(){
            int k=group-1;
            var gear=RunReady?CurrentGear(k):null;
            bool ok=gear!=null && gear.RuntimeData!=null && gear.RuntimeData.Data!=null && Time.timeScale>0;
            string title=ok?PlainName(gear.RuntimeData.Data.NameText):"进入单人战斗后可应用";
            Tile(20,238,714,250,Surface,Rim);
            Txt(37,248,678,33,"身上"+labels[group]+"   /   "+title,17,Gold,0,true);
            for(int j=0;j<3;j++){
                int i=k*3+j,y=291+j*50;
                Txt(40,y,125,38,tuneNames[i],15,Text,0,true);
                Txt(170,y,161,38,"生效中   "+TuneAmount(i,tuneLive[i]),14,Muted);
                if(Btn(338,y,50,38,"−",Plain,tuneDraft[i]>0))tuneDraft[i]-=tuneStep[i];
                Txt(393,y,100,38,TuneAmount(i,tuneDraft[i]),18,Sea,1,true);
                if(Btn(500,y,50,38,"+",Plain,tuneDraft[i]<tuneCap[i]))tuneDraft[i]+=tuneStep[i];
                if(Btn(558,y,72,38,"最高",Pick))tuneDraft[i]=tuneCap[i];
                if(Btn(637,y,76,38,"清零"))tuneDraft[i]=0;
            }
            Txt(39,442,670,33,"加成作用于当前角色，换装或停止增强时撤销。与战斗增强叠加，受游戏上限影响。",13,Muted);
            if(Btn(20,501,216,48,"身上"+labels[group]+" +1",Plain,ok))UpgradeLive(k==0,false,IntPtr.Zero);
            if(Btn(244,501,216,48,"撤销此加成",Risk,bound[k]!=IntPtr.Zero))ClearTune(k);
            if(Btn(468,501,266,48,"应用到当前"+labels[group],Go,ok)){
                var ptr=gear.Pointer;var room=GlobalManager.StageMgr.CurRoom.Pointer;var values=(int[])tuneDraft.Clone();
                string details="";
                for(int i=k*3;i<k*3+3;i++)details+=" "+tuneNames[i]+TuneAmount(i,values[i]);
                Ask(title+"  ·  "+details+"。仅本局穿戴期间有效。",s=>ApplyTune(s,k,room,ptr,values));
            }
        }
        static void Forge(){
            if(Btn(20,193,126,33,"‹  返回图鉴")){forging=false;return;}
            if(Btn(154,193,175,33,"定制掉落",tuning?Plain:Marked))tuning=false;
            if(Btn(337,193,184,33,"穿戴加成",tuning?Marked:Plain))tuning=true;
            Txt(528,193,201,33,tuning?"本局有效":"预览  ·  确认后掉落",13,Muted,2);
            if(tuning){TunePage();return;}
            var r=focus;
            int lv=setup.level<0?r.baseLevel:setup.level;
            Tile(20,238,714,78,Surface,Rim);PaintIcon(r,30,247,60);
            Txt(100,243,327,31,r.name+"   ·   "+Rarity(setup.rare),17,Gold,0,true);
            Txt(100,275,436,30,lv>=0 && lv<=6?(r.stats[lv]??"默认属性")+"  "+r.moves[lv]:"默认属性",14,Sea);
            if(Btn(445,248,122,30,"最高等级品质",Marked)){var max=Best(r);setup.level=max.level;setup.rare=max.rare;}
            if(Btn(574,248,145,30,"恢复默认"))setup=new Loadout();
            for(int j=-1;j<=6;j++){
                if(Btn(20+(j+1)*90,324,84,31,j<0?"默认等级":"Lv"+j,setup.level==j?Pick:Plain,j<0 || r.stats[j]!=null))setup.level=j;
            }
            for(int j=-1;j<=5;j++){
                if(Btn(20+(j+1)*102,361,96,31,j<0?"默认品质":Rarity(j),setup.rare==j?Marked:Plain,j<0 || (r.mask&(1<<j))!=0))setup.rare=j;
            }
            if(group==1 && Array.Exists(r.perks,p=>p.Count>0)){
                if(r.perks[forgeSlot].Count==0)forgeSlot=Array.FindIndex(r.perks,p=>p.Count>0);
                for(int j=0;j<3;j++)if(Btn(20+176*j,399,171,30,"槽 "+(j+1)+"  "+PerkLabel(j),j==forgeSlot?Pick:Plain,r.perks[j].Count>0)){
                    forgeSlot=j;perkPage=0;
                }
                var list=r.perks[forgeSlot];
                if(Btn(549,399,44,30,"",Plain,perkPage>0,10))perkPage--;
                Txt(595,399,92,30,(perkPage+1)+" / "+(list.Count/4+1),13,Muted,1);
                if(Btn(690,399,44,30,"",Plain,perkPage<list.Count/4,11))perkPage++;
                for(int j=0;j<4 && j+perkPage*4<=list.Count;j++){
                    int n=j+perkPage*4-1;
                    var perk=n<0?null:list[n];string id=n<0?"":perk.key;
                    bool selected=setup.enchant[forgeSlot]==id;
                    if(Btn(20+180*j,436,174,38,n<0?"游戏默认":perk.caption,selected?Marked:Plain,n<0 || selected || Array.IndexOf(setup.enchant,id)<0,-1,n<0?"清除当前附魔选择":perk.detail))setup.enchant[forgeSlot]=id;
                }
                Txt(22,477,709,24,"仅显示该槽的游戏候选。实际槽数由品质决定，悬停查看附魔说明。",13,Muted);
            }else{
                Txt(22,401,710,37,group==1?"技能随武器与等级变化。可在图鉴搜索技能名称，选择对应武器。":"防具沿用原有属性，穿戴后可在「穿戴加成」调整数值。",14,Muted);
                if(group==1 && Btn(20,445,224,42,"查看可附魔武器",Pick,categories.Contains("可附魔"))){
                    forging=false;typeIndex=categories.IndexOf("可附魔");onlyStars=false;quality=-1;Filter("");return;
                }
            }
            if(Btn(20,509,144,42,SetName+"   ›"))setIndex=(setIndex+1)%3;
            if(Btn(172,509,195,42,"保存"+labels[group],Pick))SavePart();
            if(Btn(375,509,359,42,RunReady?"确认掉落所选"+labels[group]:"进入战斗后可掉落",Go,RunReady && Time.timeScale>0 && queue.Count==0 && Time.unscaledTime>=nextDrop))RequestItems(false);
        }
    }
}

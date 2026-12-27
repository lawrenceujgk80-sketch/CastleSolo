using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static bool comparing;
        static string worn="";
        static float compareAt;
        static readonly Dictionary<string,string> movesByKey=new Dictionary<string,string>();
        static string MoveName(string key){
            string title;
            if(movesByKey.TryGetValue(key,out title))return title;
            title=key;
            try{
                var mgr=GlobalManager.SkillMgr;
                var data=mgr==null?null:mgr.GetSkillDataBySkillTypeStr(key);
                if(data!=null){
                    var label=PlainName(data.LocFunc_GetNameText());
                    if(label!="")title=label;
                }
            }catch(Exception){}
            return movesByKey[key]=title;
        }
        static Loadout Best(Pickable r){
            var result=new Loadout();
            for(int j=0;j<7;j++)if(r.stats[j]!=null)result.level=j;
            for(int j=0;j<6;j++)if((r.mask&(1<<j))!=0)result.rare=j;
            return result;
        }
        static string Equipped(int kind){
            if(view==null || !view.Same(Session.Read()))return "请等待场景就绪";
            var h=GlobalManager.PlayerMgr.LocalPlayer.OwnerHero;
            if(h==null)return "尚未装备";
            var item=kind==1?(Item)h.Weapon:(Item)h.Armor;
            if(item==null || item.RuntimeData==null || item.RuntimeData.Data==null)return "尚未装备";
            var rt=item.RuntimeData;int n=(int)rt.CurItemLevel;
            var d=rt.Data;var r=book.Find(x=>x.id==d.ID);
            string label="身上  "+PlainName(d.NameText)+"  Lv"+n;
            return label+(r!=null && n>=0 && n<=6 && r.stats[n]!=null?"   "+r.stats[n]:"  "+Rarity((int)rt.CurItemRare));
        }
        static void Workshop(Pickable r,int lv,string stats,string desc){
            if(Btn(444,307,81,27,comparing?"看详情":"对比",comparing?Pick:Plain,true,-1,"查看身上装备和所选装备的基础属性")){
                comparing=!comparing;compareAt=0;
            }
            if(Btn(530,307,98,27,"一键最高",Marked,true,-1,"仅预选最高等级与品质，保留已有附魔")){
                var max=Best(r);setup.level=max.level;setup.rare=max.rare;
            }
            if(Btn(633,307,86,27,"还原默认"))setup=new Loadout();
            if(comparing && Time.unscaledTime>=compareAt){
                compareAt=Time.unscaledTime+.45f;
                try{worn=Equipped(group);}catch{worn="暂时无法读取身上装备";}
            }
            string move=lv>=0 && lv<7?r.moves[lv]:null;
            string info=comparing?worn:!string.IsNullOrEmpty(move)?"技能  ·  "+move:desc;
            if(Hover(444,336,275,25))Tip(desc);
            Txt(445,335,274,26,info,12,Muted,0,false,!comparing);
            Txt(445,361,274,21,(comparing?"所选  ":"")+(string.IsNullOrEmpty(stats)?"按游戏基础值":stats),13,Sea);
        }
    }
}

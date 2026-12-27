using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static readonly ItemType[] supplyKinds={ItemType.ActiveProps,ItemType.ExhaustProps,ItemType.ExhaustProps,ItemType.Food};
        static readonly string[] supplyNames={"主动道具","全部消耗品","药水","食物"};
        static readonly int[] amounts={1,3,5};
        static bool supplies;
        static int supplyTab,amountIndex;
        static void LoadSupply(int category){
            group=0;ClearLoot();supplies=loaded=true;supplyTab=category;amountIndex=0;
            int warnings;
            foreach(var r in Catalog(supplyKinds[category],out warnings))if(category==1 || r.family==supplyNames[category])book.Add(r);
            Filter("");
            int potions=category==1?book.FindAll(x=>x.family=="药水").Count:0;
            status="已解锁且可掉落  ·  "+supplyNames[category]+"  "+book.Count+" 件"+(category==1?"  ·  含药水 "+potions+" 件":"")+(warnings>0?"  ·  部分资料不可读":"");
        }
        static void AskSupply(){
            var room=LiveRoom();
            if(room==null || focus==null || !supplies || focus.type!=supplyKinds[supplyTab] || Time.timeScale<=0)return;
            var ptr=room.Pointer;
            var requests=new List<Intent>();
            for(int i=0;i<amounts[amountIndex];i++)requests.Add(new Intent(focus.type,focus.id,null));
            Ask(focus.name+"  × "+requests.Count+"，掉落在角色脚边，请自行拾取。",s=>{
                RequireFight(s,ptr);Deliver(s,requests,ptr);
            });
        }
        static void SupplyCard(Pickable row){
            if(Btn(294,486,125,32,onlyStars?"已收藏":"只看收藏",onlyStars?Marked:Plain)){onlyStars=!onlyStars;Filter(query);return;}
            Txt(20,525,399,33,"单人战斗房间可掉落，需手动拾取",14,Muted,1);
            Tile(430,238,304,320,Surface,Rim);
            if(row==null){Txt(438,343,288,53,"点击分类可重新加载",15,Muted,1);return;}
            Txt(446,246,271,36,row.name,17,Gold,0,true);
            string desc=ItemIntro(row);
            Txt(446,287,271,122,desc==""?"游戏未提供详细说明":desc,14,Text,0,false,true);
            if(row!=focus){Txt(446,462,271,44,"点击卡片选中",15,Sea,1);return;}
            bool star=Lists.Get(StarKey(row)).Contains(row.id);
            if(Btn(446,415,271,34,star?"取消收藏":"收藏",star?Marked:Plain)){
                Lists.Toggle(StarKey(row),row.id,1000);if(onlyStars)Filter(query);return;
            }
            for(int i=0;i<3;i++)if(Btn(446+92*i,457,87,33,"× "+amounts[i],i==amountIndex?Pick:Plain))amountIndex=i;
            bool ok=LiveRoom()!=null && Time.timeScale>0 && Time.unscaledTime>=nextDrop && queue.Count==0;
            if(Btn(446,499,271,44,"掉落到地面  × "+amounts[amountIndex],Go,ok))AskSupply();
        }
    }
}
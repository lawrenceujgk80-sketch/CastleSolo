using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static int BookPages(){return Math.Max(1,(found.Count+7)/8);}
        static void TurnBook(int dir) {
            page=Math.Max(0,Math.Min(BookPages()-1,page+dir));
            if(page*8<found.Count)Focus(found[page*8]);
        }
        static string Grades(Pickable row) {
            if(supplies)return "";
            if(row.type==ItemType.PassiveProps)return "Lv"+row.baseLevel;
            int a=-1,b=-1;
            for(int i=0;i<6;i++)if((row.mask & (1<<i))!=0){if(a<0)a=i;b=i;}
            return a==b?Rarity(a):Rarity(a)+"–"+Rarity(b);
        }
        static void Atlas(){
            if(!loaded)ReadBook();
            SearchBox(20,193,289,false);
            if(supplies){
                for(int i=0;i<4;i++)if(Btn(317+i*105,193,102,33,supplyNames[i],i==supplyTab?Marked:Plain))LoadSupply(i);
            }else{
            if(Btn(317,193,116,33,categories.Count==0?"全部":categories[typeIndex]+"  ›",typeIndex==0?Plain:Pick,true,-1,"点击循环切换类型或流派")){
                typeIndex=(typeIndex+1)%categories.Count;Filter(query);
            }
            if(Btn(441,193,114,33,quality<0?(group==0?"全部等级 ›":hasQuality?"全部品质 ›":"固定品质"):(group==0?"Lv"+quality:Rarity(quality))+"  ›",quality<0?Plain:Pick,group==0||hasQuality)){
                quality=quality>=(group==0?6:5)?-1:quality+1;Filter(query);
            }
            if(Btn(563,193,93,33,onlyStars?"已收藏":"只看收藏",onlyStars?Marked:Plain)){onlyStars=!onlyStars;Filter(query);}
            if(Btn(664,193,70,33,"重置",Plain,true,-1,"清空筛选并刷新图鉴")){ClearLoot();ReadBook();}
            }
            Pickable over=null;
            for(int i=0;i<8 && page*8+i<found.Count;i++) {
                int x=20+i%2*203,y=238+i/2*61;
                var r=found[page*8+i];bool hot=Hover(x,y,196,55),active=r==focus;
                if(hot)over=r;
                Tile(x,y,196,55,active?0x433343:hot?0x393451:Surface,active?Gold:Rim);
                Tile(x+6,y+7,40,40,Well);
                PaintIcon(r,x+8,y+9,36);
                Txt(x+52,y+4,137,25,r.name,15,active?Gold:Text,0,true);
                Txt(x+52,y+29,137,21,(Lists.Get(StarKey(r)).Contains(r.id)?"★ ":"")+r.family+"  "+Grades(r),12,Muted);
                if(Hit(x,y,196,55,true))Focus(r);
            }
            if(found.Count==0) {
                Tile(20,238,399,238,Surface,Rim);
                Txt(26,312,383,42,"没有匹配的物品",17,Text,1,true);
                Txt(26,352,383,36,"尝试重置，或切换分类",14,Muted,1);
            }
            if(Btn(20,486,46,32,"",Plain,page>0,10))TurnBook(-1);
            Txt(68,486,171,32,(page+1)+" / "+BookPages()+"    ·    "+found.Count+" 件",14,Muted,1);
            if(Btn(240,486,46,32,"",Plain,page+1<BookPages(),11))TurnBook(1);
            if(supplies){SupplyCard(over??focus);return;}
            if(Btn(294,486,125,32,SetName+"   ›",Pick,true,-1,"切换三套本地方案，武器、防具和宝藏分别保存"))setIndex=(setIndex+1)%3;
            bool treasure=group==0,activeRun=RunReady && Time.timeScale>0 && Time.unscaledTime>=nextDrop && queue.Count==0;
            var set=Lists.Get(SetKey);
            bool inSet=focus!=null && set.Contains(focus.id);
            if(Btn(20,525,131,33,treasure?(inSet?"移出方案":"加入方案"):"保存"+labels[group],Plain,focus!=null))SavePart();
            if(Btn(158,525,122,33,treasure?"查看方案":"载入"+labels[group],Plain,set.Count>0)){
                if(treasure){
                    onlyStars=false;typeIndex=0;quality=-1;Filter("");found.RemoveAll(r=>!set.Contains(r.id));Focus(found.Count>0?found[0]:null);
                    status=SetName+"  ·  点击重置返回完整图鉴";
                }else Recall();
            }
            int total=treasure?set.Count:Lists.Get("plan"+setIndex+"-1").Count+Lists.Get("plan"+setIndex+"-2").Count;
            if(Btn(287,525,132,33,(treasure?"整套入包":"整套掉落")+"  "+total,Pick,activeRun && total>0))RequestItems(true);
            Tile(430,238,304,320,Surface,Rim);
            var display=over??focus;
            if(display==null){Txt(437,341,290,50,"选择左侧物品查看详情",15,Muted,1);return;}
            PaintIcon(display,446,250,45);
            Txt(501,245,215,28,display.name,17,Gold,0,true);
            Txt(501,274,215,21,display.family+"  ·  "+Grades(display),13,Muted);
            Tile(445,301,274,1,Rim);
            string desc=ItemIntro(display);
            if(desc=="")desc=display.tags.Count>0?"相关属性  ·  "+string.Join("、",display.tags.ToArray()):"游戏未提供详细说明";
            if(display!=focus){
                Txt(446,309,272,173,desc,14,Text,0,false,true);
                Txt(444,505,276,37,"点击卡片选择此物品",14,Sea,1);
                return;
            }
            if(treasure){
                Txt(446,307,272,105,desc,14,Text,0,false,true);
                Txt(446,414,272,28,string.Join("  ",display.tags.ToArray()),13,Sea);
            }else{

                int lv=setup.level<0?focus.baseLevel:setup.level;
                string stats=lv>=0 && lv<7?focus.stats[lv]:null;
                Workshop(display,lv,stats,desc);
                if(Btn(444,384,132,30,setup.level<0?"默认等级  ›":"Lv"+setup.level+"  ›",Plain,true,-1,"循环选择该装备支持的等级"))NextLevel();
                if(Btn(584,384,135,30,focus.mask==0?"固定品质":Rarity(setup.rare)+"品质  ›",Plain,focus.mask!=0,-1,focus.mask==0?"这件装备使用游戏默认品质":"仅列出该装备允许的品质"))NextRare();
                if(group==1 && !Array.Exists(focus.perks,p=>p.Count>0)){if(Btn(445,421,273,31,"筛选可附魔武器",Plain,categories.Contains("可附魔"))){typeIndex=categories.IndexOf("可附魔");quality=-1;onlyStars=false;Filter("");return;}}
                else if(group==1)for(int j=0;j<3;j++){
                    if(Btn(444+j*93,421,89,31,focus.perks[j].Count==0?"无槽":PerkLabel(j),Plain,focus.perks[j].Count>0,-1,"附魔槽 "+(j+1)+"  ·  "+PerkLabel(j)+"  ·  "+focus.perks[j].Count+" 项"))NextPerk(j);
                }
                else Txt(445,421,273,31,"防具使用游戏自带属性",13,Muted,1);
            }
            bool star=Lists.Get(StarList).Contains(focus.id);
            if(Btn(444,459,119,35,star?"取消收藏":"收藏",star?Marked:Plain)){
                Lists.Toggle(StarList,focus.id,1000);if(onlyStars){Filter(query);return;}
            }
            if(treasure){
                if(Btn(569,459,150,35,"掉落到地面",Plain,activeRun))RequestDrop(focus);
            }else if(Btn(569,459,150,35,"定制工坊  ›",Marked)){forging=true;tuning=false;forgeSlot=perkPage=0;editing=false;}
            if(Btn(444,502,275,43,CampReady?"单人战斗中可添加":treasure?"加入背包":"掉落所选"+labels[group],Go,activeRun))RequestItems(false);
        }
    }
}

using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static readonly string[] schools={"火焰","冰冻","雷电","吸血","暴击","护盾","召唤","远程"};
        static readonly string[][] words={
            new[]{"火属","燃烧","火焰","火攻","灼烧","烈焰","熔岩"},
            new[]{"冰属","冰冻","冻结","冰攻","寒冰","冰霜","冰晶"},
            new[]{"电属","雷电","闪电","电攻","感电","雷霆","雷击"},
            new[]{"吸血","生命偷取","生命恢复","恢复生命","回血","治疗","生命值"},
            new[]{"暴击","爆击","致命","会心"},
            new[]{"护盾","防御","格挡","护卫","坚韧","减伤"},
            new[]{"召唤","随从","宠物","仆从","伙伴"},
            new[]{"远程","投射","箭矢","飞弹","弓箭","火枪","投掷","枪手","游侠"}};
        static int school=4,rotation;
        static bool custom;
        static float replaceUntil;
        static List<Pickable>[] library;
        static readonly List<Pickable> lineup=new List<Pickable>();
        static readonly List<Intent> planItems=new List<Intent>();
        static Spec planGem;
        static int missing;
        static bool dirty=true;
        static string PlanKey(int part){return "plan"+setIndex+"-"+part;}
        static void ForgetBuild(){
            setGems=false;library=null;lineup.Clear();planItems.Clear();planGem=null;dirty=true;replaceUntil=0;
            movesByKey.Clear();
        }
        static void Libraries(){
            if(library==null){
                var snapshot=new List<Pickable>[3];
                int n;
                for(int i=0;i<3;i++)snapshot[i]=Catalog(kinds[i],out n);
                library=snapshot;
            }
            if(CampReady && !gemLoaded){LoadGems();status="点击搭配卡片查看详情，存入方案可在战斗中复用";}
        }
        static int Weight(string s){
            if(string.IsNullOrEmpty(s))return 0;
            int score=0;
            foreach(var term in words[school])if(Match(s,term))score+=2;
            return score;
        }
        static int Rank(Pickable r){
            int score=Weight(r.name)+Weight(r.family)+Weight(string.Join(" ",r.tags.ToArray()))*2;
            if(r.type!=kinds[0]){
                var max=Best(r);if(max.level>=0)score+=Weight(r.stats[max.level])*2;
                if(score==0 && (r.type==kinds[2] || school==4))score=1;
            }
            return score;
        }
        sealed class Score {internal Pickable row;internal int score;}
        static List<Pickable> Candidates(List<Pickable> all){
            var ranks=new List<Score>();
            foreach(var r in all){
                if(r.family=="诅咒" || r.family=="赝品")continue;
                int score=Rank(r);if(score<=0)continue;
                ranks.Add(new Score{row=r,score=score*100+r.baseLevel});
            }
            ranks.Sort((a,b)=>a.score!=b.score?b.score.CompareTo(a.score):string.CompareOrdinal(a.row.id,b.row.id));
            return ranks.ConvertAll(x=>x.row);
        }
        static Spec PickPair(){
            var choices=skills.FindAll(a=>Weight(a.label)>0);
            choices.Sort((a,b)=>Weight(b.label).CompareTo(Weight(a.label)));
            if(choices.Count==0)return null;
            var first=choices[rotation%choices.Count];
            var second=choices.Count>1?choices[(rotation+1)%choices.Count]:skills.Find(a=>a!=first && (a.label=="生命值" || a.label=="坚韧" || a.label=="法力值"));
            if(second==null)return null;
            return new Spec(first,first.max,second,Math.Min(first.max,second.max));
        }
        static Spec FromCode(string code){
            var p=code.Split('|');int a,b;
            if(p.Length!=4 || !int.TryParse(p[1],out a)||!int.TryParse(p[3],out b))return null;
            var s=new Spec(skills.Find(x=>x.key==p[0]),a,skills.Find(x=>x.key==p[2]),b);
            return ValidSpec(s)?s:null;
        }
        static void Include(Pickable row,Loadout cfg){
            if(row==null){missing++;return;}
            lineup.Add(row);planItems.Add(new Intent(row.type,row.id,cfg));
        }
        static void Compose(){
            Libraries();lineup.Clear();planItems.Clear();missing=0;planGem=null;
            for(int k=0;k<3;k++){
                var rows=library[k];int limit=k==0?8:1;
                if(custom){
                    foreach(var code in Lists.Get(PlanKey(k))){
                        string key=code;Loadout cfg=null;
                        if(k!=0)try{cfg=Decode(code,out key);}catch{missing++;continue;}
                        Include(rows.Find(r=>r.id==key),cfg);
                        if(--limit==0)break;
                    }
                }else{
                    var best=Candidates(rows);
                    if(best.Count==0 && k==1)best=rows.FindAll(r=>r.family!="");
                    int take=Math.Min(k==0?6:1,best.Count);
                    for(int j=0;j<take;j++){
                        var r=best[(j+rotation*take)%best.Count];
                        Include(r,k==0?null:Best(r));
                    }
                }
            }
            if(CampReady){
                var pairs=Lists.Get(PlanKey(3));
                planGem=custom?(pairs.Count>0?FromCode(pairs[0]):null):PickPair();
            }
            dirty=false;
            Plugin.Journal.LogInfo("Build "+(custom?SetName:schools[school])+" items="+lineup.Count+" pair="+ValidSpec(planGem));
        }
        static void SaveBuild(){
            if(!CampReady || custom || planItems.Count==0)return;
            var map=new Dictionary<string,List<string>>();
            for(int k=0;k<4;k++)map[PlanKey(k)]=new List<string>();
            foreach(var op in planItems){
                int k=Array.IndexOf(kinds,op.type);map[PlanKey(k)].Add(k==0?op.id:op.plan.Serialize(op.id));
            }
            if(ValidSpec(planGem))map[PlanKey(3)].Add(Code(planGem));
            map[PlanKey(4)]=new List<string>{schools[school]};
            Lists.PutMany(map);custom=true;dirty=true;replaceUntil=0;status="已存入"+SetName+"，可在图鉴和灵魂石页面调整";
        }
        static void RequestBuild(){
            if(!RunReady || !view.Same(Session.Read()) || planItems.Count==0 || missing!=0)return;
            var snapshot=new List<Intent>(planItems);
            var room=GlobalManager.StageMgr.CurRoom.Pointer;
            int n=snapshot.FindAll(i=>i.type==kinds[0]).Count;
            Ask((custom?SetName:schools[school]+"流")+"  ·  "+n+" 件宝藏尝试入包，"+(snapshot.Count-n)+" 件装备掉落在脚边。不会替换穿戴或生成灵魂石。",s=>Deliver(s,snapshot,room));
        }
        static void EditGem(){
            if(!CampReady || !ValidSpec(planGem))return;
            Template(planGem);gemBatch=1;tab=5;status="已载入组合，确认后才会加入背包";
        }
        static void ModifyBuild(){dirty=true;replaceUntil=0;rotation=0;}
        static void InspectPart(Pickable r){
            group=Array.IndexOf(kinds,r.type);ClearLoot();ReadBook();Filter(r.name);
            var row=found.Find(v=>v.id==r.id);
            if(row!=null){
                Focus(row);page=found.IndexOf(row)/8;
                var pick=planItems.Find(x=>x.type==r.type && x.id==r.id);
                if(pick!=null && pick.plan!=null)setup=pick.plan.Copy();
            }
            tab=4;
        }
        static void Builds(){
            if(setGems && CampReady){GemSetPage();return;}
            for(int i=0;i<8;i++)if(Btn(20+90*i,145,84,35,schools[i],!custom&&school==i?Marked:Plain)){
                custom=false;school=i;ModifyBuild();
            }
            if(Btn(20,191,136,34,"我的"+SetName,custom?Pick:Plain)){custom=true;ModifyBuild();}
            if(Btn(162,191,42,34,"",Plain,true,11,"切换本地方案")){setIndex=(setIndex+1)%3;ModifyBuild();}
            if(Btn(210,191,94,34,custom?"刷新":"换一组",Plain,view!=null)){
                if(custom)ForgetBuild();else{rotation=(rotation+1)%1000;dirty=true;replaceUntil=0;}
            }
            if(view==null){
                Txt(20,299,714,50,"进入单人营地预览流派搭配",19,Text,1,true);
                Txt(20,354,714,35,"清单按当前存档可用的装备、宝藏和词条生成",15,Muted,1);return;
            }
            if(dirty)Compose();
            var tag=Lists.Get(PlanKey(4));
            string title=custom?SetName+(tag.Count>0?"  ·  "+tag[0]+"搭配":""):schools[school]+"流  ·  推荐";
            Txt(314,191,418,34,title+"    /    "+lineup.Count+" 件物品",16,Gold,2,true);
            Tile(20,238,376,229,Surface,Rim);Tile(407,238,327,229,Surface,Rim);
            int count=lineup.FindAll(r=>r.type==kinds[0]).Count;
            Glyph(35,252,20,18,Gold);Txt(64,246,250,32,"宝藏   "+count+" / 8",16,Text,0,true);
            Txt(233,246,144,32,"点击查看详情",12,Muted,2);
            int at=0;
            foreach(var r in lineup){
                if(r.type!=kinds[0])continue;
                int x=33+177*(at%2),y=287+43*(at/2);at++;
                Tile(x,y,170,36,Hover(x,y,170,36)?0x423D62:Base,Rim);
                PaintIcon(r,x+4,y+3,30);Txt(x+38,y,128,36,r.name,14,Text);
                if(Hover(x,y,170,36))Tip(r.name+"  ·  "+string.Join("  ",r.tags.ToArray()));
                if(Hit(x,y,170,36,true)){InspectPart(r);return;}
            }
            if(count==0)Txt(30,315,356,56,custom?"从图鉴加入宝藏":"当前没有匹配的宝藏",15,Muted,1);
            for(int k=1;k<=2;k++){
                int y=247+(k-1)*70,idx=lineup.FindIndex(r=>r.type==kinds[k]);
                var item=idx<0?null:lineup[idx];var cfg=idx<0?null:planItems[idx].plan;
                if(item==null)Glyph(423,y+5,19,k==1?20:0,Gold);else PaintIcon(item,419,y,27);
                string hint=item==null?"可在图鉴中选择":!custom && Rank(item)<=1?"通用搭配":"点击查看属性";
                Txt(451,y,264,28,labels[k]+"   ·   "+hint,13,Muted);
                string label=item==null?"未搭配":item.name+"   "+(cfg.level<0?"默认":"Lv"+cfg.level)+"  "+Rarity(cfg.rare);
                if(Btn(422,y+29,296,32,label,Plain,item!=null)){InspectPart(item);return;}
            }
            Glyph(423,395,19,12,Sea);Txt(451,390,265,28,"灵魂石   ·   营地单独确认",13,Sea);
            if(Btn(422,420,296,34,!CampReady?"返回营地查看":ValidSpec(planGem)?planGem.Text:"暂无匹配组合",Pick,CampReady&&ValidSpec(planGem)))EditGem();
            string info=missing!=0?"有 "+missing+" 件已不可用，请在图鉴调整后再应用":custom?"在图鉴调整同一方案的装备和宝藏，在灵魂石页绑定组合。":"按物品名称、流派标签和基础属性匹配。未匹配的装备会使用通用搭配。";
            Txt(21,471,712,35,info,13,missing!=0?Rose:Muted);
            bool confirm=replaceUntil>Time.unscaledTime;
            if(Btn(20,512,218,43,custom?"已选本地方案":confirm?"确认覆盖"+SetName:"存入"+SetName,Marked,CampReady && !custom && planItems.Count>0)){
                bool taken=false;for(int k=0;k<4;k++)if(Lists.Get(PlanKey(k)).Count>0)taken=true;
                if(taken && !confirm){replaceUntil=Time.unscaledTime+4;status="会替换整套搭配，4 秒内再次点击确认";}
                else SaveBuild();
            }
            if(CampReady){if(Btn(247,512,187,43,"载入灵魂石",Pick,ValidSpec(planGem)))EditGem();}
            else if(Btn(247,512,187,43,"仅补齐宝藏",Pick,RunReady && count>0 && Time.timeScale>0 && queue.Count==0 && Time.unscaledTime>=nextDrop))
                RequestMissing(planItems);
            if(CampReady){if(Btn(444,512,290,43,"整套灵魂石   ›",Go,skills.Count>1))OpenGemSet();}
            else if(Btn(444,512,290,43,"整套应用  ·  "+planItems.Count+" 件",Go,RunReady && missing==0 && planItems.Count>0 && queue.Count==0 && Time.timeScale>0 && Time.unscaledTime>=nextDrop))RequestBuild();
        }
    }
}

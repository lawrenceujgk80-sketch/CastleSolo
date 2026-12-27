using System.Collections.Generic;
using System;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static int GemPages() {
            int n=templates?6:12;
            return Math.Max(1,((templates?chosen.Count:available.Count)+n-1)/n);
        }
        static void TurnGems(int step) {
            gemPage=Math.Max(0,Math.Min(GemPages()-1,gemPage+step));
        }
        static void ChooseSkill(Affix skill) {
            if(picker==1) {
                if(skill==draft.second)draft.second=null;
                draft.first=skill;draft.a=Math.Min(draft.a,skill.max);
                draft.b=Math.Min(draft.b,draft.a);picker=2;
            } else {
                if(skill==draft.first){status="主副词条需要不同，请再选一个";return;}
                draft.second=skill;draft.b=Math.Min(draft.b,Math.Min(skill.max,draft.a));
                if(draft.first==null)picker=1;
            }
            status=ValidSpec(draft)?"已选好两条，点击下方名称可以重新选":"下一步请选择"+(picker==2?"副":"主")+"词条";
        }
        static void Template(Spec pair) {
            stoneMode=false;editStone=null;draft=new Spec(pair.first,pair.a,pair.second,pair.b);
            GemMode(false,false);picker=1;
            status="已复制词条，可以调整等级或更换词条";
        }
        static int gemSchool=4,suggestAt;
        static Spec SuggestPair(){
            var pool=skills.FindAll(a=>Array.Exists(words[gemSchool],w=>Match(a.label,w)));
            var firsts=pool.FindAll(a=>shapeFilter==0 || a.shape==shapes[shapeFilter-1]);
            if(pool.Count==0)return null;
            if(firsts.Count==0)firsts=skills.FindAll(a=>a.shape==shapes[shapeFilter-1] && (a.label=="生命值" || a.label=="坚韧" || a.label=="法力值" || a.label=="老练"));
            if(firsts.Count==0)return null;
            var first=firsts[suggestAt%firsts.Count];
            pool.Remove(first);
            if(pool.Count==0)pool=skills.FindAll(a=>a!=first && (a.label=="生命值" || a.label=="坚韧" || a.label=="法力值"));
            if(pool.Count==0)return null;
            var second=pool[(suggestAt/firsts.Count)%pool.Count];
            return new Spec(first,first.max,second,Math.Min(first.max,second.max));
        }
        static void GemList() {
            if(Btn(20,143,94,33,"全部 "+skills.Count,!templates?Marked:Plain))GemMode(false,false);
            if(Btn(120,143,94,33,"模板 "+owned.Count,templates&&!savedGems?Marked:Plain))GemMode(true,false);
            if(Btn(220,143,76,33,"收藏夹",savedGems?Marked:Plain))GemMode(true,true);
            if(Btn(302,143,106,33,"背包管理",Pick,true,-1,"逐颗编辑或勾选多颗升级")){OpenStones();return;}
            if(Btn(414,143,63,33,"同款",Plain,true,-1,"生命值 Lv5  +  剑客精粹 I Lv3")){
                if(Picture()){GemMode(false,false);status="已选择生命值和剑客精粹 I";}
                else status="没有匹配到同款，请直接点选词条";
            }
            if(Btn(483,143,70,33,"刷新"))LoadGems();
            int last=GemPages();
            if(Btn(561,143,40,33,"",Plain,gemPage>0,10))TurnGems(-1);
            Txt(603,143,88,33,(gemPage+1)+" / "+last,14,Text,1,true);
            if(Btn(694,143,40,33,"",Plain,gemPage+1<last,11))TurnGems(1);
            SearchBox(20,184,319,true);
            for(int j=0;j<=4;j++){
                if(Btn(347+78*j,184,75,33,j==0?"全部":ShapeName(shapes[j-1]),shapeFilter==j?Pick:Plain)){
                    editing=false;shapeFilter=j;GemFilter(gemSearch);
                }
            }
            string hover="";
            int size=templates?6:12;
            int count=templates?chosen.Count:available.Count;
            if(count==0) {
                Tile(20,226,714,127,Surface,Rim);
                Txt(28,242,698,38,savedGems?"暂未找到收藏的组合":"没有匹配的词条",18,Text,1,true);
                Txt(28,280,698,35,skills.Count==0?"请点击刷新":"切换到全部，或清空搜索",14,Muted,1);
            }
            for(int i=0;i<size && gemPage*size+i<count;i++){
                int idx=gemPage*size+i;
                if(templates){
                    var pair=chosen[idx];
                    if(Btn(20+i%2*360,226+i/2*44,354,39,pair.Text,Plain,true,-1,"复制为当前组合，原有灵魂石会保留")){
                        var target=editStone;Template(pair);editStone=target;return;
                    }
                } else {
                    int x=20+i%4*180,y=226+i/4*44;
                    var skill=available[idx];
                    bool first=skill==draft.first,second=skill==draft.second;
                    bool over=Hover(x,y,174,39);
                    Tile(x,y,174,39,first?0x493545:second?0x193C42:over?0x423D62:Surface,first?Gold:second?Sea:Rim);
                    if(first || second)Txt(x+5,y,26,39,first?"主":"副",14,first?Gold:Sea,1,true);
                    else Glyph(x+11,y+12,15,12,Muted);
                    Txt(x+34,y,134,39,skill.label,15,first?Gold:second?Sea:Text,0,first||second);
                    if(over)hover=DetailOf(skill,Math.Min(skill.max,first?draft.a:second?draft.b:picker==1?draft.a:draft.b));
                    if(Hit(x,y,174,39,true))ChooseSkill(skill);
                }
            }
            if(hover=="" && ValidSpec(draft))hover=draft.Text+"   ·   "+ShapeName(draft.first.shape);
            if(hover=="")hover=templates?"点击一组作为模板，原灵魂石会保留":"将鼠标移到词条上查看效果。依次点击主词条和副词条。";
            if(editStone==null && !templates){
                if(Btn(20,359,95,31,schools[gemSchool]+"流  ›",Plain,true,-1,"切换推荐流派")){gemSchool=(gemSchool+1)%schools.Length;suggestAt=0;}
                if(Btn(121,359,89,31,"推荐组合",Pick,true,-1,"根据流派和当前形状筛选预填，重复点击可换一组")){
                    var pair=SuggestPair();
                    if(pair==null)status="未匹配到合适的词条，请换一个形状或流派";
                    else{draft=pair;picker=1;editing=false;suggestAt=(suggestAt+1)%1000;status="已预选"+schools[gemSchool]+"流，确认后才会加入背包";}
                }
                if(Hover(215,355,517,38))Tip(hover);
                Txt(218,355,515,38,hover,13,Sea,0,false,true);
            }else Txt(22,355,710,38,hover,14,Sea,0,false,true);
        }
        static void SkillRow(bool main,int y) {
            var skill=main?draft.first:draft.second;
            int value=main?draft.a:draft.b;
            bool selecting=picker==(main?1:2) && !templates;
            int color=main?Gold:Sea;
            Tile(20,y,325,40,selecting?(main?0x433343:0x183B41):Surface,selecting?color:Rim);
            Txt(30,y,70,40,main?"主词条":"副词条",14,color,0,true);
            Txt(100,y,230,40,skill!=null?skill.label:selecting?"请点上方词条":"待选择",15,skill==null?Muted:Text,0,true);
            if(Hit(20,y,325,40,true)){picker=main?1:2;if(templates)GemMode(false,false);status=main?"正在选择主词条":"正在选择副词条";}
            for(int i=1;i<=5;i++) {
                bool enabled=skill!=null && i<=skill.max && (main || i<=draft.a);
                if(Btn(359+(i-1)*76,y,71,40,"Lv"+i,i==value?(main?Marked:Pick):Plain,enabled)){
                    if(main){draft.a=i;draft.b=Math.Min(draft.b,i);}else draft.b=i;
                }
            }
        }
        static void GemBag() {
            if(!CampReady) {
                Tile(20,157,714,382,Surface,Rim);
                Glyph(347,222,60,12,Sea);
                Txt(35,305,684,44,"请先进入单人营地",21,Text,1,true);
                Txt(35,361,684,32,"进入营地后，这里会列出可选词条。选好主、副词条即可生成成品。",15,Muted,1);
                Txt(35,398,684,32,"战斗中需要原石，请前往「图鉴」页。",14,Gold,1);
                return;
            }
            if(!gemLoaded)LoadGems();
            if(stoneMode){StonePage();return;}
            GemList();if(stoneMode)return;
            Tile(20,394,714,1,Rim);
            SkillRow(true,405);SkillRow(false,452);
            bool ready=ValidSpec(draft);
            if(Btn(20,505,116,44,"双 Lv5",Marked,ready,-1,"按游戏词条上限设置"))MaxGem();
            if(editStone!=null){
                if(Btn(143,505,135,44,"取消编辑"))OpenStones();
                Txt(285,505,268,44,"正在编辑  #"+(editStone.index+1)+"   ·   原位修改",15,Rose,1,true);
                if(Btn(561,505,173,44,"确认修改此颗",Risk,!gemUncertain && ready && Code(draft)!=Code(editStone.pair)))AskEdit(false);
                return;
            }
            bool saved=ready && Lists.Get("gems").Contains(Code(draft));
            if(Btn(143,505,114,44,saved?"取消收藏":"收藏组合",saved?Pick:Plain,ready))StarGem();
            for(int i=0;i<3;i++){
                int amount=i==0?1:i==1?5:10;
                if(Btn(272+64*i,505,59,44,"×"+amount,gemBatch==amount?Pick:Plain))gemBatch=amount;
            }
            if(Btn(468,505,107,44,"绑定"+SetName,Plain,ready,-1,"把当前组合保存到流派页选中的方案，不生成物品")){
                Lists.Put(PlanKey(3),new List<string>{Code(draft)});dirty=true;status="已绑定到"+SetName;
            }
            if(Btn(581,505,153,44,gemUncertain?"请先核对背包":"加入背包  +"+gemBatch,Go,!gemUncertain && ready && Time.unscaledTime>=gemTime))AskGem();
        }
    }
}

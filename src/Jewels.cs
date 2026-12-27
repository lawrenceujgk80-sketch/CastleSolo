using System;
using System.Collections.Generic;
using UnityEngine;
using LC2;
namespace CastleSolo {
    internal static partial class Panel {
        sealed class Stone {
            internal int id,index;
            internal Spec pair;
            internal string locked;
            internal IntPtr pointer;
        }
        static Stone editStone;
        static bool stoneMode;
        static int stonePage;
        static readonly List<Stone> stones=new List<Stone>(),markedStones=new List<Stone>(),shownStones=new List<Stone>();
        static void ResetJewels(){
            stones.Clear();markedStones.Clear();shownStones.Clear();stonePage=0;editStone=null;stoneMode=false;
        }
        static string StoneGuard(InscriptionMgr mgr,Gem g,Spec spec){
            if(g==null || !Matches(g,spec) || g.SlotType!=spec.first.shape || g.SlotType==GemSlotType.Ancient)return "特殊";
            if(g.GetIsFavoriteGem())return "已收藏";
            if(g.IsSelectCompose)return "熔炼中";
            if(mgr.GetGemIsEquipInAnyRecord(g.DataHashID))return "已镶嵌";
            var saved=mgr.GetInscriptionGemData(g.DataHashID);
            var data=g.GetData();
            if(saved==null || data==null || saved.Pointer!=data.Pointer || data.mHashID!=g.DataHashID || data.slotType!=g.SlotType ||
               data.MainPowerData==null || data.SubPowerData==null || data.MainPowerData.mPowerType!=spec.first.key ||
               data.SubPowerData.mPowerType!=spec.second.key || data.MainPowerData.mSkillLevel!=spec.a ||
               data.SubPowerData.mSkillLevel!=spec.b)return "只读";
            return "";
        }
        static void TrackJewel(InscriptionMgr mgr,Gem g,Spec pair,int i){
            var item=new Stone{id=g.DataHashID,pointer=g.Pointer,index=i,pair=pair,locked="只读"};
            try{item.locked=StoneGuard(mgr,g,pair);}catch(Exception e){if(stones.Count==0)Plugin.Journal.LogWarning(e);}
            stones.Add(item);
        }
        static void OpenStones(){
            LoadGems();stoneMode=true;FilterStones("");
            status="点名称编辑单颗，勾选多颗可升级。已镶嵌、收藏及熔炼中的石头仅可复制。";
        }
        static void FilterStones(string term){
            gemSearch=(term??"").Trim();stonePage=0;shownStones.Clear();
            shownStones.AddRange(stones.FindAll(t=>Match(t.pair.Text,gemSearch) && (shapeFilter==0 || t.pair.first.shape==shapes[shapeFilter-1])));
        }
        static void TurnStones(int d){stonePage=Math.Max(0,Math.Min(Math.Max(0,(shownStones.Count-1)/6),stonePage+d));}
        static bool CanMax(Stone t){return t.locked=="" && (t.pair.a<5 || t.pair.b<5) && t.pair.first.max>=5 && t.pair.second.max>=5;}
        static void MarkStone(Stone t){
            if(markedStones.Remove(t) || !CanMax(t))return;
            if(markedStones.Count<10)markedStones.Add(t);else status="一次最多 10 颗";
        }
        static void StartEdit(Stone t){
            Template(t.pair);
            if(t.locked!=""){status=t.locked+"  ·  已复制为新增模板，原石保留";return;}
            editStone=t;status="编辑第 "+(t.index+1)+" 颗  ·  改变主词条会同步改变形状，需确认后才会写入";
        }
        static Gem ValidateStone(InscriptionMgr mgr,Stone t,Spec after){
            var bag=mgr.InscriptionGemList;
            if(t.locked!="" || bag==null || t.index>=bag.Count || bag.Count!=gemCount || !ValidSpec(after))throw new InvalidOperationException("背包已变化，请刷新");
            var g=bag[t.index];
            if(g==null || g.Pointer!=t.pointer || g.DataHashID!=t.id || StoneGuard(mgr,g,t.pair)!="" ||
               !Recheck(mgr,after.first,after.a) || !Recheck(mgr,after.second,after.b))throw new InvalidOperationException("状态已变化或词条不可用，已取消");
            int copies=0;
            for(int i=0;i<bag.Count;i++)if(bag[i]!=null && bag[i].DataHashID==t.id)copies++;
            if(copies!=1)throw new InvalidOperationException("编号重复，已取消");
            return g;
        }
        static void ReviseGems(Session s,List<Stone> targets,List<Spec> values){
            if(!s.camp || !s.Same(Session.Read()) || gemUncertain || targets.Count<1 || targets.Count>10 || targets.Count!=values.Count)
                throw new InvalidOperationException("请重新确认营地与选择");
            var mgr=GlobalManager.InscriptionMgr;
            var ids=new HashSet<int>();
            for(int i=0;i<targets.Count;i++){
                if(!ids.Add(targets[i].id))throw new InvalidOperationException("选择重复");
                ValidateStone(mgr,targets[i],values[i]);
            }
            var undo=new Stack<Action>();
            try{
                for(int i=0;i<targets.Count;i++){
                    if(!s.Same(Session.Read()))throw new InvalidOperationException("营地状态已变化");
                    var v=values[i];var g=ValidateStone(mgr,targets[i],v);
                    var data=g.GetData();
                    var a=data.MainPowerData;var b=data.SubPowerData;var shape=data.slotType;
                    var oldMain=g._mainPowerEntry;var oldSub=g._subPowerEntry;
                    var main=mgr.GetGemPowerEntry(v.first.key,v.a);var sub=mgr.GetGemPowerEntry(v.second.key,v.b);
                    if(main==null || sub==null)throw new InvalidOperationException("词条暂不可用");
                    undo.Push(delegate{
                        data.MainPowerData=a;data.SubPowerData=b;data.slotType=shape;
                        g._mainPowerEntry=oldMain;g._subPowerEntry=oldSub;
                    });
                    data.MainPowerData=new Gem.Data.GemEntryData(v.a,v.first.key);
                    data.SubPowerData=new Gem.Data.GemEntryData(v.b,v.second.key);
                    data.slotType=v.first.shape;g._mainPowerEntry=main;g._subPowerEntry=sub;
                    if(g.DataHashID!=targets[i].id || StoneGuard(mgr,g,v)!="")throw new InvalidOperationException("未确认词条变化");
                }
                mgr.ClearGemListCache();
            }catch(Exception){
                while(undo.Count>0)try{undo.Pop()();}catch(Exception ex){gemUncertain=true;Plugin.Journal.LogWarning(ex);}
                try{mgr.ClearGemListCache();}catch(Exception ex){Plugin.Journal.LogWarning(ex);}
                if(gemUncertain)throw new InvalidOperationException("回退未确认，请核对存档备份");
                throw;
            }
            OpenStones();status="已修改 "+targets.Count+" 颗，保留原编号。请重新打开游戏列表核对";
        }
        static void AskEdit(bool batch){
            if(!CampReady || gemUncertain)return;
            var targets=batch?new List<Stone>(markedStones):new List<Stone>{editStone};
            if(targets.Count==0 || (!batch && (editStone==null || !ValidSpec(draft))))return;
            var values=targets.ConvertAll(t=>batch?new Spec(t.pair.first,5,t.pair.second,5):new Spec(draft.first,draft.a,draft.second,draft.b));
            string q=batch?"将勾选的 "+targets.Count+" 颗原位升级为双 Lv5，保留词条与编号。":"第 "+(editStone.index+1)+" 颗  "+editStone.pair.Text+"  →  "+values[0].Text+"  ·  "+ShapeName(values[0].first.shape);
            editing=false;Ask(q,s=>ReviseGems(s,targets,values));
        }
        static void StonePage(){
            if(Btn(20,143,118,34,"‹  词条库")){stoneMode=false;GemMode(false,false);return;}
            if(Btn(146,143,100,34,"刷新")){OpenStones();return;}
            Txt(257,143,287,34,"双词条  "+stones.Count+"  /  背包  "+gemCount,15,Gold,0,true);
            int last=Math.Max(1,(shownStones.Count+5)/6);
            if(Btn(561,143,40,33,"",Plain,stonePage>0,10))TurnStones(-1);
            Txt(603,143,88,33,(stonePage+1)+" / "+last,14,Text,1,true);
            if(Btn(694,143,40,33,"",Plain,stonePage+1<last,11))TurnStones(1);
            SearchBox(20,184,319,true);
            for(int j=0;j<=4;j++)if(Btn(347+78*j,184,75,33,j==0?"全部":ShapeName(shapes[j-1]),shapeFilter==j?Pick:Plain)){
                shapeFilter=j;editing=false;FilterStones(gemSearch);
            }
            for(int i=0;i<6 && stonePage*6+i<shownStones.Count;i++){
                var t=shownStones[stonePage*6+i];int y=227+i*43;
                bool marked=markedStones.Contains(t);
                if(Btn(20,y,39,37,marked?"✓":"+",marked?Pick:Plain,CanMax(t)))MarkStone(t);
                Tile(66,y,564,37,Hover(66,y,564,37)?Base:Surface,marked?Sea:Rim);
                Txt(77,y,65,37,"#"+(t.index+1),13,Muted);
                Txt(135,y,68,37,ShapeName(t.pair.first.shape),13,Sea);
                Txt(208,y,333,37,t.pair.Text,14,Text);
                Txt(546,y,75,37,t.locked==""?"编辑":t.locked,13,t.locked==""?Gold:Muted,1);
                if(Hit(66,y,564,37,true)){StartEdit(t);return;}
                if(Btn(637,y,97,37,"复制",Plain)){Template(t.pair);return;}
            }
            if(shownStones.Count==0)Txt(20,287,714,66,"未找到可显示的双词条灵魂石",18,Muted,1);
            Txt(21,483,710,27,"左侧 + 勾选可升级的石头。点名称编辑已有词条，点复制保留原石。仅显示普通双词条。",13,Muted);
            if(Btn(20,516,146,39,"勾选本页",Pick))for(int i=stonePage*6;i<Math.Min(shownStones.Count,stonePage*6+6);i++){
                var t=shownStones[i];if(!markedStones.Contains(t))MarkStone(t);
            }
            if(Btn(173,516,123,39,"清空选择"))markedStones.Clear();
            Txt(305,516,171,39,"已选  "+markedStones.Count+" / 10",15,Sea,1,true);
            if(Btn(482,516,252,39,"升级所选  ·  双 Lv5",Marked,markedStones.Count>0 && !gemUncertain))AskEdit(true);
        }
    }
}

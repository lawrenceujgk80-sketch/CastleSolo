using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        sealed class Holding {
            internal Pickable row;
            internal List<IntPtr> refs=new List<IntPtr>();
            internal bool removable;
        }
        static bool treasury;
        static int holdIndex;
        static List<Holding> held=new List<Holding>();
        static float rescan;
        static List<Holding> Holdings(Session s){
            RequireBattle(s);
            var list=s.bag.GetPassivePropsList();
            if(list==null)throw new InvalidOperationException("宝藏列表尚未就绪");
            var result=new List<Holding>();
            for(int i=0;i<list.Count;i++){
                Item item=list[i];
                if(item==null || item.RuntimeData==null || item.RuntimeData.Data==null)throw new InvalidOperationException("背包正在变化，请稍后刷新");
                var d=item.RuntimeData.Data;
                if(d.ItemType!=kinds[0] || string.IsNullOrEmpty(d.ID))throw new InvalidOperationException("宝藏编号不可用");
                var h=result.Find(x=>x.row.id==d.ID);
                if(h==null){
                    var r=book.Find(x=>x.type==kinds[0] && x.id==d.ID);
                    if(r==null){r=new Pickable(kinds[0],d.ID,PlainName(d.NameText));Describe(r,d);}
                    var treasure=d.TryCast<PassivePropsData>();
                    h=new Holding{row=r,removable=treasure!=null && treasure.IsCanDiscard && !treasure.IsCurse};
                    result.Add(h);
                }
                if(!h.refs.Contains(item.Pointer))h.refs.Add(item.Pointer);
            }
            return result;
        }
        static void ScanHoldings(){
            held.Clear();holdIndex=0;rescan=0;
            if(!RunReady){status="进入单人战斗后，可管理本局宝藏";return;}
            if(Time.timeScale<=0){status="解除暂停后请刷新";return;}
            held=Holdings(view);status="已读取 "+held.Count+" 种宝藏，数量按背包中的独立物品计算";
        }
        static List<Intent> Needed(List<Intent> input,List<Holding> have){
            var result=new List<Intent>();
            foreach(var op in input)
                if(op.type==kinds[0] && !have.Exists(h=>h.row.id==op.id) && !result.Exists(o=>o.id==op.id))result.Add(op);
            return result;
        }
        static void RequestMissing(List<Intent> input){
            if(!RunReady)return;
            var room=GlobalManager.StageMgr.CurRoom.Pointer;
            var missingItems=Needed(input,Holdings(view));
            if(missingItems.Count==0){status="搭配中的宝藏已集齐";return;}
            Ask("仅补齐缺少的 "+missingItems.Count+" 件宝藏，跳过已持有的种类。无法拾取时留在地面。",s=>{
                RequireRoom(s,room);
                var now=Needed(missingItems,Holdings(s));
                if(now.Count==0){status="宝藏已集齐";return;}
                Deliver(s,now,room);
            });
        }
        static void ChangeHold(Session s,Holding before,IntPtr room,int amount){
            RequireRoom(s,room);
            if(queue.Count!=0 || Time.unscaledTime<nextDrop || (amount!=-1 && amount!=1 && amount!=5))throw new InvalidOperationException("操作冷却中或数量无效");
            var h=Holdings(s).Find(r=>r.row.id==before.row.id);
            if(h==null || h.refs.Count!=before.refs.Count || !before.refs.TrueForAll(p=>h.refs.Contains(p)))throw new InvalidOperationException("背包已变化，请刷新");
            if(amount>0){
                var req=new List<Intent>();
                for(int j=0;j<amount;j++)req.Add(new Intent(kinds[0],h.row.id,null));
                Deliver(s,req,room);
            }else{
                if(!h.removable)throw new InvalidOperationException("不能丢弃这件宝藏");
                var items=s.bag.GetPassivePropsList();
                Item target=null;
                for(int j=0;j<items.Count;j++)if(items[j]!=null && items[j].Pointer==before.refs[0]){target=items[j];break;}
                if(target==null || target.IsDiscarding || target.RuntimeData.Data.ID!=h.row.id)throw new InvalidOperationException("宝藏状态已变化");
                nextDrop=Time.unscaledTime+1;
                s.bag.Discard(target,true,null);
                status="已请求丢到地面，请检查背包和脚边";
            }
            rescan=Time.unscaledTime+1.2f;
        }
        static void RequestHold(Holding h,int amount){
            var room=GlobalManager.StageMgr.CurRoom.Pointer;
            Ask("「"+h.row.name+"」"+(amount<0?"从本局背包丢出 1 件到地面？可能失去联动效果。":"新增 "+amount+" 件并尝试拾取？无法叠加或空间不足时留在地面。"),s=>ChangeHold(s,h,room,amount));
        }
        static string Related(Holding h){
            var names=new List<string>();
            foreach(var other in held)if(other!=h){
                var tag=h.row.tags.Find(t=>!t.EndsWith("色") && other.row.tags.Contains(t));
                if(tag!=null)names.Add(other.row.name+" · "+tag);
            }
            return names.Count==0?"暂无相同流派标签":string.Join("、",names.ToArray());
        }
        static void Treasury(){
            if(rescan>0 && Time.unscaledTime>=rescan && queue.Count==0 && Time.timeScale>0)ScanHoldings();
            SearchBox(20,193,360,false);
            if(Btn(389,193,88,33,"刷新",Plain,RunReady))ScanHoldings();
            var results=held.FindAll(h=>Match(h.row.name,query)||Match(h.row.id,query)||h.row.tags.Exists(t=>Match(t,query)));
            int last=Math.Max(1,(results.Count+5)/6);
            holdIndex=Math.Max(0,Math.Min(results.Count-1,holdIndex));
            int current=holdIndex/6;
            if(Btn(488,193,47,33,"",Plain,current>0,10))holdIndex=(current-1)*6;
            Txt(540,193,140,33,(current+1)+" / "+last+"    "+results.Count+" 种",14,Text,1);
            if(Btn(687,193,47,33,"",Plain,current+1<last,11))holdIndex=(current+1)*6;
            for(int i=0;i<6 && current*6+i<results.Count;i++){
                int y=237+i*54,index=current*6+i;
                var h=results[index];bool active=index==holdIndex;
                Tile(20,y,304,49,active?0x433343:Hover(20,y,304,49)?Base:Surface,active?Gold:Rim);
                PaintIcon(h.row,27,y+5,39);
                Txt(74,y,192,49,h.row.name,15,active?Gold:Text,0,true);
                Txt(268,y,44,49,"×"+h.refs.Count,15,Sea,1);
                if(Hit(20,y,304,49,true))holdIndex=index;
            }
            if(results.Count==0){
                Tile(20,237,304,319,Surface,Rim);Glyph(147,319,50,18,Gold);
                Txt(25,387,294,32,CampReady?"当前在营地":"没有匹配的宝藏",17,Text,1,true);
                Txt(25,421,294,29,CampReady?"单人战斗中读取持有数量":"请刷新或清空搜索",14,Muted,1);
            }
            var pick=results.Count==0?null:results[holdIndex];
            Tile(335,237,399,319,Surface,Rim);
            bool activeRun=RunReady && Time.timeScale>0 && queue.Count==0 && Time.unscaledTime>=nextDrop && rescan==0;
            if(pick!=null){
                var r=pick.row;PaintIcon(r,350,250,44);
                Txt(403,246,312,30,r.name,18,Gold,0,true);
                Txt(403,276,312,23,r.family+"   "+Grades(r)+"   "+string.Join("  ",r.tags.ToArray()),13,Muted);
                Txt(351,304,365,65,ItemIntro(r),14,Text,0,false,true);
                Txt(351,372,365,25,"共同标签   ·   仅供搭配参考",13,Sea,0,true);
                Txt(351,396,365,45,Related(pick),13,Muted,0,false,true);
            }else{
                Txt(354,265,361,40,"本局宝藏管理",19,Gold,0,true);
                Txt(354,312,361,98,"选中已持有的宝藏可查看共同标签，追加同款或丢出一件。叠加上限由游戏决定。",15,Text,0,false,true);
            }
            if(Btn(350,452,103,38,"追加 1 件",Pick,activeRun && pick!=null))RequestHold(pick,1);
            if(Btn(460,452,103,38,"追加 5 件",Plain,activeRun && pick!=null))RequestHold(pick,5);
            if(Btn(570,452,148,38,"丢出 1 件",Risk,activeRun && pick!=null && pick.removable))RequestHold(pick,-1);
            if(Btn(350,501,368,40,"补齐"+SetName+" 的宝藏",Marked,activeRun && Lists.Get(SetKey).Count>0))RequestMissing(SetParts());
        }
    }
}

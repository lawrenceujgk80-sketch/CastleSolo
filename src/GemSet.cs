using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static bool setGems;
        static readonly Spec[] bundle=new Spec[4];
        static readonly bool[] includeStone=new bool[4];
        static readonly int[] offsets=new int[4];
        static int GemScore(Affix x){
            return Weight(x.label)*10+(x.label=="生命值" || x.label=="坚韧" || x.label=="法力值"?1:0);
        }
        static void RollStone(int i){
            var sorted=new List<Affix>(skills);
            sorted.Sort((a,b)=>GemScore(a)!=GemScore(b)?GemScore(b).CompareTo(GemScore(a)):string.CompareOrdinal(a.key,b.key));
            var mains=sorted.FindAll(a=>a.shape==shapes[i]);
            bundle[i]=null;
            if(mains.Count==0)return;
            int k=offsets[i]++;
            var first=mains[k%mains.Count];
            sorted.RemoveAll(a=>a.key==first.key);
            if(sorted.Count==0)return;
            var second=sorted[(k/mains.Count)%sorted.Count];
            int lv=Math.Min(5,first.max);
            var pair=new Spec(first,lv,second,Math.Min(lv,second.max));
            if(ValidSpec(pair))bundle[i]=pair;
        }
        static void OpenGemSet(){
            if(!CampReady)return;
            if(!gemLoaded)LoadGems();
            if(gemUncertain){status="上次结果未确认，请先检查背包并重新进营地";return;}
            setGems=true;editing=false;
            for(int i=0;i<4;i++){
                offsets[i]=0;RollStone(i);includeStone[i]=bundle[i]!=null;
            }
            status="形状按主词条划分  ·  可换组或取消勾选";
        }
        static List<Spec> SelectedGems(){
            var result=new List<Spec>();
            for(int i=0;i<4;i++)if(includeStone[i] && ValidSpec(bundle[i]))result.Add(bundle[i]);
            return result;
        }
        static void WriteSet(Session s,List<Spec> targets,int count){
            if(!CampReady || !view.Same(s) || !s.Same(Session.Read()) || gemUncertain || targets.Count<1 || targets.Count>4)
                throw new InvalidOperationException("请在单人营地重新选择");
            var seen=new HashSet<GemSlotType>();
            var manager=GlobalManager.InscriptionMgr;
            foreach(var v in targets)
                if(!ValidSpec(v) || manager==null || Array.IndexOf(shapes,v.first.shape)<0 || !seen.Add(v.first.shape) ||
                    !Recheck(manager,v.first,v.a) || !Recheck(manager,v.second,v.b))
                    throw new InvalidOperationException("整套校验失败，请刷新词条");
            gemLoaded=false;dirty=false;setGems=false;
            for(int i=0;i<targets.Count;i++){
                try{MakeGem(s,targets[i],count+i,i>0);}
                catch(Exception ex){
                    if(i==0)throw;
                    Plugin.Journal.LogWarning(ex);status="已确认 "+i+" 颗，后续生成中止，请检查背包";return;
                }
                if(gemUncertain){status="已确认 "+i+" 颗，下一颗结果未知，已停止。请检查背包";return;}
            }
            status="已将 "+targets.Count+" 颗灵魂石加入背包，未自动装备";
        }
        static void AskSet(){
            var targets=SelectedGems();
            if(!CampReady || targets.Count==0 || gemUncertain || Time.unscaledTime<gemTime)return;
            int count=gemCount;
            Ask("将预览中勾选的 "+targets.Count+" 颗灵魂石新增到当前背包，不替换原有灵魂石。若中途失败，已生成的会保留。",s=>WriteSet(s,targets,count));
        }
        static void GemSetPage(){
            if(Btn(20,145,135,36,"‹  返回搭配")){setGems=false;return;}
            Txt(174,145,350,36,schools[school]+"流  ·  整套灵魂石",18,Gold,0,true);
            Txt(518,145,215,36,"背包已有  "+gemCount+"  颗",14,Muted,2);
            for(int i=0;i<4;i++){
                int y=195+i*69;var row=bundle[i];bool on=includeStone[i] && row!=null;
                Tile(20,y,714,62,Surface,on?Sea:Rim);
                if(Btn(31,y+12,113,38,(on?"已选 ":"")+ShapeName(shapes[i]),on?Pick:Plain,row!=null))includeStone[i]=!on;
                Txt(162,y+4,443,30,row==null?"暂无可用主词条":row.Text,15,on?Text:Muted,0,true);
                if(row!=null)Txt(162,y+33,439,23,Weight(row.first.label)+Weight(row.second.label)>0?"流派关键词匹配":"通用备选",13,Muted);
                if(Btn(612,y+12,111,38,"换一组",Plain,row!=null))RollStone(i);
            }
            int n=SelectedGems().Count;
            Txt(20,471,714,30,"每种形状至多一颗，按可用最高等级搭配。只新增到背包，需自行装配。",14,Muted,1);
            if(Btn(20,512,714,43,"加入灵魂石背包    × "+n,Go,n>0 && !gemUncertain && Time.unscaledTime>=gemTime))AskSet();
        }
    }
}
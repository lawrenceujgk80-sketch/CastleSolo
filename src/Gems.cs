using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
using Skill=LC2.GemSkillSheetAsset.GemSkillData;
using Skills=Il2CppSystem.Collections.Generic.List<LC2.GemSkillSheetAsset.GemSkillData>;

namespace CastleSolo {
    internal static partial class Panel {
        sealed class Affix {
            internal string key,label;
            internal int max;
            internal GemSlotType shape;
        }
        sealed class Spec {
            internal Affix first,second;
            internal int a,b;
            internal Spec(Affix x,int m,Affix y,int n){first=x;a=m;second=y;b=n;}
            internal string Text {get{return first.label+" Lv"+a+"  +  "+second.label+" Lv"+b;}}
        }
        static readonly List<Affix> skills=new List<Affix>();
        static readonly List<Spec> owned=new List<Spec>();
        static readonly GemSlotType[] shapes={GemSlotType.Square,GemSlotType.Circle,GemSlotType.Triangle,GemSlotType.Hexagon};
        static Spec draft=new Spec(null,5,null,3);
        static bool gemLoaded,gemUncertain;
        static int picker,gemPage,gemCount;
        static bool templates;
        static float gemTime;
        static void ClearGems() {
            ResetJewels();ResetSearch();gemLoaded=false;gemUncertain=false;skills.Clear();owned.Clear();
            draft=new Spec(null,5,null,3);templates=false;picker=1;gemPage=gemCount=0;
        }
        static string ShapeName(GemSlotType t) {
            switch(t) {
                case GemSlotType.Square:return "方形";
                case GemSlotType.Circle:return "圆形";
                case GemSlotType.Triangle:return "三角形";
                case GemSlotType.Hexagon:return "六边形";
                default:return "通用";
            }
        }
        static bool AllowedSkill(InscriptionMgr mgr,string key,out Skill data) {
            data=null;
            return !string.IsNullOrWhiteSpace(key) && mgr.TryGetGemSkillData(key,out data) && data!=null
                && data.powerType==key && data.skillMaxLevel>=1 && data.slotType!=GemSlotType.Ancient
                && GlobalManager.DLCMgr!=null
                && mgr.CanAccessGemSkill(key,new Il2CppSystem.Nullable<byte>(GlobalManager.DLCMgr.GetLocalPurchasedDlcMask()));
        }
        static Affix Register(InscriptionMgr mgr,string key,string label) {
            foreach(var a in skills)if(a.key==key)return a;
            Skill data;
            if(!AllowedSkill(mgr,key,out data))return null;
            string title=PlainName(label);
            if(title=="")title=PlainName(data.skillName);
            if(string.IsNullOrEmpty(label)) {
                try {
                    var entry=mgr.GetGemPowerEntry(key,1);
                    if(entry!=null) {
                        string localized=PlainName(entry.GetNameText());
                        if(localized!="")title=localized;
                    }
                }catch(Exception){ /* The sheet name remains available. */ }
            }
            var affix=new Affix{key=key,label=title==""?key:title,shape=data.slotType,max=Math.Min(5,data.skillMaxLevel)};
            skills.Add(affix);return affix;
        }
        static void ReadSkills(InscriptionMgr mgr,Skills source) {
            if(source==null)return;
            for(int i=0;i<source.Count;i++) {
                try {
                    var row=source[i];
                    if(row!=null)Register(mgr,row.powerType,null);
                } catch(Exception e){if(!badRow){badRow=true;Plugin.Journal.LogWarning(e);}}
            }
        }
        static bool ValidSpec(Spec v) {
            return v!=null && v.first!=null && v.second!=null && v.first.key!=v.second.key &&
                v.a>=1 && v.a<=Math.Min(5,v.first.max) && v.b>=1 && v.b<=Math.Min(v.a,v.second.max);
        }
        static string Compact(string s) {
            return s.Replace(" ","").Replace("　","").Replace("Ⅰ","I").Replace("Ｉ","I").Trim();
        }
        static bool Picture() {
            foreach(var pair in owned) {
                if(pair.a==5 && pair.b==3 && pair.first.shape==GemSlotType.Square &&
                    Compact(pair.first.label)=="生命值" && Compact(pair.second.label)=="剑客精粹I") {
                    draft=new Spec(pair.first,5,pair.second,3);picker=1;return true;
                }
            }
            Affix x=null,y=null;
            foreach(var z in skills) {
                string title=Compact(z.label);
                if(title=="生命值" && z.shape==GemSlotType.Square)x=z;
                if(title=="剑客精粹I")y=z;
            }
            var v=new Spec(x,5,y,3);
            if(!ValidSpec(v))return false;
            draft=v;picker=1;return true;
        }
        static bool badRow;
        static void LoadGems() {
            ResetJewels();ResetSearch();gemLoaded=true;skills.Clear();owned.Clear();gemPage=0;picker=1;templates=false;gemCount=0;badRow=false;
            draft=new Spec(null,5,null,3);
            if(!CampReady || !view.Same(Session.Read()))return;
            var mgr=GlobalManager.InscriptionMgr;
            if(mgr==null || mgr.InscriptionGemList==null){status="灵魂石背包尚未就绪，请稍后刷新";return;}
            var list=mgr.InscriptionGemList;
            gemCount=list.Count;
            var unique=new HashSet<string>();
            bool logged=false;
            for(int i=0;i<gemCount;i++) {
                try {
                    var g=list[i];
                    if(g==null || g.IsEmptyData || !g.HaveMainSkill || g.SlotType==GemSlotType.Ancient)continue;
                    var x=Register(mgr,g.MainSkillPowerType,g.MainSkillNameText);
                    if(!g.HaveSubSkill)continue;
                    var y=Register(mgr,g.SubSkillPowerType,g.SubSkillNameText);
                    var pair=new Spec(x,g.MainSkillLevel,y,g.SubSkillLevel);
                    if(ValidSpec(pair))TrackJewel(mgr,g,pair,i);
                    if(ValidSpec(pair) && unique.Add(x.key+"|"+pair.a+"|"+y.key+"|"+pair.b))owned.Add(pair);
                }catch(Exception e){if(!logged){Plugin.Journal.LogWarning(e);logged=true;}}
            }
            try {
                var sheet=mgr._gemSkillSheetData;
                if(sheet!=null)ReadSkills(mgr,sheet.gemSkillDataSheet);
            } catch(Exception e){Plugin.Journal.LogWarning(e);}
            foreach(var shape in shapes) {
                try {
                    Skills common,weapons;
                    mgr.GetSkillSheetDataBySlotType(shape,out common,out weapons);
                    ReadSkills(mgr,common);ReadSkills(mgr,weapons);
                }catch(Exception e){Plugin.Journal.LogWarning(e);}
            }
            skills.Sort((x,y)=>StringComparer.CurrentCultureIgnoreCase.Compare(x.label,y.label));
            GemFilter("");
            Plugin.Journal.LogInfo("Gem catalog: "+skills.Count+" skills, "+owned.Count+" templates, "+stones.Count+" stones, "+stones.FindAll(t=>t.locked=="").Count+" editable");
            status=skills.Count==0?"词条暂不可用，请点刷新":"先点一个主词条，再点一个副词条。滚轮可翻页。";
        }
        static bool Recheck(InscriptionMgr mgr,Affix x,int n) {
            Skill data;
            return AllowedSkill(mgr,x.key,out data) && data.slotType==x.shape && n<=data.skillMaxLevel &&
                mgr.GetGemPowerEntry(x.key,n)!=null;
        }
        static bool Matches(Gem g,Spec v) {
            return g!=null && !g.IsEmptyData && g.HaveMainSkill && g.HaveSubSkill &&
                g.MainSkillPowerType==v.first.key && g.MainSkillLevel==v.a &&
                g.SubSkillPowerType==v.second.key && g.SubSkillLevel==v.b;
        }
        static void MakeGem(Session s,Spec spec,int expected,bool continuation=false) {
            if(!s.camp || !s.Same(Session.Read()) || !ValidSpec(spec) || gemUncertain || (!continuation && Time.unscaledTime<gemTime))
                throw new InvalidOperationException("请重新确认营地、词条及等级");
            var mgr=GlobalManager.InscriptionMgr;
            if(mgr==null || mgr.InscriptionGemList==null || mgr.InscriptionGemList.Count!=expected)
                throw new InvalidOperationException("背包已变化，请刷新后重新选择");
            if(!Recheck(mgr,spec.first,spec.a) || !Recheck(mgr,spec.second,spec.b))
                throw new InvalidOperationException("词条或等级已不可用，请刷新");
            var old=new HashSet<int>();
            var list=mgr.InscriptionGemList;
            for(int i=0;i<expected;i++)if(list[i]!=null)old.Add(list[i].DataHashID);
            gemTime=Time.unscaledTime+1;
            gemUncertain=true;
            try {
                Gem made=Gem.GenerateNewGemAndSaveIntoPlayerData(spec.first.key,spec.a,spec.second.key,spec.b);
                var now=mgr.InscriptionGemList;
                bool ok=false;
                if(Matches(made,spec) && !old.Contains(made.DataHashID) && now!=null && now.Count==expected+1) {
                    for(int i=now.Count-1;i>=0;i--) {
                        var g=now[i];
                        if(g!=null && g.DataHashID==made.DataHashID && Matches(g,spec)){ok=true;break;}
                    }
                }
                if(!ok){status="未确认入包，已停止重复添加。请重新打开灵魂石列表检查";return;}
                gemCount=now.Count;gemUncertain=false;
                status="已加入灵魂石背包  ·  "+spec.Text;
            }catch(Exception e){
                Plugin.Journal.LogWarning(e);
                status="游戏未确认写入，已停止重复添加。请检查灵魂石背包";
            }
        }
        static void GemRun(Session s,Spec spec,int count,int amount) {
            if(amount!=1 && amount!=5 && amount!=10)throw new InvalidOperationException("数量无效");
            for(int i=0;i<amount;i++){
                try {MakeGem(s,spec,count+i,i>0);}
                catch(Exception e){if(i==0)throw;status="已确认 "+i+" / "+amount+" 颗，已停止。请核对背包";Plugin.Journal.LogWarning(e);return;}
                if(gemUncertain){status="已确认 "+i+" / "+amount+" 颗，下一颗未确认，已停止。请检查背包";return;}
            }
            gemLoaded=false;status="已加入灵魂石背包  × "+amount+"  ·  "+spec.Text;
        }
        static void AskGem() {
            if(!CampReady || !ValidSpec(draft) || gemUncertain)return;
            var value=new Spec(draft.first,draft.a,draft.second,draft.b);
            int count=gemCount,amount=gemBatch;editing=false;
            Ask(value.Text+"。向当前存档的灵魂石背包新增 "+amount+" 颗，保留原有灵魂石。",s=>GemRun(s,value,count,amount));
        }
    }
}

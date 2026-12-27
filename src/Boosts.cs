using System;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static bool advanced,invulnerable,fullMp,charge;
        static readonly StatValueType[] modifiers={StatValueType.Atk_Add_0,StatValueType.Crit_Add_final,StatValueType.AtkSpd_Mul_0,StatValueType.Spd_Mul_0,StatValueType.FinalDamageScale,StatValueType.DodgeDist_Mul_1};
        static readonly string[] modNames={"攻击力","暴击率","攻击速度","移动速度","最终伤害","闪避距离","游戏速度"};
        static readonly float[][] increments={
            new float[]{0,10,25,50,100},new float[]{0,.1f,.25f,.5f,1},
            new float[]{0,.1f,.25f,.5f,1},new float[]{0,.1f,.25f,.5f},
            new float[]{0,.25f,.5f,1,2},new float[]{0,.25f,.5f,1},new float[]{1,1.25f,1.5f,.75f,.5f}};
        static readonly int[] boosts=new int[7];
        static HeroRuntimeData changedHero;
        static float pace=1,pulse,statAt;
        static int damage=-1,peak=-1,taken=-1;
        static bool Active {get{return ExtraActive || HasTuning || fullMp || charge || invulnerable || Array.Exists(boosts,x=>x!=0);}}
        static string ModSource(int i){return "CastleSolo.Local."+i;}
        static void StopBoosts(){
            EndSpecials();ClearTune(0);ClearTune(1);invulnerable=charge=fullMp=false;
            for(int i=0;i<modifiers.Length;i++){
                if(boosts[i]!=0 && changedHero!=null){
                    try{changedHero.RemoveAttributeChange(modifiers[i],ModSource(i),true,false);}
                    catch(Exception e){Plugin.Journal.LogWarning(e);}
                }
            }
            Array.Clear(boosts,0,boosts.Length);changedHero=null;
            if(pace!=1){
                try{if(Math.Abs(GlobalManager.TimeScale-pace)<.001f)GlobalManager.SetTimeScale(1);}
                catch(Exception e){Plugin.Journal.LogWarning(e);}
            }
            pace=1;pulse=statAt=0;damage=peak=taken=-1;
        }
        static void RequireBattle(Session s){
            if(!RunReady || s==null || !view.Same(s) || !s.Same(Session.Read()) || Time.timeScale<=0)
                throw new InvalidOperationException("请在单人战斗中解除暂停");
        }
        static void SetBoost(Session s,int i,int index){
            RequireBattle(s);
            if(i<0 || i>=boosts.Length || index<0 || index>=increments[i].Length)throw new ArgumentException("无效档位");
            float val=increments[i][index];
            if(i==6){
                if(Math.Abs(GlobalManager.TimeScale-pace)>.001f || Math.Abs(Time.timeScale-pace)>.001f){
                    status="请等待游戏恢复普通速度";return;
                }
                GlobalManager.SetTimeScale(val);pace=val;boosts[i]=index;
            }else{
                if(boosts[i]!=0)s.hero.RemoveAttributeChange(modifiers[i],ModSource(i),true,false);
                changedHero=s.hero;boosts[i]=index;
                if(index!=0)s.hero.AddAttributeChange(modifiers[i],val,10000f,ModSource(i),false,false);
            }
            status=modNames[i]+"  ·  "+ModLabel(i);
        }
        static string ModLabel(int i){
            float v=increments[i][boosts[i]];
            if(i==6)return "× "+v.ToString("0.##");
            if(v==0)return "默认";
            return "+"+(i==0?v:v*100).ToString("0")+" "+(i==0?"":"%");
        }
        static void BoostTick(){
            if(ExtraActive)PulseSpecials();
            if(HasTuning)CheckTune();
            if(!Active || Time.unscaledTime<pulse)return;
            pulse=Time.unscaledTime+.08f;
            var s=Session.Read();
            if(!RunReady || !view.Same(s)){Reset();return;}
            if(pace!=1 && Math.Abs(GlobalManager.TimeScale-pace)>.001f){boosts[6]=0;pace=1;}
            if(invulnerable)s.hero.SetInjuryType(InjuryType.RealInvincible,1,.35f,false);
            if(fullMp && (float)s.hero.CurMP<(float)s.hero.MaxMP)Mana(s);
            if(charge && !rapid){
                var w=GlobalManager.PlayerMgr.LocalPlayer.OwnerHero.Weapon;
                var logic=w==null?null:w.SkillLogic;
                var cd=logic==null?null:logic.CdLogic;
                if(cd!=null && cd.CurUseNum<cd.MaxUseNum)cd.FullCurCDValue();
            }
        }
        static void ReadDamage(){
            if(!RunReady || Time.unscaledTime<statAt)return;
            statAt=Time.unscaledTime+.45f;
            damage=peak=taken=-1;
            try{
                var mgr=GlobalManager.StatisticsMgr;
                var list=mgr==null?null:mgr.mAdventureRecordDataList;
                if(list==null || list.Count!=1)return;
                var record=list[0];if(record==null)return;
                damage=record.mDamageValue;peak=record.mOneHitDamage;taken=record.mTakeDamageValue;
            }catch(Exception){}
        }
        static string Damage(int n){return n<0?"—":n.ToString("N0");}
        static void BoostPage(){
            bool ok=RunReady && Time.timeScale>0;
            ReadDamage();
            for(int i=0;i<3;i++){
                int x=20+i*240;
                Tile(x,188,234,62,Surface,Rim);
                Txt(x+12,193,113,49,i==0?"累计伤害":i==1?"单击最高":"累计承伤",14,Muted);
                Txt(x+118,193,104,49,Damage(i==0?damage:i==1?peak:taken),18,i==2?Rose:Gold,2,true);
            }
            if(Btn(20,262,234,41,"无敌  ·  "+(invulnerable?"开":"关"),invulnerable?Pick:Plain,ok,-1,"每次提供短暂无敌，关闭后自然到期"))
                Execute(s=>{RequireBattle(s);invulnerable=!invulnerable;});
            if(Btn(260,262,234,41,"持续满魔  ·  "+(fullMp?"开":"关"),fullMp?Pick:Plain,ok))
                Execute(s=>{RequireBattle(s);fullMp=!fullMp;});
            if(Btn(500,262,234,41,"武器技能充能  ·  "+(charge?"开":"关"),charge?Pick:Plain,ok,-1,"自动补满当前主武器技能次数，保留施法动作"))
                Execute(s=>{RequireBattle(s);charge=!charge;});
            for(int i=0;i<7;i++){
                int x=20+i%2*360,y=315+i/2*49;
                Tile(x,y,354,43,Surface,Rim);
                Txt(x+14,y,133,43,modNames[i],15,Text);
                Txt(x+186,y,93,43,ModLabel(i),15,boosts[i]==0?Muted:Sea,1,true);
                int idx=i,n=increments[i].Length;
                if(Btn(x+148,y+5,39,33,"",Plain,ok,10))Execute(s=>SetBoost(s,idx,(boosts[idx]+n-1)%n));
                if(Btn(x+301,y+5,39,33,"",Plain,ok,11))Execute(s=>SetBoost(s,idx,(boosts[idx]+1)%n));
            }
            if(Btn(380,462,354,43,"停止增强与自动补给",Risk,Active||autoHeal||autoMp)){
                StopBoosts();autoHeal=autoMp=false;status="已停止增强";
            }
            Txt(21,514,710,42,"仅当前单人冒险生效。数值为额外加成，受游戏上限影响。伤害统计跟随游戏记录刷新。",13,Muted,1,false,true);
        }
    }
}

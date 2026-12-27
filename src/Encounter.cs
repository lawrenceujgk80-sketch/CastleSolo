using System;
using System.Collections.Generic;
using LC2;
using LC2.Power;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static readonly string[] battleTabs={"状态与补给","战斗增强","战场控制","实时统计"};
        static bool rapid,freeDodge,freeze;
        static IntPtr effectRoom;
        static float nextScan,killWait;
        static PowerBase dodgePower;
        static PowerExecutor dodgeOwner;
        static int readySkills;
        static bool ExtraActive {get{return rapid || freeDodge || freeze;}}
        static Stage LiveRoom(){
            if(!RunReady || !view.Same(Session.Read()))return null;
            var room=GlobalManager.StageMgr.CurRoom;
            return room!=null && room.CurRoomStatus==Stage.RoomStatus.Battle?room:null;
        }
        static Stage RequireFight(Session s,IntPtr ptr){
            RequireBattle(s);RequireRoom(s,ptr);
            var room=LiveRoom();
            if(room==null || room.Pointer!=ptr)throw new InvalidOperationException("请在同一个单人战斗房间操作");
            return room;
        }
        static bool AllowDodge(Hero hero){
            var owner=hero.PowerExecutor;
            var entry=PowerEntryUtils.PowerEntry_Battle_DodgeCoolDown;
            PowerBase power;
            if(owner==null || entry==null || !owner.TryGetPower(entry,out power) || power==null || !power.IsEnable)return false;
            if(owner.Counter_GetCurValue(HideCounterType.CanNotDodge.ToString())>0){status="请等当前闪避结束";return false;}
            dodgeOwner=owner;dodgePower=power;freeDodge=true;
            power.IsEnable=false;
            return true;
        }
        static void RestoreDodge(){
            try{
                if(dodgeOwner!=null && dodgePower!=null){
                    PowerBase cur;
                    var entry=PowerEntryUtils.PowerEntry_Battle_DodgeCoolDown;
                    if(entry!=null && dodgeOwner.TryGetPower(entry,out cur) && cur!=null && cur.Pointer==dodgePower.Pointer && !cur.IsEnable)
                        cur.IsEnable=true;
                }
            }catch(Exception ex){Plugin.Journal.LogWarning(ex);}
            dodgePower=null;dodgeOwner=null;freeDodge=false;
        }
        static int RefillSkill(Skill_Logic skill){
            var cd=skill==null?null:skill.CdLogic;
            if(cd==null || cd.MaxUseNum<=0)return 0;
            if(cd.CurUseNum<cd.MaxUseNum)cd.FullCurCDValue();
            return 1;
        }
        static int RefillSkills(Hero h){
            int n=0;
            var w=h.Weapon;var sub=h.SubWeapon;var l=h.LeftActiveProps;var r=h.RightActiveProps;
            if(w!=null)n+=RefillSkill(w.SkillLogic);
            if(sub!=null)n+=RefillSkill(sub.SkillLogic);
            if(l!=null)n+=RefillSkill(l.SkillLogic);
            if(r!=null)n+=RefillSkill(r.SkillLogic);
            return n;
        }
        sealed class Slowed {
            internal Monster monster;
            internal float prior;
        }
        static readonly Dictionary<IntPtr,Slowed> frozen=new Dictionary<IntPtr,Slowed>();
        static bool Hostile(Monster m){
            return m!=null && m.IsSpawned && m.IsAlive && !m.IsDying && !m.IsPLSummonCreature &&
                (m.TeamID==Entity.TeamIDType.Monster || m.TeamID==Entity.TeamIDType.Monster_1);
        }
        static void Thaw(Slowed saved){
            try{
                var m=saved.monster;
                if(m!=null && m.IsSpawned && m.TimeScale==0f)m.TimeScale=saved.prior;
            }catch(Exception ex){Plugin.Journal.LogWarning(ex);}
        }
        static void ThawAll(){
            foreach(var item in frozen.Values)Thaw(item);
            frozen.Clear();freeze=false;
        }
        static void FreezeWave(Stage room){
            var waves=room._waveMonsterDataDic;
            if(waves==null)throw new InvalidOperationException("当前房间没有可用波次");
            var keep=new HashSet<IntPtr>();
            var it=waves.GetEnumerator();
            try{
                while(it.MoveNext()){
                    var wave=it.Current.Value;
                    var list=wave==null?null:wave.mUsingMonsterList;
                    if(list==null)continue;
                    for(int i=0;i<list.Count;i++){
                        var m=list[i];
                        if(!Hostile(m) || !room.IsMonsterInUsing(m) || !keep.Add(m.Pointer))continue;
                        if(frozen.ContainsKey(m.Pointer))continue;
                        float speed=m.TimeScale;
                        if(!Valid(speed) || speed<=0f)continue;
                        frozen.Add(m.Pointer,new Slowed{monster=m,prior=speed});
                        m.TimeScale=0f;
                    }
                }
            }finally{it.Dispose();}
            foreach(var id in new List<IntPtr>(frozen.Keys))if(!keep.Contains(id)){
                Thaw(frozen[id]);frozen.Remove(id);
            }
        }
        static void EndSpecials(){
            ThawAll();RestoreDodge();rapid=false;readySkills=0;effectRoom=IntPtr.Zero;nextScan=0;
        }
        static void ToggleSpecial(Session s,int index,IntPtr ptr){
            var room=RequireFight(s,ptr);
            if(effectRoom!=ptr)EndSpecials();
            effectRoom=ptr;
            var h=GlobalManager.PlayerMgr.LocalPlayer.OwnerHero;
            if(index==0){
                if(freeDodge)RestoreDodge();
                else if(!AllowDodge(h)){status="闪避冷却尚未就绪，等动作结束后重试";return;}
            }else if(index==1){
                rapid=!rapid;readySkills=rapid?RefillSkills(h):0;
            }else if(index==2){
                if(freeze)ThawAll();
                else{freeze=true;FreezeWave(room);}
            }
            status="本房间  ·  "+specialNames[index]+((index==0?freeDodge:index==1?rapid:freeze)?"已开启":"已关闭");
        }
        static void PulseSpecials(){
            var room=LiveRoom();
            if(room==null || room.Pointer!=effectRoom){EndSpecials();return;}
            var h=GlobalManager.PlayerMgr.LocalPlayer.OwnerHero;
            if(rapid)readySkills=RefillSkills(h);
            if(Time.unscaledTime<nextScan)return;
            nextScan=Time.unscaledTime+.18f;
            if(freeze)FreezeWave(room);
            if(freeDodge){
                PowerBase active;
                var owner=h.PowerExecutor;
                if(owner==null || owner.Pointer!=dodgeOwner.Pointer ||
                    !owner.TryGetPower(PowerEntryUtils.PowerEntry_Battle_DodgeCoolDown,out active) ||
                    active==null || active.Pointer!=dodgePower.Pointer || active.IsEnable)RestoreDodge();
            }
        }
        static void AskClear(){
            var room=LiveRoom();
            if(room==null || Time.timeScale<=0 || room.GetAliveMonsterCount()<=0 || Time.unscaledTime<killWait)return;
            var ptr=room.Pointer;
            Ask("清除本房间当前存活的怪物？可能包括首领，并触发掉落或推进关卡。此操作不可撤销。",s=>{
                var current=RequireFight(s,ptr);
                if(Time.unscaledTime<killWait || current.GetAliveMonsterCount()<=0)throw new InvalidOperationException("当前没有可清理的怪物");
                ThawAll();killWait=Time.unscaledTime+2f;
                current.KillAllMonster();status="已请求清怪  ·  后续波次按游戏流程出现";
            });
        }
        static readonly string[] specialNames={"连续闪避","技能快速充能","冻结怪物"};
        static void EncounterPage(){
            var room=LiveRoom();bool ok=room!=null && Time.timeScale>0;
            int alive=room==null?0:room.GetAliveMonsterCount();
            Tile(20,190,714,62,Surface,Rim);Glyph(38,207,27,0,Gold);
            Txt(78,198,380,45,room==null?"仅限单人冒险的战斗阶段":"当前房间   /   "+alive+" 个存活目标",17,Gold,0,true);
            Txt(464,198,250,45,"换房间后自动关闭",14,Muted,2);
            for(int i=0;i<3;i++){
                int y=263+72*i;bool on=i==0?freeDodge:i==1?rapid:freeze;
                Tile(20,y,714,64,Surface,on?Sea:Rim);
                Txt(37,y+4,394,27,specialNames[i],16,on?Sea:Text,0,true);
                string info=i==0?"暂停角色的闪避冷却，保留动作和受控限制":i==1?"补充主副武器和左右主动道具次数，仍需魔法":"暂停当前波次的敌人，已发出的飞行物不受影响";
                Txt(37,y+30,490,27,info,13,Muted);
                int index=i;
                string label=on?"开启中"+(i==1?"  ·  "+readySkills+" 项":i==2?"  ·  "+frozen.Count+" 个":""):"已关闭  ·  点击开启";
                if(Btn(538,y+11,179,42,label,on?Pick:Plain,ok)){var id=room.Pointer;Execute(s=>ToggleSpecial(s,index,id));}
            }
            if(Btn(20,488,350,47,"关闭本页效果",Plain,ExtraActive))EndSpecials();
            if(Btn(378,488,356,47,"清除当前怪物  ›",Risk,ok && alive>0 && Time.unscaledTime>=killWait))AskClear();
            Txt(21,538,710,26,"清怪可能影响首领、奖励及关卡进度，点击后需再次确认。",13,Muted,1);
        }
    }
}

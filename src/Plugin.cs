using System;
using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using LC2;

[assembly:System.Reflection.AssemblyVersion("0.8.0.1")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.8.0-beta")]
namespace CastleSolo {
    [BepInPlugin("local.castle.solo","CastleSolo","0.8.0")]
    [BepInProcess("LostCastle2.exe")]
    public class Plugin:BasePlugin {
        internal static BepInEx.Logging.ManualLogSource Journal;
        public override void Load(){
            Journal=Log;
            AddComponent<CastlePanel>();
            Log.LogInfo("CastleSolo 0.8.0 Beta loaded (Steam build 27646781)");
        }
    }
    public class CastlePanel:MonoBehaviour {
        public CastlePanel(IntPtr ptr):base(ptr){}
        void Update(){ if(!Panel.closing)Panel.Tick(); }
        void OnApplicationQuit(){ Panel.Shutdown(); }
        void OnGUI(){ if(!Panel.closing && Application.isFocused && (Panel.show || Event.current.type==EventType.KeyDown || Event.current.type==EventType.KeyUp))Panel.Display(); }
        void OnDisable(){ if(!Panel.closing)Panel.Reset(); }
    }
    internal static class Rules {
        internal static bool Solo(bool single,bool local,bool online,bool coop,bool adventure,bool loading,int count,bool localPlayer,bool remote) {
            return single && local && !online && !coop && adventure && !loading && count==1 && localPlayer && !remote;
        }
        internal static int Sum(int now,int delta,int cap){
            if(now<0 || delta<1 || delta>cap || now>cap-delta) throw new InvalidOperationException("超过本项上限 "+cap);
            return now+delta;
        }
        internal static float Gap(float now,float max){
            if(float.IsNaN(now) || float.IsNaN(max) || now<0 || max<=0 || max>1000000 || float.IsInfinity(now))throw new InvalidOperationException("数值未就绪");
            return Math.Max(0f,max-now);
        }
    }
    internal sealed class Session {
        internal HeroRuntimeData hero;
        internal BagSystem bag;
        internal GameSaveData save;
        internal bool camp;
        internal IntPtr id;
        internal int slot;
        internal static Session Read() {
            var setting=GlobalManager.GameRunningTimeSetting;
            if(setting==null || !setting.IsSinglePlayer || setting.mGamePlayerType!=GamePlayType.Single || setting.IsOnlineGame || setting.IsLocalMulti || !setting.IsAdventureMode)return null;
            var pm=GlobalManager.PlayerMgr;
            var stage=GlobalManager.StageMgr;
            if(pm==null || stage==null || pm.IsLocalPlayerNull || stage.LoadingStage || pm.PlayerCount!=1)return null;
            var p=pm.LocalPlayer;
            if(p==null || !p.IsInit || !Rules.Solo(setting.IsSinglePlayer,setting.IsLocalGame,setting.IsOnlineGame,setting.IsLocalMulti,setting.IsAdventureMode,stage.LoadingStage,pm.PlayerCount,p.IsLocal,p.IsNetPlayer))return null;
            var mgr=GlobalManager.GameSaveDataMgr;
            if(mgr==null)return null;
            var save=mgr.MineData;
            if(save==null || !save.IsInit || save.DataIndex_Cache<0)return null;
            bool camp=stage.IsInCamp;
            var result=new Session{save=save,camp=camp,id=p.Pointer,slot=save.DataIndex_Cache};
            if(!camp) {
                var h=p.OwnerHero;
                if(h==null || !h.IsAlive || stage.CurRoom==null)return null;
                var bag=p.OwnBagSystem;
                if(bag==null || !bag.IsInit || bag.IsDestroying || !bag.IsLocalPlayerBagSystem)return null;
                result.bag=bag;result.hero=h.RuntimeData;result.id=h.Pointer;
                if(result.hero==null)return null;
            }
            return result;
        }
        internal bool Same(Session other) {
            return other!=null && camp==other.camp && slot==other.slot && id==other.id && (camp || hero.Pointer==other.hero.Pointer) && save.Pointer==other.save.Pointer;
        }
    }
    internal static partial class Panel {
        internal static bool show=false,closing;
        static bool autoHeal,autoMp,backed;
        static int tab;
        static string status="进入单人冒险后启用操作",question="";
        static Action<Session> pending;
        static Session view,warming;
        static float readyAfter;
        internal static void Shutdown(){
            if(closing)return;
            closing=true;show=false;pending=null;editing=false;
            queue.Clear();autoHeal=autoMp=false;
            view=warming=null;
            Plugin.Journal.LogInfo("Shutdown: panel stopped");
        }
        static float pollAt,actionAt,reportAt;
        internal static void Reset() { StopBoosts();ResetMeter();ForgetBuild();warming=null;autoHeal=autoMp=backed=false;pending=null;view=null;ClearLoot();ClearGems();queue.Clear(); }
        static void Error(Exception e) {
            string msg=e.GetBaseException().Message.Split('\r','\n')[0];
            status="未完成  ·  "+(msg.Length>54?"请查看 BepInEx 日志":msg);
            autoHeal=autoMp=false;StopBoosts();
            if(Time.unscaledTime>=reportAt) { Plugin.Journal.LogWarning(e);reportAt=Time.unscaledTime+8; }
        }
        static void Backup(string reason){
            string dir=Archive.Snapshot(Archive.Game,Archive.Folder,reason);
            status="备份完成  ·  已校验 "+Archive.Verify(dir).Count+" 个文件";
            ListBackups();
        }
        static void Execute(Action<Session> action) {
            try {
                var live=Session.Read();
                if(view==null || !view.Same(live)){Reset();status="场景或单机状态已变化，已取消操作";return;}
                if(!backed){Backup("首次修改");backed=true;}
                live=Session.Read();
                if(!view.Same(live)){Reset();status="操作已取消，请稍后重试";return;}
                action(live);
            }catch(Exception e){Error(e);}
        }
        static void Ask(string text,Action<Session> a) { question=text;pending=a; }
        static void Heal(Session s) {
            float before=s.hero.GetCurrentHpValue(),gap=Rules.Gap(before,s.hero.GetMaxHpValue());
            if(before<=0 || gap<=0){status="当前无需恢复生命";return;}
            s.hero.ChangeCurrentHp(gap,DoInjuryType.Normal,false,false,"CastleSolo",false);
            status="生命  "+Math.Round(before)+" → "+Math.Round(s.hero.GetCurrentHpValue());
        }
        static void Mana(Session s) {
            float before=s.hero.CurMP,max=s.hero.MaxMP,gap=Rules.Gap(before,max);
            if(gap>0)s.hero.ChangeCurrentMp(gap,false,"CastleSolo",false);
            status="魔法  "+Math.Round(before)+" → "+Math.Round((float)s.hero.CurMP);
        }
        static void Shield(Session s) {
            float before=s.hero.TempShield;
            if(before<0 || before>950)throw new Exception("临时护盾已达到操作上限");
            s.hero.ChangeData(StatValueType.TempShield,50f,"CastleSolo");
            status="临时护盾  "+Math.Round(before)+" → "+Math.Round(s.hero.TempShield);
        }
        static void Food(Session s) {
            float before=s.hero.CurFoodEnergy;
            float gap=Rules.Gap(before,s.hero.MaxFoodEnergy);
            if(gap>0)s.hero.ChangeFoodEnergy(gap);
            status="生命能量  "+Math.Round(before)+" → "+Math.Round(s.hero.CurFoodEnergy);
        }
        static readonly ItemType[] Items={ItemType.Coin,ItemType.Crystal,ItemType.IronPowder,ItemType.ExchangeStone,ItemType.Refresh_WeaponArmor,ItemType.Refresh_PassiveProp};
        static readonly string[] Names={"钱币","魂晶","魔铁锭","虚灵通票","装备刷新币","宝藏刷新币"};
        static int Count(Session s,int n){
            if(n==0)return s.bag.Coin;
            if(n==1)return s.bag.Crystal;
            if(n==2)return s.bag.IronPowder;
            if(n==3)return s.bag.ExchangeStone;
            if(n==4)return s.bag.Refresh_WeaponArmor;
            return s.bag.GetValue_Internal(Items[n]);
        }
        static void Give(Session s,int n,int amount){
            int old=Count(s,n);
            Rules.Sum(old,amount,n==0?999999:9999);
            if(n==0)s.bag.ChangeCoin(amount);
            else s.bag.ChangeValueItem(Items[n],amount,true,ItemLevel.Level0);
            status=Names[n]+"  "+old+" → "+Count(s,n);
        }
        static int CampValue(Session s,int n) {
            return n==0?(int)s.save.Coin:(int)s.save.CampTicket_UnLockActiveProp;
        }
        static void Supply(Session s,int n,int amount,int expected){
            if(!s.camp || expected!=CampValue(s,n))throw new Exception("营地数据变化，请重试");
            int next=Rules.Sum(expected,amount,n==0?999999:9999);
            if(n==0)s.save.Coin=next;else s.save.CampTicket_UnLockActiveProp=next;
            if(CampValue(s,n)!=next)throw new Exception("游戏未接受该数值");
            status=(n==0?"营地钱币":"黑铁原石")+"  "+expected+" → "+next+"  ·  以游戏正常存档为准";
        }
        static void Refresh() {
            var s=Session.Read();
            if(view!=null && !view.Same(s)){Reset();status="场景变化，自动补给已停止";}
            if(s==null || !s.camp)warming=null;
            if(view==null && s!=null && s.camp){
                if(warming==null || !warming.Same(s)){
                    warming=s;readyAfter=Time.unscaledTime+4f;
                    status="营地载入中，请稍候";return;
                }
                if(Time.unscaledTime<readyAfter)return;
                warming=null;
            }
            if(view==null && s!=null){status=s.camp?"单人营地已就绪":"单人冒险已就绪";Plugin.Journal.LogInfo(s.camp?"Single player camp":"Single player adventure");}
            view=s;
        }
        static bool keyError,miniHeld,miniDownSeen;
        static float miniReleasedAt=-1;
        // Some keyboards only deliver the release event to Unity. Restrict recovery
        // to the UI toggle so a missed press cannot trigger a gameplay action.
        static void MiniKeyDown(){
            miniDownSeen=true;
            Shortcut(9);
        }
        static void MiniKeyUp(){
            float now=Time.unscaledTime;
            if(!miniDownSeen && now-miniReleasedAt>=.18f && keys[3]==9 && pending==null)Shortcut(9);
            miniReleasedAt=now;
            miniDownSeen=false;
        }
        static float[] nextKey=new float[11];
        static void Shortcut(int code) {
            float time=Time.unscaledTime;
            if(time<nextKey[code])return;
            nextKey[code]=time+.18f;
            if(code==10){show=!show;pending=null;editing=false;return;}
            if(code==keys[2]){pending=null;StopBoosts();autoHeal=autoMp=false;status="已停止增强与补给";return;}
            if(pending!=null)return;
            if(code==keys[3]){ToggleMini();return;}
            if(editing || !RunReady || Time.timeScale<=0)return;
            if(code==keys[0])Execute(Heal);
            if(code==keys[1])Execute(Mana);
        }
        internal static void Tick(){
            if(closing)return;
            bool health=false,mana=false;
            try {
                Preferences();
                var kb=UnityEngine.InputSystem.Keyboard.current;
                if(kb!=null && Application.isFocused) {
                    if(kb.f8Key.wasPressedThisFrame)Shortcut(8);
                    bool held=kb.f9Key.isPressed;
                    if(kb.f9Key.wasPressedThisFrame || (held && !miniHeld))MiniKeyDown();
                    if(kb.f9Key.wasReleasedThisFrame)MiniKeyUp();
                    miniHeld=held;
                    if(kb.f10Key.wasPressedThisFrame)Shortcut(10);
                    if(pending!=null && kb.escapeKey.wasPressedThisFrame)pending=null;
                    health=kb.f6Key.wasPressedThisFrame;
                    mana=kb.f7Key.wasPressedThisFrame;
                }
            } catch(Exception e) {
                if(!keyError) {keyError=true;Plugin.Journal.LogWarning(e);status="快捷键暂不可用，可点击面板操作";}
            }
            try {
                if(!show && view==null && !health && !mana && !Active && !autoHeal && !autoMp && queue.Count==0){
                    warming=null;return;
                }
                if(Time.unscaledTime>=pollAt) {
                    pollAt=Time.unscaledTime+.35f;
                    Refresh();
                }
                if(health)Shortcut(6);
                if(mana)Shortcut(7);
                if(view==null || view.camp)return;
                BattleTelemetry();
                if(pending!=null || Time.timeScale<=0)return;
                if(queue.Count!=0)ProcessPickups();
                BoostTick();
                if(Time.unscaledTime<actionAt || (!autoHeal && !autoMp))return;
                actionAt=Time.unscaledTime+.55f;
                Session now=Session.Read();
                if(!view.Same(now)){ Reset(); return; }
                if(autoHeal && now.hero.GetCurrentHpValue()<now.hero.GetMaxHpValue()*.45f)Execute(Heal);
                if(autoMp && (float)now.hero.CurMP<(float)now.hero.MaxMP*.35f)Execute(Mana);
            }catch(Exception e){Reset();Error(e);}
        }
    }
}



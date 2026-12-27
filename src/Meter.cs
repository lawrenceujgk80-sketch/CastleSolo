using System;
using System.Collections.Generic;
using LC2;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        struct Sample { internal float t; internal int sum; }
        static bool meterMini;
        static readonly List<Sample> history=new List<Sample>();
        static IntPtr meterRoom;
        static float meterAt;
        static int dps=-1;
        static void ResetMeter(){
            history.Clear();meterAt=0;meterRoom=IntPtr.Zero;dps=-1;
            if(meterMini)mini=meterMini=false;
        }
        static void SampleDamage(IntPtr room,float time,int total){
            if(room!=meterRoom || total<0 || (history.Count>0 &&
                (history[history.Count-1].sum>total || time-history[history.Count-1].t>1.5f ||
                time<=history[history.Count-1].t)))history.Clear();
            meterRoom=room;dps=-1;
            if(room==IntPtr.Zero || total<0)return;
            history.Add(new Sample{t=time,sum=total});
            while(history.Count>1 && time-history[0].t>5f)history.RemoveAt(0);
            if(history.Count>=2 && time-history[0].t>=.4f)
                dps=(int)Math.Min(int.MaxValue,Math.Round((total-history[0].sum)/(double)(time-history[0].t)));
        }
        static void BattleTelemetry(){
            float now=Time.unscaledTime;
            if(!show || !(meterMini || (tab==0 && battlePanel==3)) || Time.timeScale<=0){
                if(history.Count!=0)SampleDamage(IntPtr.Zero,now,-1);
                return;
            }
            if(now<meterAt)return;
            meterAt=now+.5f;
            var room=LiveRoom();
            statAt=0;ReadDamage();
            SampleDamage(room==null?IntPtr.Zero:room.Pointer,now,damage);
        }
        static readonly string[] statLabels={"攻击力","防御力","暴击率","暴击伤害","攻击速度","移动速度"};
        static string CurrentStat(int i){
            if(!RunReady)return "—";
            var h=view.hero;
            switch(i){
                case 0:return h.Atk.ToString();
                case 1:return h.ShowDef.ToString();
                case 2:return ((float)h.Crit).ToString("0.#%");
                case 3:return ((float)h.CritDmg).ToString("0.#%");
                case 4:return ((float)h.AtkSpd).ToString("0.##");
                default:return ((float)h.Spd).ToString("0.##");
            }
        }
        static void MeterPage(){
            for(int i=0;i<4;i++){
                int x=20+i*180;
                Tile(x,191,174,94,Surface,Rim);
                Txt(x+14,198,148,26,i==0?"近 5 秒 DPS":i==1?"本局伤害":i==2?"单击最高":"本局承伤",14,Muted);
                Txt(x+14,226,150,46,Damage(i==0?dps:i==1?damage:i==2?peak:taken),21,i==0?Sea:i==3?Rose:Gold,0,true);
            }
            Section(301,"角色面板",RunReady?"按当前装备及增益显示":"单人冒险中读取属性");
            for(int i=0;i<6;i++){
                int x=20+i%3*240,y=340+i/3*59;
                Tile(x,y,234,53,Surface,Rim);
                Txt(x+14,y,98,53,statLabels[i],15,Muted);
                Txt(x+112,y,108,53,CurrentStat(i),17,Text,2,true);
            }
            Txt(22,465,710,30,"DPS 按游戏伤害记录和实际经过时间估算。暂停、切换房间或隐藏统计会重新计时。",13,Muted,1);
            if(Btn(20,508,714,46,"悬浮显示统计     ·     拖动标题栏调整位置",Go))mini=meterMini=true;
        }
        static void MiniMeter(){
            Tile(0,0,MiniW,MiniH,Ink,Rim);
            Txt(15,4,210,36,"近 5 秒 DPS     "+Damage(dps),16,Sea,0,true);
            if(Btn(238,7,92,30,"展开 F"+keys[3],Marked))ToggleMini();
            for(int j=0;j<6;j++){
                int x=14+j%2*161,y=46+j/2*36,k=j==2?0:j==3?2:j==4?4:5;
                Txt(x,y,73,32,j==0?"总伤害":j==1?"最高":statLabels[k],13,Muted);
                Txt(x+68,y,82,32,j<2?Damage(j==0?damage:peak):CurrentStat(k),14,j<2?Gold:Text,2,true);
            }
        }
    }
}
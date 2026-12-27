using System;
using System.Collections.Generic;
using UnityEngine;
namespace CastleSolo{
    internal static partial class Panel{
        const int MiniW=340,MiniH=160;
        static bool mini,options,preferences;
        static int theme,scale=1;
        static readonly string[] themes={"深紫金","暗黑红","冰蓝"};
        static readonly int[] sizes={85,100,115,130};
        static readonly int[] keys={6,7,8,9};
        static readonly string[] actions={"恢复生命","补充魔法","停止增强","迷你面板"};
        static readonly List<int> pins=new List<int>();
        static readonly List<int> recent=new List<int>{0,4,6};
        static readonly int[][] tones={
            new[]{Ink,Surface,Rim,Gold,Base,Well,Muted,0x29203A,0x433343,0x3C3043,0x473047,0x655072,0x78536A,0x423D62,0x524054,0x28273C,0x39364E,0xFFDB97},
            new[]{0x191214,0x2C1E23,0x56373C,0xFF997F,0x40292E,0x100B0F,0xD3B6B3,0x351A20,0x4C262E,0x482129,0x56262F,0x734047,0x904452,0x643943,0x75353F,0x302326,0x493336,0xFFB298},
            new[]{0x0D1726,0x162840,0x324F72,0x85D7FF,0x243D5B,0x09101D,0xABC5E3,0x142D47,0x1E415F,0x22425E,0x234964,0x426B91,0x467CAD,0x335274,0x305E7F,0x1F2E40,0x2F4863,0xB4E7FF}};
        static int Tone(int color){
            if(theme==0)return color;
            int i=Array.IndexOf(tones[0],color);return i<0?color:tones[theme][i];
        }
        static void Preferences(){
            if(preferences)return;
            preferences=true;
            pins.Clear();
            foreach(var code in Lists.Get("pinned-tabs")){
                int i;
                if(int.TryParse(code,out i) && i>=0 && i<pages.Length && !pins.Contains(i) && pins.Count<3)pins.Add(i);
            }
            var raw=Lists.Get("ui-v6");
            if(raw.Count==0)return;
            string[] p=raw[0].Split('|');
            if(p.Length!=6)return;
            int[] nums=new int[6];
            for(int i=0;i<6;i++)if(!int.TryParse(p[i],out nums[i]))return;
            if(nums[0]<0||nums[0]>=3||nums[1]<0||nums[1]>=4)return;
            for(int j=2;j<6;j++)if(nums[j]<6||nums[j]>9||Array.IndexOf(nums,nums[j],2)!=j)return;
            theme=nums[0];scale=nums[1];Array.Copy(nums,2,keys,0,4);
        }
        static void StorePrefs(){Lists.Put("ui-v6",new List<string>{theme+"|"+scale+"|"+string.Join("|",keys)});}
        static void Navigate(int next){
            meterMini=editing=options=mini=false;setGems=false;tab=next;replaceUntil=0;
            recent.Remove(next);recent.Insert(0,next);
            if(next==3)ListBackups();
            if(next==6)dirty=true;
        }
        static void ToggleMini(){
            if(pending!=null)return;
            meterMini=editing=options=false;mini=!mini;show=true;
        }
        static void SwitchKey(int i){
            int j=Array.IndexOf(keys,keys[i]==9?6:keys[i]+1);
            int temp=keys[i];keys[i]=keys[j];keys[j]=temp;StorePrefs();
        }
        static void Pin(int i){
            if(pins.Count==3 && !pins.Contains(i)){status="已固定三项，请先取消一项";return;}
            bool add=Lists.Toggle("pinned-tabs",i.ToString(),3);
            if(add)pins.Add(i);else pins.Remove(i);
            status="迷你面板  ·  "+(add?"已固定":"已取消固定")+pages[i];
        }
        static int QuickPage(int i){
            if(i<pins.Count)return pins[i];
            int index=pins.Count;
            foreach(var id in recent)if(!pins.Contains(id) && index++==i)return id;
            return 0;
        }
        static void OptionsPage(){
            Section(94,"外观与快捷键","偏好仅保存在本机");
            for(int i=0;i<3;i++)if(Btn(20+i*240,136,234,49,themes[i],theme==i?Marked:Plain,true,12)){
                theme=i;StorePrefs();
            }
            Section(204,"面板大小","按住标题区域可拖动");
            for(int i=0;i<4;i++)if(Btn(20+i*180,243,174,39,sizes[i]+" %",scale==i?Pick:Plain)){
                scale=i;StorePrefs();
            }
            Section(303,"常用操作","点击切换键位，F10 固定开关面板");
            for(int i=0;i<4;i++){
                int x=20+i%2*360,y=340+i/2*56;
                Tile(x,y,354,50,Surface,Rim);Txt(x+16,y,210,50,actions[i],15,Text);
                if(Btn(x+234,y+7,108,36,"F"+keys[i]+"   ›",Plain))SwitchKey(i);
            }
            Txt(20,451,320,25,"迷你面板  ·  固定常用页签",14,Text);
            Txt(340,451,394,25,"最多三项，空位显示最近使用的页面",13,Muted,2);
            for(int j=0;j<7;j++)if(Btn(20+j*102,481,100,32,pages[j],pins.Contains(j)?Marked:Plain))Pin(j);
            if(Btn(20,522,230,36,"恢复默认设置")){
                pins.Clear();Lists.Put("pinned-tabs",new List<string>());theme=0;scale=1;for(int i=0;i<4;i++)keys[i]=6+i;StorePrefs();
            }
            if(Btn(260,522,229,36,"迷你面板",Pick))ToggleMini();
            if(Btn(500,522,234,36,"返回",Go))options=false;
        }
        static void Mini(){
            if(meterMini){MiniMeter();return;}
            Tile(0,0,MiniW,MiniH,Ink,Rim);Glyph(14,11,22,15,Gold);
            Txt(47,5,171,35,RunReady?"单人冒险":CampReady?"单人营地":"等待单人冒险",15,Text,0,true);
            if(Btn(238,7,92,30,"展开 F"+keys[3],Marked))ToggleMini();
            var h=RunReady?view.hero:null;
            Glyph(14,52,17,16,Rose);Glyph(177,52,17,17,Sea);
            Txt(37,44,135,34,h==null?"生命  —":N(h.GetCurrentHpValue())+" / "+N(h.GetMaxHpValue()),15,Rose);
            Txt(200,44,125,34,h==null?"魔法  —":N(h.CurMP)+" / "+N(h.MaxMP),15,Sea);
            for(int i=0;i<3;i++){
                int page=QuickPage(i);
                if(Btn(10+i*108,83,104,33,pages[page],Plain,true,icons[page])){Navigate(page);return;}
            }
            bool on=Active||autoHeal||autoMp;
            if(Btn(10,122,320,30,on?"停止增强和补给   F"+keys[2]:"未开启战斗辅助",on?Risk:Quiet,on)){
                StopBoosts();autoHeal=autoMp=false;
            }
        }
    }
}

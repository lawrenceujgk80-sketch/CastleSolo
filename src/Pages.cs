using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        static readonly string[] pages={"战斗","背包","营地","存档","图鉴","灵魂石","流派"};
        static readonly int[] icons={0,1,6,4,2,12,5};
        static List<string> snapshots=new List<string>();
        static int backupPage;
        static void ListBackups(){snapshots=Archive.List(Archive.Folder);backupPage=0;}
        static bool RunReady {get{return view!=null && !view.camp;}}
        static bool CampReady {get{return view!=null && view.camp;}}
        static void Section(int y,string text,string note) {
            Glyph(23,y+6,16,12,Gold);
            Txt(48,y,325,28,text,17,Text,0,true);
            Txt(377,y,350,28,note,13,Muted,2);
        }
        static string N(float value) {return Math.Round(value).ToString("N0");}
        static void Draw() {
            _hint="";Preferences();if(mini){Mini();return;}
            Tile(0,0,W,H,Ink,0x655072);
            Tile(2,2,W-4,77,0x29203A);
            Tile(2,75,W-4,4,0x29203A);
            Tile(2,78,W-4,1,0x78536A);
            Tile(22,16,49,49,0x473047,0x98634C);Glyph(30,23,33,15,Gold);
            Txt(85,10,255,35,"失落城堡 2",22,Text,0,true);
            Txt(87,42,300,21,"C A S T L E   S O L O   /   0.8.0 Beta",12,Gold);
            if(Btn(353,22,68,36,options?"返回":"设置",Quiet,pending==null,-1,"主题、缩放和快捷键")){options=!options;editing=false;replaceUntil=0;}
            if(Btn(425,22,68,36,"迷你",Quiet,pending==null,-1,"切换至悬浮面板  ·  F"+keys[3]))ToggleMini();
            int tint=view==null?Muted:Sea;
            Tile(501,23,176,34,view==null?Base:0x173F41);
            Glyph(514,31,17,view==null?14:7,tint);
            Txt(536,23,130,34,view==null?"等待单人冒险":(view.camp?"单人营地":"单人冒险")+"  ·  档 "+(view.slot+1),14,tint,1,true);
            if(Btn(694,22,38,36,"",Quiet,true,9,"隐藏面板  ·  F10 再次打开")){show=false;pending=null;editing=false;}
            if(options)OptionsPage();
            else if(pending==null) {
                for(int i=0;i<pages.Length;i++)
                    if(Btn(20+i*102,90,100,40,pages[i],tab==i?SelectedTab:Tab,true,icons[i])) {
                        Navigate(i);
                    }
                Tile(20,131,714,1,Rim);
                if(tab==0) Battle();
                if(tab==1) Inventory();
                if(tab==2) Camp();
                if(tab==3) Backups();
                if(tab==4) Loot();
                if(tab==5) GemBag();
                if(tab==6) Builds();
            } else {
                Tile(83,169,588,297,Surface,Rim);
                Glyph(354,196,46,12,Gold);
                Txt(108,250,538,40,tab==5?(stoneMode||editStone!=null?"确认修改已有灵魂石":"确认加入背包"):"确认操作",23,Text,1,true);
                Txt(126,300,502,58,question,16,Text,1,false,true);
                var run=pending;
                if(Btn(175,388,185,43,"取消  /  Esc"))pending=null;
                if(Btn(394,388,185,43,"确认",Go)){pending=null;Execute(run);}
            }
            Tile(22,570,710,1,Rim);
            Glyph(24,588,16,14,Gold);
            Txt(50,578,545,35,_hint.Length==0?status:_hint,13,Muted);
            Txt(589,578,139,35,(Active?"增强中  ":(autoHeal||autoMp)?"自动补给  ":"")+"F10  开关",13,Sea,2,true);
        }
        static void Meter(int x,int icon,int color,string title,float now,float cap) {
            Tile(x,186,351,119,Surface,Rim);
            Tile(x+14,201,36,36,Base);Glyph(x+22,209,20,icon,color);
            Txt(x+61,200,120,37,title,16,Text,0,true);
            Txt(x+186,199,147,38,RunReady?N(now)+" / "+N(cap):"—",19,color,2,true);
            Tile(x+18,255,315,9,Well);
            if(cap>0)Tile(x+18,255,(int)(315*Math.Max(0,Math.Min(1,now/cap))),9,color);
            Txt(x+18,269,315,26,!RunReady?"进入单人战斗后显示":(icon==16?"低于 45% 时可自动回血":"低于 35% 时可自动补魔"),13,Muted);
        }
        static int battlePanel;
        static void Battle() {
            var h=RunReady?view.hero:null;
            int selection=battlePanel>=2?battlePanel:advanced?1:0;
            for(int i=0;i<4;i++)if(Btn(20+180*i,143,174,33,battleTabs[i],selection==i?Marked:Plain)){
                advanced=i==1;battlePanel=i;
            }
            if(battlePanel==2){EncounterPage();return;}
            if(battlePanel==3){MeterPage();return;}
            if(advanced){BoostPage();return;}
            Meter(20,16,Rose,"生命",h==null?0:h.GetCurrentHpValue(),h==null?0:h.GetMaxHpValue());
            Meter(383,17,Sea,"魔法",h==null?0:(float)h.CurMP,h==null?0:(float)h.MaxMP);
            string[] stats={"攻击","防御","临时护盾","生命能量"};
            for(int i=0;i<4;i++){
                int x=20+i*179;
                Tile(x,317,176,69,Surface,Rim);
                Txt(x+14,325,145,22,stats[i],13,Muted);
                string val=h==null?"—":i==0?N(h.Atk):i==1?N(h.ShowDef):i==2?N(h.TempShield):N(h.CurFoodEnergy)+" / "+N(h.MaxFoodEnergy);
                Txt(x+14,346,147,33,val,19,Text,0,true);
            }
            Section(401,"战斗补给","切换模式或角色时自动关闭持续补给");
            if(Btn(20,441,176,44,"恢复生命   F"+keys[0],Go,RunReady))Execute(Heal);
            if(Btn(199,441,176,44,"补充魔法   F"+keys[1],Pick,RunReady))Execute(Mana);
            if(Btn(378,441,176,44,"临时护盾 +50",Plain,RunReady))Execute(Shield);
            if(Btn(557,441,176,44,"补充生命能量",Plain,RunReady))Execute(Food);
            if(Btn(20,500,230,45,autoHeal?"自动回血   开":"自动回血   关",autoHeal?Pick:Plain,RunReady))autoHeal=!autoHeal;
            if(Btn(262,500,230,45,autoMp?"自动补魔   开":"自动补魔   关",autoMp?Pick:Plain,RunReady))autoMp=!autoMp;
            if(Btn(504,500,229,45,"停止自动补给",Risk,autoHeal||autoMp)){autoHeal=autoMp=false;status="已停止自动补给";}
        }
        static void Inventory() {
            Section(145,"冒险背包",RunReady?"右侧显示持有数量":"仅在单人冒险的战斗场景可用");
            for(int i=0;i<6;i++){
                int idx=i,x=20+i%2*363,y=185+i/2*126;
                Tile(x,y,351,115,Surface,Rim);
                Glyph(x+15,y+17,23,i==0?5:i==1?12:i==2?19:i==3?4:2,i%2==0?Gold:Sea);
                Txt(x+49,y+10,151,37,Names[i],16,Text,0,true);
                Txt(x+211,y+10,124,37,RunReady?Count(view,i).ToString("N0"):"—",19,Gold,2,true);
                for(int j=0;j<3;j++){
                    int add=(i==0?new[]{10,100,1000}:i<3?new[]{1,10,100}:new[]{1,5,10})[j];
                    if(Btn(x+14+j*110,y+59,102,39,"+"+add,j==2?Marked:Plain,RunReady)){
                        if(j==2) Ask(Names[idx]+" +"+add+"，本次冒险将使用增加后的数量。",s=>Give(s,idx,add));
                        else Execute(s=>Give(s,idx,add));
                    }
                }
            }
        }
        static void Camp(){
            Section(145,"营地物资",CampReady?"本次存档的局外养成资源":"返回单人营地后可以修改");
            for(int i=0;i<2;i++){
                int idx=i,x=20+i*363;
                Tile(x,186,351,198,Surface,Rim);
                Glyph(x+16,204,30,i==0?5:19,i==0?Gold:Sea);
                Txt(x+58,199,255,40,i==0?"营地钱币":"黑铁原石",18,Text,0,true);
                int old=CampReady?CampValue(view,i):0;
                Txt(x+18,245,298,44,CampReady?old.ToString("N0"):"—",28,i==0?Gold:Sea,0,true);
                Txt(x+19,291,310,23,i==0?"用于营地天赋等养成项目":"可交给工匠交换猎人道具",13,Muted);
                for(int j=0;j<3;j++){
                    int delta=(i==0?new[]{100,500,1000}:new[]{1,5,10})[j];
                    if(Btn(x+14+j*110,330,102,39,"+"+delta,j==2?Marked:Plain,CampReady))
                        Ask((idx==0?"营地钱币":"黑铁原石")+"  "+old+" → "+(old+delta)+"。修改后请让游戏正常存档。",s=>Supply(s,idx,delta,old));
                }
            }
            Tile(20,404,714,139,Surface,Rim);
            Glyph(38,423,22,0,Sea);
            Txt(71,416,530,34,"先备份，再修改",16,Text,0,true);
            Txt(39,459,642,61,"第一次修改前自动备份已写入磁盘的进度。营地资源会影响后续冒险，请在独立存档中试用。还原前请退出游戏，并等待云同步完成。",14,Muted,0,false,true);
        }
        static void Backups() {
            Section(145,"本地快照","仅备份游戏存档及其历史文件");
            Tile(20,186,714,82,Surface,Rim);Glyph(36,211,29,4,Gold);
            Txt(79,198,313,31,"一键备份  /  全部本地槽",16,Text,0,true);
            Txt(79,230,345,22,"保留账号分目录，复制后逐一校验",13,Muted);
            if(Btn(431,206,106,42,"刷新"))ListBackups();
            if(Btn(549,206,170,42,"新建备份",Go))Backup("手动");
            int count=snapshots.Count,pages=Math.Max(1,(count+2)/3);
            Txt(22,283,340,31,"已保存 "+count+" 份",15,Text,0,true);
            if(Btn(581,281,37,33,"",Plain,backupPage>0,10))backupPage--;
            Txt(619,281,75,33,(backupPage+1)+" / "+pages,14,Muted,1);
            if(Btn(695,281,38,33,"",Plain,backupPage+1<pages,11))backupPage++;
            if(count==0)Txt(30,362,694,70,"暂无快照，点击「新建备份」保存进度",16,Muted,1);
            for(int i=0;i<3 && backupPage*3+i<count;i++){
                string p=snapshots[backupPage*3+i];int y=325+i*54;
                Tile(20,y,714,48,Surface,Rim);Glyph(36,y+14,20,18,Sea);
                string label=Path.GetFileName(p);
                string[] pieces=label.Split('_');
                DateTime stamp;
                if(pieces.Length==5 && DateTime.TryParseExact(pieces[0]+pieces[1],"yyyyMMddHHmmss",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out stamp))
                    label=stamp.ToString("yyyy / MM / dd   HH:mm:ss")+"     ·     "+pieces[3]+"     ·     "+pieces[4];
                Txt(69,y,491,48,label,14,Text);
                if(Btn(594,y+7,125,34,"校验快照",Pick))status="校验通过  ·  "+Archive.Verify(p).Count+" 个文件";
            }
            Txt(25,497,702,26,"退出游戏后运行 CastleSoloRestore.exe，选择备份并还原。",14,Text);
            Txt(25,525,704,25,@"本地目录   %LOCALAPPDATA%\CastleSolo\Backups",13,Muted);
        }
    }
}


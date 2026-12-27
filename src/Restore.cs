using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
namespace CastleSolo {
    internal sealed class RestoreForm:Form {
        ListBox rows=new ListBox();
        List<string> folders;
        Label message=new Label();
        Button recover;
        static Color bg=Color.FromArgb(22,21,38),highlight=Color.FromArgb(249,202,114);
        Label Caption(string text,int y,int h,int size,Color color){
            var l=new Label{Text=text,Location=new Point(24,y),Size=new Size(602,h),ForeColor=color,Font=new Font("Microsoft YaHei UI",size,FontStyle.Regular,GraphicsUnit.Pixel)};
            Controls.Add(l);return l;
        }
        Button Make(string text,int x,int width,Color color,Action run){
            var b=new Button{Text=text,Location=new Point(x,368),Size=new Size(width,42),FlatStyle=FlatStyle.Flat,BackColor=color,ForeColor=color==highlight?bg:Color.White};
            b.FlatAppearance.BorderSize=0;
            b.Click+=delegate {try{run();}catch(Exception e){Notice(e.Message,true);} };
            Controls.Add(b);return b;
        }
        void Notice(string text,bool bad=false){
            message.Text=text;message.ForeColor=bad?Color.LightSalmon:Color.PaleTurquoise;
        }
        void Reload(){
            folders=Archive.List(Archive.Folder);
            rows.Items.Clear();
            foreach(var path in folders)rows.Items.Add("   "+Path.GetFileName(path).Replace("_","    ·    "));
            if(folders.Count>0)rows.SelectedIndex=0;
            recover.Enabled=!Archive.Playing() && folders.Count>0;
            Notice(Archive.Playing()?"游戏运行中，请退出并等待云同步结束，再点刷新。":"本地快照   "+folders.Count+" 份");
        }
        void RestoreSelected(){
            if(rows.SelectedIndex<0 || Archive.Playing())throw new Exception("请退出游戏后选择一份备份。");
            string folder=folders[rows.SelectedIndex];
            var data=Archive.Verify(folder);
            if(MessageBox.Show("将覆盖快照内全部账号和旧目录的同名存档、设置与记录，共 "+data.Count+" 个文件。\n\n"+Path.GetFileName(folder)+"\n\n会先备份当前进度，保留快照之外的文件。请确认云同步已结束。是否继续？","确认还原",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            Archive.Restore(Archive.Game,Archive.Folder,folder);
            Reload(); Notice("已还原并校验 "+data.Count+" 个文件。请留意下一次云同步提示。");
        }
        public RestoreForm(){
            Text="失落城堡 2   /   Castle Solo   ·   存档助手";
            StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(650,485);
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
            BackColor=bg;ForeColor=Color.White;Font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
            Caption("存档助手    /    CASTLE SOLO",21,36,22,highlight);
            Caption("请在游戏关闭、Steam 云同步完成后操作。还原前会自动备份当前存档。",66,35,14,Color.Lavender);
            rows.Location=new Point(24,111);rows.Size=new Size(602,236);rows.BackColor=Color.FromArgb(42,39,65);rows.ForeColor=Color.White;
            rows.HorizontalScrollbar=true;rows.BorderStyle=BorderStyle.None;rows.IntegralHeight=false;
            Controls.Add(rows);
            Color plain=Color.FromArgb(56,53,83);
            Make("刷新",24,95,plain,Reload);
            Make("校验快照",129,139,plain,delegate{if(rows.SelectedIndex>=0)Notice("校验通过，共 "+Archive.Verify(folders[rows.SelectedIndex]).Count+" 个文件");});
            Make("备份当前进度",278,157,plain,delegate{
                if(Archive.Playing())throw new Exception("请先退出游戏");
                var folder=Archive.Snapshot(Archive.Game,Archive.Folder,"手动");Reload();
                Notice("已备份并验证 "+Archive.Verify(folder).Count+" 个文件");
            });
            recover=Make("还原选中快照",445,181,highlight,RestoreSelected);
            message=Caption("",427,52,14,Color.PaleTurquoise);
            try{Reload();}catch(Exception e){Notice(e.Message,true);}
        }
        [STAThread] static void Main(){Application.EnableVisualStyles();Application.Run(new RestoreForm());}
    }
}

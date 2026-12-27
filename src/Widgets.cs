using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        private const int W = 754, H = 620;
        private const int Ink=0x151525, Surface=0x22223A, Rim=0x433F5C, Text=0xF8F1E5, Muted=0xB9B4CC,
            Gold=0xF9CA72, Sea=0x70DFCF, Rose=0xFF8991, Base=0x31304B, Well=0x10101F;
        private const int Plain=0, Pick=1, Go=2, Risk=3, Quiet=4, Marked=5, Tab=6, SelectedTab=7;
        static string _hint="";
        private static readonly string[] Symbols = {
            "12 2 21 6 20 15 17 19 12 22 7 19 4 15 3 6 12 2|8 11 12 7 16 11 12 15 8 11",
            "3 8 12 3 21 8 21 18 12 22 3 18 3 8 12 12 21 8|12 12 12 22|8 6 17 10 17 14",
            "12 1 15 9 23 12 15 15 12 23 9 15 1 12 9 9 12 1|4 2 4 6|2 4 6 4|20 18 20 22|18 20 22 20",
            "4 7 20 7|4 17 20 17|9 4 9 10|15 14 15 20",
            "4 3 20 3 20 21 4 21 4 3|8 3 8 11 11 9 14 11 14 3|9 16 15 16",
            "12 3 16 5 18 9 16 13 12 15 8 13 6 9 8 5 12 3|9 14 6 22 12 19 18 22 15 14",
            "2 6 7 11 12 3 17 11 22 6 19 17 5 17 2 6|6 20 18 20|12 11 12 13",
            "4 12 10 18 20 6", "10 3 15 5 17 10 15 15 10 17 5 15 3 10 5 5 10 3|15 15 21 21",
            "6 6 18 18|6 18 18 6", "15 5 8 12 15 19", "9 5 16 12 9 19",
            "12 1 22 12 12 23 2 12 12 1|12 7 16 12 12 17 8 12 12 7",
            "2 4 22 4 22 20 2 20 2 4|6 9 7 9|11 9 12 9|16 9 17 9|8 15 16 15",
            "12 2 21 12 12 22 3 12 12 2",
            "3 21 3 8 6 8 6 11 9 11 9 6 12 2 15 6 15 11 18 11 18 8 21 8 21 21 3 21|10 21 10 17 12 15 14 17 14 21|12 8 12 10",
            "12 21 3 12 2 7 5 4 9 4 12 7 15 4 19 4 22 7 21 12 12 21",
            "14 2 4 14 11 14 9 22 20 9 13 9 14 2",
            "4 8 7 4 17 4 20 8 20 18 17 21 7 21 4 18 4 8|4 10 20 10|10 10 10 13 14 13 14 10",
            "12 2 21 7 21 17 12 22 3 17 3 7 12 2|3 7 12 12 21 7|12 12 12 22",
            "2 22 8 16|4 12 12 20|6 14 17 3 22 2 21 7 10 18|10 14 18 6"
        };
        private static void Tip(string text) { if (!string.IsNullOrEmpty(text)) _hint = text; }
        private static bool Btn(int x,int y,int w,int h,string label,int kind=Plain,bool enabled=true,int icon=-1,string hint=null)
        {
            bool over = Hover(x,y,w,h);
            if (over) Tip(hint);
            int fg = Text, bg = Base, line = Rim;
            switch(kind)
            {
                case Pick: bg=0x183B41; line=0x386D6D; fg=Sea; break;
                case Go: bg=Gold; line=0xFFDE9C; fg=0x25221B; break;
                case Risk: bg=0x48283B; line=0x813B54; fg=Rose; break;
                case Quiet: bg=0; line=0; fg=Muted; break;
                case Marked: bg=0x433343; line=0x935D49; fg=Gold; break;
                case Tab: bg=0; line=0; fg=Muted; break;
                case SelectedTab: bg=0x3C3043; line=0; fg=Gold; break;
            }
            if (!enabled) { fg=0x918CA6; bg=0x28273C; line=0x39364E; }
            else if (over)
            {
                if (kind==Go) bg=0xFFDB97;
                else if (kind==Risk) bg=0x663749;
                else if (kind==Pick) bg=0x245256;
                else if (kind==Marked || kind==SelectedTab) bg=0x524054;
                else { bg=0x423D62; fg=Text; }
            }
            if (bg!=0) Tile(x,y,w,h,bg,line);
            if (kind==SelectedTab) Tile(x+10,y+h-3,w-20,3,Gold);
            int size = kind==Tab || kind==SelectedTab ? 16 : h<30 ? 13 : 14;
            int pad = 0;
            if (icon>=0)
            {
                int d = kind==Tab || kind==SelectedTab ? 19 : 16;
                int dx = label.Length==0 ? (w-d)/2 : Math.Max(7,(w-WidthOf(label,size)-d-8)/2);
                Glyph(x+dx,y+(h-d)/2,d,icon,fg);
                pad = d+7;
            }
            if (label.Length>0) Txt(x+pad+3,y,w-pad-6,h,label,size,fg,1,kind==Go || kind==SelectedTab);
            return Hit(x,y,w,h,enabled);
        }


    }
}

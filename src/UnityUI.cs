using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace CastleSolo {
    internal static partial class Panel {
        private static readonly Dictionary<long,GUIStyle> _tiles=new Dictionary<long,GUIStyle>();
        private static readonly Dictionary<int,GUIStyle> _typeStyles=new Dictionary<int,GUIStyle>();
        private static readonly Dictionary<int,Texture2D> _icons=new Dictionary<int,Texture2D>();
        private static int _lastWidth, _lastHeight;
        private static float _zoom=1f;
        private static Color Dye(int rgb)
        {
            rgb=Tone(rgb);return new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,1f);
        }
        private static bool Paint { get { return Event.current.type==EventType.Repaint; } }
        private static GUIStyle Face(int size,bool bold,int align=0,bool wrap=false)
        {
            int index=size*16+align+(bold?4:0)+(wrap?8:0);
            GUIStyle g;
            if (_typeStyles.TryGetValue(index,out g)) return g;
            g=new GUIStyle();
            g.fontSize=size;
            g.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            g.alignment=align==1 ? TextAnchor.MiddleCenter : align==2 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            g.wordWrap=wrap;
            g.clipping=TextClipping.Clip;
            _typeStyles[index]=g;
            return g;
        }
        private static int WidthOf(string value,int size)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            return (int)Math.Ceiling(Face(size,false).CalcSize(new GUIContent(value)).x);
        }
        private static void Txt(int x,int y,int w,int h,string s,int size,int color,int align=0,bool bold=false,bool wrap=false)
        {
            if(!Paint || string.IsNullOrEmpty(s)) return;
            GUIContent c=new GUIContent(s);
            GUIStyle g=Face(size,bold,align,wrap);
            while(size>11 && (wrap ? g.CalcHeight(c,w)>h : g.CalcSize(c).x>w)) g=Face(--size,bold,align,wrap);
            g.normal.textColor=Dye(color);
            g.Draw(new Rect(x,y,w,h),c,false,false,false,false);
        }
        private static void Tile(int x,int y,int w,int h,int color,int edge=0)
        {
            if(!Paint || w<1 || h<1) return;
            if(w<14 || h<14)
            {
                Color old=GUI.color;
                GUI.color=Dye(color);
                GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
                GUI.color=old;
                return;
            }
            long key=((long)theme<<48)+((long)color<<24)+(long)edge;
            GUIStyle g;
            if(!_tiles.TryGetValue(key,out g))
            {
                Texture2D tex=new Texture2D(16,16,TextureFormat.RGBA32,false);
                tex.hideFlags=HideFlags.HideAndDontSave;
                tex.wrapMode=TextureWrapMode.Clamp;
                for(int j=0;j<16;j++) for(int i=0;i<16;i++)
                {
                    float dx=Math.Max(0,Math.Abs(i-7.5f)-2),dy=Math.Max(0,Math.Abs(j-7.5f)-2);
                    float d=6f-(float)Math.Sqrt(dx*dx+dy*dy);
                    Color tone=Dye(color);
                    if(edge!=0) tone=Color.Lerp(Dye(edge),tone,Mathf.Clamp01(d-0.5f));
                    tone.a=Mathf.Clamp01(d+0.5f);
                    tex.SetPixel(i,j,tone);
                }
                tex.Apply(false,true);
                g=new GUIStyle(); g.normal.background=tex; g.border=new RectOffset(7,7,7,7);
                _tiles[key]=g;
            }
            g.Draw(new Rect(x,y,w,h),GUIContent.none,false,false,false,false);
        }
        private static void Glyph(int x,int y,int size,int index,int color)
        {
            if(!Paint) return;
            Texture2D icon;
            if(!_icons.TryGetValue(index,out icon))
            {
                icon=new Texture2D(48,48,TextureFormat.RGBA32,true);
                icon.hideFlags=HideFlags.HideAndDontSave;
                icon.wrapMode=TextureWrapMode.Clamp;
                float[] alpha=new float[48*48];
                foreach(string line in Symbols[index].Split('|'))
                {
                    string[] p=line.Split(' ');
                    for(int n=2;n<p.Length;n+=2)
                    {
                        float ax=int.Parse(p[n-2])*2,ay=int.Parse(p[n-1])*2;
                        float dx=int.Parse(p[n])*2-ax,dy=int.Parse(p[n+1])*2-ay;
                        for(int j=0;j<48;j++) for(int i=0;i<48;i++)
                        {
                            float u=i+0.5f-ax,v=j+0.5f-ay,t=Mathf.Clamp01((u*dx+v*dy)/(dx*dx+dy*dy));
                            u-=t*dx; v-=t*dy;
                            int at=j*48+i;
                            alpha[at]=Math.Max(alpha[at],Mathf.Clamp01(2.45f-(float)Math.Sqrt(u*u+v*v)));
                        }
                    }
                }
                for(int j=0;j<48;j++) for(int i=0;i<48;i++) icon.SetPixel(i,47-j,new Color(1,1,1,alpha[j*48+i]));
                icon.Apply(true,true); _icons[index]=icon;
            }
            Color old=GUI.color;
            GUI.color=Dye(color);
            GUI.DrawTexture(new Rect(x,y,size,size),icon);
            GUI.color=old;
        }
        private static bool Hover(int x,int y,int w,int h)
        {
            return new Rect(x,y,w,h).Contains(Event.current.mousePosition);
        }
        private static bool Hit(int x,int y,int w,int h,bool enabled)
        {
            Rect r=new Rect(x,y,w,h);
            bool active=GUI.enabled;
            GUI.enabled=active && enabled;
            bool result=GUI.Button(r,GUIContent.none,GUIStyle.none);
            GUI.enabled=active;
            return result && enabled;
        }

        static Rect pos;
        static bool dragging,wasMini;
        static int oldScale=-1;
        static Vector2 offset;
        static void Fit(int sw,int sh) {
            _lastWidth=sw;_lastHeight=sh;oldScale=scale;wasMini=mini;dragging=false;
            int width=mini?MiniW:W,height=mini?MiniH:H;
            float left=pos.x*_zoom,top=pos.y*_zoom;bool first=pos.width<=0;
            _zoom=Math.Max(.1f,Math.Min(2f,Math.Min((sw-24f)/width,Math.Min((sh-24f)/height,Math.Max(1f,sh/1200f)*sizes[scale]/100f))));
            pos=new Rect(Mathf.Clamp(first?22:left/_zoom,0,sw/_zoom-width),Mathf.Clamp(first?(sh/_zoom-height)/2:top/_zoom,0,sh/_zoom-height),width,height);
        }
        static string ClipText() {
            try {return (GUIUtility.systemCopyBuffer??"").Split('\r','\n')[0];}
            catch {status="无法粘贴，请点击搜索框输入";return tab==5?gemSearch:query;}
        }
        static bool painted;
        internal static void Display() {
            var input=Event.current;
            if(input.type==EventType.KeyUp && input.keyCode==KeyCode.F9 && Application.isFocused)MiniKeyUp();
            if(input.type==EventType.KeyDown && Application.isFocused) {
                if(show && editing && (tab==4 || tab==5) && pending==null && input.keyCode!=KeyCode.F10 && input.keyCode!=KeyCode.F9 && input.keyCode!=KeyCode.F8) {
                    string inputText=tab==5?gemSearch:query;
                    if(input.keyCode==KeyCode.Return || input.keyCode==KeyCode.KeypadEnter || input.keyCode==KeyCode.Escape)editing=false;
                    else if(input.keyCode==KeyCode.Backspace && inputText.Length>0)UpdateText(inputText.Substring(0,inputText.Length-1));
                    else if(input.control && input.keyCode==KeyCode.V)UpdateText(ClipText());
                    else if(!input.control && !input.alt && !char.IsControl(input.character) && inputText.Length<32)UpdateText(inputText+input.character);
                    input.Use();
                }
                if(input.keyCode==KeyCode.F10)Shortcut(10);
                if(input.keyCode==KeyCode.F6)Shortcut(6);
                if(input.keyCode==KeyCode.F7)Shortcut(7);
                if(input.keyCode==KeyCode.F8)Shortcut(8);
                if(input.keyCode==KeyCode.F9)MiniKeyDown();
                if(input.keyCode==KeyCode.Escape)pending=null;
            }
            if(!show)return;
            var before=GUI.matrix;
            var color=GUI.color; var content=GUI.contentColor;var bg=GUI.backgroundColor;
            int depth=GUI.depth;
            try {
                int sw=Screen.width,sh=Screen.height;
                if(sw<1 || sh<1)return;
                if(sw!=_lastWidth || sh!=_lastHeight || oldScale!=scale || wasMini!=mini)Fit(sw,sh);
                GUI.depth=-1800;
                GUI.matrix=Matrix4x4.Scale(new Vector3(_zoom,_zoom,1f));
                GUI.color=GUI.contentColor=GUI.backgroundColor=Color.white;
                Event ev=Event.current;
                var mouse=ev.mousePosition;
                if(!mini && !options && tab==5 && pending==null && CampReady && ev.type==EventType.ScrollWheel &&
                   new Rect(pos.x+20,pos.y+145,714,243).Contains(mouse) && ev.delta.y!=0f) {
                    if(stoneMode)TurnStones(ev.delta.y>0f?1:-1);else TurnGems(ev.delta.y>0f?1:-1);ev.Use();
                }
                if(ev.type==EventType.MouseDown && ev.button==0 && new Rect(pos.x,pos.y,mini?228:345,mini?40:72).Contains(mouse)){
                    dragging=true;offset=mouse-pos.position;ev.Use();
                }
                if(ev.type==EventType.MouseUp)dragging=false;
                if(dragging && ev.type==EventType.MouseDrag) {
                    pos.x=Mathf.Clamp(mouse.x-offset.x,0,sw/_zoom-pos.width);
                    pos.y=Mathf.Clamp(mouse.y-offset.y,0,sh/_zoom-pos.height);ev.Use();
                }
                if(!mini && !options && tab==4 && !treasury && !forging && pending==null && group<3 && ev.type==EventType.ScrollWheel &&
                   new Rect(pos.x+20,pos.y+230,398,310).Contains(mouse) && ev.delta.y!=0f) {
                    TurnBook(ev.delta.y>0f?1:-1);ev.Use();
                }
                GUI.BeginGroup(pos);
                try { Draw(); } finally { GUI.EndGroup(); }
                if(!painted && Paint){painted=true;Plugin.Journal.LogInfo("Panel drawn "+sw+"x"+sh);}
            } catch(Exception e){Error(e);}
            finally {GUI.matrix=before;GUI.color=color;GUI.contentColor=content;GUI.backgroundColor=bg;GUI.depth=depth;}
        }

    }
}

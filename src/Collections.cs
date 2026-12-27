using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using LC2;
namespace CastleSolo {
    // Local UI preferences. Entries contain IDs only, never game objects or save content.
    internal static class Lists {
        internal static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CastleSolo");
        static string FileName {get{return Path.Combine(Folder,"Favorites-v1.txt");}}
        static Dictionary<string,List<string>> all;
        internal static void Reload(){all=null;}
        internal static List<string> Get(string key) {
            if(all==null) {
                all=new Dictionary<string,List<string>>();
                if(File.Exists(FileName))foreach(string line in File.ReadAllLines(FileName)) {
                    var row=line.Split('\t');
                    if(row.Length!=2 || row[1].Length>2048)continue;
                    List<string> set;
                    if(!all.TryGetValue(row[0],out set))all[row[0]]=set=new List<string>();
                    if(!set.Contains(row[1]) && set.Count<1000)set.Add(row[1]);
                }
            }
            if(!all.ContainsKey(key))all[key]=new List<string>();
            return all[key];
        }
        internal static void Put(string key,List<string> value) {
            PutMany(new Dictionary<string,List<string>>{{key,value}});
        }
        internal static void PutMany(Dictionary<string,List<string>> changes){
            var previous=new Dictionary<string,List<string>>();
            foreach(var e in changes)previous[e.Key]=Get(e.Key);
            foreach(var e in changes)all[e.Key]=new List<string>(e.Value);
            try {
                Directory.CreateDirectory(Folder);
                string tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
                var rows=new List<string>();
                foreach(var set in all)foreach(string v in set.Value) {
                    if(v.Length>2048 || v.IndexOfAny(new[]{'\r','\n','\t'})>=0)throw new InvalidDataException("收藏编号无效");
                    rows.Add(set.Key+"\t"+v);
                }
                File.WriteAllLines(tmp,rows.ToArray());
                if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
            }catch{foreach(var e in previous)all[e.Key]=e.Value;throw;}
        }
        internal static bool Toggle(string key,string v,int cap) {
            var next=new List<string>(Get(key));bool add=!next.Remove(v);
            if(add){if(next.Count>=cap)throw new InvalidOperationException("该列表最多保存 "+cap+" 项");next.Add(v);}
            Put(key,next);return add;
        }
    }
    internal static partial class Panel {
        static string Clean(string s) {
            if(string.IsNullOrWhiteSpace(s))return "";
            var t=System.Text.RegularExpressions.Regex.Replace(s,"<[^>]*>","").Replace('\n',' ').Replace('\r',' ').Trim();
            return t.Length>145?t.Substring(0,142)+"…":t;
        }
        static string gemSearch="";
        static int shapeFilter,gemBatch=1;
        static bool savedGems;
        static readonly List<Affix> available=new List<Affix>();
        static readonly List<Spec> chosen=new List<Spec>();
        static string Code(Spec pair){return pair.first.key+"|"+pair.a+"|"+pair.second.key+"|"+pair.b;}
        static void ResetSearch() {
            shapeFilter=0;gemSearch="";savedGems=editing=false;gemBatch=1;
            available.Clear();chosen.Clear();effectCache.Clear();
        }
        static bool Match(string value,string term){return value!=null && value.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;}
        static void GemFilter(string search) {
            gemSearch=(search??"").Trim();
            if(gemSearch.Length>28)gemSearch=gemSearch.Substring(0,28);
            gemPage=0;available.Clear();chosen.Clear();
            foreach(var a in skills)if((shapeFilter==0||a.shape==shapes[shapeFilter-1]) && (Match(a.label,gemSearch)||Match(a.key,gemSearch)))available.Add(a);
            if(!templates)return;
            if(savedGems){
                foreach(var row in Lists.Get("gems")) {
                    var bits=row.Split('|');int m,n;
                    if(bits.Length!=4||!int.TryParse(bits[1],out m)||!int.TryParse(bits[3],out n))continue;
                    var s=new Spec(skills.Find(x=>x.key==bits[0]),m,skills.Find(x=>x.key==bits[2]),n);
                    if(ValidSpec(s))chosen.Add(s);
                }
            }else chosen.AddRange(owned);
            chosen.RemoveAll(s=>(shapeFilter!=0 && s.first.shape!=shapes[shapeFilter-1]) || !Match(s.Text,gemSearch));
        }
        static void GemMode(bool pairs,bool fav) {
            templates=pairs;savedGems=fav;editing=false;shapeFilter=0;GemFilter("");
        }
        static void SearchBox(int x,int y,int w,bool gem) {
            string q=gem?gemSearch:query;
            if(Btn(x,y,w-112,33,(q.Length==0&&!editing?gem?"搜词条":group==1?"名称 / 技能":"名称 / 编号":q+(editing?" |":"")),editing?Pick:Plain,true,8))editing=!editing;
            if(Btn(x+w-106,y,60,33,"粘贴")){editing=false;UpdateText(ClipText());}
            if(Btn(x+w-40,y,40,33,"",Plain,true,9,"清空搜索")){editing=false;UpdateText("");}
        }
        static void UpdateText(string text){if(tab==5){if(stoneMode)FilterStones(text);else GemFilter(text);}else{holdIndex=0;Filter(text);}}
        static Dictionary<string,string> effectCache=new Dictionary<string,string>();
        static string DetailOf(Affix a,int n) {
            string id=a.key+"|"+n,detail;
            if(!effectCache.TryGetValue(id,out detail)){
                detail="";
                try{
                    var entry=GlobalManager.InscriptionMgr.GetGemPowerEntry(a.key,n);
                    if(entry!=null)detail=Clean(entry.GetIntroText(GlobalManager.PlayerMgr.LocalPlayer));
                }catch(Exception){ }
                effectCache[id]=detail;
            }
            return a.label+" Lv"+n+"  ·  "+(detail==""?ShapeName(a.shape)+"  最高 Lv"+a.max:detail);
        }
        static void MaxGem(){
            if(!ValidSpec(draft))return;
            draft.a=Math.Min(5,draft.first.max);draft.b=Math.Min(draft.a,draft.second.max);
        }
        static void StarGem(){
            if(!ValidSpec(draft))return;
            bool add=Lists.Toggle("gems",Code(draft),100);
            status=add?"已保存这组词条和等级":"已取消收藏";GemFilter(gemSearch);
        }
    }
}

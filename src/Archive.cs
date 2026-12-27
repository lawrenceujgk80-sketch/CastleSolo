using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Diagnostics;

namespace CastleSolo {
    // Opaque snapshots only. File names are relative to GameData, including the profile subdirectories.
    internal static class Archive {
        internal static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CastleSolo","Backups");
        internal static readonly string Game=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","HunterStudio","LostCastle2","DataFile","GameData");
        internal static bool Playing() { return Process.GetProcessesByName("LostCastle2").Length>0; }
        internal static bool Allowed(string name) {
            return Regex.IsMatch(name,@"\A(?:(?:[0-9]{1,20}/)?(?:SaveData_[0-9]{1,3}(?:_(?:AdventureRecord|Backup|BetaTest|InterruptSave))?|Achievement|StatisticsValue|Manual|PlayerPrefs|GameSettings)|History_[0-9]{1,3}/(?:[0-9]{1,20}/)?History_[0-9]{1,3}_[0-9]{1,4})\z");
        }
        static void Plain(string path) {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) throw new IOException("不处理目录链接");
        }
        static string Hash(string file) {
            Plain(file);
            using(var s=File.OpenRead(file)) using(var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");
        }
        internal static SortedDictionary<string,string> State(string dir) {
            var map=new SortedDictionary<string,string>(StringComparer.Ordinal);
            Walk(dir,"",map);return map;
        }
        static void Walk(string dir,string prefix,SortedDictionary<string,string> map) {
            Plain(dir);
            foreach(var path in Directory.GetFiles(dir)) {
                string key=prefix+Path.GetFileName(path);
                if(Allowed(key))map.Add(key,Hash(path));
            }
            foreach(var path in Directory.GetDirectories(dir)) {
                string name=prefix+Path.GetFileName(path)+"/";
                if(Regex.IsMatch(name,@"\A(?:[0-9]{1,20}/|History_[0-9]{1,3}/(?:[0-9]{1,20}/)?)\z")) Walk(path,name,map);
            }
        }
        static string Manifest(SortedDictionary<string,string> map) {
            var rows=new List<string>();
            foreach(var p in map)rows.Add(p.Value+"  "+p.Key);
            return string.Join("\n",rows.ToArray());
        }
        static string Target(string dir,string name) {
            if(!Allowed(name))throw new IOException("非法文件名");
            Plain(dir);
            string path=dir;
            var parts=name.Split('/');
            for(int i=0;i<parts.Length-1;i++) {
                path=Path.Combine(path,parts[i]);Directory.CreateDirectory(path);Plain(path);
            }
            path=Path.Combine(path,parts[parts.Length-1]);
            if(File.Exists(path))Plain(path);
            return path;
        }
        internal static SortedDictionary<string,string> Verify(string path) {
            var map=State(path);
            if(map.Count==0 || Manifest(map)!=File.ReadAllText(Path.Combine(path,"sha256.txt")))throw new IOException("快照不完整或校验失败");
            return map;
        }
        internal static string Snapshot(string dir,string folder,string reason) {
            if(!Regex.IsMatch(reason,@"\A[A-Za-z0-9一-龥]+\z"))throw new ArgumentException("备份标记无效");
            var before=State(dir);
            if(before.Count==0)throw new IOException("未找到存档，请先建立进度");
            string manifest=Manifest(before);
            Directory.CreateDirectory(folder);Plain(folder);
            var to=Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+reason+"_"+Guid.NewGuid().ToString("N").Substring(0,6));
            Directory.CreateDirectory(to);
            foreach(string name in before.Keys)File.Copy(Path.Combine(dir,name),Target(to,name));
            if(Manifest(State(to))!=manifest || Manifest(State(dir))!=manifest)throw new IOException("正在写盘，已中止备份，请稍后再试");
            File.WriteAllText(Path.Combine(to,"sha256.txt"),manifest);
            return to;
        }
        internal static List<string> List(string folder) {
            var rows=new List<string>();
            if(Directory.Exists(folder))foreach(var path in Directory.GetDirectories(folder)) {
                if(File.Exists(Path.Combine(path,"sha256.txt")))rows.Add(path);
            }
            rows.Sort(StringComparer.Ordinal);rows.Reverse();return rows;
        }
        static void ReplaceOne(string dir,string backup,string key,string hash) {
            string dest=Target(dir,key);
            if(hash==null) {File.Delete(dest);return;}
            string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.Copy(Path.Combine(backup,key),tmp);
                if(Hash(tmp)!=hash)throw new IOException("写入前校验失败");
                if(File.Exists(dest))File.Replace(tmp,dest,null); else File.Move(tmp,dest);
            }finally {if(File.Exists(tmp))File.Delete(tmp);}
        }
        internal static void Restore(string dir,string folder,string path) {
            if(Playing())throw new IOException("请先退出游戏");
            if(!List(folder).Contains(path)) throw new IOException("无效的快照");
            var src=Verify(path);
            Directory.CreateDirectory(dir);
            var old=State(dir);
            string prev=old.Count>0?Snapshot(dir,folder,"还原前"):null;
            if(prev!=null && Manifest(Verify(prev))!=Manifest(old))throw new IOException("存档变化，请稍后再试");
            if(Playing() || Manifest(State(dir))!=Manifest(old))throw new IOException("游戏已启动或存档变化");
            var touched=new List<string>();
            var result=new SortedDictionary<string,string>(old,StringComparer.Ordinal);
            try {
                foreach(var entry in src) {
                    if(Playing())throw new IOException("游戏已启动");
                    string hash;
                    bool exists=old.TryGetValue(entry.Key,out hash);
                    var dest=Path.Combine(dir,entry.Key);
                    if(exists?(!File.Exists(dest)||Hash(dest)!=hash):File.Exists(dest))throw new IOException("存档发生变化");
                    if(hash==entry.Value)continue;
                    ReplaceOne(dir,path,entry.Key,entry.Value);
                    touched.Add(entry.Key);result[entry.Key]=entry.Value;
                }
                if(Manifest(State(dir))!=Manifest(result))throw new IOException("写入后校验失败");
            } catch(Exception ex) {
                bool failed=false;
                foreach(string key in touched) {
                    try {string hash;old.TryGetValue(key,out hash);ReplaceOne(dir,prev,key,hash);}
                    catch {failed=true;}
                }
                throw new IOException(failed?"回滚不完整。请保留还原前快照。":"已中止还原 · "+ex.Message,ex);
            }
        }
    }
}

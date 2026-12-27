using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace AshLan
{
    // One small allowlist. Never copy all PlayerPrefs or inspect older product paths.
    internal static class PcPreferences64
    {
        static readonly Dictionary<string,string> session;
        static readonly Profile profile;

        static PcPreferences64()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR && !DEVELOPMENT_BUILD && !UNITY_INCLUDE_TESTS
            try
            {
                if(NormalLaunch(Application.productName,Application.isBatchMode,Debug.isDebugBuild,
                    Environment.GetCommandLineArgs().Length))
                {
                    // A missing shared directory must not disable normal per-product PlayerPrefs.
                    try
                    {
                        var home=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        if(!string.IsNullOrEmpty(home) && Path.IsPathRooted(home))
                            profile=new Profile(Path.Combine(home,"AshCrossroads","UnityPC","Settings","v1"));
                    }
                    catch(Exception) { }
                    return;
                }
            }
            catch(Exception) { }
#endif
            // Keep QA hotkeys, sliders and toggles usable without touching either real store.
            session=new Dictionary<string,string>();
#endif
        }

        internal static bool NormalLaunch(string product,bool batch,bool debug,int argumentCount)
        {
            if(batch || debug || argumentCount!=1 || string.IsNullOrEmpty(product))return false;
            const string prefix="灰烬交汇 Unity 移植预览 ";
            if(product=="灰烬交汇")return true;
            if(!product.StartsWith(prefix,StringComparison.Ordinal) || product.Length==prefix.Length)return false;
            for(int i=prefix.Length;i<product.Length;i++)if(product[i]<'0' || product[i]>'9')return false;
            return true;
        }

        internal static string GetString(string key,string fallback)
        {
            if(session!=null)return session.TryGetValue(key,out var value)?value:fallback;
            if(profile==null || PlayerPrefs.HasKey(key))return PlayerPrefs.GetString(key,fallback);
            return profile.Get(key)??fallback;
        }
        internal static int GetInt(string key,int fallback=0)
        {
            string raw;
            if(session!=null)session.TryGetValue(key,out raw);
            else if(profile==null || PlayerPrefs.HasKey(key))return PlayerPrefs.GetInt(key,fallback);
            else raw=profile.Get(key);
            return int.TryParse(raw,NumberStyles.None,CultureInfo.InvariantCulture,out int value)?value:fallback;
        }
        internal static bool Imported(string key)=>profile!=null && !PlayerPrefs.HasKey(key) && profile.Get(key)!=null;
        internal static void SetString(string key,string value)
        {
            if(session!=null){session[key]=value;return;}
            PlayerPrefs.SetString(key,value);
            profile?.Stage(key,value);
        }
        internal static void SetInt(string key,int value)
        {
            if(session!=null){session[key]=value.ToString(CultureInfo.InvariantCulture);return;}
            PlayerPrefs.SetInt(key,value);
            profile?.Stage(key,value.ToString(CultureInfo.InvariantCulture));
        }
        internal static void Save(){if(session==null)PlayerPrefs.Save();}
        internal static void Flush()=>profile?.Flush();

        internal sealed class Profile
        {
            const string Header="PC-settings-v1";
            const string Bindings="ash.win.bindings.v1.";
            readonly string folder,file;
            readonly Dictionary<string,string> pending=new Dictionary<string,string>();
            readonly Dictionary<string,string> saved;
            internal Profile(string root)
            {
                folder=root;
                file=Path.Combine(root,"preferences.txt");
                saved=Load()??new Dictionary<string,string>();
            }

            static bool Allowed(string key,string value)
            {
                if(string.IsNullOrEmpty(key) || string.IsNullOrEmpty(value))return false;
                switch(key)
                {
                    case "ash.controlScheme.v1":return value=="ark" || value=="lol";
                    case "ash.prts.uiVolume":case "ash.prts.battleVolume":
                        return value.Length<=3 && int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out int n)
                            && n<=100 && value==n.ToString(CultureInfo.InvariantCulture);
                    case "ash.prts.uiMuted":case "ash.prts.battleMuted":case "ash.camera.free.v2":
                    case "ash.pc.showFrameTime":case "ash.desktop.manualWindow.v1":return value=="0" || value=="1";
                }
                if(key.Length!=Bindings.Length+1 || !key.StartsWith(Bindings,StringComparison.Ordinal))return false;
                int layout=key[Bindings.Length]-'0';
                return layout>=0 && layout<6 && LanClient.AcceptLayout64(layout,value);
            }

            Dictionary<string,string> Load()
            {
                var result=new Dictionary<string,string>();
                try
                {
                    using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
                    {
                        if(input.Length>1024)return null;
                        using(var reader=new StreamReader(input,new UTF8Encoding(false,true),false))
                        {
                            if(reader.ReadLine()!=Header)return null;
                            string row;
                            while((row=reader.ReadLine())!=null)
                            {
                                int at=row.IndexOf('=');
                                if(at<1)return null;
                                string key=row.Substring(0,at),value=row.Substring(at+1);
                                if(result.ContainsKey(key) || !Allowed(key,value))return null;
                                result.Add(key,value);
                            }
                        }
                    }
                    return result;
                }
                catch(FileNotFoundException){return result;}
                catch(DirectoryNotFoundException){return result;}
                catch(Exception){return null;}
            }

            internal string Get(string key)=>pending.TryGetValue(key,out var v) || saved.TryGetValue(key,out v)?v:null;
            internal void Stage(string key,string value)
            {
                if(Allowed(key,value))pending[key]=value;
            }

            // Cold path only. Re-read under a short exclusive lock so different previews can
            // update different keys without copying stale defaults over the other instance.
            internal bool Flush()
            {
                if(pending.Count==0)return true;
                try
                {
                    Directory.CreateDirectory(folder);
                    using(var gate=new FileStream(Path.Combine(folder,"write.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None))
                    {
                        var merged=Load();
                        if(merged==null)return false;
                        bool changed=false;
                        foreach(var pair in pending)
                        {
                            if(merged.TryGetValue(pair.Key,out var prior) && pair.Value==prior)continue;
                            merged[pair.Key]=pair.Value;
                            changed=true;
                        }
                        if(changed)
                        {
                            string tmp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
                            using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                            using(var writer=new StreamWriter(output,new UTF8Encoding(false)))
                            {
                                writer.WriteLine(Header);
                                foreach(var pair in merged)writer.WriteLine(pair.Key+"="+pair.Value);
                            }
                            if(File.Exists(file))File.Replace(tmp,file,null);
                            else File.Move(tmp,file);
                        }
                        pending.Clear();
                        saved.Clear();
                        foreach(var pair in merged)saved.Add(pair.Key,pair.Value);
                        return true;
                    }
                }
                catch(Exception){return false;} // The local PlayerPrefs value is still authoritative.
            }
        }
    }
}

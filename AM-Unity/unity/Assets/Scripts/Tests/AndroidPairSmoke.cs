#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // ADB places a short-lived request inside this application's files
        // directory before an explicit launch with the matching intent extra.
        // Neither input alone enables automation. Only a loopback guest is allowed.
        static StreamWriter androidPairLog;
        const string PairPrefix="ash-pair-";

        static bool ClaimAndroidPair(string token,string root,out string path,out bool untilWin,out bool mapPings)
        {
            path=null;
            untilWin=mapPings=false;
            if(string.IsNullOrEmpty(root) || token==null || token.Length!=32)return false;
            foreach(char c in token)
                if(!(c>='0' && c<='9' || c>='a' && c<='f'))return false;
            var prefix=Path.Combine(root,PairPrefix+token);
            var request=new FileInfo(prefix+".request");
            var expected="ASH_ANDROID_PAIR/1 "+token;
            var extended=expected+" until-win";
            var signals=expected+" map-pings";
            if(!request.Exists || (request.Length!=expected.Length && request.Length!=extended.Length && request.Length!=signals.Length))return false;
            double age=(DateTime.UtcNow-request.LastWriteTimeUtc).TotalSeconds;
            if(age< -5 || age>120 ||
                File.Exists(prefix+".partial") || File.Exists(prefix+".trace"))return false;
            string marker=File.ReadAllText(request.FullName);
            if(marker!=expected && marker!=signals && (marker!=extended || File.Exists(prefix+".png")))return false;
            request.Delete();
            path=prefix;
            untilWin=marker==extended;
            mapPings=marker==signals;
            return true;
        }

        static string OpenAndroidPair(out bool untilWin,out bool mapPings)
        {
            untilWin=mapPings=false;
            bool claimed=false;
            try
            {
                using var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity=unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent=activity.Call<AndroidJavaObject>("getIntent");
                if(!intent.Call<bool>("hasExtra","ashPairRun"))return null;
                var token=intent.Call<string>("getStringExtra","ashPairRun");
                if(!ClaimAndroidPair(token,Application.persistentDataPath,out string prefix,out untilWin,out mapPings))return null;
                claimed=true;
                androidPairLog=new StreamWriter(new FileStream(prefix+".partial",
                    FileMode.CreateNew,FileAccess.Write,FileShare.None),new UTF8Encoding(false),16384);
                return prefix;
            }
            catch(Exception)
            {
                // A malformed intent cannot terminate an ordinary launch.
                if(claimed)Application.Quit(1);
                return null;
            }
        }

        void FinishAndroidPair(string prefix,bool passed)
        {
            try
            {
                androidPairLog.Dispose();
                File.Move(prefix+".partial",prefix+".trace");
            }
            catch(Exception)
            {
                // A timed-out harness may have removed its own temporary
                // file. Still close the guest so the host sees the final EOF.
                passed=false;
            }
            finally
            {
                androidPairLog=null;
                localView=null;
                try { nativeRoom?.Dispose(); }
                finally { nativeRoom=null; Application.Quit(passed?0:1); }
            }
        }

        IEnumerator Start()
        {
            var prefix=OpenAndroidPair(out bool untilWin,out bool mapPings);
            if(prefix==null)yield break;
            bool passed=false;
            int previousTimeout=Screen.sleepTimeout;
            try
            {
                if(untilWin)Screen.sleepTimeout=SleepTimeout.NeverSleep;
#if ENABLE_IL2CPP
                const int il2cpp=1;
#else
                const int il2cpp=0;
#endif
                var tag=Path.GetFileName(prefix).Substring(PairPrefix.Length,12);
                PairTrace($"ASH_ANDROID_PAIR id={tag} version={Application.version} platform={Application.platform} il2cpp={il2cpp} graphics={SystemInfo.graphicsDeviceType} width={Screen.width} height={Screen.height}");
                var run=RunNativePair(mapPings?new[]{"-nativePairSmoke","guest","-pairMapPings"}:untilWin
                    ? new[]{"-nativePairSmoke","guest","-pairUntilWin"}
                    : new[]{"-nativePairSmoke","guest"});
                while(true)
                {
                    try { if(!run.MoveNext()){passed=true;break;} }
                    catch(Exception e)
                    {
                        // Record the failure class only. Do not include user-supplied text.
                        PairTrace("LAN_SMOKE_FAIL "+e.GetType().Name);
                        break;
                    }
                    yield return run.Current;
                }
            }
            finally
            {
                try { if(untilWin)Screen.sleepTimeout=previousTimeout; }
                finally { FinishAndroidPair(prefix,passed); }
            }
        }
    }
}
#endif

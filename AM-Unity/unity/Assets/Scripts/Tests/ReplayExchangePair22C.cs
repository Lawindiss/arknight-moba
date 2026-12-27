#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEngine;
namespace AshLan
{
    public sealed partial class LanClient
    {
        static double Clock22=>Time.realtimeSinceStartupAsDouble;
        static void Check22(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException(why);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot22()
        {
            var args=Environment.GetCommandLineArgs();
            int k=Array.IndexOf(args,"-record22C");
            if(k<0 || k+2>=args.Length)return;
            var client=FindObjectOfType<LanClient>();
            if(client)client.StartCoroutine(client.Driver22(args[k+1],args[k+2]));
            else Application.Quit(2);
        }
        IEnumerator Driver22(string role,string folder)
        {
            var process=Test22(role,folder);
            while(true)
            {
                try{if(!process.MoveNext())break;}
                catch(Exception ex){Debug.LogError("R22_FAIL "+ex+" notice="+notice);Application.Quit(1);yield break;}
                yield return process.Current;
            }
            Debug.Log("R22_PASS "+role);
            Application.Quit(0);
        }
        static string Sight22(Snapshot view)
        {
            string ids=string.Join(",",view.units.Select(x=>x.id).OrderBy(x=>x,StringComparer.Ordinal));
            string fog=string.Join(",",(view.vision??Array.Empty<WorldEffect>()).Select(x=>
                $"{Mathf.RoundToInt(x.x*100)}:{Mathf.RoundToInt(x.z*100)}:{Mathf.RoundToInt(x.r*100)}").OrderBy(x=>x,StringComparer.Ordinal));
            return ids+"\t"+fog;
        }
        IEnumerator Test22(string role,string folder)
        {
            string root=Path.GetDirectoryName(Application.consoleLogPath);
            replayTestRoot21C=Path.Combine(root,"library");
            Check22(!Directory.Exists(replayTestRoot21C),"fresh library required");
            terminalKey="ash.smoke.22C."+role;controlPrefsKey=terminalKey+".controls";
            terminalInitialized=false;RestoreTerminal();
            double end=Clock22+110;
            while(!frontReady && loadFailure==null && Clock22<end)yield return null;
            Check22(frontReady,"front");
            bool host=role=="host";
            bool guest=role=="guest";
            terminalDraft=guest?"Guest22":"Host22";terminalRemember=false;EnterTerminal();SaveControls("ark");
            soakActive=true;hostAddress="127.0.0.1";
            Check22(guest || EnsureLocalEngine(),"VM");
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=90;
            options.map="sanctuary-forest-185";options.team=guest?"E":"A";options.hero=guest?"eyja":"chen";
            options.summons=new[]{"flash","heal"};
            options.training=options.trial=options.draft=options.hexMode=false;
            options.scrim=null;options.record=!guest;
            if(!host && !guest)
            {
                var solo=Local22(role,folder,root);
                while(solo.MoveNext())yield return solo.Current;
                yield break;
            }
            string flag(string key)=>Path.Combine(folder,key+".txt");
            int port=host?0:int.Parse(File.ReadAllText(flag("port")));
            OpenRoom(host,loopbackOnly:true,loopbackPort:port);
            var peer=nativeRoom;
            Check22(peer!=null && peer.Host==host,"room open");
            int restores=0,losses=0,welcomes=0,seq=0,orders=0;
            string error="",assigned="";
            peer.LostSeat+=who=>{losses++; Debug.Log("R22_LOST "+who+" "+localView?.time);};
            peer.RestoredSeat+=who=>{restores++;Debug.Log("R22_RESTORED "+who+" "+localView?.time);};
            peer.Received+=msg=>{
                if(msg.type=="error")error=msg.error;
                if(msg.type=="welcome"){
                    if(assigned!="" && assigned!=msg.player)error="seat changed";
                    assigned=msg.player;welcomes++;
                }
                if(msg.type=="order" && restores>0)orders++;
                if(msg.snapshotSequence>0)seq=msg.snapshotSequence;
            };
            if(host)File.WriteAllText(flag("port"),peer.RoomPort.ToString());
            bool ready=false;
            end=Clock22+100;
            while(localView==null || !peer.Playing)
            {
                Check22(nativeRoom==peer && Clock22<end && error=="","lobby "+error);
                if(!host && !ready && peer.PlayerId!=null){peer.Ready();ready=true;}
                if(host && peer.Seats.Length==2 && peer.CanStart && !ready){ready=true;Deploy();}
                yield return null;
            }
            string seat=peer.PlayerId;
            Check22(localView.roster.Length==10 && (host?recording!=null:recording==null),"roster or recording");
            Debug.Log($"R22_START {role} team={options.team} seat={seat} roster={localView.roster.Length}");
            string native=recording;
            double started=Clock22;
            end=started+1100;
            bool cut=false,back=false,ack=false,shot=false;
            int prev=-1,next=0,orderSeq=0,nextShot=1200;
            using(var log=new StreamWriter(Path.Combine(root,"clock.tsv")){AutoFlush=true})
            {
                log.WriteLine("tick\tseq\twall_ms\tseat\tteam\twinner\treconnect\tids\tfog");
                while(true)
                {
                    Check22(Clock22<end && nativeRoom==peer && localView!=null && error=="","progress "+error);
                    Check22(peer.PlayerId==seat,"seat");
                    float t=localView.time;
                    int at=Mathf.RoundToInt(t*20);
                    Check22(at>=prev,"clock reversed");
                    bool won=!string.IsNullOrEmpty(localView.winner);
                    if(host && t>=85)soakDrain=true;
                    bool finished=host ? (soakDrain && pendingStep==null) : File.Exists(flag("stop")) && at>=int.Parse(File.ReadAllText(flag("stop")));
                    if(at!=prev && (at>=next || at<500 || won || t>=84))
                    {
                        log.WriteLine($"{at}\t{seq}\t{(long)((Clock22-started)*1000)}\t{seat}\t{options.team}\t{localView.winner}\t{peer.Reconnecting}\t{Sight22(localView)}");
                        if(at>=next && at%2==0)next=at+100;
                    }
                    prev=at;
                    if(at>=nextShot){Debug.Log($"R22_TIME {at} elapsed={(int)(Clock22-started)}");nextShot+=1200;}
                    if(guest && !cut && t>=8)
                    {
                        cut=true;orderSeq=seq;
                        Debug.Log($"R22_CUT tick={at} seq={seq} seat={seat}");
                        peer.InterruptPairGuest(peer.RoomPort);
                    }
                    else if(guest && cut && !back && welcomes>=2 && !peer.Reconnecting && seq>orderSeq)
                    {
                        back=true;
                        Debug.Log($"R22_BACK tick={at} seq={seq} seat={seat} welcomes={welcomes}");
                        peer.Order(new BattleOrder{type="move",x=1,z=0});
                        File.WriteAllText(flag("resume"),at.ToString());
                    }
                    else if(guest && back && !ack && t>=16)
                    {
                        ack=true;peer.Order(new BattleOrder{type="move",x=0,z=0});
                    }
                    if(!shot && t>=18)
                    {
                        shot=true;yield return new WaitForEndOfFrame();SaveFrontFrame(root,"resumed");
                    }
                    // Only shorten the wait between normal game ticks. The original host VM,
                    // recorder, network publisher and both renderers remain enabled.
                    if(host && t>=19 && restores==1 && orders>0 && File.Exists(flag("resume")))tickDebt=.25;
                    if(won || finished){if(host){File.WriteAllText(flag("pending"),at.ToString());File.Move(flag("pending"),flag("stop"));}break;}
                    if(t>35)Check22(host?restores==1 && losses==1 && orders>0:back && ack,"reconnect");
                    yield return null;
                }
            }
            string win=localView.winner;
            float duration=localView.time;
            Debug.Log($"R22_END {role} winner={win} duration={duration} elapsed={Clock22-started:F2} seat={seat} restores={restores} orders={orders} welcomes={welcomes}");
            yield return new WaitForEndOfFrame();SaveFrontFrame(root,"result");
            if(guest)
            {
                File.WriteAllText(flag("guest"),win??"");
                CloseLocal();
                yield break;
            }
            end=Clock22+40;
            while(!File.Exists(flag("guest")) && Clock22<end)yield return null;
            Check22(File.Exists(flag("guest")) && File.ReadAllText(flag("guest"))==(win??""),"different outcomes");
            CloseLocal();
            Check22(File.Exists(Path.Combine(native,"meta.json")),"recording missing");
            Debug.Log("R22_ARCHIVE "+Path.GetFileName(native));
            Check22(EnsureLocalEngine(),"reopen VM");
            OpenLibrary();Check22(records.Length==1,"library");
            LoadReplay(native);
            Check22(playingReplay==native,"load "+replayMessage);
            ToggleReplayPause();
            Seek(replayInfo.duration);
            Check22(pausedReplay && Mathf.Abs(replayInfo.duration-duration)<.11f && (localView.winner??"")== (win??""),"replay end");
            yield return new WaitForEndOfFrame();SaveFrontFrame(root,"replay-end");
            ReplayReturn();
            LoadReplay(native);Check22(playingReplay==native && replayTime==0,"reopen");
            ReplayReturn();library=false;soakDrain=false;
            options.record=false;options.seats=null;options.training=false;options.trial=false;options.draft=false;
            BeginLocal();
            Check22(localView!=null && localView.time<1 && localView.roster.Length==10,"next match");
            yield return new WaitForEndOfFrame();SaveFrontFrame(root,"restart");
            CloseLocal();
            Debug.Log("R22_REOPEN_PASS replay then fresh local 5v5");
        }
    }
}
#endif

#if UNITY_STANDALONE_WIN
using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    internal static class TrialExport35
    {
        internal static string Folder()
        {
            string root=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            return string.IsNullOrWhiteSpace(root)?Path.Combine(Application.persistentDataPath,"危机合约"):
                Path.Combine(root,"灰烬交汇","危机合约");
        }
        internal static Task<string> Save(Texture2D image,TrialReport35 report,string folder)
        {
            var pixels=image.GetRawTextureData();var format=image.graphicsFormat;
            int w=image.width,h=image.height;
            string caption=report.Title+"_"+(report.win?"通关":"挑战")+report.score+"_"+w+"x"+h+"_"+
                DateTime.Now.ToString("yyyyMMdd_HHmmss_fff",CultureInfo.InvariantCulture);
            // No Unity objects cross the thread boundary. Encode a detached, unscaled RGB buffer.
            return Task.Run(()=>
            {
                var data=ImageConversion.EncodeArrayToPNG(pixels,format,(uint)w,(uint)h);
                if(data==null || data.Length<64||data[0]!=137||data[1]!='P'||data[2]!='N'||data[3]!='G')
                    throw new IOException("无法编码战报");
                Directory.CreateDirectory(folder);
                string id=Guid.NewGuid().ToString("N");
                var tmp=Path.Combine(folder,"."+id+".tmp");
                var dest=Path.Combine(folder,caption+"_"+id.Substring(0,6)+".png");
                bool own=false;
                try
                {
                    using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {own=true;f.Write(data,0,data.Length);f.Flush(true);}
                    File.Move(tmp,dest);own=false;return dest;
                }
                finally{if(own&&File.Exists(tmp))File.Delete(tmp);}
            });
        }
    }
    public sealed partial class LanClient
    {
        TrialReport35 report35;
        Texture2D ink35;
        int format35;
        bool details35,full35,artError35;
        Task<string> writing35;
        string saved35,status35;
        float reveal35;
        void ResetReport35()
        {
#if !UNITY_EDITOR
            ResetMatch259();
#endif
            if(ink35!=null)Destroy(ink35);ink35=null;
            report35=null;full35=details35=artError35=false;format35=0;
            saved35=status35=null;writing35=null;reveal35=0;
        }
        void EndTrial35()
        {
            ResetReport35();CloseSelector35();atlas35?.Dispose();atlas35=null;
            options.trialCode35=null;
        }
        void CaptureReport35(Snapshot view)
        {
            if(report35!=null||string.IsNullOrEmpty(view?.winner)||view.contract35==null)return;
            bool local=localMatch!=null&&room==null&&nativeRoom==null&&playingReplay==null&&
                !connected&&string.IsNullOrEmpty(token)&&activeMap?.id=="prts-duel149h";
            try
            {
                report35=TrialReport35.Seal(options,view,trialAttempt29,local,ScoreTotalGold,
                    key=>BattleHero(key)?.name,TerminalAlias);
                if(report35==null){Debug.LogWarning("CC35 invalid report proof. Kept the native scoreboard.");return;}
                Debug.Log("CC35 sealed "+report35.code+" win="+report35.win+" score="+report35.score+
                    " k="+report35.kills+" d="+report35.deaths+" cs="+report35.cs+" gold="+report35.gold+
                    " clock="+report35.Timer+" hero="+report35.hero+" lv="+report35.level);
                // Compose once in the late frame, outside the GUI clip stack.
            }
            catch(Exception e){Debug.LogWarning("CC35 receipt unavailable: "+e.Message);report35=null;}
        }
        void AdvanceReport35()
        {
            if(report35==null)return;
            if(writing35!=null&&writing35.IsCompleted)
            {
                try
                {
                    saved35=writing35.GetAwaiter().GetResult();
                    status35="已保存到  "+Path.GetDirectoryName(saved35);
                    Debug.Log("CC35 PNG saved "+Path.GetFileName(saved35));
                }
                catch(Exception e){status35="保存失败，请检查图片文件夹权限和磁盘空间后重试";Debug.LogWarning("CC35 save: "+e.Message);}
                finally{writing35=null;}
            }
            if(ink35!=null||artError35)return;
            try
            {
                atlas35??=TrialAtlas35.Load();
                ink35=new TrialPoster35(atlas35,report35,format35).Compose();
                Debug.Log("CC35 ready "+ink35.width+"x"+ink35.height);
            }
            catch(Exception e){Debug.LogWarning("CC35 picture unavailable: "+e);artError35=true;details35=true;}
        }
        void Format35(int target)
        {
            if(writing35!=null||ink35==null||format35==target)return;
            format35=target;Destroy(ink35);ink35=null;status35=null;saved35=null;
        }
        void SaveReport35()
        {
            if(writing35!=null||ink35==null||report35==null)return;
            try
            {
                status35="正在保存战报…";saved35=null;
                writing35=TrialExport35.Save(ink35,report35,TrialExport35.Folder());
            }
            catch(Exception e){status35="图片目录不可用，请稍后重试";Debug.LogWarning("CC35 export: "+e.Message);}
        }
        void DrawResult35()
        {
            if(ink35==null)return;
            var e=Event.current;
            if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape)
            {e.Use();if(full35)full35=false;else details35=true;return;}
            if(reveal35==0)reveal35=Time.unscaledTime;
            float t=Mathf.Clamp01((Time.unscaledTime-reveal35)/.26f);
            float k=Mathf.Min(1600f/ink35.width,(full35?900:822f)/ink35.height);
            var frame=new Rect((1600-k*ink35.width)/2,full35?0:6+8*(1-t),ink35.width*k,ink35.height*k);
            var tint=GUI.color;GUI.color=new Color(1,1,1,1-(1-t)*(1-t));
            GUI.DrawTexture(frame,ink35,ScaleMode.StretchToFill,false);GUI.color=tint;
            if(GUI.Button(full35?new Rect(0,0,1600,900):frame,GUIContent.none,GUIStyle.none)){full35=!full35;return;}
            if(full35)return;
            DeployFill(new Rect(0,834,1600,66),PanelNavy);
            DeployFill(new Rect(0,834,1600,3),DarkLayout?PanelCyan:LayoutLine);
            if(Key35(new Rect(22,845,140,44),"返回大厅",dark35,paper35,18,UiCue.Back)){ExitBattle();return;}
            if(Key35(new Rect(170,845,144,44),"详细战绩",dark35,paper35,18,UiCue.Select)){details35=true;return;}
            var label=status35??(report35.win?(trialResult29??"试炼通过"):"未通关 · 本局仅记录挑战等级");
            Word35(new Rect(333,842,573,49),label,label.Length>31?15:18,saved35!=null?yellow35:paper35,true,TextAnchor.MiddleLeft,true);
            bool enabled=GUI.enabled; GUI.enabled=writing35==null;
            for(int i=0;i<3;i++)
            {
                bool current=format35==i;
                if(Key35(new Rect(925+i*122,845,117,44),i==0?"横版  HD":i==1?"竖版  4:5":"横版  4K",
                    current?paper35:dark35,current?night35:paper35,17))Format35(i);
            }
            if(Key35(new Rect(1318,842,260,50),writing35!=null?"保存中…":"保存战报   ↓",PanelOrange,Color.white,22,UiCue.Confirm))
                SaveReport35();
            GUI.enabled=enabled;
        }
        void BackToReport35(float width,float height)
        {
            if(!details35||report35==null)return;
            if(Key35(new Rect(14,height-48,Mathf.Min(178,width-28),37),artError35?"重试生成战报":"返回合约战报",red35,paper35,15,UiCue.Back))
            {details35=false;artError35=false;}
        }
    }
}
#endif

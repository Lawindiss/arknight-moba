using System;
using System.Collections;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        CancellationTokenSource replayTransfer;
        volatile string replayProgress;
        string replayMessage="", recentReplay;
        string ReplayIssue(Exception e)
        {
            if(e is OperationCanceledException)return "已取消，原录像未改动。";
            if(e is InvalidDataException)return e.Message;
            if(e is UnauthorizedAccessException)return "没有访问权限，请选择可用的本机目录。";
            if(e is FileNotFoundException || e is DirectoryNotFoundException)return "缺少录像文件或分段。";
            if(e is IOException)return "文件读写失败，请检查磁盘空间、占用情况及文件名。";
            return "录像格式或帧数据有误，无法处理。";
        }
        void ReplayPick(string source=null)
        {
            try
            {
                string file=ReplayExchangePicker.Pick(source!=null);
                if(file!=null)StartCoroutine(ReplayTransfer(file,source));
            }
            catch(Exception e){replayMessage=e.Message;}
        }
        IEnumerator ReplayTransfer(string file,string source=null)
        {
            if(replayTransfer!=null)yield break;
            string root=ReplayRoot;
            replayMessage="";
            replayProgress=source==null?"正在读取录像…":"正在打包录像…";
            using var cancel=new CancellationTokenSource();
            replayTransfer=cancel;
            var token=cancel.Token;
            Action<string> progress=x=>replayProgress=x;
            try
            {
                if(source!=null)
                {
                    var save=Task.Run(()=>ReplayExchangeFile.Export(source,file,token,progress),token);
                    while(!save.IsCompleted)yield return null;
                    try
                    {
                        save.GetAwaiter().GetResult();
                        replayMessage="已导出至 "+file;
                    }
                    catch(Exception e){replayMessage=ReplayIssue(e);}
                    yield break;
                }

                var load=Task.Run(()=>ReplayExchangeFile.PrepareImport(file,root,token,progress),token);
                while(!load.IsCompleted)yield return null;
                ReplayExchangeFile.Import pending=null;
                try
                {
                    pending=load.GetAwaiter().GetResult();
                    token.ThrowIfCancellationRequested();
                    localMatch.OpenReplay(ReplayExchangeFile.ReadLocal(Path.Combine(pending.Folder,"meta.json")));
                }
                catch(Exception e){pending?.Dispose();replayMessage=ReplayIssue(e);yield break;}
                using(pending)
                {
                    // ReplayCodec165 lives on the VM owner. Yield between chunks so cancel stays responsive.
                    for(int i=0;i<pending.Count;i++)
                    {
                        replayProgress=$"正在核对回放帧  {i+1} / {pending.Count}";
                        yield return null;
                        try
                        {
                            token.ThrowIfCancellationRequested();
                            localMatch.ReadChunk(ReplayExchangeFile.ReadLocal(Path.Combine(pending.Folder,"chunk-"+i+".json")));
                        }
                        catch(Exception e){replayMessage=ReplayIssue(e);yield break;}
                    }
                    try
                    {
                        recentReplay=pending.Commit();
                        OpenLibrary();
                        selectScroll=Vector2.zero;
                        replayMessage="已导入 "+Path.GetFileName(file)+"，可从下方播放。";
                    }
                    catch(Exception e){replayMessage=ReplayIssue(e);}
                }
            }
            finally {replayTransfer=null;}
        }
        void ReplayReturn(string message="")
        {
            CloseLocal();
            if(!EnsureLocalEngine())return;
            OpenLibrary();
            replayMessage=message;
        }
        string[] replayTitles=Array.Empty<string>();
        static string ReplayArchiveTitle(string folder)
        {
            string key=Path.GetFileName(folder);
            if(!key.StartsWith("import-",StringComparison.Ordinal))return "本机   "+key;
            try
            {
                var sidecar=new FileInfo(Path.Combine(folder,"title.txt"));
                if(sidecar.Exists && sidecar.Length<=2048)
                {
                    string title=File.ReadAllText(sidecar.FullName).Replace('<','＜').Replace('>','＞').Replace('\r',' ').Replace('\n',' ');
                    if(title.Length>32)title=title.Substring(0,char.IsHighSurrogate(title[30])?30:31)+"…";
                    if(title.Length>0)return "导入   "+title;
                }
            }
            catch(IOException){}catch(UnauthorizedAccessException){}
            return "导入   "+key.Substring(7,Math.Min(12,key.Length-7));
        }
        void DrawReplayArchive(float height)
        {
            bool idle=replayTransfer==null;
            GUILayout.BeginHorizontal();
            GUILayout.Label("本机录像   /   "+records.Length,GUILayout.ExpandWidth(true),GUILayout.Height(30));
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(idle)
            {
                if(GUILayout.Button("导入录像",GUILayout.Width(110),GUILayout.Height(30)))ReplayPick();
            }
            else if(GUILayout.Button("取消",GUILayout.Width(80),GUILayout.Height(30)))replayTransfer.Cancel();
#endif
            GUI.enabled=idle;
            if(GUILayout.Button("返回",GUILayout.Width(80),GUILayout.Height(30))){library=false;replayMessage="";}
            GUILayout.EndHorizontal();
            GUILayout.Label(idle?(string.IsNullOrEmpty(replayMessage)?"支持 .arkreplay 文件   ·   红蓝视野 / 事件跳转 / 倍速播放":replayMessage):replayProgress,GUILayout.Height(32));
            selectScroll=GUILayout.BeginScrollView(selectScroll,GUILayout.Height(Mathf.Max(80,height-84)));
            if(records.Length==0)GUILayout.Label("还没有本机录像。可导入旧版对局，或录制一场新对局。");
            string play=null,save=null;
            for(int i=0;i<records.Length;i++)
            {
                string folder=records[i];
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label((folder==recentReplay?"▶  ":"")+replayTitles[i],GUILayout.ExpandWidth(true),GUILayout.Height(29));
                if(GUILayout.Button("播放",GUILayout.Width(88),GUILayout.Height(28)))play=folder;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if(GUILayout.Button("导出",GUILayout.Width(88),GUILayout.Height(28)))save=folder;
#endif
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUI.enabled=true;
            if(play!=null)LoadReplay(play);
            else if(save!=null)ReplayPick(save);
        }
    }
}

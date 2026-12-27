#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Main-thread command only. There is intentionally no GUI hook here.
        internal async Task<string> ArchiveCurrentWebReplay62(CancellationToken cancel)
        {
            if(replayTransfer!=null || room==null || !connected || nativeRoom!=null || observer28!=null ||
               string.IsNullOrEmpty(token) || room.players==null ||
               (snapshot?.winner!="A" && snapshot?.winner!="E"))return "请在网页房间对局结束后取回本人录像。";
            var me=Array.Find(room.players,x=>x!=null && x.id==id);
            if(me==null)return "未找到本人的参战席位。";
            var current=generation;
            string origin=endpoint,configured=server,seat=id,side=me.team,map=room.mapId,winner=snapshot.winner,code62=room.code;
            string root=ReplayRoot,auth=token;
            bool restricted=webRestricted28;
            using var linked=CancellationTokenSource.CreateLinkedTokenSource(cancel);
            replayTransfer=linked;
            var stop=linked.Token;
            void CheckSession()
            {
                stop.ThrowIfCancellationRequested();
                if(current!=generation || room==null || !connected || endpoint!=origin || server!=configured ||
                    id!=seat || auth!=token || room.mapId!=map || room.code!=code62 || snapshot?.winner!=winner ||
                    room.players==null || !Array.Exists(room.players,s=>s!=null && s.id==seat && s.team==side))
                    throw new OperationCanceledException();
            }
            try
            {
                using var pending=await Task.Run(()=>ReplayExchangeFile.PrepareCurrentRoom62(configured,origin,
                    restricted,seat,side,map,winner,auth,root,stop),stop);
                CheckSession();
                // Do not let import verification change a running match VM.
                using(var verify=new EmbeddedMatch(true,true))
                {
                    await verify.Ready;
                    CheckSession();
                    verify.OpenReplay(ReplayExchangeFile.ReadLocal(Path.Combine(pending.Folder,"meta.json")));
                    for(int i=0;i<pending.Count;i++)
                    {
                        await Task.Yield();
                        CheckSession();
                        verify.ReadChunk(ReplayExchangeFile.ReadLocal(Path.Combine(pending.Folder,"chunk-"+i+".json")));
                    }
                }
                CheckSession();
                recentReplay=pending.Commit();
                return "已保存当局录像。";
            }
            catch(OperationCanceledException){return "已取消取回录像。";}
            catch{return "未保存。请检查录像是否已生成、已导入，或当前会话是否仍有效。";}
            finally {auth=null;replayTransfer=null;}
        }
    }
}
#endif

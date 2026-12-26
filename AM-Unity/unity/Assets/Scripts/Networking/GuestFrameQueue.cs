using System;
using System.Text;
using System.Threading.Tasks;

namespace AshLan
{
    // Only the main thread owns the queue. LAN may submit restored UTF-8.
    // On an ordered tunnel, retain the key even if we skip rendering it.
    // A job captures its own key so a reset or rollover cannot change it.
    internal sealed class GuestFrameQueue
    {
        Task<RoomMessage> running;
        byte[] latest;
        int latestSequence;

        Lazy<RoomDelta> key;
        bool latestPacked;
        internal int DecodedDeltas {get;private set;}

        internal void RememberKey(int sequence,byte[] body)
        {
            key=new Lazy<RoomDelta>(()=>
            {
                var raw=RoomFrames.Inflate(body);
                if(raw[0]==0)throw new FormatException("Invalid stream key");
                var basis=new RoomDelta();
                basis.Set(sequence,raw,false);
                return basis;
            });
        }

        internal void Submit(int sequence,byte[] bytes,bool packed=false)
        {
            if(running==null)Start(sequence,bytes,packed);
            else
            {
                latest=bytes;
                latestSequence=sequence;latestPacked=packed;
            }
        }

        void Start(int sequence,byte[] bytes,bool packed)
        {
            var basis=key;
            running=Task.Run(()=>
            {
                bool delta=false;
                if(packed)
                {
                    bytes=RoomDelta.Key(sequence)?basis.Value.Raw:RoomFrames.Inflate(bytes);
                    if(bytes[0]==0)
                    {
                        delta=true;
                        bytes=basis?.Value.Restore(bytes) ?? throw new FormatException("Stream key missing");
                    }
                }
                var text=Encoding.UTF8.GetString(bytes);
                return new RoomMessage{type="snapshot",packedSnapshots=true,snapshotSequence=sequence,
                    basis=delta?basis.Value.Sequence:0,view=text,decoded=NetworkProjection.Native(text) ?? throw new FormatException("Empty team view")};
            });
        }

        internal RoomMessage Poll()
        {
            if(running==null || !running.IsCompleted)return null;
            var result=running.GetAwaiter().GetResult();
            running=null;
            if(result.basis>0)DecodedDeltas++;
            if(latest!=null)
            {
                Start(latestSequence,latest,latestPacked);
                latest=null;
            }
            return result;
        }

        // No task touches a room or Unity scene. Drop old results on a seat
        // change, including work that finishes after the new map is displayed.
        internal void Reset()
        {
            if(running!=null)
                running.ContinueWith(t=>{_=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
            running=null;
            key=null;
            latest=null;
        }
    }
}

using System;
using System.IO;

namespace AshLan
{
    // A delta always refers to one complete, fog-filtered frame, never another
    // delta. The outer numbered DEFLATE frame stays unchanged. Inflated JSON
    // starts with '{', a patch starts with NUL, basis sequence and output size.
    internal sealed class RoomDelta
    {
        internal static bool Key(int n)=>n==1 || (n>0 && n%20==0);
        internal int Sequence {get;private set;}
        byte[] basis;
        internal byte[] Raw=>basis;
        int[] index;
        byte[] scratch;
        const int Minimum=12;

        static int Bucket(byte[] data,int p)
        {
            uint word=unchecked((uint)RoomFrames.Size(data,p));
            uint next=unchecked((uint)RoomFrames.Size(data,p+4));
            return (int)(unchecked((word*31+next)*2654435761u)>>16);
        }

        internal void Set(int sequence,byte[] bytes,bool encode)
        {
            basis=bytes;
            Sequence=sequence;
            if(!encode)return;
            index??=new int[65536];
            Array.Clear(index,0,index.Length);
            for(int i=0;i<=bytes.Length-Minimum;i+=4)index[Bucket(bytes,i)]=i+1;
        }

        int Match(byte[] data,int p,int at)
        {
            if(at<0 || at>basis.Length-Minimum || data[p]!=basis[at] ||
                data[p+Minimum-1]!=basis[at+Minimum-1])return 0;
            int n=0,limit=Math.Min(data.Length-p,basis.Length-at);
            while(n<limit && data[p+n]==basis[at+n])n++;
            return n;
        }

        void Put(ref int p,int value)
        {
            while(value>=128){scratch[p++]=(byte)((value&127)|128);value>>=7;}
            scratch[p++]=(byte)value;
        }

        // Copy long runs (including unchanged units). Re-index after inserted
        // events, variable-length numbers or visibility changes.
        internal byte[] Encode(byte[] raw,int sequence)
        {
            if(index==null || raw.Length<128 || raw.Length>RoomFrames.MaxSnapshot)return null;
            if(scratch==null || scratch.Length<raw.Length*2)scratch=new byte[raw.Length*2];
            scratch[0]=0;
            RoomFrames.PutSize(scratch,1,Sequence);
            RoomFrames.PutSize(scratch,5,raw.Length);
            int p=9,literal=0,shift=0;
            for(int i=0;i<=raw.Length-Minimum;)
            {
                int at=i+shift;
                int count=Match(raw,i,at);
                if(count<Minimum)
                {
                    at=index[Bucket(raw,i)]-1;
                    count=Match(raw,i,at);
                    if(count<Minimum){i++;continue;}
                    shift=at-i;
                }
                if(i>literal)
                {
                    Put(ref p,(i-literal)*2);
                    Buffer.BlockCopy(raw,literal,scratch,p,i-literal);
                    p+=i-literal;
                }
                Put(ref p,count*2+1);
                Put(ref p,at);
                i+=count;
                literal=i;
            }
            if(literal<raw.Length)
            {
                Put(ref p,(raw.Length-literal)*2);
                Buffer.BlockCopy(raw,literal,scratch,p,raw.Length-literal);
                p+=raw.Length-literal;
            }
            return p<raw.Length/2?RoomFrames.PackBytes(scratch,p,sequence):null;
        }

        static int Get(byte[] data,ref int p)
        {
            int value=0;
            for(int shift=0;shift<=21 && p<data.Length;shift+=7)
            {
                int b=data[p++];
                value|=(b&127)<<shift;
                if(b<128)return value;
            }
            throw new InvalidDataException("Invalid delta length");
        }

        // Null signals a missing key. The caller requests a complete frame.
        internal byte[] Restore(byte[] data)
        {
            if(data.Length<=9 || data[0]!=0)throw new InvalidDataException("Invalid delta");
            if(basis==null || RoomFrames.Size(data,1)!=Sequence)return null;
            int size=RoomFrames.Size(data,5);
            if(size<2 || size>RoomFrames.MaxSnapshot)throw new InvalidDataException("Invalid delta size");
            var result=new byte[size];
            int written=0,p=9;
            while(p<data.Length)
            {
                int code=Get(data,ref p),n=code>>1;
                bool copy=(code&1)!=0;
                var source=copy?basis:data;
                int at=copy?Get(data,ref p):p;
                if(n==0 || n>size-written || n>source.Length-at)throw new InvalidDataException("Invalid delta range");
                Buffer.BlockCopy(source,at,result,written,n);
                if(!copy)p+=n;
                written+=n;
            }
            if(written!=size)throw new InvalidDataException("Incomplete delta");
            return result;
        }
    }
}

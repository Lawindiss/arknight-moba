#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    internal static partial class ReplayExchangeFile
    {
        const string Route62="/api/replays165";

        // The 2.5.4 loopback list may include other locally recorded matches.
        // Skip the list. Only the authenticated room's "recording" can be fetched.
        static string CurrentRecording62(Stream source,CancellationToken stop)
        {
            using var input=new StreamReader(source,Utf8,false,16384,true);
            using var r=Reader(input);
            string key=null;
            Require(r.Read() && r.TokenType==JsonToken.StartObject,"无录像目录");
            while(r.Read() && r.TokenType!=JsonToken.EndObject)
            {
                stop.ThrowIfCancellationRequested();
                Require(r.TokenType==JsonToken.PropertyName,"无效目录");
                string name=(string)r.Value;
                Require(r.Read(),"目录不完整");
                if(name!="recording"){r.Skip();continue;}
                Require(key==null && r.TokenType==JsonToken.String,"无当局录像");
                key=(string)r.Value;
            }
            Require(r.TokenType==JsonToken.EndObject && !r.Read() && Guid.TryParseExact(key,"D",out var uuid)
                && uuid!=Guid.Empty && uuid.ToString("D")==key,"无当局录像");
            return key;
        }

        sealed class Limited62 : Stream
        {
            readonly Stream source;
            readonly CancellationToken stop;
            int left;
            internal Limited62(Stream source,int max,CancellationToken stop)
            {this.source=source;this.stop=stop;left=max;}
            public override int Read(byte[] buffer,int offset,int count)
            {
                stop.ThrowIfCancellationRequested();
                int n=source.Read(buffer,offset,Math.Min(left+1,count));
                if((left-=n)<0)throw new InvalidDataException("录像过大");
                return n;
            }
            public override bool CanRead=>true;
            public override bool CanSeek=>false;
            public override bool CanWrite=>false;
            public override long Length=>throw new NotSupportedException();
            public override long Position { get=>throw new NotSupportedException();set=>throw new NotSupportedException(); }
            public override void Flush(){}
            public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
            public override void SetLength(long value)=>throw new NotSupportedException();
            public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
        }

        static byte[] Bytes62(Stream s)
        {
            using var ms=new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        }

        static T ReadWeb62<T>(Uri origin,string suffix,string ticket,int cap,string mime,
                              Func<Stream,T> read,CancellationToken stop)
        {
            stop.ThrowIfCancellationRequested();
            var target=new Uri(origin,Route62+suffix);
            Require(target.GetLeftPart(UriPartial.Authority)==origin.GetLeftPart(UriPartial.Authority) &&
                target.AbsolutePath==Route62+suffix && target.Query=="" && target.Fragment=="","无效地址");
            var req=WebRequest.CreateHttp(target);
            req.Method="GET";req.AllowAutoRedirect=false;req.Proxy=null;req.UseDefaultCredentials=false;
            req.Timeout=15000;req.ReadWriteTimeout=15000;req.AutomaticDecompression=DecompressionMethods.None;
            req.Headers[HttpRequestHeader.Authorization]="Bearer "+ticket;
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            using var abort=timeout.Token.Register(req.Abort);
            try
            {
                using var res=(HttpWebResponse)req.GetResponse();
                Require(res.StatusCode==HttpStatusCode.OK && res.ResponseUri==target &&
                    res.ContentLength<=cap && string.IsNullOrEmpty(res.ContentEncoding) &&
                    string.Equals(res.ContentType?.Split(';')[0].Trim(),mime,StringComparison.OrdinalIgnoreCase),
                    "录像响应无效");
                using var stream=res.GetResponseStream();
                using var bounded=new Limited62(stream,cap,timeout.Token);
                var value=read(bounded);
                timeout.Token.ThrowIfCancellationRequested();
                return value;
            }
            catch(WebException ex)
            {
                ex.Response?.Dispose();
                stop.ThrowIfCancellationRequested();
                throw new InvalidDataException("当前会话不可读取此录像");
            }
        }

        static bool Hex62(string value,int length)
        {
            if(value?.Length!=length)return false;
            foreach(char c in value)if(!Uri.IsHexDigit(c))return false;
            return true;
        }

        static void NoCredentials62(string json,string ticket)
        {
            // Check the cleaned JSON before writing even the staging directory.
            // Private draft and Hex choices have already gone through PublicData.
            Require(json.IndexOf(ticket,StringComparison.OrdinalIgnoreCase)<0,"录像包含会话字段");
            if(json.IndexOf("token",StringComparison.OrdinalIgnoreCase)<0 &&
               json.IndexOf("authorization",StringComparison.OrdinalIgnoreCase)<0 &&
               json.IndexOf("password",StringComparison.OrdinalIgnoreCase)<0)return;
            using var r=Reader(new StringReader(json));
            while(r.Read())
                if(r.TokenType==JsonToken.PropertyName)
                {
                    var name=(string)r.Value;
                    Require(!name.Equals("token",StringComparison.OrdinalIgnoreCase) &&
                        !name.Equals("sessionToken",StringComparison.OrdinalIgnoreCase) &&
                        !name.Equals("authorization",StringComparison.OrdinalIgnoreCase) &&
                        !name.Equals("password",StringComparison.OrdinalIgnoreCase),"录像包含会话字段");
                }
        }

        // Called only by the current participant command. No path, match id,
        // token, download URL or filename is accepted from a user command.
        internal static Import PrepareCurrentRoom62(string configured,string endpoint,bool restricted,
            string seat,string side,string map,string winner,string ticket,string root,CancellationToken stop)
        {
            Import stage=null;
            try
            {
                stop.ThrowIfCancellationRequested();
                Require(Hex62(ticket,48) && Hex62(seat,16) && (side=="A" || side=="E") &&
                    (winner=="A" || winner=="E"),"缺少当前参战身份");
                var origin=new Uri(configured.Trim(),UriKind.Absolute);
                Require((origin.Scheme=="http" || origin.Scheme=="https") && origin.UserInfo=="" &&
                    origin.Query=="" && origin.Fragment=="" && origin.AbsolutePath=="/" &&
                    origin.GetLeftPart(UriPartial.Authority)==endpoint &&
                    ((!restricted && origin.Scheme=="https") || WebLobby28E.LocalOrigin(configured)==endpoint),
                    "房间服务已改变");
                string key=ReadWeb62(origin,"",ticket,128*MiB,"application/json",s=>CurrentRecording62(s,stop),stop);
                string prefix="/"+key+"/";
                var meta=Parse(Utf8.GetString(ReadWeb62(origin,prefix+"meta",ticket,MaxRaw,
                    "application/json",Bytes62,stop)));
                var chunks=CheckMeta(meta);
                Require((string)meta["id"]==key && (string)meta["mode"]=="lan" &&
                    true.Equals((meta["complete"] as JValue)?.Value) && (string)meta["winner"]==winner &&
                    (string)meta["map"]?["id"]==map,"录像尚未完成");
                int found=0;
                foreach(var row in (JArray)meta["roster"])
                    if((string)row?["id"]==seat){found++;Require((string)row["team"]==side,"成员不匹配");}
                Require(found==1,"未找到本人席位");
                meta["id"]="import-"+Guid.NewGuid().ToString("N");
                string clean=Text(meta);
                Require(Utf8.GetByteCount(clean)<=MaxRaw,"无效目录");
                NoCredentials62(clean,ticket);
                // Bind de-duplication to the authority and match, never the session.
                using var hash=SHA256.Create();
                var stamp=BitConverter.ToString(hash.ComputeHash(Utf8.GetBytes(endpoint+"\n"+key))).Replace("-","").ToLowerInvariant();
                foreach(var path in new[]{root,Path.Combine(root,".incoming")})
                {
                    Directory.CreateDirectory(path);
                    Require((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"存储位置不可用");
                }
                stage=new Import(root,stamp,stop);
                long size=Utf8.GetByteCount(clean),raw=0;
                for(int i=0;i<chunks.Count;i++)
                {
                    stop.ThrowIfCancellationRequested();
                    string number=i.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    var bytes=ReadWeb62(origin,prefix+number,ticket,MaxData,"application/gzip",Bytes62,stop);
                    size+=4L*((bytes.Length+2)/3)+32;
                    Require(size<=MaxFile,"录像过大");
                    var decoded=DecodeGzip62(bytes,stop);
                    raw+=Utf8.GetByteCount(decoded);
                    Require(raw<=MaxTotal,"录像过大");
                    CheckChunk(decoded,i,stop,out string part).Match(chunks[i]);
                    NoCredentials62(part,ticket);
                    stage.Append(part);
                }
                stop.ThrowIfCancellationRequested();
                File.WriteAllText(Path.Combine(stage.Folder,"meta.json"),clean,Utf8);
                File.WriteAllText(Path.Combine(stage.Folder,"title.txt"),"联机 · 本人对局",Utf8);
                return stage;
            }
            catch
            {
                stage?.Dispose();
                stop.ThrowIfCancellationRequested();
                throw new InvalidDataException("当局录像未就绪、已在本机或会话无权读取");
            }
        }
    }
}
#endif

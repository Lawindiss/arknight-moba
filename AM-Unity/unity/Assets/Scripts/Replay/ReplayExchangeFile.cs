using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    // Storage adapter for release-165..170. No Unity objects on the file worker.
    // Caller additionally checks staged segments with the game's own ReplayCodec165.
    internal static partial class ReplayExchangeFile
    {
        const int MiB=1024*1024, MaxFile=256*MiB, MaxData=16*MiB, MaxRaw=32*MiB;
        const long MaxTotal=1024L*MiB;
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        static readonly JsonLoadSettings Unique=new JsonLoadSettings {DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error};
        static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException(message);
        }
        static JsonTextReader Reader(TextReader stream) => new JsonTextReader(stream)
        { DateParseHandling=DateParseHandling.None,MaxDepth=64,CloseInput=false };
        static JObject Parse(string text)
        {
            using var r=Reader(new StringReader(text));
            var obj=JObject.Load(r,Unique);
            Require(!r.Read(),"录像有多余数据");
            return obj;
        }
        static string Text(JObject o)=>o.ToString(Formatting.None);
        static bool Number(JToken t)=>t!=null && (t.Type==JTokenType.Float || t.Type==JTokenType.Integer)
            && !double.IsNaN((double)t) && !double.IsInfinity((double)t);
        static int Int(JToken t)=>t?.Type==JTokenType.Integer ? (int)t : -1;
        static double Time(JToken t)
        {
            Require(Number(t) && (double)t>=0 && (double)t<=(24*3600),"录像时间无效");
            return (double)t;
        }
        // Strip private choice state on full frames, deltas, roster and nested seat objects.
        static void PublicData(JToken node)
        {
            if(node is JObject obj)
            {
                if(obj["hex206"] is JObject hx && hx["offer"]!=null)hx["offer"]=null;
                if(obj["hex254"] is JObject seat){seat.Remove("token");seat.Remove("cards");seat.Remove("offer");}
                foreach(var p in obj.Properties())if(p.Value.HasValues)PublicData(p.Value);
            }
            else if(node is JArray a)
                foreach(var v in a)if(v.HasValues)PublicData(v);
        }

        static JArray CheckMeta(JObject meta)
        {
            string build=(string)meta["build"];
            Require((string)meta["format"]=="ark-moba-replay" && Int(meta["schema"])==1 &&
                (build=="ark-moba-release-165" || build=="ark-moba-release-166" ||
                 build=="ark-moba-release-167" || build=="ark-moba-release-168" ||
                 build=="ark-moba-release-169" || build=="ark-moba-release-170"),"不支持的录像版本或格式");
            string mode=(string)meta["mode"];
            Require(mode=="offline" || mode=="lan" || mode=="unity","暂不支持该录像模式");
            var map=meta["map"] as JObject;
            var id=(string)map?["id"];
            Require(id=="sanctuary-forest-185" || id=="summoners-rift-14-1" || id=="prts-duel149h","暂不支持这张地图");
            Require(map["allyBase"] is JObject && map["enemyBase"] is JObject && map["lanes"] is JArray lanes && lanes.Count>0 &&
                    map["towersA"] is JArray && map["towersE"] is JArray,"录像缺少地图数据");
            Require(meta["roster"] is JArray roster && roster.Count>=1 && roster.Count<=10,"录像阵容无效");
            var chunks=meta["chunks"] as JArray;
            Require(chunks!=null && chunks.Count>0 && chunks.Count<=20000,"分段目录无效");
            double duration=Time(meta["duration"]),last=0;
            for(int i=0;i<chunks.Count;i++)
            {
                var row=chunks[i];
                Require(row is JObject && Int(row["index"])==i && Int(row["count"])>=1 && Int(row["count"])<=200,"分段索引无效");
                double start=Time(row["start"]),end=Time(row["end"]);
                Require(start>=last && end>=start,"分段时间错序");
                last=end;
            }
            Require(Math.Abs(duration-last)<.0001,"总时长与末段不符");
            if(meta["markers"] is JArray markers)
                foreach(var item in markers)Require(item is JObject && Time(item["time"])<=duration+.001,"录像事件时间无效");
            meta.Remove("remote");
            PublicData(meta);
            return chunks;
        }
        readonly struct Segment
        {
            readonly int count;
            readonly double first,last;
            internal Segment(JObject c,int index)
            {
                var frames=c["frames"] as JArray;
                Require(Int(c["index"])==index && frames!=null && frames.Count>=1 && frames.Count<=200,"录像分段缺失或错序");
                count=frames.Count;
                first=last=-1;
                for(int i=0;i<count;i++)
                {
                    var f=frames[i] as JObject;
                    Require(f!=null,"录像帧格式错误");
                    var full=f["full"] as JObject;
                    if(full!=null)
                    {
                        Require(full["units"] is JArray units && units.Count<=10000,"关键帧无效");
                        foreach(var unit in (JArray)full["units"])
                            Require(unit is JObject && unit["id"]?.Type==JTokenType.String && Number(unit["x"]) && Number(unit["z"]),"关键帧单位无效");
                    }
                    else Require(i>0 && f["set"] is JObject && f["units"] is JArray,"缺少关键帧或增量");
                    var t=(full ?? (JObject)f["set"])["time"];
                    double now=t==null && full==null ? last : Time(t);
                    Require(now>=last,"录像帧时间倒退");
                    if(i==0)first=now;
                    last=now;
                }
                PublicData(c);
            }
            internal void Match(JToken entry)
            {
                Require(Int(entry["count"])==count && Math.Abs(first-Time(entry["start"]))<.0001 &&
                    Math.Abs(last-Time(entry["end"]))<.0001,"录像目录与分段内容不匹配");
            }
        }

#if UNITY_STANDALONE_WIN
        // Standard compact chunks can keep their exact numeric spelling. Parse every
        // token, including extensions, but only allocate the tree consumed by Segment.
        // Keep the original decoder for escaped keys, private choices and legacy JSON.
        enum Field { Skip, Value, Chunk, Frames, Frame, Full, Set, Units, Unit }
        static Field SelectField(Field parent,string key)
        {
            switch(parent)
            {
                case Field.Chunk:return key=="frames"?Field.Frames:key=="index"?Field.Value:Field.Skip;
                case Field.Frame:return key=="full"?Field.Full:key=="set"?Field.Set:key=="units"?Field.Value:Field.Skip;
                case Field.Full:return key=="units"?Field.Units:key=="time"?Field.Value:Field.Skip;
                case Field.Set:return key=="time"?Field.Value:Field.Skip;
                case Field.Unit:return key=="id" || key=="x" || key=="z"?Field.Value:Field.Skip;
                default:return Field.Skip;
            }
        }
        static bool Compact(string text)
        {
            // JsonTextReader also understands JavaScript extensions. Do not copy
            // them to a strict JSON consumer. Any uncertain form takes the old path.
            int end=text.Length;
            for(int i=0;i<end;i++)
            {
                char c=text[i];
                if(c=='"')
                {
                    while(++i<end && text[i]!='"')
                        if(text[i]=='\\' || text[i]<' ')return false;
                    if(i==end)return false;
                }
                else if(c==':'){if(i==0 || text[i-1]!='"')return false;}
                else if(c==','){if(i+1>=end || text[i+1]==']' || text[i+1]=='}')return false;}
                else if(c=='-' || (c>='0' && c<='9'))
                {
                    if(c=='-' && ++i==end)return false;
                    if(text[i]<'0' || text[i]>'9')return false;
                    if(text[i]=='0' && i+1<end && text[i+1]>='0' && text[i+1]<='9')return false;
                    while(i+1<end && text[i+1]>='0' && text[i+1]<='9')i++;
                    if(i+1<end && text[i+1]=='.')
                    {
                        i++;
                        if(i+1==end || text[i+1]<'0' || text[i+1]>'9')return false;
                        while(i+1<end && text[i+1]>='0' && text[i+1]<='9')i++;
                    }
                    if(i+1<end && (text[i+1]=='e' || text[i+1]=='E'))
                    {
                        i++;
                        if(i+1<end && (text[i+1]=='+' || text[i+1]=='-'))i++;
                        if(i+1==end || text[i+1]<'0' || text[i+1]>'9')return false;
                        while(i+1<end && text[i+1]>='0' && text[i+1]<='9')i++;
                    }
                }
                else if(c!='{' && c!='}' && c!='[' && c!=']' && "truefalsenull".IndexOf(c)<0)return false;
            }
            return true;
        }
        sealed class Projection
        {
            readonly HashSet<string>[] keys=new HashSet<string>[65];
            readonly CancellationToken stop;
            internal bool rewrite;
            internal Projection(CancellationToken cancel){stop=cancel;}
            internal JToken Read(JsonTextReader r,Field field)
            {
                switch(r.TokenType)
                {
                    case JsonToken.StartObject:
                    {
                        stop.ThrowIfCancellationRequested();
                        var seen=keys[r.Depth]??=new HashSet<string>(StringComparer.Ordinal);
                        seen.Clear();
                        var obj=field==Field.Skip?null:new JObject();
                        while(r.Read() && r.TokenType!=JsonToken.EndObject)
                        {
                            Require(r.TokenType==JsonToken.PropertyName,"录像对象无效");
                            var key=(string)r.Value;
                            Require(seen.Add(key),"录像字段重复");
                            if(key=="offer" || key=="cards" || key=="token")rewrite=true;
                            Require(r.Read(),"录像字段不完整");
                            var child=Read(r,SelectField(field,key));
                            if(child!=null)obj.Add(key,child);
                        }
                        Require(r.TokenType==JsonToken.EndObject,"录像对象不完整");
                        return obj;
                    }
                    case JsonToken.StartArray:
                    {
                        var arr=field==Field.Skip?null:new JArray();
                        Field entry=field==Field.Frames?Field.Frame:field==Field.Units?Field.Unit:Field.Skip;
                        int limit=field==Field.Frames?200:10000;
                        while(r.Read() && r.TokenType!=JsonToken.EndArray)
                        {
                            if(entry!=Field.Skip)Require(arr.Count<limit,"录像数组超限");
                            var child=Read(r,entry);
                            if(child!=null)arr.Add(child);
                        }
                        Require(r.TokenType==JsonToken.EndArray,"录像数组不完整");
                        return arr;
                    }
                    case JsonToken.Float:
                        double v=(double)r.Value;
                        Require(!double.IsNaN(v) && !double.IsInfinity(v),"录像数值无效");
                        break;
                    case JsonToken.Integer:case JsonToken.String:case JsonToken.Boolean:case JsonToken.Null:break;
                    default:throw new InvalidDataException("录像值无效");
                }
                return field==Field.Skip?null:new JValue(r.Value);
            }
        }
#endif
        static Segment CheckChunk(string text,int index,CancellationToken cancel,out string clean)
        {
            cancel.ThrowIfCancellationRequested();
#if UNITY_STANDALONE_WIN
            if(Compact(text))
            {
                using var r=Reader(new StringReader(text));
                var projection=new Projection(cancel);
                Require(r.Read() && r.TokenType==JsonToken.StartObject,"录像分段格式错误");
                var obj=(JObject)projection.Read(r,Field.Chunk);
                Require(!r.Read(),"录像有多余数据");
                if(!projection.rewrite)
                {
                    clean=text;
                    return new Segment(obj,index);
                }
            }
#endif
            var chunk=Parse(text);
            var segment=new Segment(chunk,index);
            clean=Text(chunk);
            return segment;
        }

        // Mono GZipStream may return partial output on a truncated trailer.
        static readonly uint[] Table=BuildTable();
        static uint[] BuildTable()
        {
            var table=new uint[256];
            for(uint i=0;i<256;i++)
            {
                uint v=i;
                for(int n=0;n<8;n++)v=(v&1)==1?(v>>1)^0xedb88320u:v>>1;
                table[i]=v;
            }
            return table;
        }
        static string Decode(JObject packed,CancellationToken cancel)
        {
            Require(packed["gzip"]?.Type==JTokenType.Boolean && packed["data"]?.Type==JTokenType.String,"分段编码无效");
            string data=(string)packed["data"];
            Require(data.Length>0 && data.Length<=((MaxData+2)/3)*4,"录像分段过大");
            var bytes=Convert.FromBase64String(data);
            Require(bytes.Length<=MaxData,"录像分段过大");
            if(!(bool)packed["gzip"])return Utf8.GetString(bytes);
            return DecodeGzip62(bytes,cancel);
        }
        static string DecodeGzip62(byte[] bytes,CancellationToken cancel)
        {
            Require(bytes.Length>=18 && bytes[0]==31 && bytes[1]==139 && bytes[2]==8,"无效的压缩分段");
            using var gzip=new GZipStream(new MemoryStream(bytes,false),CompressionMode.Decompress);
            using var raw=new MemoryStream();
            var buffer=new byte[65536];
            uint crc=uint.MaxValue;
            int n;
            while((n=gzip.Read(buffer,0,buffer.Length))>0)
            {
                cancel.ThrowIfCancellationRequested();
                Require(raw.Length+n<=MaxRaw,"录像分段解压后超过 32 MiB");
                raw.Write(buffer,0,n);
                for(int j=0;j<n;j++)crc=(crc>>8)^Table[(crc^buffer[j])&255];
            }
            Require(raw.Length==BitConverter.ToUInt32(bytes,bytes.Length-4) &&
                ~crc==BitConverter.ToUInt32(bytes,bytes.Length-8),"录像压缩分段不完整");
            return Utf8.GetString(raw.GetBuffer(),0,(int)raw.Length);
        }
        internal sealed class Import : IDisposable
        {
            readonly string dest;
            readonly CancellationToken cancel;
            internal readonly string Folder;
            internal int Count {get; private set;}
            bool committed;
            internal Import(string root,string fingerprint,CancellationToken token)
            {
                dest=Path.Combine(root,"import-"+fingerprint);
                Require(!Directory.Exists(dest),"该录像已在本机录像库中");
                cancel=token;
                // Outside the directory enumerated by OpenLibrary, but on the same volume.
                Folder=Path.Combine(root,".incoming",Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Folder);
            }
            internal void Append(string json)
            {
                File.WriteAllText(Path.Combine(Folder,"chunk-"+Count++ +".json"),json,Utf8);
            }
            internal string Commit()
            {
                cancel.ThrowIfCancellationRequested();
                Directory.Move(Folder,dest);
                committed=true;
                return dest;
            }
            public void Dispose()
            {
                if(committed || !Directory.Exists(Folder))return;
                for(int i=0;i<Count;i++)File.Delete(Path.Combine(Folder,"chunk-"+i+".json"));
                File.Delete(Path.Combine(Folder,"meta.json"));
                File.Delete(Path.Combine(Folder,"title.txt"));
                Directory.Delete(Folder);
            }
        }
        // Unity's Windows Mono runtime still uses legacy short Win32 paths by default.
        // The picker supplies an absolute pathname. Never take one from the recording.
        static string ExternalPath(string file)
        {
            if(Path.DirectorySeparatorChar!='\\' || file.Length<240 || file.StartsWith(@"\\?\",StringComparison.Ordinal))return file;
            var full=Path.GetFullPath(file);
            return full.StartsWith(@"\\",StringComparison.Ordinal)?@"\\?\UNC\"+full.Substring(2):@"\\?\"+full;
        }
        internal static Import PrepareImport(string file,string root,CancellationToken cancel,Action<string> progress)
        {
            cancel.ThrowIfCancellationRequested();
            Require(string.Equals(Path.GetExtension(file),".arkreplay",StringComparison.OrdinalIgnoreCase),"请选择 .arkreplay 录像");
            file=ExternalPath(file);
            using var input=File.OpenRead(file);
            Require(input.Length>0 && input.Length<=MaxFile,"录像文件为空或超过 256 MiB");
            using var sha=SHA256.Create();
            string stamp=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
            input.Position=0;
            var stage=new Import(root,stamp,cancel);
            try
            {
                using var sr=new StreamReader(input,Utf8,false,65536,true);
                if(sr.Peek()==0xFEFF)sr.Read();
                using var r=Reader(sr);
                Require(r.Read() && r.TokenType==JsonToken.StartObject,"无法识别录像");
                JObject meta=null;
                JArray catalog=null;
                List<Segment> segments=null;
                long total=0;
                while(r.Read() && r.TokenType!=JsonToken.EndObject)
                {
                    Require(r.TokenType==JsonToken.PropertyName,"录像结构不完整");
                    var key=(string)r.Value;
                    Require(r.Read(),"录像内容不完整");
                    if(key=="meta" && meta==null)
                    {
                        meta=JObject.Load(r,Unique);
                        catalog=CheckMeta(meta);
                        meta["id"]="import-"+Guid.NewGuid().ToString("N");
                    }
                    else if(key=="chunks" && segments==null)
                    {
                        Require(r.TokenType==JsonToken.StartArray,"缺少分段列表");
                        segments=new List<Segment>();
                        while(r.Read() && r.TokenType!=JsonToken.EndArray)
                        {
                            cancel.ThrowIfCancellationRequested();
                            Require(segments.Count<20000 && (catalog==null || segments.Count<catalog.Count),"分段数量超限");
                            progress?.Invoke("正在读取第 "+(segments.Count+1)+" 段");
                            string decoded=Decode(JObject.Load(r,Unique),cancel);
                            total+=Utf8.GetByteCount(decoded);
                            Require(total<=MaxTotal,"录像解压总量超过 1 GiB");
                            var segment=CheckChunk(decoded,segments.Count,cancel,out var clean);
                            if(catalog!=null)segment.Match(catalog[segments.Count]);
                            segments.Add(segment);
                            stage.Append(clean);
                        }
                        Require(r.TokenType==JsonToken.EndArray,"分段列表不完整");
                    }
                    else throw new InvalidDataException("录像字段不支持或重复");
                }
                Require(r.TokenType==JsonToken.EndObject && !r.Read() && meta!=null && segments!=null && segments.Count==catalog.Count,"录像分段不完整");
                for(int i=0;i<segments.Count;i++)segments[i].Match(catalog[i]);
                string json=Text(meta);
                Require(Utf8.GetByteCount(json)<=MaxRaw,"录像目录过大");
                File.WriteAllText(Path.Combine(stage.Folder,"meta.json"),json,Utf8);
                // UI hint only. Never retain the original path or include this in an export.
                string name=Path.GetFileNameWithoutExtension(file);
                string mode=(string)meta["mode"]=="lan"?"联机":(string)meta["mode"]=="offline"?"单机":"Unity";
                int seconds=(int)Math.Floor(Time(meta["duration"])+.00001);
                File.WriteAllText(Path.Combine(stage.Folder,"title.txt"),$"{mode}   {seconds/60:D2}:{seconds%60:D2}   {name}",Utf8);
                cancel.ThrowIfCancellationRequested();
                return stage;
            }
            catch {stage.Dispose();throw;}
        }
        internal static string ReadLocal(string path)
        {
            using var fs=File.OpenRead(path);
            Require(fs.Length>0 && fs.Length<=MaxRaw,"录像文件段为空或过大");
            using var reader=new StreamReader(fs,Utf8);
            return reader.ReadToEnd();
        }
        internal static void Export(string folder,string file,CancellationToken cancel,Action<string> progress)
        {
            cancel.ThrowIfCancellationRequested();
            file=ExternalPath(file);
            Require(!File.Exists(file) && string.Equals(Path.GetExtension(file),".arkreplay",StringComparison.OrdinalIgnoreCase),"请选择未占用的 .arkreplay 文件名");
            var meta=Parse(ReadLocal(Path.Combine(folder,"meta.json")));
            var catalog=CheckMeta(meta);
            string temp=ExternalPath(Path.Combine(Path.GetDirectoryName(file)??"",".replay-"+Guid.NewGuid().ToString("N")+".tmp"));
            long total=0;
            using var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            try
            {
                using(var writer=new StreamWriter(output,Utf8,65536,true))
                using(var json=new JsonTextWriter(writer))
                {
                    json.WriteStartObject();
                    json.WritePropertyName("meta");meta.WriteTo(json);
                    json.WritePropertyName("chunks");json.WriteStartArray();
                    for(int i=0;i<catalog.Count;i++)
                    {
                        cancel.ThrowIfCancellationRequested();
                        progress?.Invoke($"正在导出第 {i+1} / {catalog.Count} 段");
                        var text=ReadLocal(Path.Combine(folder,"chunk-"+i+".json"));
                        CheckChunk(text,i,cancel,out var clean).Match(catalog[i]);
                        var bytes=Utf8.GetBytes(clean);
                        total+=bytes.Length;
                        Require(total<=MaxTotal && bytes.Length<=MaxRaw,"录像解压数据超限");
                        using var packed=new MemoryStream();
                        using(var gzip=new GZipStream(packed,CompressionLevel.Fastest,true))gzip.Write(bytes,0,bytes.Length);
                        Require(packed.Length<=MaxData,"压缩分段超过 16 MiB");
                        json.WriteStartObject();
                        json.WritePropertyName("gzip");json.WriteValue(true);
                        json.WritePropertyName("data");json.WriteValue(packed.ToArray());
                        json.WriteEndObject();json.Flush();
                        Require(output.Length<=MaxFile,"录像超出 256 MiB");
                    }
                    json.WriteEndArray();json.WriteEndObject();
                }
                Require(output.Length<=MaxFile,"录像超出 256 MiB");
                output.Close();
                cancel.ThrowIfCancellationRequested();
                File.Move(temp,file);
            }
            finally {output.Dispose();if(File.Exists(temp))File.Delete(temp);}
        }
    }
}

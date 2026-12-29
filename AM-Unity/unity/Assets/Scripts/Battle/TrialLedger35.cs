#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class TrialWarning35
    {
        public string type;
        public float x,z,r,length,dx,dz,until;
        public int count,max;
    }
    [Serializable] public sealed class TrialProof35
    {
        public string code,attempt;
        public int points;
        public TrialWarning35[] markers;
    }
    public partial class Snapshot { public TrialProof35 contract35; }

    [Serializable] internal sealed class Clause35
    {
        public int slot,route;
        public string id,label,tag,rule;
        public string[] levels;
    }
    [Serializable] internal sealed class TrialBook35
    {
        public string id,title,en,boss,stage,group;
        public Clause35[] contracts;
        public string[] presets;
        internal Clause35 Get(int slot,int value)
        {
            int route=value<0?-1:1;
            foreach(var c in contracts)if(c.slot==slot && c.route==route)return c;
            throw new InvalidDataException("合约资料不完整");
        }
    }
    [Serializable] internal sealed class TrialSprite35
    {
        public string key;
        public int x,y,ox,oy,w,h;
        public float advance;
    }
    [Serializable] internal sealed class TrialAtlas35 : IDisposable
    {
        public TrialBook35[] trials;
        public TrialSprite35[] sprites;
        public string[] operators;
        [NonSerialized] internal Texture2D atlas;
        [NonSerialized] Dictionary<string,TrialSprite35> index;
        static string Asset(string file) => Path.Combine(Application.streamingAssetsPath,"Trial35",file);
        internal static TrialAtlas35 Load()
        {
            var a=JsonUtility.FromJson<TrialAtlas35>(File.ReadAllText(Asset("Contracts.json")));
            if(a?.trials?.Length!=2 || a.trials[0].id!="T" || a.trials[1].id!="D")throw new InvalidDataException("行动资料不完整");
            foreach(var t in a.trials)
            {
                if(t.contracts?.Length!=14 || t.presets?.Length!=4)throw new InvalidDataException("合约配置不完整");
                for(int i=0;i<12;i++)
                {
                    if(t.Get(i,1).levels?.Length!=(i==3?2:3) || i>=10 && t.Get(i,-1).levels?.Length!=3)
                        throw new InvalidDataException("合约等级缺失");
                }
                for(int i=0;i<4;i++)
                    if(!Contract35.Try(t.presets[i],t.id=="D",out var v)||Contract35.Sum(v)!=new[]{8,18,26,35}[i])
                        throw new InvalidDataException("推荐合约版本不符");
            }
            a.index=new Dictionary<string,TrialSprite35>(a.sprites.Length);
            foreach(var s in a.sprites)a.index.Add(s.key,s);
            a.atlas=Read("Atlas.png"); return a;
        }
        internal static Texture2D Read(string name)
        {
            var data=File.ReadAllBytes(Asset(name));
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
            try
            {
                if(!ImageConversion.LoadImage(tex,data,true))throw new InvalidDataException("无法读取战报图片");
                tex.name=name;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
                return tex;
            }
            catch{UnityEngine.Object.Destroy(tex);throw;}
        }
        public void Dispose(){if(atlas!=null)UnityEngine.Object.Destroy(atlas);atlas=null;}
        internal TrialSprite35 this[string key]=>index[key];
        internal Rect UV(TrialSprite35 r)=>new Rect((float)r.x/atlas.width,1-(float)(r.y+r.h*2)/atlas.height,
            2f*r.w/atlas.width,2f*r.h/atlas.height);
        internal void Icon(string key,Rect rect)
        {
            if(Event.current.type==EventType.Repaint)GUI.DrawTextureWithTexCoords(rect,atlas,UV(index[key]));
        }
    }

    internal static class Contract35
    {
        internal static int Sum(int[] a,int start=0,int count=12)
        {
            int score=0;for(int i=0;i<count;i++)score+=Math.Abs(a[start+i]);return score;
        }
        internal static string Code(bool duke,int[] a)
        {
            var letters=new char[12];
            for(int i=0;i<12;i++)letters[i]=(char)(a[i]<0?'A'-a[i]-1:'0'+a[i]);
            return (duke?"CC35-D-":"CC35-T-")+new string(letters);
        }
        internal static bool Try(string code,bool duke,out int[] a)
        {
            a=null;
            if(code==null||code.Length!=19||!code.StartsWith(duke?"CC35-D-":"CC35-T-",StringComparison.Ordinal))return false;
            var v=new int[12];
            for(int i=0;i<12;i++)
            {
                char c=code[i+7];
                if(c>='0'&&c<=(i==3?'2':'3'))v[i]=c-'0';
                else if(i>=10&&c>='A'&&c<='C')v[i]='A'-c-1;
                else return false;
            }
            a=v;return true;
        }
    }

    // Captured exactly once from the authoritative final row. The menu and subsequent matches
    // have no references to the chosen levels, K/D or economy once this receipt is sealed.
    internal sealed class TrialReport35
    {
        internal readonly string code,attempt,player,hero,id;
        internal readonly bool win;
        internal readonly int score,kills,deaths,cs,gold,seconds,level;
        internal readonly int[] values;
        TrialReport35(TrialProof35 proof,int[] plan,Unit row,bool cleared,string alias,string name,int wealth,float clock)
        {
            code=proof.code;id=code.Substring(5,1);attempt=proof.attempt;
            win=cleared;score=proof.points;values=plan;
            player=alias;hero=name;level=row.level;kills=row.kills;deaths=row.deaths;cs=row.cs;
            gold=wealth;seconds=Mathf.FloorToInt(clock);
        }
        internal static TrialReport35 Seal(MatchOptions options,Snapshot view,string attempt,bool local,
            Func<Unit,int> value,Func<string,string> name,string alias)
        {
            var proof=view?.contract35;
            if(!local || proof==null || options==null || !options.trial || options.training || options.hexMode ||
               options.team!="A" || (view.winner!="A"&&view.winner!="E") || string.IsNullOrEmpty(attempt) ||
               view.trialMatch29!=attempt || proof.attempt!=attempt || options.trialCode35!=proof.code ||
               !Contract35.Try(proof.code,options.dukeTrial,out var plan) || Contract35.Sum(plan)!=proof.points ||
               !string.IsNullOrEmpty(view.theresisTrial?.invalidated) || view.roster==null || view.roster.Length!=2 ||
               float.IsNaN(view.time)||float.IsInfinity(view.time)||view.time<0)return null;
            bool win=TrialProgress29.Award(options,view,attempt,local)!=null;
            if(win!=(view.winner=="A"))return null;
            var row=Array.Find(view.roster,u=>u!=null&&u.id=="local"&&u.team=="A");
            var opponent=Array.Find(view.roster,u=>u!=null&&u.id=="rival"&&u.team=="E");
            if(row==null||opponent==null||row.level<1||row.level>18||row.kills<0||row.deaths<0||row.cs<0)return null;
            string operatorName=name(options.hero);
            if(string.IsNullOrWhiteSpace(operatorName))return null;
            return new TrialReport35(proof,plan,row,win,LanClient.RoomAlias(alias,row.name),operatorName,value(row),view.time);
        }
        internal string Timer=>(seconds/60).ToString("D2",CultureInfo.InvariantCulture)+":"+(seconds%60).ToString("D2",CultureInfo.InvariantCulture);
        internal string Amount=>gold.ToString("N0",CultureInfo.InvariantCulture);
        internal string RankKey=>!win?"-1":score==35?"35":score>=18?"18":score==0?"0":"1";
        internal string Title=>id=="D"?"赤宴行动":"折冠行动";
    }
}
#endif

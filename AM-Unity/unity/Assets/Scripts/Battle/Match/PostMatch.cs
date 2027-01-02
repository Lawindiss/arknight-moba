#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Only a terminal local frame may open this screen. Trial receipts,
        // rematches, network rooms and old replays keep their own exit path.
        sealed class Result259
        {
            internal PostMatchReport257 report;
            internal PostMatchPlayer257[] rows;
            internal Unit[] roster;
            internal string[] names;
            internal readonly int[] gold=new int[2], kills=new int[2];
            internal readonly int[,] average=new int[2,5];
            internal int pick, self, tab, metric, theme;
            internal bool rules,legacy;
            internal bool Duel => rows.Length==2;
            internal bool Won => rows[self].team==report.winner;
            internal int Count => rows.Length/2;
        }
        Result259 result259;
        Texture2D crests259;
        static readonly string[] postGrades259={"—","D","C","C+","B−","B","B+","A−","A","A+","S−","S","S+"};
        static readonly string[] postTabs259={"战绩总览","数据对比","评分明细"};
        static readonly string[] postMetrics259={"干员伤害","承受伤害","建筑伤害","首领伤害","治疗","护盾","控制","经济"};
        static readonly string[] postAxes259={"输出","协作","生存","推进","发育"};
        static readonly string[] postDuel259={"输出","交锋","生存","推进","发育"};
        static readonly Color postPaper259=new Color32(239,245,249,255),postSoft259=new Color32(169,191,205,255),
            postSky259=new Color32(107,214,250,255),postRed259=new Color32(248,147,127,255),
            postLine259=new Color32(86,120,140,115),postInk259=new Color32(7,16,25,255);
        static readonly Color[] postTints259={new Color32(246,204,131,255),new Color32(82,219,246,255),new Color32(252,147,69,255)};
        static string PostValue259(int x) => x.ToString("N0",CultureInfo.InvariantCulture);
        static string PostScore259(PostMatchPlayer257 p) => p.score10<0?"—":(p.score10*.1f).ToString("F1",CultureInfo.InvariantCulture);
        static string PostRole259(string role)
        {
            switch(role)
            {
                case "top":return "上路"; case "jungle":return "打野";case "mid":return "中路";
                case "bot":return "下路";case "support":return "辅助";case "duel":return "单挑";
                default:return "游走";
            }
        }
        static string Reason259(PostMatchPlayer257 p) => p.why=="short"?"对局不足 3 分钟":p.why=="inactive"?"有效贡献不足":"未评级";
        static int PostMetric259(PostMatchPlayer257 p,int id)
        {
            switch(id)
            {
                case 0:return p.damage;case 1:return p.taken;case 2:return p.building;
                case 3:return p.epic;case 4:return p.heals;case 5:return p.shields;case 6:return p.control;
                default:return p.worth;
            }
        }
        static int RoleOrder259(string role)
        {
            switch(role){case "top":return 0;case "jungle":return 1;case "mid":return 2;case "bot":return 3;case "support":return 4;default:return 5;}
        }
        Texture2D matchCity259;
        void ResetMatch259()
        {
            matchCity259=null;
            result259=null;
            if(crests259!=null && crests259!=Texture2D.whiteTexture)Destroy(crests259);
            crests259=null;
        }
        void CaptureMatch259(Snapshot view)
        {
            var report=view?.post257;
            if(result259!=null || !string.IsNullOrEmpty(view?.contract35?.code) || report?.schema!=1 || report.players==null ||
                options.trial || options.dukeTrial || localMatch==null || room!=null || nativeRoom!=null ||
                playingReplay!=null || connected || !string.IsNullOrEmpty(token) ||
                view.winner!=report.winner || (view.winner!="A" && view.winner!="E"))return;
            bool duel=report.mode=="duel" || report.mode=="hexDuel";
            if(!duel && report.mode!="standard" && report.mode!="hex")return;
            int n=duel?2:10;
            if(report.players.Length!=n || view.roster?.Length!=n)return;
            var self=Array.Find(report.players,p=>p?.id=="local");
            if(self==null || (self.team!="A" && self.team!="E"))return;
            var used=new HashSet<string>();
            var d=new Result259{report=report,rows=new PostMatchPlayer257[n],roster=new Unit[n],names=new string[n]};
            var order=new List<PostMatchPlayer257>(n);
            foreach(var p in report.players)
            {
                if(p==null || string.IsNullOrEmpty(p.id) || string.IsNullOrEmpty(p.hero) ||
                    (p.team!="A" && p.team!="E") || !used.Add(p.id) || p.points?.Length!=5 || p.weights?.Length!=5 ||
                    p.score10 < -1 || p.score10>100 || Array.IndexOf(postGrades259,p.grade)<0)return;
                int w=0;
                for(int k=0;k<5;k++){if(p.points[k]<0||p.points[k]>100||p.weights[k]<0)return;w+=p.weights[k];}
                if(w!=100)return;
                int pos=order.Count;
                int rank=RoleOrder259(p.role)+(self.team==p.team?0:10);
                while(pos>0 && RoleOrder259(order[pos-1].role)+(order[pos-1].team==self.team?0:10)>rank)pos--;
                order.Insert(pos,p);
            }
            for(int i=0;i<n;i++)
            {
                var p=order[i];int side=i/d.Count;
                if((p.team==self.team)!=(side==0))return;
                var u=Array.Find(view.roster,x=>x?.id==p.id && x.team==p.team);
                if(u==null)return;
                d.roster[i]=u;d.names[i]=ScoreOperatorName(p.hero);d.rows[i]=p;
                d.gold[side]+=p.worth;d.kills[side]+=p.kills;
                for(int k=0;k<5;k++)d.average[side,k]+=p.points[k];
                if(p==self)d.pick=d.self=i;
            }
            matchCity259=Resources.Load<Texture2D>("FrontEnd/DeploymentCity");
            result259=d;
            Debug.Log("PC259 score sealed mode="+report.mode+" rows="+n+" score10="+self.score10+" seconds="+report.seconds);
        }
        void PrepareCrests259()
        {
            if(crests259!=null)return;
            var file=Path.Combine(Application.streamingAssetsPath,"MatchCrests259.png");
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(file),true)||tex.width!=3520||tex.height!=1352)
                    throw new InvalidDataException("Crest atlas");
                tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
                crests259=tex;
            }
            catch(Exception e)
            {
                Destroy(tex);
                Debug.LogWarning("PC259 using letter grades: "+e.Message);
                crests259=Texture2D.whiteTexture;
            }
        }
        void Sheet259(Rect dst,float x,float y,float w,float h,Color tint)
        {
            var old=GUI.color;
            GUI.color=old*tint;
            GUI.DrawTextureWithTexCoords(dst,crests259,new Rect((x+.5f)/3520,1-(y+h-.5f)/1352,(w-1)/3520,(h-1)/1352));
            GUI.color=old;
        }
        static void Band259(float x,float y,float w,float h,Color color) => DeployFill(new Rect(x,y,w,h),color);
        void Say259(float x,float y,float w,float h,string text,int size,Color tint,bool bold=false,TextAnchor align=TextAnchor.MiddleCenter)
            => Word35(new Rect(x,y,w,h),text,size,tint,bold,align);
        void Left259(float x,float y,float w,float h,string text,int size,Color tint,bool bold=false)
            => Say259(x,y,w,h,text,size,tint,bold,TextAnchor.MiddleLeft);
        static void Rail259(float x,float y,float w,float h,Color c)
        {
            Band259(x,y,w,1,c);Band259(x,y+h-1,w,1,c);
            Band259(x,y,1,h,c);Band259(x+w-1,y,1,h,c);
        }
        static Vector2 Axis259(Vector2 v,int k,float length)
        {
            float a=k*2*Mathf.PI/5;
            return v+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*length;
        }
        void Radar259(Result259 d,PostMatchPlayer257 p,Color accent)
        {
            var v=new Vector2(265,637);
            var labels=d.Duel?postDuel259:postAxes259;
            for(int k=0;k<5;k++)
            {
                int j=(k+1)%5;
                TerminalLine(v,Axis259(v,k,85),1,postLine259);
                for(int h=1;h<=5;h++) TerminalLine(Axis259(v,k,h*17),Axis259(v,j,h*17),1,postLine259);
                if(!d.Duel)
                {
                    int side=d.pick/d.Count;
                    var a=Axis259(v,k,d.average[side,k]*.85f/d.Count);
                    var b=Axis259(v,j,d.average[side,j]*.85f/d.Count);
                    for(int f=0;f<12;f+=2)TerminalLine(Vector2.Lerp(a,b,f/12f),Vector2.Lerp(a,b,(f+1)/12f),1.5f,postSky259);
                }
                var start=Axis259(v,k,p.points[k]*.85f);
                var end=Axis259(v,j,p.points[j]*.85f);
                TerminalLine(start,end,2.6f,accent);
                Band259(start.x-2.5f,start.y-2.5f,5,5,accent);
                var at=Axis259(v,k,k==0?105:126);
                Say259(at.x-58,at.y-14,116,27,labels[k]+" "+p.points[k],16,postPaper259,true);
            }
            Say259(103,749,324,26,d.Duel?"实线   所选干员":"实线   所选干员      虚线   队伍平均",15,postSoft259);
        }
        void Portrait259(PostMatchPlayer257 p,float x,float y,float side,Color edge)
        {
            Rect r=new Rect(x,y,side,side);
            Band259(x,y,side,side,postInk259);
            var tex=media?.VisibleIcon(p.hero);
            if(tex!=null)GUI.DrawTexture(r,tex,ScaleMode.ScaleAndCrop);
            Rail259(x,y,side,side,edge);
            Band259(x+side-19,y+side-17,19,17,postInk259);
            Say259(x+side-19,y+side-17,19,17,p.level.ToString(),12,postPaper259,true);
        }
        string hint259;
        void Gear259(Unit u,float x,float y,float side)
        {
            int n=Mathf.Max(6,u.items?.Length??0);
            float size=(6*(side+5))/n-5;
            for(int j=0;j<n;j++)
            {
                var box=new Rect(x+(size+5)*j,y+(side-size)*.5f,size,size);
                DeployFill(box,new Color(0,0,0,.32f));
                string key=j<(u.items?.Length??0)?u.items[j]:null;
                bool hover=!string.IsNullOrEmpty(key)&&box.Contains(Event.current.mousePosition);
                if(!string.IsNullOrEmpty(key))
                {
                    var icon=media?.VisibleIcon(key);
                    if(icon!=null)GUI.DrawTexture(box,icon,ScaleMode.ScaleToFit);
                    if(hover || icon==null)
                    {
                        var info=Item127(key);
                        if(!string.IsNullOrEmpty(info?.name))
                        {
                            if(hover)hint259=info.name;
                            if(icon==null)Word35(box,info.name.Substring(0,1),16,postPaper259,true,TextAnchor.MiddleCenter);
                        }
                    }
                }
                Rail259(box.x,box.y,size,size,hover?postSky259:postLine259);
            }
        }
        void Profile259(Result259 d,Color accent)
        {
            var p=d.rows[d.pick];
            Band259(77,137,380,702,new Color32(8,22,34,243));Rail259(77,137,380,702,accent);
            Portrait259(p,99,154,67,accent);
            Left259(182,151,262,44,d.names[d.pick]+(d.self==d.pick?"  ·  我":""),23,postPaper259,true);
            Left259(183,191,260,25,PostRole259(p.role)+"    /    "+(d.pick<d.Count?"我方":"敌方"),16,postSoft259);
            Band259(106,235,319,1,postLine259);
            int id=Array.IndexOf(postGrades259,p.grade);
            if(id>0&&id<10 && (p.award=="MVP"||p.award=="SVP"))id+=p.award=="MVP"?12:21;
            if(crests259!=Texture2D.whiteTexture)Sheet259(new Rect(90,243,354,233),440*(id%8),290*(id/8),440,290,Color.white);
            else Say259(82,250,365,145,p.grade,84,accent,true);
            Say259(126,392,282,51,p.score10<0?"未评级":PostScore259(p),36,postPaper259,true);
            string who=p.score10<0?Reason259(p):d.Duel?"个人表现":(d.pick<d.Count?"我方":"敌方")+"第 "+p.rank+" 名";
            if(!string.IsNullOrEmpty(p.award))who=p.award+"    "+who;
            Say259(88,444,356,33,who,18,accent,true);
            Say259(88,488,356,34,(p.participation<0?"交锋 "+(p.kills+p.deaths):"参团 "+p.participation+"%")+
                "     击杀贡献 "+(p.kills+p.assists),16,postSoft259);
            Radar259(d,p,accent);
            if(Key35(new Rect(106,784,320,41),d.tab==2?"返回战绩总览   ‹":"查看评分明细   ›",
                new Color32(21,37,49,249),accent,18,UiCue.Select))d.tab=d.tab==2?0:2;
            Rail259(106,784,320,41,accent);
        }
        void Mark259(PostMatchPlayer257 p,float y,float x)
        {
            if(!string.IsNullOrEmpty(p.award))
            {
                var color=p.award=="MVP"?postTints259[0]:(Color)new Color32(168,218,255,255);
                Band259(x,y-12,57,24,color);
                Say259(x,y-13,57,26,p.award,16,postInk259,true);
            }
            var tone=p.score10>=85?postTints259[0]:p.score10>=65?postSky259:postPaper259;
            Say259(x+61,y-19,58,38,PostScore259(p),22,tone,true);
            Say259(x+118,y-19,49,38,p.score10<0?"未评":p.grade,17,p.score10<0?postSoft259:tone,true);
        }
        void Team259(Result259 d,int group,Color accent)
        {
            int n=d.Count;
            float y=189+group*325;
            Color edge=group==0?postSky259:postRed259;
            bool won=d.Won==(group==0);
            Band259(484,y,1038,43,group==0?new Color32(22,59,78,245):new Color32(73,43,45,249));
            Left259(506,y,126,43,(group==0?"我方":"敌方")+"  /  "+(won?"胜":"负"),18,edge,true);
            Left259(618,y,123,43,PostValue259(d.gold[group])+" G",14,postPaper259,true);
            if(d.tab==0)
            {
                Say259(715,y,161,43,"击杀 / 阵亡 / 助攻",15,postPaper259);
                Say259(882,y,71,43,"补刀",16,postPaper259);
                Say259(959,y,110,43,"总经济",16,postPaper259);
                Say259(1083,y,215,43,"装备",16,postPaper259);
                Say259(1371,y,135,43,"评分",16,postPaper259);
            }
            else
            {
                for(int k=0;k<8;k++)
                {
                    var r=new Rect(716+100*k,y+3,99,37);
                    if(Key35(r,postMetrics259[k],d.metric==k?postInk259:Color.clear,
                        d.metric==k?accent:postPaper259,15,UiCue.Select))d.metric=k;
                }
            }
            float step=282f/n;
            for(int j=0;j<n;j++)
            {
                int i=group*n+j;
                var p=d.rows[i];
                var bounds=new Rect(484,y+43+j*step,1038,step);
                float cy=bounds.center.y;
                bool mine=d.self==i,selected=d.pick==i,hot=bounds.Contains(Event.current.mousePosition);
                Color fill=selected?Color.Lerp(postInk259,accent,.14f):hot?new Color32(33,55,71,254):
                    j%2==0?new Color32(10,22,33,226):new Color32(15,29,42,224);
                DeployFill(bounds,fill);
                Band259(484,bounds.yMax-1,1038,1,postLine259);
                if(selected){Rail259(484,bounds.y,1038,step,accent);Band259(484,bounds.y,4,step,accent);}
                float square=d.Duel?63:44;
                Portrait259(p,503,cy-square/2,square,selected?accent:postLine259);
                float x=513+square;
                Left259(x,cy-26,711-x,27,d.names[i],d.names[i].Length>=7?15:17,mine?accent:postPaper259,true);
                Left259(x,cy+1,711-x,23,PostRole259(p.role)+(mine?"   /   我":""),14,mine?accent:postSoft259);
                if(d.tab==0)
                {
                    Say259(716,cy-19,158,38,p.kills+"   /   "+p.deaths+"   /   "+p.assists,19,postPaper259,true);
                    Say259(882,cy-19,71,38,p.cs.ToString(),18,postPaper259,true);
                    Say259(955,cy-19,112,38,PostValue259(p.worth),18,accent,true);
                    Gear259(d.roster[i],1081,cy-16,32);
                    Mark259(p,cy,1352);
                    if(d.Duel)
                    {
                        Left259(506,cy-98,450,35,"对干员伤害   "+PostValue259(p.damage)+"     /     承伤   "+PostValue259(p.taken),19,edge,true);
                        Left259(506,cy+58,970,32,"建筑伤害  "+PostValue259(p.building)+"        治疗  "+PostValue259(p.heals)+
                            "        护盾  "+PostValue259(p.shields)+"        控制  "+p.control+" 次        持有  "+PostValue259(p.gold)+" G",17,postSoft259);
                    }
                }
                else
                {
                    for(int k=0;k<8;k++)
                    {
                        int val=PostMetric259(p,k),peak=1;
                        foreach(var row in d.rows)peak=Math.Max(peak,PostMetric259(row,k));
                        float at=716+k*100;
                        Say259(at,cy-22,100,31,PostValue259(val),val>999999?15:17,k==d.metric?accent:postPaper259,true);
                        Band259(at+11,cy+13,78,4,postLine259);
                        if(val>0)Band259(at+11,cy+13,78f*val/peak,4,k==d.metric?accent:edge);
                    }
                    if(d.Duel)
                    {
                        float total=PostMetric259(d.rows[0],d.metric)+PostMetric259(d.rows[1],d.metric);
                        float ratio=total>0?PostMetric259(p,d.metric)/total:0;
                        Left259(508,cy+61,400,30,postMetrics259[d.metric]+"     "+(ratio*100).ToString("F1")+"%",17,edge,true);
                        Band259(742,cy+72,721,10,postLine259);
                        if(ratio>0)Band259(742,cy+72,721*ratio,10,edge);
                    }
                }
                if(GUI.Button(bounds,GUIContent.none,GUIStyle.none)){d.pick=i;UiSound(UiCue.Select);}
            }
        }
        void Detail259(Result259 d,Color accent)
        {
            var p=d.rows[d.pick];
            Left259(521,209,540,41,d.names[d.pick]+"    /    "+PostRole259(p.role),25,postPaper259,true);
            Say259(1103,208,374,42,p.score10<0?Reason259(p):"综合评分   "+PostScore259(p)+"    "+p.grade,22,accent,true,TextAnchor.MiddleRight);
            var labels=d.Duel?postDuel259:postAxes259;
            Left259(524,268,110,37,"维度",16,postSoft259);
            Left259(665,268,400,37,"表现分  /  100",16,postSoft259);
            Say259(1117,268,104,37,"得分",16,postSoft259);
            Say259(1233,268,121,37,"分路权重",16,postSoft259);
            Say259(1367,268,124,37,"加权得分",16,postSoft259);
            for(int k=0;k<5;k++)
            {
                float y=305+66*k;
                Band259(513,y,975,1,postLine259);
                Left259(524,y,125,65,labels[k],19,postPaper259,true);
                Band259(665,y+27,413,10,postLine259);
                if(p.points[k]>0)Band259(665,y+27,4.13f*p.points[k],10,k%2==0?accent:postSky259);
                Say259(1117,y,104,65,p.points[k].ToString(),21,postPaper259,true);
                Say259(1233,y,121,65,p.weights[k]+"%",19,postSoft259);
                Say259(1367,y,124,65,(p.weights[k]*p.points[k]*.01f).ToString("F2"),21,accent,true);
            }
            Band259(514,650,975,1,postLine259);
            Left259(523,662,924,43,"以五项加权得分之和除以 10，保留一位小数。"+(p.score10<0?"本场仅展示表现，未参与排名。":""),17,postSoft259);
            Left259(523,721,420,38,"携带装备    /    总经济  "+PostValue259(p.worth)+" G",17,postPaper259,true);
            Gear259(d.roster[d.pick],522,763,46);
            if(Key35(new Rect(1122,758,167,47),"上一位",postInk259,postPaper259,17))d.pick=(d.pick+d.rows.Length-1)%d.rows.Length;
            if(Key35(new Rect(1305,758,167,47),"下一位",postInk259,postPaper259,17))d.pick=(d.pick+1)%d.rows.Length;
        }
        void Rules259(Result259 d,Color accent)
        {
            Band259(0,0,1600,900,new Color(.01f,.025f,.04f,.83f));
            Band259(284,140,1032,618,new Color32(13,29,42,255));
            Rail259(284,140,1032,618,accent);
            Left259(328,168,884,63,"评分规则    /    "+PostRole259(d.rows[d.pick].role),31,accent,true);
            string[] heads={"评分方式","输出和协作","生存与推进","发育与有效贡献","未评级","队内称号"};
            string[] text={
                "五项表现各按百分制计算，按分路加权求和后除以 10。胜负只影响称号。",
                d.Duel?"单挑以交锋替代协作，结合击杀、阵亡与控制次数。":"输出看对干员伤害。协作综合参团、治疗、护盾及控制，辅助更看重支援。",
                "生存结合承伤与阵亡频率。推进计入建筑伤害和 35% 的首领伤害。",
                "经济与补刀按分路折算。有效贡献偏低时，生存和发育两项也会折减。",
                "对局不足 3 分钟或每分钟有效贡献低于 20 时，不计评分，保留战绩。",
                d.Duel?"单挑保留个人评分，不颁发 MVP、SVP。":"胜方第 1 名获 MVP，败方第 1 名获 SVP。同分并列，未评级者不参与排名。"
            };
            for(int k=0;k<heads.Length;k++)
            {
                float y=251+66*k;
                Band259(327,y,946,1,postLine259);
                Left259(333,y,173,64,heads[k],18,accent,true);
                Word35(new Rect(517,y+3,745,59),text[k],18,postPaper259,false,TextAnchor.MiddleLeft,true);
            }
            if(Key35(new Rect(1080,682,191,49),"关闭    Esc",accent,postInk259,19,UiCue.Back))d.rules=false;
        }
        void DrawMatch259()
        {
            if(lobbyFolder!=null)PumpLobbySmokeInput();
            var d=result259;
            var ev=Event.current;
            if(ev.type==EventType.KeyDown)
            {
                if(ev.keyCode==KeyCode.Escape && d.rules){d.rules=false;UiSound(UiCue.Back);ev.Use();return;}
                if(!d.rules)
                {
                    bool used=true;
                    switch(ev.keyCode)
                    {
                        case KeyCode.UpArrow:d.pick=(d.pick+d.rows.Length-1)%d.rows.Length;break;
                        case KeyCode.DownArrow:d.pick=(d.pick+1)%d.rows.Length;break;
                        case KeyCode.LeftArrow:d.tab=(d.tab+2)%3;break;
                        case KeyCode.RightArrow:d.tab=(d.tab+1)%3;break;
                        default:used=false;break;
                    }
                    if(used){ev.Use();UiSound(UiCue.Select);}
                }
            }
            PrepareCrests259();
            var accent=postTints259[d.theme];
            var tone=d.Won?new Color32(255,226,178,255):new Color32(247,153,132,255);
            if(matchCity259!=null)GUI.DrawTexture(new Rect(0,0,1600,900),matchCity259,ScaleMode.ScaleAndCrop);
            Band259(0,0,1600,900,DarkLayout?new Color32(3,11,21,236):LayoutCanvas);
            Band259(0,0,1600,128,PanelNavy);
            Band259(0,128,1600,3,DarkLayout?PanelCyan:accent);
            Band259(0,841,1600,59,PanelNavy);
            Band259(0,0,1600,128,new Color(accent.r,accent.g,accent.b,.046f));
            if(crests259!=Texture2D.whiteTexture)
                Sheet259(new Rect(506,3,588,128),d.Won?0:800,1160,800,192,Color.white);
            Say259(661,19,278,70,d.Won?"胜 利":"失 败",51,tone,true);
            Say259(648,80,304,31,d.Won?"V I C T O R Y":"D E F E A T",15,tone,true);
            Left259(78,28,382,45,"◇   作战结算",27,postPaper259,true);
            string mode=d.report.mode=="hex"?"海克斯 5V5":d.report.mode=="hexDuel"?"海克斯 1V1":d.Duel?"单挑 1V1":"常规 5V5";
            Left259(84,73,391,32,mode+"     /     "+(d.report.seconds/60).ToString("00")+":"+(d.report.seconds%60).ToString("00"),17,postSoft259);
            for(int g=0;g<2;g++)
            {
                var c=g==0?postSky259:postRed259;
                Say259(501+g*478,22,120,59,d.kills[g].ToString(),40,c,true);
                Say259(501+g*478,77,120,26,g==0?"我方击杀":"敌方击杀",15,c,true);
            }
            bool before=GUI.enabled;
            GUI.enabled=!d.rules;
            if(Key35(new Rect(1191,43,144,51),"详细战绩",postInk259,postPaper259,18,UiCue.Select))d.legacy=true;
            if(Key35(new Rect(1352,43,169,51),BattleReturnLabel,PanelOrange,Color.white,20,UiCue.Back))
            {GUI.enabled=before;ExitBattle();return;}
            hint259=null;
            Profile259(d,accent);
            Band259(484,137,1038,702,DarkLayout?new Color32(10,24,36,242):PanelNavy);
            Rail259(484,137,1038,702,postLine259);
            for(int i=0;i<3;i++)
            {
                if(Key35(new Rect(499+149*i,138,147,50),postTabs259[i],i==d.tab?new Color(1,1,1,.058f):Color.clear,
                    i==d.tab?accent:postSoft259,18,UiCue.Select))d.tab=i;
                if(i==d.tab)Band259(518+149*i,186,109,3,accent);
            }
            if(Key35(new Rect(1390,140,123,46),"定位自己",Color.clear,postPaper259,16,UiCue.Select))d.pick=d.self;
            if(d.tab==2)Detail259(d,accent);
            else{Team259(d,0,accent);Team259(d,1,accent);}
            Left259(80,847,555,42,hint259??"本局表现    /    仅供复盘，不影响奖励",16,hint259==null?postSoft259:accent);
            Say259(570,847,503,42,"↑ ↓   切换干员           ← →   切换视图",16,postSoft259);
            for(int i=0;i<3;i++)
            {
                var tile=new Rect(1230+39*i,850,36,36);
                if(Key35(tile,i==d.theme?"◈":"◆",Color.clear,postTints259[i],22,UiCue.Select))d.theme=i;
            }
            if(Key35(new Rect(1380,846,141,44),"评分规则   ?",Color.clear,accent,18,UiCue.Select))d.rules=true;
            GUI.enabled=before;
            if(d.rules)Rules259(d,accent);
        }
        bool ActiveMatch259 => result259!=null && localView?.winner==result259.report.winner &&
            localMatch!=null && room==null && nativeRoom==null && playingReplay==null && !options.trial;
        void ShowMatch259()
        {
            try{Canvas35(DrawMatch259);}
            catch(ExitGUIException){throw;}
            catch(Exception e){Debug.LogWarning("PC259 fallback scoreboard: "+e.Message);ResetMatch259();}
        }
    }
}
#endif

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Four17 is authored in world units. Offset is measured from the
        // origin (or contact point), before scaling the travel axis.
        [Serializable] sealed class FourSheet
        {
            public string hero,name;
            public int frames,cols,rows;
            public float w,h,cx,cy,length;
            [NonSerialized] public SkillLibrary.Clip clip;
        }
        [Serializable] sealed class FourBook { public FourSheet[] clips; }

        struct FourStroke
        {
            public CombatEvent source;
            public FourSheet sheet;
            public string portrait;
            public Vector2 anchor,axis;
            public float scale,lift,duration;
            public bool contact;
        }

        readonly FourStroke[] fourStrokes=new FourStroke[80];
        int fourCount,fourLast;
        FourBook fourBook;
        readonly Dictionary<string,FourSheet> fourSheets=new Dictionary<string,FourSheet>(64);
        readonly HashSet<string> fourReady=new HashSet<string>();

        internal static bool FourOperator(string hero) =>
            hero=="qiubai" || hero=="hellagur" || hero=="chongyue" || hero=="crownslayer";

        void PrepareFour(string hero,bool prime=false)
        {
            if(!FourOperator(hero) || !fourReady.Add(hero))return;
            if(hero=="qiubai")PrepareAutumn();
            else PrepareNative19(hero);
            if(fourBook==null)
            {
                var file=Resources.Load<TextAsset>("SkillFX/Four17/index");
                fourBook=JsonUtility.FromJson<FourBook>(file.text);
            }
            foreach(var row in fourBook.clips)
            {
                if(row.hero!=hero)continue;
                row.clip=new SkillLibrary.Clip{name="Four17/"+row.name};
                fourSheets.Add(row.name,row);
                if(hero=="qiubai" ? !NativeAutumn || row.name=="qiubai-mark" || row.name=="qiubai-blade"
                                    : !native19.ContainsKey(hero) || Retain19(row.name))
                    library.QueuePresentationClip(row.clip);
            }
            // Never prime during a replay seek, reconnect or first fog reveal.
            // Use one existing emitter and the real contact path. End before rendering.
            if(!prime || snapshot!=null || !camera || !AutumnEffects.PrimeEnabled)return;
            AutumnEffects bank;
            if(hero=="qiubai")bank=autumn;
            else if(!native19.TryGetValue(hero,out bank))return;
            if(bank==null || !bank.Available)return;
            var sample=new FourStroke{
                source=new CombatEvent{id=-1,type="hit",hero=hero,audioSlot=0},
                sheet=new FourSheet(),axis=Vector2.right,contact=true,duration=.21f,scale=1
            };
            bank.Begin();
            try
            {
                if(hero=="qiubai")DrawAutumn(sample,.04f);
                else DrawNative19(bank,sample,.04f);
            }
            finally {bank.End(true);}
        }

        Texture2D FourTexture(string name) =>
            fourSheets.TryGetValue(name,out var row)?SkillLibrary.Resolve(row.clip):null;

        void ResetFourFx()
        {
            Array.Clear(fourStrokes,0,fourCount);
            fourCount=fourLast=0;
            autumn?.End(true);
            foreach(var bank in native19.Values)bank.End(true);
            ResetFourFields();
        }

        // The engine may emit the dash, two different contacts and the
        // sheathing burst at the exact same time. Use the public event id,
        // never a (slot,time) key, and discard stale records on a seek.
        void SyncFourFx()
        {
            SyncFourFields();
            if(fourMists.Count!=0)PrepareFour("crownslayer");
            foreach(var host in fourHosts)PrepareFour(host.hero);
            if(fourMarks.Count>0)
                foreach(var unit in snapshot.units)
                    if(unit?.op250?.marks?.Length>0)PrepareFour(unit.hero);
            int kept=0;
            for(int i=0;i<fourCount;i++)
            {
                var stroke=fourStrokes[i];
                var e=stroke.source;
                if(snapshot.time-e.time>=stroke.duration || Visible(e.from)?.hero!=stroke.sheet.hero ||
                   (!string.IsNullOrEmpty(e.to) && Visible(e.to)==null))continue;
                fourStrokes[kept++]=stroke;
            }
            if(kept<fourCount)Array.Clear(fourStrokes,kept,fourCount-kept);
            fourCount=kept;
            int high=fourLast;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.id<=fourLast || e.time>snapshot.time+.0001f)continue;
                high=Mathf.Max(e.id,high);
                if(e.silent || snapshot.time-e.time>.84f || !FourOperator(e.hero))continue;
                bool hit=e.type=="hit",swing=e.type=="attack";
                if(hit && e.n<=0 || swing && (!e.attackLaunched188 || e.attack188Id<=0))continue;
                if(!hit && !swing && (string.IsNullOrEmpty(e.op250) || e.type!="skill" && e.type!="op250"))continue;
                if(snapshot.hexMode && !string.IsNullOrEmpty(e.hexProjectile206))continue;
                var owner=Visible(e.from);
                if(owner?.kind!="hero" || !owner.alive || owner.hero!=e.hero)continue;
                if(!string.IsNullOrEmpty(e.to) && Visible(e.to)==null)continue;
                if(swing && owner.attack188?.id==e.attack188Id && owner.attack188.phase=="cancelled")continue;
                var start=hit || swing?new Vector2(owner.x,owner.z):new Vector2(e.ox,e.oz);
                var end=hit || swing?new Vector2(e.x,e.z):new Vector2(e.tx,e.tz);
                float distance=Vector2.Distance(end,start);
                var axis=distance>.001f?(end-start)/distance:(owner.face<0?Vector2.left:Vector2.right);
                bool odd=(e.id&1)!=0;
                string part=null,portrait=null;
                float life=hit?.21f:swing || e.action=="slash"?.32f:Mathf.Clamp((e.duration>0?e.duration:.3f)+.19f,.39f,.84f);
                if(snapshot.time-e.time>=life)continue;
                bool path=false,atEnd=hit;
                float lift=0;
                if(hit)
                {
                    part=e.audioSlot<0?"contact":"impact";
                    lift=2.35f;
                }
                else if(swing)
                {
                    part=e.hero=="qiubai" && distance<=5?(odd?"closeA":"closeB"):(odd?"swingA":"swingB");
                    lift=2.32f;
                }
                else switch(e.hero)
                {
                    case "qiubai":
                        if(e.action=="sheath"){part="sheath";atEnd=true;}
                        else if(e.action=="snow"){part="final";atEnd=true;}
                        else if(e.slot==2){part="bloom";atEnd=true;}
                        else
                        {
                            path=true;part=e.slot==0?"thrust":"dash";
                            lift=e.slot==0?1.16f:.52f;
                            if(e.slot==1)portrait="qiubai-qiubai_01";
                        }
                        break;
                    case "hellagur":
                        if(e.slot==1)part=e.action=="block"?"block":"guard";
                        else
                        {
                            path=true;lift=1.38f;
                            part=e.slot==0?"dash":e.action=="slash"?((e.index&1)!=0?"slashA":"slashB"):"windup";
                        }
                        break;
                    case "chongyue":
                        if(e.action=="drop" || e.action=="slam"){part="slam";atEnd=true;break;}
                        portrait=e.slot==0?"chongyue-chyue_01":e.slot==1?"chongyue-chyue_02":"chongyue-chyue_03";
                        lift=1.85f;
                        if(e.action=="grab")portrait=null;
                        if(e.slot==0)
                        {
                            part="punch";atEnd=true;
                            var fist=new Vector2(e.dx,e.dz);
                            if(fist.sqrMagnitude>.001f)axis=fist.normalized;
                        }
                        else if(e.slot==1){part="lift";path=true;}
                        else if(e.slot==2){part="grab";path=true;}
                        else part=e.action=="finish"?"finish":"sealburst";
                        break;
                    case "crownslayer":
                        if(e.action=="land"){part="land";atEnd=true;}
                        else if(e.slot==2){part=e.action=="explode"?"explode":"smoke";atEnd=true;}
                        else if(e.slot==0 && e.action!="cut"){part="ready";portrait="crownslayer-crosly_01";}
                        else
                        {
                            part=e.slot==0?"cut":e.slot==1?"leap":"dash";
                            portrait=e.slot==1?"crownslayer-crosly_02":"crownslayer-crosly_03";
                            path=true;lift=1.34f;
                        }
                        break;
                }
                if(part==null)continue;
                PrepareFour(e.hero);
                if(!fourSheets.TryGetValue(e.hero+"-"+part,out var sheet))continue;
                float scale=1;
                if(swing)scale=Mathf.Clamp(distance,1.7f,e.hero=="qiubai"?12:8)/sheet.length;
                else if(path)scale=Mathf.Clamp(distance/sheet.length,.14f,2.4f);
                var stroke=new FourStroke{source=e,sheet=sheet,axis=axis,anchor=atEnd?end:start,
                    scale=scale,lift=lift,duration=life,contact=hit,portrait=portrait};
                if(fourCount==fourStrokes.Length)
                {
                    int victim=0;
                    while(victim<fourCount && !fourStrokes[victim].contact)victim++;
                    if(victim==fourCount && hit)continue;
                    fourStrokes[victim%fourCount]=stroke;
                }
                else fourStrokes[fourCount++]=stroke;
            }
            fourLast=high;
        }

        // The fallback HUD glint stays at full strength when an authored
        // impact is missing, for example on a replaced projectile.
        internal bool FourContactReady(int eventId)
        {
            for(int i=fourCount-1;i>=0;i--)
                if(fourStrokes[i].contact && fourStrokes[i].source.id==eventId)
                    return native19.ContainsKey(fourStrokes[i].sheet.hero) || (fourStrokes[i].sheet.hero=="qiubai" && NativeAutumn) || fourStrokes[i].sheet.clip.texture!=null;
            return false;
        }

        void DrawFourFx(float now)
        {
            autumn?.Begin();
            foreach(var bank in native19.Values)bank.Begin();
            DrawFourFields(now);
            for(int i=0;i<fourCount;i++)
            {
                var b=fourStrokes[i];
                var e=b.source;
                float t=(now-e.time)/b.duration;
                if(t<0 || t>=1)continue;
                var sheet=b.sheet;
                if(e.action=="sheath")DrawFourPaths(e.slashes,Mathf.Clamp01(2-2*t),true);
                var at=Ground(b.anchor+b.axis*(sheet.cx*b.scale));
                if(!OnScreen(at,Mathf.Max(sheet.w*b.scale,sheet.h)*.6f))continue;
                if(e.hero=="qiubai" && NativeAutumn){DrawAutumn(b,t);continue;}
                bool sourced=native19.TryGetValue(e.hero,out var native);
                if(b.portrait!=null)
                {
                    var decal=FourTexture(b.portrait);
                    if(decal)
                    {
                        float h=e.hero=="chongyue" && e.slot==2?10:e.hero=="qiubai"?8.5f:8;
                        var origin=Ground(new Vector2(e.ox,e.oz));
                        float opacity=.58f*Mathf.Clamp01((1-t)*2);
                        var cam=camera.transform;
                        float mirror=b.axis.x<0?-1:1;
                        if(sourced)
                        {
                            float age=t*b.duration;
                            Vector3 travel=new Vector3(b.axis.x,0,b.axis.y);
                            mirror=Vector3.Dot(travel,cam.right)<0?-1:1;
                            if(e.hero=="chongyue")
                            {
                                float time=age/(e.slot==2?.36f:.29f);
                                h=e.slot==2?8.9f:7.85f;
                                opacity=.84f*(1-Mathf.SmoothStep(0,1,(time-.33f)/.67f));
                                origin-=travel*(.87f+.68f*time);
                            }
                            else if(e.hero=="crownslayer")
                            {
                                // The provided smear moves along the visible displacement.
                                // Never keep a copy at the start of an invisible leap.
                                float time=age/(e.slot==1?Mathf.Max(.12f,e.duration):.245f);
                                h=5.84f;
                                opacity=.64f*(1-Mathf.SmoothStep(0,1,time));
                                if(e.slot==1 || e.slot==3)
                                    origin+=travel*(Mathf.Clamp01(time)*sheet.length*b.scale*.79f);
                            }
                        }
                        if(opacity>.01f)pool.Draw(origin+cam.up*(h*.45f),cam.rotation,
                            new Vector2(mirror*h,h),FourFieldShape,
                            new Color(1,1,1,opacity),decal,fixedOrder:-16995);
                    }
                }
                float guide=1;
                if(sourced)
                {
                    DrawNative19(native,b,t);
                    guide=Guide19(sheet.name);
                    if(fog20!=null && sheet.name=="crownslayer-smoke")
                        guide=e.action=="smoke"?0:(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.50f,now-e.time)))*.41f;
                    if(e.hero=="chongyue" && e.slot==2 && e.action!="grab" && sheet.name=="chongyue-grab")guide=0;
                    if(guide<=.002f)continue;
                }
                var tex=SkillLibrary.Resolve(sheet.clip);
                if(!tex)continue;
                int frame=Mathf.Min(sheet.frames-1,(int)(t*sheet.frames));
                float alpha=b.contact && fourCount>10 && e.from!=viewer && e.to!=viewer ? .55f : 1;
                var dims=new Vector2(sheet.w*b.scale,sheet.h*(e.type=="attack"?Mathf.Clamp(b.scale,.72f,1.4f):1));
                var turn=Quaternion.AngleAxis(-Mathf.Atan2(b.axis.y,b.axis.x)*Mathf.Rad2Deg,Vector3.up);
                pool.Draw(at+camera.transform.up*b.lift,turn*Horizontal,dims,
                    new Vector4(-2,frame,sheet.cols,sheet.rows),new Color(1,1,1,alpha*guide),tex,
                    fixedOrder:b.contact?BattleEffectPool.ImpactOrder:b.lift==0?-16990:BattleEffectPool.ImpactOrder-2);
            }
            autumn?.End();
            foreach(var bank in native19.Values)bank.End();
        }
    }
}
#endif

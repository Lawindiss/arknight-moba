#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.Mathf;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Motion is a function of visible event time. Seeking a frame, pausing,
        // changing refresh rate or obscuring the caster cannot leave orphans.
        Texture2D[] element;
        bool elementReady;
        int usedSkin;
        readonly List<Mesh> skins=new List<Mesh>(6);
        readonly List<Vector3> rims=new List<Vector3>(1152);
        readonly List<Vector2> coords=new List<Vector2>(1152);
        readonly List<int> faces=new List<int>(6144);
        ResourceRequest elementFetch257E;
        Task<byte[]> incoming;
        void WarmElement()
        {
            if(incoming!=null || elementReady || elementFetch257E!=null)return;
            elementFetch257E=Resources.LoadAsync<TextAsset>("Formation257E/Element");
        }
        void BeginElement257E()
        {
            if(elementFetch257E==null || !elementFetch257E.isDone)return;
            var packed=(elementFetch257E.asset as TextAsset)?.bytes;
            elementFetch257E=null;
            incoming=Task.Run(()=>{
                using(var raw=new MemoryStream(packed??throw new InvalidDataException("Missing Element"),false))
                using(var zip=new DeflateStream(raw,CompressionMode.Decompress))
                using(var dst=new MemoryStream(35027296)){
                    zip.CopyTo(dst);
                    if(dst.Length!=35027296)throw new InvalidDataException("FX study map length");
                    return dst.GetBuffer();
                }
            });
        }
        int uploadOffset,uploadIndex;
        Texture2D[] loading;
        void PumpElement()
        {
            usedSkin=0;
            if(snapshot.time<previous3)first3=float.NegativeInfinity;
            previous3=snapshot.time;
            BeginElement257E();
            if(incoming==null || !incoming.IsCompleted)return;
            var task=incoming;
            try
            {
                var data=task.GetAwaiter().GetResult();
                if(loading==null)loading=new Texture2D[44];
                int offset=uploadOffset;
                // Do not block the first cast or render a partially ready set.
                for(int budget=0;uploadIndex<loading.Length && budget<2359296;uploadIndex++){
                    int i=uploadIndex;
                    int w=BitConverter.ToInt32(data,offset),h=BitConverter.ToInt32(data,offset+4);
                    offset+=8;
                    var pix=new byte[checked(w*h*4)];
                    Buffer.BlockCopy(data,offset,pix,0,pix.Length);offset+=pix.Length;
                    budget+=pix.Length;var surf=loading[i]=new Texture2D(w,h,TextureFormat.RGBA32,false,false)
                    {name="Study / "+i,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    surf.LoadRawTextureData(pix);surf.Apply(false,true);
                }
                uploadOffset=offset;
                if(uploadIndex<loading.Length)return;
                if(offset!=data.Length)throw new InvalidDataException("Material size mismatch");
                first3=snapshot.time; element=loading;loading=null;incoming=null;
            }catch(Exception e){ReleaseElement();Debug.LogWarning("Material fallback "+e.Message);}
            elementReady=true;
        }
        void ReleaseElement(){
            if(element!=null)foreach(var t in element)if(t)Battlefield.DestroyOwned(t);
            foreach(var mesh in skins)Battlefield.DestroyOwned(mesh);
            if(loading!=null)foreach(var t in loading)if(t)Battlefield.DestroyOwned(t);
            loading=null;uploadOffset=uploadIndex=0;elementReady=false;
            element=null;skins.Clear();incoming=null;elementFetch257E=null;
        }
        const int frontE=BattleEffectPool.ImpactOrder-4;
        const float tauE=6.283185307f;
        static float EaseE(float x){x=Clamp01(x);return x*x*(3-2*x);}
        static float EnvE(float t,float rise,float hold)=>EaseE(t/rise)*EaseE((1-t)/(1-hold));
        static float SeedE(int i,float shift)=>Repeat(.5f+Sin(4.37f*i+shift)*214.19f,1);
        void CardE(int map,Vector3 p,float w,float h,float turn,Color tint,int order)
        {
            if(tint.a<.006f)return;
            pool.Draw(p,camera.transform.rotation*Quaternion.AngleAxis(turn,Vector3.forward),
                new Vector2(w,h),new Vector4(21,0,0,0),tint,element[map],fixedOrder:order);
        }
        void GroundE(int map,Vector3 p,float d,float turn,Color tint,int order)
        {
            pool.Draw(p,Quaternion.AngleAxis(turn,Vector3.up)*Horizontal,Vector2.one*d,
                new Vector4(21,0,0,0),tint,element[map],fixedOrder:order);
        }
        void SkinE(int map,int order,Color tint)
        {
            if(usedSkin<24){
                if(usedSkin==skins.Count){
                    var m=new Mesh{name="Element / flowing surface"};
                    m.MarkDynamic();skins.Add(m);
                }
                var skin=skins[usedSkin++];
                skin.Clear();skin.SetVertices(rims);skin.SetUVs(0,coords);skin.SetTriangles(faces,0,true);
                pool.Draw(Vector3.zero,Quaternion.identity,Vector2.one,new Vector4(21,0,0,0),
                    tint,element[map],skin,order);
            }
            rims.Clear();coords.Clear();faces.Clear();
        }
        void NodeE(Vector3 p,float u,float v,int stride,bool cell)
        {
            int n=rims.Count;
            rims.Add(p);coords.Add(new Vector2(u,v));
            if(!cell)return;
            faces.Add(n-stride-1);faces.Add(n-stride);faces.Add(n);
            faces.Add(n);faces.Add(n-1);faces.Add(n-stride-1);
        }
        // Existing cast and impact clips keep their exact atlas times and anchors.
        // Restore loop phases separately from 2.5.4. RGB is premultiplied by the
        // installed shader for the three terrain meshes.
        void SourceWaveE(int index,Vector3 p,float span,float phase,float a,int order){
            float step=Repeat(phase,1)*16;int cell=(int)step;
            pool.Draw(p,camera.transform.rotation,Vector2.one*span,new Vector4(-2,cell,4,4),
                new Color(1,1,1,a),element[index],fixedOrder:order);
        }
        // Original clips from the local particle packs. One texture holds 16
        // premultiplied samples. A clip never loops for contact events.
        void Atlas3(int map,Vector3 p,float w,float h,float turn,float t,float a,int order)
        {
            if(t<0 || t>=1 || a<.007f)return;
            pool.Draw(p,camera.transform.rotation*Quaternion.AngleAxis(turn,Vector3.forward),
                new Vector2(w,h),new Vector4(-2,(int)(t*16),4,4),new Color(1,1,1,a),element[map],fixedOrder:order);
        }
        // Late texture loads must not swap an attack halfway through its motion.
        float first3=float.NegativeInfinity,previous3;
        bool Eligible3(float eventAt)
        {
            return element!=null && eventAt>first3;
        }
        float Bearing3(Vector3 v)=>Atan2(Vector3.Dot(v,up124),Vector3.Dot(v,right124))*Rad2Deg;
        Vector3 Planar3(Vector3 v)
        {
            v=Vector3.ProjectOnPlane(v,camera.transform.forward);
            return v.sqrMagnitude<.003f?right124:v.normalized;
        }
        static bool Core3(string h)=>h=="surtr" || h=="texas2" || h=="gladiia";
        bool WeaponE(Strike s,float t,float elapsed)
        {
            var e=s.launch;
            if(!Eligible3(e.time) || FxQuality257D.Level==0 || !Core3(e.hero))return false;
            var b=Ground(s.contact?s.start:s.start+s.axis)+up124*2.55f;
            var a=Ground(s.contact?s.start-s.axis:s.start)+up124*2.55f;
            if(!OnScreen(b,11) && !OnScreen(a,11))return true;
            float alpha=(viewer==e.from?1:viewer==e.to?.85f:.67f)*(1-EaseE((t-.70f)/.3f));
            if(s.contact){
                if(e.hero=="gladiia")Salt3(b,a,elapsed,alpha,0);
                else if(e.hero=="surtr")FireHit3(b,elapsed,alpha,-1);
                else Shatter3(b,elapsed,alpha*.72f);
            }else if(e.hero=="surtr"){
                if(e.slot==2)Dusk3(a,b,elapsed,alpha);
                else Flame3(a,b,elapsed,alpha,-1);
            }else if(e.hero=="texas2")Crescent3(a,b,elapsed,alpha,-1);
            else Hook3(a,b,elapsed,alpha,-1);
            return true;
        }
        bool ElementBurst(Burst burst,Vector3 at,float age,float opacity)
        {
            var c=burst.cue;
            if(!Eligible3(c.time) || FxQuality257D.Level<1 || c.evt==null || !Core3(c.hero) || c.slot<0 || c.slot>2)return false;
            var a=Ground(c.origin)+up124*2.55f;
            var b=Ground(c.target)+up124*2.55f;
            if(c.hit)b=at+up124*2.55f;
            if(c.hit){
                if(c.evt.silent || c.evt.n<=0 && c.evt.absorbed171<=0)return false;
                if(c.hero=="surtr")FireHit3(b,age,opacity,c.slot);
                else if(c.hero=="texas2"){
                    if(c.slot==2)Rain3(b,age,opacity,c.evt.id);
                    else Shatter3(b,age,opacity);
                }else Salt3(b,a,age,c.slot==2?.28f*opacity:opacity,c.slot+1);
                return true;
            }
            if(c.hero=="surtr"){
                if(c.slot==2){
                    var p=at+up124*1.6f;
                    if(age<.8f){
                        var v=EnvE(age/.8f,.13f,.5f)*opacity;
                        SourceWaveE(9,p,14,age*1.05f,.89f*v,-26);
                        Atlas3(20,at,17,10,0,age/.8f,.85f*opacity,-32);
                        Plume3(at-right124*2.43f,age/.71f,7,opacity,-21);
                        Plume3(at+right124*2.51f,age/.72f,8.8f,opacity,-22);
                        Atlas3(19,p,22,22,0,age/.70f,v,frontE);
                    }
                }else Flame3(a,b,age,opacity,c.slot);
                return true;
            }
            if(c.hero=="texas2"){
                if(c.slot==2)return false; // existing timed field and warning stay authoritative
                Crescent3(a,b,age,opacity,c.slot);
                return true;
            }
            if(c.slot==2)return false;
            if((b-a).sqrMagnitude<.25f && c.direction.sqrMagnitude>.001f)b=a+Ground(c.direction.normalized*6)-Ground(Vector2.zero);
            Hook3(a,b,age,opacity,c.slot);
            return true;
        }
        void Plume3(Vector3 p,float u,float h,float alpha,int order)
        {
            if(u<0 || u>=1)return;
            float x=h*(.63f+.37f*EnvE(u,.20f,.50f));
            var m=p+up124*(x*.42f);
            pool.Draw(m,camera.transform.rotation,new Vector2(h*.74f,x),new Vector4(-2,(int)(u*24),6,4),
                  new Color(1,1,1,alpha*EnvE(u,.10f,.62f)),element[0],fixedOrder:order);
            Atlas3(13,m,h*.84f,h*1.11f,0,u,alpha,order+1);
        }
        void FireHit3(Vector3 p,float age,float alpha,int slot)
        {
            bool ult=slot==2;
            float u=age/(ult?.62f:slot<0?.31f:.41f);
            if(u>=1)return;
            float w=slot<0?8:ult?16:12;
            var feet=p-up124*2.43f;
            if(ult){
                var core=feet+up124*1.17f;
                float glare=alpha*EnvE(u,.072f,.24f);
                for(int j=-1;j<=1;j++){
                    var pos=core+right124*(j*1.72f);
                    Atlas3(14,pos+up124,6.2f,7.95f,-j*29,u,glare,frontE+2);
                    CardE(5,pos,6.7f,5.91f,0,new Color(1,.73f,.049f,.89f*glare),frontE+3);
                }
                Atlas3(20,feet,19,12,0,u,alpha,-24);
                Plume3(feet,u,8.3f,alpha,-20);
                Plume3(feet+right124*1.23f,u-.11f,5.5f,.84f*alpha,frontE);
            }
            Atlas3(18,p,w,w,0,u,alpha*.97f,frontE+2);
            float glow=alpha*EnvE(u,.057f,.27f);
            CardE(5,p,w*.35f,w*.31f,0,new Color(1,.67f,.09f,glow*.80f),frontE+3);
            CardE(33,p,w*.24f,w*.32f,13,new Color(1,.91f,.34f,glow*.79f),frontE+4);
            Atlas3(19,p,w*1.8f,w*1.8f,13,u,alpha,frontE+3);
            CardE(5,p,w*.58f,w*.57f,0,new Color(1,.35f,.04f,alpha*(1-EaseE(u*2.4f))*.72f),frontE+1);
        }
        void Flame3(Vector3 a,Vector3 b,float age,float alpha,int slot)
        {
            bool broad=slot==1;
            float u=age/(broad?.42f:.32f);
            if(u>=1)return;
            float k=EnvE(u,.16f,.40f)*alpha;
            var d=Planar3(b-a);
            float reach=Clamp(Vector3.ProjectOnPlane(b-a,camera.transform.forward).magnitude,3.8f,10);
            float turn=Bearing3(d),flip=Vector3.Dot(d,right124)>0?1:-1;
            var center=a+d*reach*.38f;
            float phi=turn+flip*((broad?25:71)-(broad?54:122)*EaseE(u*1.46f));
            float w=reach*1.41f+2.5f;
            float h=broad?5.8f:slot<0?9.8f:13.9f;
            // Expose incandescent hot metal through the original fine bevel.
            for(int i=0;i<=30;i++){
                float t=i/30f,theta=Lerp(-1.79f,1.84f,t);
                float ang=phi*Deg2Rad;
                var ray=right124*(w*Cos(theta)*Cos(ang)-h*Sin(theta)*Sin(ang))
                       +up124*(w*Cos(theta)*Sin(ang)+h*Sin(theta)*Cos(ang));
                float edge=.428f;
                NodeE(center+ray*(edge-(slot<0?.079f:.115f)*Sin(PI*t)), .18f,.5f,2,false);
                NodeE(center+ray*edge,.56f,.5f,2,i>0);
            }
            SkinE(5,frontE+2,new Color(1,.69f,.044f,k));
            if(broad)for(int i=0;i<4;i++){
                float f=i/3f;
                var impact=a+d*reach*(.23f+.80f*f)-up124*1.42f;
                Plume3(impact,u-.11f*f,4+f*1.83f,k*.84f,frontE);
                CardE(5,impact+up124,6,3,turn,new Color(1,.67f,.036f,k*.70f),frontE+1);
            }
            CardE(16,center,w,h,phi,new Color(1,.55f,.055f,k*1.28f),frontE+3);
            CardE(16,center,w*.96f,h*.85f,phi+flip*7,new Color(1,.93f,.53f,k*.84f),frontE+4);
            for(int i=0;i<(slot<0?3:5);i++){
                float f=i/(slot<0?2f:4f);
                float v=u-.21f*f;
                if(v<0 || v>=.90f)continue;
                float ray=phi+flip*(f-.21f)*(broad?47:92);
                var tip=center+(right124*Cos(ray*Deg2Rad)*w+up124*Sin(ray*Deg2Rad)*h)*.41f;
                Atlas3(i%2==0?13:14,tip,broad?6.7f:4.9f,broad?6:4.6f,ray-22*flip,v/.90f,k*.89f,frontE);
            }
            if(broad)Atlas3(19,a+d*reach*.7f,25,16,turn,u,alpha,frontE+1);
        }
        void Dusk3(Vector3 a,Vector3 b,float age,float alpha)
        {
            float t=age/.5f;
            if(t>=1)return;
            float drop=EaseE(t*3.85f),k=EnvE(t,.07f,.40f)*alpha;
            float side=Vector3.Dot(b-a,right124)<0?-1:1;
            var center=Vector3.Lerp(a+up124*8.2f,b+up124*3.02f,drop);
            float tilt=side*(-70+62*drop);
            CardE(5,center,8,12,tilt,new Color(1,.17f,.01f,k*.64f),-22);
            CardE(42,center,6.7f,14.55f,tilt,new Color(1,1,1,k),-19);
            Atlas3(14,center+right124*(side*1.5f),9,13,tilt,t,k,-17);
            Atlas3(19,center,19,20,tilt,t,k,frontE+1);
        }
        void Shatter3(Vector3 p,float age,float alpha)
        {
            float t=age/.25f;
            if(t>=1)return;
            float v=alpha*(1-EaseE(t*1.41f));
            CardE(5,p,6,5,0,new Color(.15f,.43f,1,v*.76f),frontE);
            CardE(33,p,4.15f,5.1f,18,new Color(.86f,.96f,1,v),frontE+3);
            Atlas3(22,p,7,7,14,t*.38f,v,frontE+2);
            Flecks257(p,right124,7,age,Pearl,Cyan,alpha,8,.76f,false);
        }
        // Pin the leading edge to the weapon direction in the camera plane.
        // The bevel and original sweep have independent phase and thickness.
        void Crescent3(Vector3 a,Vector3 b,float age,float alpha,int slot)
        {
            bool spin=slot==1;
            float u=age/(slot<0?.29f:spin?.46f:.39f);
            if(u>=1)return;
            float amp=alpha*EnvE(u,.14f,.54f);
            var aim=Planar3(b-a);
            float sign=Vector3.Dot(aim,right124)<0?-1:1;
            float angle=Bearing3(aim);
            float reach=Clamp(Vector3.ProjectOnPlane(b-a,camera.transform.forward).magnitude,4,11);
            float rad=spin?6.5f:slot<0?4.82f:5.93f;
            var m=spin?b:a+aim*Min(reach*.51f,reach-rad*.54f);
            float tilt=angle+sign*(spin?0:35-66*EaseE(u*1.59f));
            float squeeze=spin?.82f:1;
            float w=rad*2.49f;
            Atlas3(spin?23:21,m,w,w*squeeze,tilt,u,amp,frontE);
            CardE(15,m,w,w*squeeze,tilt,new Color(.87f,1,1,amp*1.91f),frontE+1);
            CardE(16,m,w*.94f,w*squeeze*.94f,tilt,new Color(.85f,.98f,1,amp*1.6f),frontE+4);
            if(spin){
                Atlas3(23,m,w*.89f,w*squeeze*.91f,tilt+176,u*.74f,amp,-23);
                CardE(16,m,w*.89f,w*squeeze*.89f,tilt+180,new Color(1,.22f,.25f,amp),-17);
            }
            if(spin)CardE(15,m,w,w*squeeze,tilt+180,new Color(.49f,.71f,1,amp*1.3f),-19);
            int n=FxQuality257D.Level==1?22:42;
            float start=EaseE((u-.35f)/.65f)*.87f;
            float finish=.31f+.69f*EaseE(u*3.3f);
            for(int i=0;i<=n;i++){
                float t=i/(float)n;
                float f=Lerp(start,finish,t);
                float theta=sign*Lerp(spin?3.45f:2.16f,spin?-2.96f:-1.89f,f);
                var axis=Quaternion.AngleAxis(tilt,camera.transform.forward)*(right124*Cos(theta)+up124*(squeeze*Sin(theta)));
                float edge=rad*(1+.11f*Sin(f*PI));
                float thickness=Pow(Max(0,Sin(PI*t)),.75f)*(spin?3.19f:slot<0?2.26f:3.24f);
                NodeE(m+axis*(edge-thickness*.85f),t,0,2,false);
                NodeE(m+axis*(edge+thickness*.15f),t,1,2,i>0);
            }
            SkinE(4,frontE+2,new Color(.84f,.94f,1,amp));
            // A narrow white bevel grows into a broad reflective patch at mid-swing.
            for(int i=0;i<=n;i++){
                float t=i/(float)n;
                float f=Lerp(start,finish,t);
                float theta=sign*Lerp(spin?3.45f:2.16f,spin?-2.96f:-1.89f,f);
                var axis=(right124*Cos(theta)+up124*(squeeze*Sin(theta)));
                axis=Quaternion.AngleAxis(tilt,camera.transform.forward)*axis;
                float edge=rad*(1+.11f*Sin(f*PI));
                float thick=Pow(Max(0,Sin(PI*t)),1.55f)*(spin?2.17f:slot<0?1.13f:1.75f);
                NodeE(m+axis*(edge-.91f*thick),.33f,.50f,2,false);
                NodeE(m+axis*(edge+.14f*thick),.54f,.5f,2,i>0);
            }
            SkinE(5,frontE+3,new Color(.91f,.97f,1,amp*.98f));
            if(!spin)return;
            // Back edge of the second blade goes behind the torso. Let the
            // red bounce reflect only along the opposing rim.
            for(int i=0;i<=n;i++){
                float t=i/(float)n;
                float phi=(u*3.82f+4.47f*t-1.16f)*sign;
                var d=right124*Cos(phi)+up124*Sin(phi)*squeeze;
                float r=rad*(.78f+.36f*t);
                NodeE(m+d*(r-Sin(t*PI)*1.33f),.19f,.5f,2,false);
                NodeE(m+d*r,.49f,.5f,2,i>0);
            }
            SkinE(5,-10,new Color(1,.63f,.59f,amp));
            CardE(16,m,w*.85f,w*.62f,-27-110*u,new Color(1,.96f,.95f,amp*1.3f),frontE+3);
        }
        void Rain3(Vector3 p,float age,float alpha,int id)
        {
            float t=age/.56f;
            if(t>=1)return;
            float tilt=(SeedE(id,3)-.5f)*14;
            var axis=up124*Cos(tilt*Deg2Rad)-right124*Sin(tilt*Deg2Rad);
            float drop=1-EaseE(t/.18f);
            var foot=p-up124*2.25f;
            float v=alpha*EnvE(t,.054f,.39f);
            var center=foot+axis*(4.31f+drop*10);
            CardE(5,center,3,13,tilt,new Color(.87f,.014f,.055f,.73f*v),frontE);
            CardE(43,center,1.14f,9.4f,tilt,new Color(1,1,1,v),frontE+1);
            CardE(32,center+axis*.36f,7.9f,1.83f,90+tilt,new Color(.96f,.31f,.34f,.77f*v),frontE+2);
            if(t<.14f)return;
            float f=(t-.14f)/.86f;
            var flash=foot+up124*.86f;
            Atlas3(24,flash,12,11,0,f,alpha,frontE+2);
            CardE(33,flash,5.91f,4.68f,-17,new Color(1,.70f,.6f,v*.72f),frontE+4);
            CardE(5,flash,6.23f,6,0,new Color(1,.94f,.91f,alpha*EnvE(f,.078f,.16f)*.82f),frontE+3);
            CardE(36,flash+up124*.46f,8.79f,7.08f,tilt,new Color(1,.86f,.83f,v*.8f),frontE+2);
            CardE(5,flash+up124*.59f,3.65f,3.7f,0,new Color(1,1,1,v*.95f),frontE+4);
            CardE(34,flash+up124*(2*f),7,5,tilt+f*46,new Color(.39f,.34f,.44f,alpha*EnvE(f,.14f,.49f)*.53f),-18);
            Flecks257(flash,right124,8,f*.41f,Pearl,Coral,alpha,9,.85f,false);
        }
        void Salt3(Vector3 p,Vector3 a,float age,float alpha,int skill)
        {
            float t=age/.38f;
            if(t>=1)return;
            float k=alpha*EnvE(t,.092f,.37f);
            float bearing=Bearing3(p-a);
            float span=skill==0?9:skill==3?8:10.73f;
            Atlas3(skill==1?27:skill==0?26:29,p,span*1.31f,span*1.31f,bearing,.08f+.91f*t,alpha,frontE+2);
            CardE(36,p,span*.72f,span*.68f,bearing+28*t,new Color(.64f,.84f,1,.92f*k),frontE);
            CardE(35,p,span*(.58f+.36f*t),span*(.59f+.42f*t),bearing-21*t,new Color(.8f,.93f,1,.79f*k),frontE+3);
        }
        void Hook3(Vector3 a,Vector3 b,float age,float alpha,int slot)
        {
            float u=age/(slot<0?.32f:slot==0?.51f:.46f);
            if(u>=1)return;
            float gain=alpha*EnvE(u,.08f,.59f);
            float phase=slot<0?.22f:.39f;
            float pull=EaseE((u-phase)/(1-phase));
            float travel=EaseE(u/phase)*(1-.79f*pull);
            var tip=Vector3.Lerp(a,b,travel);
            var axis=Planar3(b-a);
            var wing=Vector3.Cross(camera.transform.forward,axis).normalized;
            float tilt=Bearing3(axis);
            float scale=slot<0?4.3f:slot==1?5.81f:4.8f;
            float flip=Vector3.Dot(axis,right124)<0?-1:1;
            // White breaker passes the leading hand then trails the harpoon.
            float w=slot==1?8:slot==0?8.72f:7.42f;
            float heading=tilt+flip*(slot==1?-50+73*travel:56-78*travel);
            float crest=alpha*EnvE(u,.10f,.25f);
            var pivot=a+axis*(1.54f+.47f*travel)+(slot==1?-1.16f:.48f)*up124;
            CardE(37,pivot,w,w*.87f,heading+180,new Color(.87f,.94f,1,.93f*crest),-14);
            CardE(16,pivot,w,w*.92f,heading,new Color(.84f,.96f,1,crest*.76f),frontE+2);
            CardE(35,pivot+axis*2,w*.66f,w*.88f,heading,new Color(.72f,.94f,1,crest),frontE+3);

            int n=FxQuality257D.Level==1?14:30;
            for(int j=0;j<2;j++){
                for(int i=0;i<=n;i++){
                    float t=i/(float)n;
                    float wave=Sin(t*PI);
                    var m=Vector3.Lerp(a,tip,t)+wing*(wave*(j==1?-.71f:1.13f)*Sin(4*t-7*u+j));
                    float thickness=scale*(.105f+.097f*j)*wave;
                    NodeE(m-wing*thickness,1-t,0,2,false);
                    NodeE(m+wing*thickness,1-t,1,2,i>0);
                }
                SkinE(j==0?37:17,frontE-1+j,new Color(.78f,.93f,1,gain*(j==0?.82f:.91f)));
            }
            CardE(38,tip,scale,scale,tilt+180,new Color(.92f,.98f,1,gain*.78f),frontE+1);
            CardE(35,tip,scale*1.27f,scale,tilt+17,new Color(.84f,.95f,1,.8f*gain),frontE+2);
            if(slot==1){
                CardE(35,Vector3.Lerp(a,b,.57f)-up124*1.34f,9,3.48f,tilt,new Color(.94f,1,1,gain),frontE+1);
                CardE(16,tip-up124*1.37f,6,3.06f,tilt-51,new Color(.9f,1,1,gain),frontE+1);
                Atlas3(28,tip,16,15,tilt,u,alpha,frontE);
                CardE(37,tip,scale*.97f,scale*1.06f,tilt-56+u*99,new Color(.67f,.89f,1,.68f*gain),-19);
            }
        }

        bool ElementWater(Vector3 p,float radius,float age,float left,bool ally)
        {
            if(!inkSolo124 || element==null || FxQuality257D.Level==0 || left<=0)return false;
            float a=Clamp01(.20f+age*6.5f)*Clamp01(left*6);
            float turn=age*2.41f;
            int q=FxQuality257D.Level,n=q==1?36:64;
            var hue=ally?new Color(1,1,1,a):new Color(.94f,.68f,.85f,.94f*a);
            // Concave bed. Both surface height and UV twist change with radius.
            // Rotation accelerates towards the throat, with no moving hitbox.
            var o=p+Vector3.up*.19f;
            for(int j=0;j<=8;j++){
                float t=j/8f;
                float lift=1.18f*t*t-.50f;
                for(int i=0;i<=n;i++){
                    float theta=i*tauE/n;
                    float swept=theta+turn-.32f*Sin(age*3+t*4);
                    float ripple=Sin(3*swept-9*t);
                    float h=lift+(.17f*Sin(2*theta+age*5)+.36f*ripple)*t*t;
                    var pos=o+Polar257(theta)*(radius*t)+Vector3.up*h;
                    NodeE(pos,.5f+.499f*t*Cos(swept),.5f+.499f*t*Sin(swept),n+1,i>0&&j>0);
                }
            }
            SkinE(2,-41,new Color(hue.r,hue.g,hue.b,a*.22f));
            GroundE(11,o,2*radius,age*95,new Color(.62f,.8f,1,.19f*a),-40);
            GroundE(12,o,2*radius,age*128,new Color(.6f,.94f,1,.21f*a),-39);
            GroundE(10,o,2.02f*radius,age*82,new Color(.84f,.94f,1,.25f*a),-36);
            SourceWaveE(7,o+up124*.61f,2.4f*radius,age/1.64f,a*.61f,-31);
            Atlas3(30,o+up124*1.22f,2.72f*radius,2.5f*radius,age*103, .24f+.21f*Sin(age*5.7f),a*.42f,-32);
            GroundE(41,o,2.12f*radius,age*116,new Color(.81f,.95f,1,.52f*a),-30);
            int len=q==1?19:35;
            for(int k=0;k<3;k++){
                float theta=k*tauE/3-turn;
                for(int j=0;j<=len;j++){
                    float t=j/(float)len;
                    var angle=theta+3.27f*t;
                    var d=Polar257(angle);
                    var side=new Vector3(-d.z,0,d.x);
                    float r=radius*(.16f+.82f*t);
                    float lift=(4.36f+.65f*Cos(8*t+age*3)+.35f*Sin(17*t-age*4))*t+.40f;
                    var bottom=o+d*(r-1.19f*t)+Vector3.up*(.13f*t);
                    var peak=o+d*r+side*(.59f*t)+Vector3.up*lift;
                    NodeE(bottom,t,0,2,false);
                    NodeE(peak,t,1,2,j>0);
                }
                SkinE(3,-27,new Color(hue.r,hue.g,hue.b,a*.86f));
                // Each patch of the original foam curls back along the tangential velocity.
                float drift=age*4+k*5.71f;
                float phi=theta+2.82f+.14f*Sin(drift);
                for(int y=0;y<=5;y++)for(int x=0;x<=15;x++){
                    float t=x/15f,v=y*.2f;
                    float ang=phi+(t-.5f)*(1.28f+.13f*Sin(drift))-.31f*v;
                    float rad=radius*(.458f+.50f*v+.07f*Sin(PI*t));
                    float crest=(2.5f+.72f*Sin(drift+4*t))*Sin(PI*t)*v;
                    var spot=o+Polar257(ang)*rad+Vector3.up*(.47f+crest+.45f*v);
                    NodeE(spot,1-v,t,16,y>0&&x>0);
                }
                SkinE(17,-22,new Color(.76f,.98f,1,(.68f+.23f*Sin(drift))*a));
            }
            for(int k=0;k<3;k++){
                float ray=k*tauE/3-turn;
                float lift=.6f+.53f*Sin(4*age+k);
                var pos=o+Polar257(ray)*radius*.81f+up124*(1.54f+lift);
                float h=2.9f+.81f*Cos(4*age+k);
                for(int j=0;j<=24;j++){
                    float u=j/24f;
                    float angle=ray+u*3.57f;
                    var dir=Polar257(angle);
                    var rim=o+dir*radius*(.94f-.19f*u);
                    float y=(h+u*3.84f+Sin(u*4.45f))*(.48f+.52f*u);
                    float thick=Max(0,Sin(PI*u))*(1.85f+.48f*Sin(PI*u*2+age*4));
                    NodeE(rim+Vector3.up*(y-thick),.14f,.5f,2,false);
                    NodeE(rim+Vector3.up*y,.51f,.5f,2,j>0);
                }
                SkinE(5,-15,new Color(hue.r*.83f,hue.g*.91f,1,a*.59f));
                float alpha=a*(.59f+.19f*Cos(ray));
                CardE(35,pos,4.88f,4.19f,ray*Rad2Deg,new Color(.88f,.97f,1,alpha),frontE);
                CardE(38,pos,4.45f,4.58f,ray*Rad2Deg+175,new Color(.9f,.95f,1,.73f*alpha),-20);
            }
            // Spray emitted off the lip inherits angular velocity before falling inwards.
            int count=q==1?16:q==2?38:56;
            for(int j=0;j<count;j++){
                float f=Repeat(age*1.57f+j*.618034f,1);
                float v=SeedE(j,.26f);
                float theta=tauE*(j%3)/3-turn+3.26f*(.59f+.38f*v)+.76f*f*f;
                float r=radius*(.63f+.32f*v-.26f*f);
                var d=Polar257(theta);
                var tangent=new Vector3(d.z,0,-d.x);
                var pos=o+d*r+Vector3.up*(.95f+v*2.28f+(6+4*v)*f-11*f*f);
                float alpha=Sin(f*PI)*a;
                float size=.069f+.129f*SeedE(j,8);
                var velocity=(tangent*4+Vector3.up*(5+2*v-12*f)).normalized;
                var wing=Vector3.Cross(velocity,camera.transform.forward).normalized;
                high124.Gem(pos,velocity*(size*2.08f),wing*size,ally?Cyan:Coral,alpha);
                high124.Gem(pos+up124*(size*.29f),velocity*(size*1.30f),wing*size*.58f,Pearl,alpha);
            }
            return true;
        }
    }
}
#endif

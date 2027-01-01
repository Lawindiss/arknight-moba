using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        Material indicatorMaterial;
        float skillPulseUntil;
        int skillPulseSlot;
        AimShape skillPulseGuide;
        Vector2? returnPoint;
        Unit skillPrimary;
        Color skillPrimaryTint;
        internal void ShowReturnPulse(Point anchor)
        {
            ShowSkillPulse(2,null);
            returnPoint=new Vector2(anchor.x,anchor.z);
        }
        internal string IndicatorHint { get; private set; }
        string pulseSummoner;
        internal void ShowSkillPulse(int index,AimShape guide,string summon=null)
        {
            pulseSummoner=summon;
            returnPoint=null;
            skillPulseSlot=index;
            skillPulseGuide=guide;
            skillPulseUntil=Time.unscaledTime+.75f;
        }

        internal void AlignSkillDirection(Point point,string self,int slot,AimShape guide)
        {
            // Texas E sorts targets by distance to the absolute cursor.
            if(slot==1 && actors.TryGetValue(self,out var a) && a.unit.hero=="texas2")return;
            AlignDirection(point,self,guide);
        }

        internal const string LostAim="原目标已失效";

        Unit SkillBody(Rect area,Vector2 pointer,Unit me,int slot,bool desktop)
        {
            // These skills rank candidates by cursor distance. When the
            // pointer is on a model or plate use that unit's feet instead.
            if((me.hero=="haruka" || me.hero=="swire2") && slot==0)return PickTarget(area,pointer,me.team,true,desktop);
            if(OperatorTargeting.Locked(me,slot))
            {
                bool friendly=me.hero=="lee" || me.hero=="skadi" || me.hero=="talulah";
                var hit=PickTarget(area,pointer,me.team,friendly,desktop);
                return hit!=null && hit.id!=me.id && !hit.VisualCompanion?hit:null;
            }
            bool link=me.hero=="exusiai" && slot==1;
            bool flame=me.hero=="viviana" && slot==2;
            bool whirl=me.hero=="gladiia" && slot==2;
            if(!whirl && !link && !flame && !(slot==1 && (me.hero=="texas2" || me.hero=="logos")))return null;
            var u=PickTarget(area,pointer,me.team,link,desktop);
            if(u==null || u==me || (!link && !SkillEnemy(u,me)))return null;
            if((link || flame || me.hero=="logos") && u.kind!="hero")return null;
            return !whirl || Vector2.Distance(SkillPosition(u),SkillPosition(me))<=22?u:null;
        }

        internal static readonly Color AimBlue=new Color32(163,219,255,145);
        static readonly Color HitBlue=new Color32(158,230,255,232);
        static readonly Color HitShadow=new Color32(4,52,85,100);
        static readonly Color AimAmber=new Color32(255,190,69,255);
        static readonly Color AimMint=new Color32(91,255,163,255);
        static readonly Color AimRed=new Color32(255,109,85,255);
        static readonly Color AimShade=new Color32(3,24,39,195);
        static Color Opacity(Color c,float alpha){c.a=alpha;return c;}

        // Draw the fill, outlines and brackets in one batch in HUD coordinates.
        // Every sample on the perimeter is projected through the terrain.
        void BeginIndicator()=>BeginIndicatorBatch(ref indicatorMaterial);
        static void BeginIndicatorBatch(ref Material indicatorMaterial)
        {
            if(indicatorMaterial==null)
            {
                indicatorMaterial=new Material(Shader.Find("Hidden/Internal-Colored")){hideFlags=HideFlags.HideAndDontSave};
                indicatorMaterial.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
                indicatorMaterial.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                indicatorMaterial.SetInt("_Cull",(int)CullMode.Off);
                indicatorMaterial.SetInt("_ZWrite",0);
                indicatorMaterial.SetInt("_ZTest",(int)CompareFunction.Always);
            }
            var start=GUIUtility.GUIToScreenPoint(Vector2.zero);
            var scale=GUIUtility.GUIToScreenPoint(Vector2.one)-start;
            indicatorMaterial.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(-start.x/scale.x,(Screen.width-start.x)/scale.x,
                (Screen.height-start.y)/scale.y,-start.y/scale.y);
            GL.Begin(GL.TRIANGLES);
        }

        static void Tri(Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            GL.Color(color);
            GL.Vertex3(a.x,a.y,0);
            GL.Vertex3(b.x,b.y,0);
            GL.Vertex3(c.x,c.y,0);
        }

        static void Stroke(Vector2 a,Vector2 b,float width,Color color)
        {
            var v=(b-a).normalized;
            var n=new Vector2(-v.y,v.x)*(width*.5f);
            a-=v*.3f;b+=v*.3f;
            Tri(a+n,a-n,b+n,color);
            Tri(b+n,a-n,b-n,color);
        }

        static void Edge(Vector2 a,Vector2 b,Color color,float width=2)
        {
            Stroke(a,b,width+2,AimShade);
            Stroke(a,b,width,color);
        }

        // Shared by the attack stick, operator skills and summoner spells.
        static void AimArrow(Vector2 start,Vector2 end)
        {
            float length=(end-start).magnitude;
            if(length<5)return;
            var axis=(end-start)/length;
            var side=new Vector2(-axis.y,axis.x)*3.5f;
            var head=end-axis*Mathf.Min(9,length*.36f);
            Stroke(start,head,1.5f,AimBlue);
            Tri(end,head-side,head+side,AimBlue);
        }

        static void WarningArrow(Vector2 a,Vector2 b)
        {
            float length=(b-a).magnitude;
            if(length<8)return;
            var axis=(b-a)/length;
            var side=new Vector2(-axis.y,axis.x);
            var tip=b-axis*2;
            var basePoint=tip-axis*Mathf.Min(length*.44f,13);
            Edge(a+axis*Mathf.Min(10,length*.15f),basePoint,AimRed,1.7f);
            Tri(tip+axis*2,basePoint-side*8-axis*2,basePoint+side*8-axis*2,AimShade);
            Tri(tip,basePoint-side*6,basePoint+side*6,AimRed);
        }

        void MarkSkillTarget(Rect area,Actor a,bool ally,bool primary)
        {
            var foot=ActorPoint(area,a,0);
            var top=ActorPoint(area,a,1);
            float h=Mathf.Max(18,foot.y-top.y),w=Mathf.Clamp(h*.39f,12,45);
            Color color=ally?AimMint:AimAmber;
            if(primary)w+=2;
            for(int i=0;i<4;i++)
            {
                float dx=(i&1)==0?1:-1,dy=i<2?1:-1;
                var corner=new Vector2(foot.x-dx*w,(i<2?top.y-3:foot.y+3));
                float size=Mathf.Min(w*.68f,primary?13:8);
                Edge(corner,corner+Vector2.right*(dx*size),color,primary?3:2);
                Edge(corner,corner+Vector2.up*(dy*size),color,primary?3:2);
            }
            if(!primary)return;
            skillPrimary=a.unit;
            skillPrimaryTint=color;
            var prev=foot+Vector2.right*w;
            for(int i=1;i<=36;i++)
            {
                float t=i*Mathf.PI/18;
                var next=foot+new Vector2(Mathf.Cos(t),.35f*Mathf.Sin(t))*w;
                Edge(prev,next,color,2.5f);prev=next;
            }
            var tip=top-Vector2.up*3;
            Tri(tip+Vector2.up*2,tip+new Vector2(-9,-10),tip+new Vector2(9,-10),AimShade);
            Tri(tip,tip+new Vector2(-7,-9),tip+new Vector2(7,-9),color);
        }

        bool DrawSkillIndicator(Rect area,Actor source,int slot,AimShape guide,Vector2 pointer,bool pulse,string spell,bool touchPointer,bool touchControls,Unit suggestion)
        {
            var me=source.unit;
            bool returning=pulse && returnPoint.HasValue && me.hero=="ulpian";
            var spec=returning?new SkillFootprint {area=SkillArea.Disk,reach=UlpianRecast.Radius,radius=UlpianRecast.Radius}:
                spell!=null?SummonerArea(spell):SkillFootprint.For(me,slot,guide);
            // Render-only prediction, independent of smart cast selection. Both
            // sweeps use distance to the finite segment, including the end caps.
            bool inesSweep=spell==null && me.hero=="ines" && (slot==0 || slot==1) &&
                spec.area==SkillArea.None && guide!=null;
            if(inesSweep)spec=new SkillFootprint {area=SkillArea.Capsule,reach=slot==0?18:7,radius=1.8f};
            if(spec.area==SkillArea.None || spec.reach<=0 && spec.area!=SkillArea.Self)return false;
            Vector2 origin=SkillPosition(me);
            Vector3 shown=source.root.transform.position;
            Vector2 display=new Vector2(shown.x,shown.z);
            var cursor=origin;
            Unit body=null;
            bool tapRange=touchControls && spell!=null && !pulse && !touchPointer && suggestion==null;
            if(!pulse && !tapRange)
            {
                if(suggestion!=null)body=suggestion;
                else if(spell==null)body=SkillBody(area,pointer,me,slot,!touchControls);
                else if(spec.area==SkillArea.Lock)body=PickTarget(area,pointer,me.team,true,!touchControls);
                if(body!=null)cursor=SkillPosition(body);
                else if(TryGroundPoint(area,pointer,out var ground))
                {
                    cursor=new Vector2(ground.x,ground.z);
                    if(spell==null && spec.pick==SkillLock.None && (guide.shape=="line" || guide.shape=="cone" || guide.shape=="capsule" || guide.shape=="dash"))
                        cursor+=origin-display;
                }
                else return false;
                skillPulseUntil=0;
            }
            var delta=cursor-origin;
            if(spell==null && me.hero=="duke234" && slot==2 && delta.sqrMagnitude<=.12f*.12f &&
                me.duke234?.unlocked==true && current?.units!=null)
                foreach(var prey in current.units)
                    if(prey!=null && prey.id==me.duke234.targetId && prey.alive)
                    {delta=SkillPosition(prey)-origin;break;}
            if(spell==null && me.hero=="exusiai" && slot==0 && delta.magnitude<.6f)
                delta=Vector2.right*(me.face>=0?5:-5);
            Vector2 fallback=(me.hero=="logos"?Vector2.up:Vector2.right)*(me.face>=0?1:-1);
            Vector2 dir=delta.sqrMagnitude<.000001f?fallback:delta.normalized;
            Vector2 end=spec.fixedLength?dir*spec.reach:Vector2.ClampMagnitude(delta,spec.reach);
            var target=spell!=null && spec.area==SkillArea.Lock?SummonerTarget(me,spell,cursor,body):
                SkillTarget(me,spec,spec.pick==SkillLock.Trap?origin+end:cursor);
            bool injector=spell==null && me.hero=="saria" && slot==0;
            if(injector)target=InjectorContact(me,spec,dir);
            if(spec.NeedsTarget && target!=null)
            {
                end=SkillPosition(target)-origin;
                dir=end.normalized;
                if(spec.pick==SkillLock.Strike)end+=dir*1.8f;
            }
            if(returning)end=returnPoint.Value-origin;
            bool fist=spell==null && me.hero=="saria" && slot==2 && spec.area==SkillArea.Strip;
            bool lance=spell==null && slot==2 && SunCharge.Ready(me);
            bool placement=spell==null && OperatorTargeting.Placement(me,slot);
            if(placement)end=OperatorTargeting.PlacementOffset(delta,spec.reach);
            var wanted=end;
            if(fist)end=SkillLanding(origin,end,false,.15f);
            else if(spell=="flash")end=FlashDestination(origin+end)-origin;
            else if(lance)
            {
                end=SkillLanding(origin,end,false,.1f);
                target=ChargePreview(me,origin,dir,ref end);
            }
            else if(spell==null && me.hero=="chongyue" && (slot==0 || slot==2))
                end=SkillLanding(origin,end,false,.14f);
            else if(spell==null && me.hero=="mlynar" && slot<2)
                end=CrossingLanding(origin,end);
            else if(spell==null && me.hero=="jian" && slot==2)
                end=SkillLanding(origin,end,true,.2f);
            else if(spell==null && me.hero=="ines" && slot==1)
                end=SkillLanding(origin,end,true,.1f);
            else if(spell==null && me.hero=="ascln" && slot==1)
                end=SkillLanding(origin,end,false);
            else if(spell==null && ((me.hero=="gladiia" && slot!=2) || spec.area==SkillArea.Dash))
            {
                if(me.hero=="schwarz")end=dir*(Mathf.Floor(end.magnitude*5+.005f)*.2f);
                end=SkillLanding(origin,end,false,me.hero=="exusiai" ? .15f : .2f);
            }
            if(spell==null && me.hero=="eyja" && me.spring125!=null && slot==2 && spec.area==SkillArea.Strip)end=SkillLanding(origin,end,false,.2f);
            if(spec.texas && slot!=0)end=SkillLanding(origin,end,true,.1f);
            var paths=spell==null && !pulse?SkillPaths.For(current,me,slot,dir,end,spec.radius):default;
            bool bottles=spell==null && me.hero=="swire2" && slot==1;
            var grid=bottles?Bottles(origin+end,me.swire158?.coins??0):default;
            bool mine=spell==null && me.hero=="cqbw" && slot==1;
            bool blocked=(wanted-end).sqrMagnitude>.0001f;
            bool invalid=injector && delta.sqrMagnitude<.000001f || paths.tooFar || bottles && grid.count==0 || (placement || mine) && !SkillClear(origin+end) ||
                spell==null && me.hero=="chongyue" && (slot==0 || slot==2) && end.sqrMagnitude<.000001f ||
                spell==null && me.hero=="jian" && slot==2 && end.sqrMagnitude<.0025f ||
                spec.NeedsTarget && target==null ||
                inesSweep && (delta.magnitude<.15f || end.magnitude<.1f) ||
                spec.pick==SkillLock.Trap && !SkillClear(origin+end) ||
                spec.texas && slot!=0 && end.magnitude<.05f;
            bool capped=!pulse && !spec.fixedLength && !spec.NeedsTarget && delta.magnitude>spec.reach+.01f;
            bool healing=spell=="heal" || spell==null && (spec.area==SkillArea.Aura && me.hero=="saria" ||
                spec.pick==SkillLock.Shield || (injector || spec.NeedsTarget) && target!=null && target.team==me.team);
            var color=invalid?AimRed:lance?(Color)new Color32(255,216,130,246):healing?AimMint:HitBlue;
            // Range and bearing are guidance only. Reserve a continuous,
            // higher-contrast rim for the bounds used by the hit tests.
            void Boundary(Vector2 a,Vector2 b,Color tint,float width=2)
            {
                Stroke(a,b,width+1.2f,HitShadow);
                Stroke(a,b,width,tint);
            }
            Vector2 At(Vector2 p)=>GroundScreen(area,p.x,p.y);
            // Absolute placement skills stay on the cursor during interpolation.
            Vector2 from=display,to=display+end;
            if(spec.area==SkillArea.Disk || spec.area==SkillArea.Square || spec.NeedsTarget || spell=="flash")to=origin+end;
            if(spec.area==SkillArea.Aura || spec.area==SkillArea.Empower || spec.area==SkillArea.Self)to=from;
            Vector2 start=At(from),finish=At(to);
            void Arc(Vector2 center,float radius,Color tint,float fill=0,float arc=360,bool dashed=false)
            {
                int steps=bottles && radius<=3?24:Mathf.Max(20,Mathf.CeilToInt(112*arc/360));
                float angle=Mathf.Atan2(dir.y,dir.x)-arc*Mathf.Deg2Rad*.5f;
                var hub=At(center);
                var last=hub;
                for(int i=0;i<=steps;i++)
                {
                    var t=angle+arc*Mathf.Deg2Rad*i/steps;
                    var p=At(center+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*radius);
                    if(i>0 && (!dashed || i%2==1))
                    {
                        if(fill>0)Tri(hub,last,p,Opacity(tint,fill));
                        if(dashed)Stroke(last,p,1.15f,tint);
                        else Boundary(last,p,tint,2.1f);
                    }
                    if(arc<360 && !dashed && (i==0 || i==steps))Boundary(hub,p,tint);
                    last=p;
                }
            }
            // Straight edges follow terrain so an origin on a slope does
            // not draw under the intended landing point in the screen plane.
            void Strip(Vector2 a,Vector2 b,Vector2 side,float opacity)
            {
                var fill=Opacity(color,opacity);
                var lo=At(a-side);var hi=At(a+side);
                Boundary(lo,hi,color);
                int steps=Mathf.Clamp(Mathf.CeilToInt((b-a).magnitude/2),2,32);
                for(int j=1;j<=steps;j++)
                {
                    var c=Vector2.Lerp(a,b,j/(float)steps);
                    var l=At(c-side);var h=At(c+side);
                    Tri(lo,hi,h,fill);Tri(lo,h,l,fill);
                    Boundary(lo,l,color);Boundary(hi,h,color);
                    lo=l;hi=h;
                }
                Boundary(lo,hi,color);
            }
            int hits=0;
            BeginIndicator();
            try
            {
                if(!pulse && spec.reach>0)
                {
                    bool bearing=!tapRange && end.sqrMagnitude>.001f && spec.area!=SkillArea.Self &&
                        spec.area!=SkillArea.Aura && spec.area!=SkillArea.Empower;
                    Color dial=invalid?AimRed:lance?color:blocked?AimAmber:healing?AimMint:DialCyan;
                    DrawCastReach(area,from,spec.reach,bearing?dir:Vector2.zero,dial);
                }
                if(tapRange)
                {
                    IndicatorHint=SummonerHelp(spell);
                    return true;
                }
                if(!invalid || !spec.NeedsTarget)
                {
                    if(bottles)
                    {
                        if(grid.count==0)Arc(to,1.8f,color,.25f);
                        for(int i=0;i<grid.count;i++)
                        {
                            Arc(grid[i],1.8f,color,.12f);
                            var pt=At(grid[i]);
                            Boundary(pt-Vector2.right*3,pt+Vector2.right*3,color,3);
                        }
                        if(grid.count>0)Arc(to,2.76f,AimAmber,dashed:true);
                    }
                    else if(paths.Count>0)
                    {
                        for(int i=0;i<paths.Count;i++)
                        {
                            var lane=paths[i];
                            var axis=(lane.end-lane.start).normalized;
                            var side=new Vector2(-axis.y,axis.x)*lane.halfWidth;
                            if(axis.sqrMagnitude>.01f)
                                Strip(lane.start,lane.end,side,paths.Count>1?.15f:.25f);
                            if(lane.blast>0)
                            {
                                bool duplicate=false;
                                for(int j=0;j<i;j++)
                                    if((paths[j].impact-lane.impact).sqrMagnitude<.01f)duplicate=true;
                                if(!duplicate)Arc(lane.impact,lane.blast,AimAmber,.115f);
                            }
                            if(paths.fromPet)
                            {
                                Arc(lane.start,lane.halfWidth,color,.16f);
                                Arc(lane.end,lane.halfWidth,color,.19f);
                            }
                            if(paths.fromPet || me.hero=="magallan" && i>0 || me.hero=="chongyue")
                                AimArrow(At(lane.start),At(lane.end));
                        }
                        if(me.hero=="chongyue")Arc(paths.castPoint,.56f,AimAmber,.35f);
                    }
                    else switch(spec.area)
                    {
                        case SkillArea.Square:
                            Strip(to-Vector2.right*spec.radius,to+Vector2.right*spec.radius,Vector2.up*spec.radius,.21f);
                            break;
                        case SkillArea.Disk:
                            if(mine)Arc(to,1.8f,AimAmber,.22f);
                            if(spec.pick==SkillLock.Flame)Arc(to,7,AimAmber,.06f,360,true);
                            if(spec.secondary>0)Arc(to,spec.secondary+spec.Padding,AimAmber,.075f);
                            Arc(to,spec.radius+spec.Padding,color,.23f);
                            Boundary(finish-Vector2.right*5,finish+Vector2.right*5,color);
                            Boundary(finish-Vector2.up*5,finish+Vector2.up*5,color);
                            break;
                        case SkillArea.Sector:
                            Arc(from,spec.reach+spec.Padding,color,.22f,spec.angle);
                            if(spec.secondary>0)Arc(from,spec.secondary,AimAmber,0,spec.angle,true);
                            break;
                        case SkillArea.Aura:case SkillArea.Empower:
                            Arc(from,spec.reach,color,.14f);
                            break;
                        case SkillArea.Self:
                            Arc(from,2,AimMint,.11f);
                            break;
                        case SkillArea.Dash:
                            Arc(to,.8f,color,.4f);
                            if(spell=="flash")Arc(to,1.25f,HitBlue,0,360,true);
                            break;
                        case SkillArea.Strip:case SkillArea.Capsule:
                            var fill=Opacity(color,.23f);
                            bool round=spec.area==SkillArea.Capsule;
                            float radius=spec.radius+spec.Padding;
                            var center=At((from+to)*.5f);
                            Vector2 first=default,last=default;
                            for(int side=0;side<2;side++)
                            {
                                Vector2 normal=new Vector2(-dir.y,dir.x)*(side==0?1:-1);
                                int count=round?24:1;
                                for(int i=0;i<=count+7;i++)
                                {
                                    float t=Mathf.PI*i/count;
                                    var offset=round?normal*Mathf.Cos(t)-dir*((side==0?1:-1)*Mathf.Sin(t)):normal*(1-2*i);
                                    Vector2 a=side==0?from:to,b=side==0?to:from;
                                    var p=At(i<=count?a+offset*radius:Vector2.Lerp(a,b,(i-count)/8f)-normal*radius);
                                    if(i==0 && side==0)first=p;
                                    else {Tri(center,last,p,fill);Boundary(last,p,color);}
                                    last=p;
                                }
                            }
                            Tri(center,last,first,fill);Boundary(last,first,color);
                            if(lance)
                            {
                                Arc(to,radius,color,.18f,180);
                                // Short gilded chevrons emphasize direction even if
                                // the player drags only a few pixels from their feet.
                                var wing=new Vector2(-dir.y,dir.x)*.86f;
                                for(float step=1.6f;step+.5f<end.magnitude;step+=2.7f)
                                {
                                    var point=from+dir*step;
                                    var tail=point-dir*.57f;
                                    Boundary(At(tail+wing),At(point),color,1.5f);
                                    Boundary(At(tail-wing),At(point),color,1.5f);
                                }
                            }
                            if(spell==null && me.hero=="mlynar")Arc(to,.7f,color,.36f);
                            break;
                    }
                }
                if(!pulse)
                {
                    if(invalid)WarningArrow(start,finish);
                    else if(paths.Count>0 && (paths[0].blast>0 || me.hero=="lee" || paths.bloodColumn))AimArrow(start,At(paths[paths.Count/2].end));
                    else AimArrow(start,finish);
                    if(inesSweep && !invalid)Arc(to,.38f,blocked?AimAmber:DialIce,.18f);
                }
                if(capped || blocked)
                {
                    var outer=capped?pointer:At(from+wanted);
                    for(int i=0;i<12;i+=2)
                        Edge(Vector2.Lerp(finish,outer,i/12f),Vector2.Lerp(finish,outer,(i+1)/12f),AimRed,1.4f);
                }
                if(!invalid)foreach(var a in actors.Values)
                {
                    if(!SkillVisible(a))continue;
                    var u=a.unit;
                    if((lance || injector) && u!=target)continue;
                    bool ally=u.team==me.team;
                    bool primary=target==u || (spec.area==SkillArea.Empower || spec.area==SkillArea.Self) && u==me;
                    if(!primary)
                    {
                        if(spec.area==SkillArea.Lock || spec.pick==SkillLock.Trap)continue;
                        if(spell=="heal" && !ally)continue;
                        if(ally?(!spec.dual || u.kind!="hero"):!SkillEnemy(u,me))continue;
                        var offset=SkillPosition(u)-origin;
                        if(bottles?!grid.Contains(SkillPosition(u)):
                            paths.Count>0?!paths.Contains(u):!spec.Contains(offset,end,dir))continue;
                        if(spell==null && (me.hero=="silence2" && !ally ||
                            me.hero=="kaltsit" && slot==3 || me.hero=="wisdel" && slot==0 ||
                            me.hero=="magallan" && slot==1 && me.trio209?.mode!="frost" ||
                            me.hero=="duke234" && slot==1 && u.kind!="amber234"))continue;
                        if(spec.texas && slot==2 &&
                            (SkillLanding(origin+end,offset-end,false)-(offset-end)).sqrMagnitude>.001f)continue;
                    }
                    MarkSkillTarget(area,a,ally,primary || u==suggestion || u==paths.stoppedBy);
                    hits++;
                }
            }
            finally {GL.End();GL.PopMatrix();}
            if(spell!=null)
            {
                IndicatorHint=SummonerHint(spell,target,end,blocked,capped,hits);
                return true;
            }
            if(fist)
            {
                int power=Mathf.RoundToInt(100*(CalciumState.Read(me)?.charge??0));
                IndicatorHint="重拳    "+power+"%    "+(blocked?"遇墙停止":"松开冲锋")+"    距离 "+end.magnitude.ToString("0.0");
                return true;
            }
            if(me.hero=="saria" && spec.area==SkillArea.Aura)
            {
                var follow=slot==2?CalciumState.Read(me):null;
                if(follow!=null)
                    IndicatorHint=follow.phase=="ground"
                        ?$"钙质化    引导 {follow.remaining:0.0} 秒    半径 14.4"
                        :$"钙质化    可再次施放 {follow.remaining:0.0} 秒    半径 14.4";
                else IndicatorHint="药物配置    半径 11.7    治疗友方、伤害并减速敌方";
                return true;
            }
            if(injector)
            {
                IndicatorHint=invalid?"激素枪    请选择发射方向":target==null?"激素枪    首个有效目标    射程 13.5":
                    healing?"激素枪    预计治疗队友":"激素枪    预计命中敌方并眩晕 0.4 秒";
                return true;
            }
            if(lance)
            {
                IndicatorHint=target!=null?"骑枪突进    首名敌方干员拦截":blocked?"骑枪突进    地形截停":"骑枪突进    最远 10    敌方干员可拦截";
                return true;
            }
            if(returning){IndicatorHint="回锚    半径 6.3    范围内 "+hits;return true;}
            if(invalid && spec.pick==SkillLock.Operator)
            {
                IndicatorHint=OperatorTargeting.Hint(me.hero);
                return true;
            }
            if(spec.pick==SkillLock.Flame)
            {
                IndicatorHint=invalid?"范围内无可见敌方干员":"锁定敌方    爆炸半径 4 → 7";
                return true;
            }
            if(paths.tooFar){IndicatorHint="超出 Mon3tr 的冲锋距离";return true;}
            if(bottles)
            {
                IndicatorHint=grid.count==0?"中心落点受阻":$"香槟 × {grid.count}    消耗 {(grid.count-1)/4} 枚    可触发 {hits}";
                return true;
            }
            if(invalid && me.hero=="swire2" && slot==0){IndicatorHint="请选择范围内受伤的友方干员";return true;}
            string size=paths.bloodColumn?(paths.stoppedBy!=null?"首名干员截断":"贯穿小兵"):mine?"触发 1.8   爆炸 4.5":
                paths.Count>0 && paths[0].blast>0?(slot==2?"D12 × 3   爆炸 4.5":"爆炸半径 4"):
                paths.fromPet?"Mon3tr 冲锋":paths.Count>1?(me.hero=="lee"?"符咒 × 3":"激光 × "+paths.Count):
                me.hero=="chongyue" && paths.Count==1?"落点出拳 3":
                spell==null && me.hero=="mlynar" && slot<2?(slot==1?"穿过蓄刃":"突进斩击"):
                spell==null && me.hero=="dionysus" && slot==0?"双波 · 首波续段":
                spec.area==SkillArea.Square?$"边长 {2*spec.radius:0.#}":
                spec.area==SkillArea.Sector?$"扇形 {spec.angle:0}°":
                spec.area==SkillArea.Strip || spec.area==SkillArea.Capsule?$"宽 {(spec.radius+spec.Padding)*2:0.#}":
                spec.area==SkillArea.Disk?$"半径 {spec.radius+spec.Padding:0.##}":
                spec.area==SkillArea.Dash?$"位移 {end.magnitude:0.#}":
                spec.area==SkillArea.Empower?"强化普攻":spec.area==SkillArea.Aura?"自身范围":"单体";
            if(spec.secondary>0)size+=slot==0?"   外圈沉默":$"   剑雨 {spec.secondary+spec.Padding:0.##}";
            string state=invalid?(target==null && spec.NeedsTarget?"未锁定":"落点受阻"):
                blocked?"地形截断":capped?"已限距":spec.pick==SkillLock.Trap && target!=null?"预判触发":target!=null?(target==me?"自身":target.team==me.team?"锁定友方":"锁定敌方"):
                spec.area==SkillArea.Dash || spec.area==SkillArea.Empower?"":$"范围内 {hits}";
            if(spec.area==SkillArea.Self){IndicatorHint="自身施放";return true;}
            if(placement && !invalid && !capped && (me.hero=="kaltsit" && slot==3 || me.hero=="wisdel" && slot==0 ||
                me.hero=="magallan" && slot==1 && me.trio209?.mode!="frost"))state="部署";
            IndicatorHint=$"射程 {spec.reach:0.#}    {size}    {state}";
            return true;
        }
    }
}

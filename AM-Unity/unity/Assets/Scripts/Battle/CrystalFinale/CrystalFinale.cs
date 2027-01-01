#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class LanClient
    {
        Battlefield.CrystalFinale finale257;

        void StartCrystal257(Snapshot view)
        {
            if(finale257!=null || battlefield==null || playingReplay!=null || rulesTraining!=null ||
               (nativeRoom==null && room==null && (localMatch==null || options.training)))return;
            battlefield.CancelMapPing();
            // Presentation only. The server has already decided the winner.
            try
            {
                finale257=Battlefield.CrystalFinale.Open(battlefield,view,options.team);
                if(finale257!=null)finale257.CaptionStyle(DarkLayout,LargeLayout);
                finale257?.Begin(media?.BattleLevel??0);
            }
            catch(Exception e){EndCrystal257();Debug.LogWarning("Core finale skipped: "+e.Message);}
        }

        void EndCrystal257()
        {
            var old=finale257;finale257=null;
            old?.Dispose();
        }

        void AdvanceCrystal257()
        {
            try
            {
                if(!finale257.Advance(battlefield,localView) ||
                    (finale257.CanSkip && Application.isFocused && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) ||
                        (Input.touchCount==1 && Input.GetTouch(0).phase==TouchPhase.Began))))
                    EndCrystal257();
            }
            catch(Exception e){EndCrystal257();Debug.LogWarning("Core finale interrupted: "+e.Message);}
        }

        bool DrawCrystal257()
        {
            if(finale257==null)return false;
            var ev=Event.current;
            if(GUIUtility.hotControl!=0)GUIUtility.hotControl=0;
            if(ev.type==EventType.Repaint)
            {
                var old=GUI.matrix;
                try { GUI.matrix=Matrix4x4.identity;finale257.Paint(interfaceFont); }
                catch(Exception e){EndCrystal257();Debug.LogWarning("Core finale ended: "+e.Message);}
                finally{GUI.matrix=old;}
            }
            else if(ev.isMouse || ev.isKey || ev.type==EventType.ScrollWheel)
            {
                bool skip=finale257.CanSkip && ((ev.type==EventType.MouseDown && ev.button==0) ||
                    ev.type==EventType.KeyDown && (ev.keyCode==KeyCode.Escape || ev.keyCode==KeyCode.Space));
                ev.Use();
                if(skip)finale257.Skip();
            }
            return true;
        }
    }

    public sealed partial class Battlefield
    {
        // The camera and all temporary visuals are borrowed only while the finished frame is frozen.
        internal sealed partial class CrystalFinale : IDisposable
        {
            internal const float Impact=1.27f, Result=2.35f, End=4.05f;
            readonly Battlefield field;
            readonly Snapshot finished;
            readonly Actor site;
            readonly Camera cam;
            readonly bool blue,won,duel,far;
            readonly float startSize,gemRise,gemScale;
            readonly Vector3 eye,feet,gem;
            readonly Quaternion rotation;
            readonly List<(Renderer renderer,SpriteRenderer image,Color tint)> blockers=
                new List<(Renderer,SpriteRenderer,Color)>(24);
            readonly Color hue,hot,ice,ink;
            readonly Material draw;
            readonly double started;
            bool hidden,broken,skip,released;
            float time,span,wide;
            Vector2 focus,ground;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            internal bool BurstVisible => broken && time>=Impact+.18f && time<Impact+.85f;
#endif
            internal bool CanSkip=>time>=Impact+.32f;
            internal void Skip()=>skip=true;

            internal static CrystalFinale Open(Battlefield f,Snapshot v,string team)
            {
                if(v?.units==null || (v.winner!="A" && v.winner!="E") || (team!="A" && team!="E") ||
                   f.current!=v || !f.camera || !f.camera.orthographic)return null;
                var loser=v.winner=="A"?"E":"A";
                foreach(var u in v.units)
                {
                    if(u==null || u.kind!="base" || u.team!=loser || u.alive || !(u.hp<=0) ||
                       string.IsNullOrEmpty(u.id) || !f.actors.TryGetValue(u.id,out var a) || !a.root ||
                       (!a.standing && (!a.image || !a.image.sprite)))continue;
                    var shader=Shader.Find("Hidden/Internal-Colored");
                    if(shader && shader.isSupported)return new CrystalFinale(f,v,a,loser=="A",team==v.winner,shader);
                }
                return null;
            }

            CrystalFinale(Battlefield f,Snapshot v,Actor a,bool isBlue,bool victory,Shader shader)
            {
                field=f;finished=v;cam=f.camera;site=a;blue=isBlue;won=victory;
                started=Time.realtimeSinceStartupAsDouble;
                rotation=cam.transform.rotation;eye=cam.transform.position;startSize=cam.orthographicSize;
                feet=a.root.transform.position;duel=f.artMap==DuelArt220.Id;
                // The authored crys transform is 7.10 above a .21 plinth. Sprite offsets are measured
                // from their imported pivots, not from the centre of the terrain tile.
                gemRise=7.31f;
                gemScale=1;
                if(!site.standing)
                {
                    var shape=a.image.sprite.bounds;
                    float units=a.image.transform.lossyScale.y;
                    float rise=(shape.min.y+shape.size.y*(duel?.508f:.565f))*units;
                    gemRise=rise/Max(.25f,cam.transform.up.y);
                    gemScale=Clamp(shape.size.y*units*(duel?.043f:.061f),.58f,1.15f);
                }
                gem=feet+Vector3.up*gemRise;
                var at=cam.WorldToViewportPoint(gem);
                far=Abs(at.x-.5f)>.60f || Abs(at.y-.5f)>.66f;
                hue=Hex(blue?0x11cfff:0xff392c);
                hot=Hex(blue?0x82f7ff:0xffb34c);
                ice=Hex(blue?0xeaffff:0xfff6d8);
                ink=Hex(blue?0x062058:0x61071c);
                BuildDebris();
                draw=new Material(shader){name="Terminal refraction",hideFlags=HideFlags.HideAndDontSave};
                draw.SetInt("_Cull",(int)CullMode.Off);
                draw.SetInt("_ZWrite",0);
                draw.SetInt("_ZTest",(int)CompareFunction.Always);
                draw.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
                draw.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            }

            internal void Begin(float audioLevel)
            {
                field.ClearHover();
                if(site.standing){site.ruin.SetActive(false);site.standing.SetActive(true);}
                else site.root.SetActive(true);
                // Leave every actor and simulation transform intact; only fade obstructing renderers.
                var pieces=new List<Renderer>(8);
                foreach(var actor in field.actors.Values)
                {
                    if(actor==site || !actor.root || !actor.root.activeSelf || actor.unit==null ||
                       actor.unit.kind=="tower" || actor.unit.kind=="base")continue;
                    var offset=actor.root.transform.position-feet;
                    if(Abs(offset.x)>13 || Abs(offset.z)>16)continue;
                    actor.root.GetComponentsInChildren(false,pieces);
                    foreach(var part in pieces)
                    {
                        if(part.forceRenderingOff)continue;
                        var image=part as SpriteRenderer;
                        blockers.Add((part,image,image?image.color:Color.white));
                    }
                }
                SoundStart(audioLevel);
                UpdateCamera();
            }

            internal bool Advance(Battlefield f,Snapshot v)
            {
                time=(float)(Time.realtimeSinceStartupAsDouble-started);
                if(skip || !(time<End) || f!=field || v!=finished || !cam || !site.root)return false;
                UpdateCamera();
                return true;
            }

            void UpdateCamera()
            {
                SoundTick();
                if(!hidden)
                {
                    float opacity=1-Ease(0,.20f,time);
                    hidden=opacity<=0;
                    foreach(var part in blockers)
                    {
                        if(!part.renderer)continue;
                        if(hidden)part.renderer.forceRenderingOff=true;
                        else if(part.image)part.image.color=A(part.tint,part.tint.a*opacity);
                    }
                }
                float d=time-Impact;
                if(!broken && d>=0){broken=true;ShowRuin();}
                if(far && time<.18f)
                {
                    span=cam.orthographicSize;wide=span*cam.aspect;
                    return;
                }
                // Never scan the whole map across the screen if the player was looking at the other end.
                float progress=Ease(0,far?.85f:.75f,far?time-.18f:time);
                float pre=Ease(.26f,Impact,time),release=Ease(0,.65f,d);
                float finalSize=Lerp(13.4f,9.5f,pre)+release*4.6f+Ease(.68f,2.6f,d)*1.15f;
                if(duel)finalSize*=.87f;
                finalSize*=Max(1,1.30f/Max(cam.aspect,.5f));
                float hit=Max(0,d);
                float kick=d<0?0:Exp(-6.7f*hit);
                cam.orthographicSize=Lerp(far?21:startSize,finalSize,progress)-kick*.82f;
                var up=rotation*Vector3.up;
                var anchor=Vector3.Lerp(gem,feet,release*.65f)-up*.40f;
                var view=anchor-cam.transform.forward*(field.extent+60);
                var origin=far?view+up*3:eye;
                cam.transform.position=Vector3.Lerp(origin,view,progress)+
                    (cam.transform.right*Sin(hit*77)*.18f+up*Cos(hit*64)*.24f)*kick;
                span=cam.orthographicSize;wide=span*cam.aspect;
                Vector2 Project(Vector3 pos)
                {
                    Vector3 p=cam.WorldToViewportPoint(pos);
                    return new Vector2((p.x-.5f)*2*wide,(p.y-.5f)*2*span);
                }
                focus=Project(gem);ground=Project(feet);
            }

            void ShowRuin()
            {
                if(!site.root)return;
                if(site.standing){site.standing.SetActive(false);if(site.ruin)site.ruin.SetActive(true);}
                else site.root.SetActive(false);
            }

            public void Dispose()
            {
                if(released)return;
                released=true;
                SoundStop();
                DestroyOwned(draw);
                ShowRuin();
                foreach(var part in blockers)
                {
                    if(!part.renderer)continue;
                    part.renderer.forceRenderingOff=false;
                    if(part.image)part.image.color=part.tint;
                }
                if(cam){cam.orthographicSize=startSize;cam.transform.SetPositionAndRotation(eye,rotation);}
            }
        }
    }
}
#endif

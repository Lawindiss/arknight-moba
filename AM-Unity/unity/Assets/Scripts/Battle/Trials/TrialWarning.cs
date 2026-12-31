#if UNITY_STANDALONE_WIN
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        void DrawWarnings35(Rect area)
        {
            if(Event.current.type!=EventType.Repaint||battlefield==null||!options.trial||playingReplay!=null||nativeRoom!=null||room!=null)return;
            var cc=localView.contract35;
            if(cc.attempt!=trialAttempt29||cc.markers==null||cc.markers.Length==0)return;
            var old=GUI.matrix;
            Vector2 Project(float x,float z)=>battlefield.GroundScreen(area,x,z);
            void Segment(Vector2 a,Vector2 b,Color c,float size=2)
            {
                Vector2 v=b-a;if(v.sqrMagnitude<.001f)return;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,a);
                DeployFill(new Rect(a.x,a.y-size*.5f,v.magnitude+1,size),c);
                GUI.matrix=old;
            }
            try
            {
                foreach(var mark in cc.markers)
                {
                    float dt=mark.until-localView.time;if(dt<=0)continue;
                    var center=Project(mark.x,mark.z);
                    var urgent=mark.type=="trace"||mark.type=="fall"||mark.type=="burst";
                    var color=urgent?new Color(1,.29f,.18f,.94f):yellow35;
                    if(mark.length>0)
                    {
                        Vector2 A(float f,float side)=>Project(mark.x+mark.dx*f-mark.dz*side,mark.z+mark.dz*f+mark.dx*side);
                        var a=A(0,mark.r);var b=A(0,-mark.r);var d=A(mark.length,mark.r);var e=A(mark.length,-mark.r);
                        Segment(a,b,color);Segment(a,d,color);Segment(d,e,color);Segment(e,b,color);
                        for(int i=0;i<=16;i++)
                        {
                            float f=mark.length*i/16;
                            Segment(A(f,mark.r),A(f,-mark.r),new Color(1,.17f,.07f,.18f),3);
                        }
                        center=A(mark.length*.58f,0);
                    }
                    else
                    {
                        Vector2 Ring(float angle)=>Project(mark.x+Mathf.Cos(angle)*mark.r,mark.z+Mathf.Sin(angle)*mark.r);
                        var a=Ring(0);
                        for(int i=1;i<=40;i++){var b=Ring(i*(Mathf.PI/20));Segment(a,b,color);a=b;}
                    }
                    if(!area.Contains(center))continue;
                    bool tower=mark.type=="shield";
                    string caption=tower?"塔盾  "+mark.count:mark.type=="flag"?"拔旗  "+mark.count+"/3":
                        mark.type=="burst"?"破茧":mark.type=="feast"?"吞噬":mark.type=="trace"?"余刃":"落剑";
                    float w=tower?161:136;
                    var rect=new Rect(center.x-w*.5f,center.y-(tower?64:mark.type=="flag"?45:24),w,24);
                    DeployFill(rect,new Color(.07f,.08f,.1f,.91f));
                    Word35(rect,caption+"   "+dt.ToString("0.0")+"s",13,color,true,TextAnchor.MiddleCenter);
                    if(tower)DeployFill(new Rect(rect.x,rect.yMax,w*Mathf.Clamp01((float)mark.count/Mathf.Max(1,mark.max)),4),color);
                    if(mark.type=="flag"){DeployFill(new Rect(center.x-2,rect.yMax,3,20),paper35);DeployFill(new Rect(center.x+1,rect.yMax,17,10),red35);}
                }
            }
            finally{GUI.matrix=old;}
        }
    }
}
#endif

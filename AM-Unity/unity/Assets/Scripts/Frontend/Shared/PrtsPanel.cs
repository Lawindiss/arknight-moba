using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color PrtsCyan = new Color32(28,194,242,255);
        static readonly Color PrtsBlack = new Color32(18,21,24,255);
        static readonly Color PrtsGrey = new Color32(45,50,55,255);
        static readonly Color PrtsPale = new Color32(205,212,216,255);
        static Texture2D prtsFade,prtsSide;
        GUIStyle prLogo, prThin, prTab, prLight, prName, prSub, prAccent;
        void InitPrts()
        {
            if(prLogo!=null)return;
            prLogo=TerminalText(17,Color.white,true);
            prLogo.fontStyle=FontStyle.BoldAndItalic;
            prThin=TerminalText(9,PrtsPale);
            prTab=TerminalText(10,Color.white,true,TextAnchor.MiddleCenter);
            prLight=TerminalText(10,Ink,true,TextAnchor.MiddleCenter);
            prName=TerminalText(11,Color.white,true);
            prSub=TerminalText(8,PrtsCyan,true);
            prAccent=TerminalText(10,PrtsCyan,true);
        }
        // Create only two shared ramps. Tint at draw time, including transparent fades over artwork.
        static Texture2D PrtsGradient(bool side)
        {
            var tex=side?prtsSide:prtsFade;
            if(tex!=null)return tex;
            tex=new Texture2D(side?64:1,side?1:64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            for(int i=0;i<64;i++)
                tex.SetPixel(side?i:0,side?0:i,new Color(1,1,1,1-Mathf.SmoothStep(0,1,i/63f)));
            tex.Apply(false,true);
            if(side)prtsSide=tex;else prtsFade=tex;
            return tex;
        }
        static void PrtsShade(Rect rect, Color c, bool side=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Color prior=GUI.color;
            GUI.color=c;GUI.DrawTexture(rect,PrtsGradient(side));GUI.color=prior;
        }
        static void PrtsFrame(Rect a,Color c,float t=1)
        {
            DeployFill(new Rect(a.x,a.y,a.width,t),c);
            DeployFill(new Rect(a.x,a.yMax-t,a.width,t),c);
            DeployFill(new Rect(a.x,a.y,t,a.height),c);
            DeployFill(new Rect(a.xMax-t,a.y,t,a.height),c);
        }
        static void PrtsGround(float w,float h)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeployFill(new Rect(0,0,w,h),new Color32(228,232,233,255));
            var rule=new Color(0,0,0,.045f);
            for(float x=0;x<w;x+=22)DeployFill(new Rect(x,0,.6f,h),rule);
            for(float y=0;y<h;y+=22)DeployFill(new Rect(0,y,w,.6f),rule);
            TerminalLine(new Vector2(w*.73f,-60),new Vector2(w*.38f,h+60),w*.31f,new Color(0,0,0,.065f));
            TerminalLine(new Vector2(w*.50f,-60),new Vector2(w*.15f,h+60),w*.13f,new Color(1,1,1,.21f));
            PrtsShade(new Rect(0,h*.21f,w,h*.8f),new Color32(17,21,25,244));
        }
        bool PrtsButton(Rect rect,string text,bool prime=false)
        {
            bool hit=GUI.Button(rect,GUIContent.none,GUIStyle.none);
            if(hit)UiSound(text=="×" || text.StartsWith("返回",StringComparison.Ordinal) ||
                text.StartsWith("退出",StringComparison.Ordinal)?UiCue.Back:prime?UiCue.Confirm:UiCue.Tap);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hover=GUI.enabled && rect.Contains(Event.current.mousePosition);
            DeployFill(rect,prime?(hover?Color.white:PrtsCyan):hover?new Color32(65,79,89,255):PrtsGrey);
            if(prime)
            {
                TerminalLine(new Vector2(rect.xMax-28,rect.yMax-1),new Vector2(rect.xMax-12,rect.y+1),3,new Color(1,1,1,.43f));
                GUI.Label(rect,text,depButton);
            }
            else GUI.Label(rect,text,prTab);
            return hit;
        }
    }
}

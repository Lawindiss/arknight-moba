using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Gold marks the primary action. Cyan, a check or an underline marks the current choice.
        static readonly Color Gilt = new Color32(255,203,61,255);
        static readonly Color GiltOver = new Color32(255,218,106,255);
        static readonly Color Ivory = new Color32(248,249,249,255);
        static readonly Color Frost = new Color32(138,219,245,255);
        static readonly Color DeepBlue = new Color32(14,17,21,255);
        static readonly Color Brass = new Color32(199,158,50,255);
        static readonly Color Bevel = new Color32(191,207,214,86);
        static readonly Color Chalk = new Color32(229,232,231,255);
        static readonly Color Graphite = new Color32(24,28,32,255);
        const TextAnchor LeftText = TextAnchor.MiddleLeft, RightText = TextAnchor.MiddleRight;
        readonly Dictionary<int,GUIStyle> hallType = new Dictionary<int,GUIStyle>();

        static Rect InsetBox(Rect r,float n) => new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        static Rect SkySquare(Vector2 c,float size) => new Rect(c.x-size*.5f,c.y-size*.5f,size,size);
        static Color Opacity(Color color,float a) => new Color(color.r,color.g,color.b,a);
        bool SkyOver(Rect rect) => !TouchInterface && GUI.enabled && rect.Contains(Event.current.mousePosition);

        void SkyText(Rect r,string label,int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter,
            bool bold=true,bool shadow=false)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(label))return;
            int key=(int)anchor*256+size*2+(bold?1:0);
            if(!hallType.TryGetValue(key,out var style))
                hallType[key]=style=TerminalText(size,Color.white,bold,anchor);
            if(shadow)BattleLabel(new Rect(r.x+.5f,r.y+1.25f,r.width,r.height),label,style,Opacity(DeepBlue,.86f));
            BattleLabel(r,label,style,color);
        }

        // Stretch the opaque edge column across the flat part of the panel.
        // One quad avoids both gaps and doubled alpha at fractional UI scales.
        void SlopedFill(Rect r,float slope,Color color)
        {
            if(Event.current.type!=EventType.Repaint || r.width<=0 || r.height<=0)return;
            if(slope<=0){DeployFill(r,color);return;}
            var shape=MarkTexture(Mark.Wedge);
            var prior=GUI.color;
            GUI.color=color;
            float u=(1f-1f/shape.width)*r.width/slope;
            GUI.DrawTextureWithTexCoords(r,shape,new Rect(0,0,u,1));
            GUI.color=prior;
        }

        void HallIcon(Rect r,int id)
        {
            DrawMark(InsetBox(r,r.width*.16f),(Mark)id,Ivory);
        }

        void SkyRule(Rect r,Color color)
        {
            DeployFill(new Rect(r.x,r.center.y-.5f,r.width,1),color);
        }

        void SkySurface(Rect r,bool active=false)
        {
            DeployFill(r,active?HeaderBlue:Card);
            if(active)DeployFill(new Rect(r.x,r.y,3,r.height),Gilt);
        }

        // Only the primary action and the alternate, held exit use colour.
        void ActionPlate(Rect r,int row,bool hot)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Color face=row==0?(hot?GiltOver:Gilt):
                row==1?(hot?Line:Paper):new Color32(100,42,43,255);
            DeployFill(r,GUI.enabled?face:HeaderBlue);
            if(row==2)Glass(r,new Color32(212,96,91,255),0,1);
            if(row==0 && GUI.enabled)
                DeployFill(new Rect(r.x,r.yMax-1.5f,r.width,1.5f),Brass);
        }

        bool SkyCommand(Rect r,string label,bool gold=true,int size=16,bool preview=false)
        {
            bool hit=!preview && GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            // The click was already gated by GUI.enabled above. Restore the
            // normal paint multiplier so an inactive label stays legible.
            bool enabled=GUI.enabled;
            ActionPlate(r,gold?0:1,SkyOver(r));
            int fit=Mathf.Min(size,Mathf.FloorToInt(r.width*.84f/Mathf.Max(1,label.Length)));
            if(!enabled)GUI.enabled=true;
            SkyText(r,label,Mathf.Max(11,fit),!enabled?Muted:gold?Ink:Ivory);
            GUI.enabled=enabled;
            return hit;
        }

        void DrawUtilityIcon(Vector2 center,Mark icon,Color color)
        {
            DrawMark(SkySquare(center,23),icon,color);
            if(icon==Mark.Help)SkyText(SkySquare(center-Vector2.up*.3f,20),"?",14,color);
        }

        bool UtilityButton(Rect r,Mark icon,string caption=null,bool light=false)
        {
            bool click=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return click;
            bool over=SkyOver(r);
            if(over)DeployFill(r,light?Graphite:DockOver);
            var c=new Vector2(r.center.x,r.center.y-(caption==null?0:7));
            var tint=light?(over?Ivory:Graphite):over?Gilt:Ivory;
            DrawUtilityIcon(c,icon,tint);
            if(caption!=null)SkyText(new Rect(r.x,r.center.y+4,r.width,18),caption,11,tint,bold:false);
            return click;
        }
    }
}

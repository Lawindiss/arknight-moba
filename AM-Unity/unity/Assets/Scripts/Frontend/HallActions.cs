using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Only the current cover, besides the two startup images, needs to
        // stay resident. Never unload a portrait shared with cards or HUD.
        string coverId;
        Texture2D activeCover;
        Texture2D HallPortrait(ContentEntry hero)
        {
            if(hero==null)return null;
            if(hero.id!=coverId)
            {
                if(activeCover!=null)Resources.UnloadAsset(activeCover);
                coverId=hero.id;
                activeCover=coverId=="ulpian" || coverId=="chen"?null:
                    Resources.Load<Texture2D>("FrontEnd/Posters/"+coverId);
            }
            var sheet=coverId=="ulpian"?firstPortrait:coverId=="chen"?titlePortrait:activeCover;
            return sheet!=null?sheet:PortraitOf(hero);
        }

        void HallBackdrop(Rect screen)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var texture=HallPortrait(RosterHero(options.hero));
            if(hallHidden)
            {
                DeployFill(screen,Graphite);
                if(texture!=null)GUI.DrawTexture(screen,texture,ScaleMode.ScaleToFit);
                return;
            }
            DrawPoster(screen,texture,false);
        }

        void DrawPoster(Rect screen,Texture2D texture,bool title)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float w=screen.width,h=screen.height;
            var safe=MobileSafe(screen);
            if(safe.width<=0 || safe.height<=0)return;
            float tilt=safe.width*(title?.135f:HallLayout.Slant)/safe.height;
            float cut=safe.x+safe.width*(title?.429f:HallLayout.Cut)-(h-safe.yMax)*tilt;
            float slope=h*tilt;
            float end=cut+slope;
            var cover=new Rect(0,0,end,h);
            DeployFill(screen,new Color32(63,76,91,255));
            Fade(screen,new Color32(158,173,183,192),true,true);
            if(texture!=null)
            {
                // Keep a face near its native centre even when a very wide
                // screen crops the top and bottom of the square portrait.
                bool chen=texture==titlePortrait,ulpian=texture==firstPortrait;
                float aspect=end*texture.height/(h*texture.width);
                float size=chen?.56f:ulpian?.575f:texture==activeCover?.88f:1;
                float u=size*Mathf.Min(1,aspect),v=size*Mathf.Min(1,1/aspect);
                float eye=chen?.603f:ulpian?.528f:coverId=="ceobe"?.70f:.63f;
                float x=Mathf.Clamp((chen?.48f:ulpian?.65f:.5f)-u*.5f,0,1-u);
                float y=Mathf.Clamp(eye-v*.596f,0,1-v);
                GUI.DrawTextureWithTexCoords(cover,texture,new Rect(x,y,u,v));
            }
            if(!title)
            {
                Fade(new Rect(0,0,end,h*.35f),new Color32(8,12,17,190),true,true);
                Fade(new Rect(0,h*.50f,end,h*.5f),new Color32(8,12,17,246),true);
                Fade(new Rect(0,h*.71f,end,h*.29f),new Color32(8,12,17,183),true);
            }
            else Fade(new Rect(0,h*.8f,end,h*.2f),Opacity(Ink,.43f),true);
            SlopedFill(new Rect(cut-12,0,w-cut+12,h),slope,Opacity(Chalk,.42f));
            SlopedFill(new Rect(cut,0,w-cut,h),slope,title?Graphite:Chalk);
            var line=new Vector2(slope,-h);
            if(title)
            {
                var origin=new Vector2(cut,h)+line*.64f;
                TerminalLine(origin,origin+line*.18f,3,Gilt);
                return;
            }
            // Movement is confined to the margin. Text, targets and artwork
            // never shift under a player's finger.
            float t=hallMotion?Mathf.Sin(.63f*Time.unscaledTime)*.048f:0;
            var p=new Vector2(cut,h)+line*(.18f+t);
            TerminalLine(p,p+line*.22f,5,Gilt);
        }

        bool HallAction(Rect r,bool squad,float tilt)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hot=SkyOver(r);
            float d=r.height*tilt;
            var ink=squad?Graphite:Ivory;
            var sub=squad?new Color32(78,85,93,255):new Color32(186,196,202,255);
            SlopedFill(r,d,squad?hot?Color.white:Ivory:hot?Paper:Graphite);
            float x=r.x+d+9;
            float size=Mathf.Min(37,r.height*.47f);
            DrawMark(SkySquare(new Vector2(x+size*.5f,r.center.y),size),squad?Mark.Squad:Mark.Battle,ink);
            x+=size+16;
            SkyText(new Rect(x,r.center.y-27,r.xMax-x-32,33),squad?"联机组队":"单人对战",21,ink,LeftText);
            SkyText(new Rect(x+1,r.center.y+6,r.xMax-x-28,21),squad?"创建房间   /   加入房间":"5v5   /   1v1   /   训练",12,sub,LeftText,false);
            TerminalArrow(new Vector2(r.xMax-(hot?15:20),r.center.y),ink,5);
            return hit;
        }

        bool QuickBattle(Rect r,float tilt)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hot=SkyOver(r);
            float d=r.height*tilt;
            SlopedFill(r,d,hot?GiltOver:Gilt);
            var label=options.draft?"进入禁选":options.training?"快速训练":"快速开战";
            float x=r.x+d+12;
            SkyText(new Rect(x,r.y,r.xMax-x-56,r.height),label,24,Ink,LeftText);
            DrawMark(SkySquare(new Vector2(r.xMax-(hot?29:36),r.center.y),27),Mark.Advance,Ink);
            return hit;
        }

        void DrawCurrentOperator(Rect r)
        {
            var hero=RosterHero(options.hero);
            if(hero==null)return;
            bool hot=SkyOver(r);
            float x=r.x;
            int font=Mathf.Min(31,Mathf.FloorToInt((r.width-45)/Mathf.Max(1,hero.name.Length)));
            DeployFill(new Rect(x,r.y+9,3,12),Gilt);
            SkyText(new Rect(x+10,r.y,200,29),"出战干员",12,Ivory,LeftText,shadow:true);
            SkyText(new Rect(x-2,r.y+23,r.width,47),hero.name,font,hot?Gilt:Ivory,LeftText,shadow:true);
            SkyText(new Rect(x,r.y+69,r.width,24),hero.role,13,Body,LeftText,false,true);
            float a=x+Mathf.Min(r.width-40,hero.name.Length*font+18);
            TerminalArrow(new Vector2(a+(hot?3:0),r.y+49),hot?Gilt:Ivory,5);
        }
    }
}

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

        void DrawPoster(Rect screen,Texture2D texture)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float w=screen.width,h=screen.height;
            var safe=MobileSafe(screen);
            if(safe.width<=0 || safe.height<=0)return;
            float tilt=safe.width*.135f/safe.height;
            float cut=safe.x+safe.width*.429f-(h-safe.yMax)*tilt;
            float slope=h*tilt;
            float end=cut+slope;
            var cover=new Rect(0,0,end,h);
            DeployFill(screen,new Color32(63,76,91,255));
            Fade(screen,new Color32(158,173,183,192),true,true);
            if(texture!=null)
            {
                // Keep a face near its native centre even when a very wide
                // screen crops the top and bottom of the square portrait.
                float aspect=end*texture.height/(h*texture.width);
                float u=.56f*Mathf.Min(1,aspect),v=.56f*Mathf.Min(1,1/aspect);
                float x=Mathf.Clamp(.48f-u*.5f,0,1-u);
                float y=Mathf.Clamp(.603f-v*.596f,0,1-v);
                GUI.DrawTextureWithTexCoords(cover,texture,new Rect(x,y,u,v));
            }
            Fade(new Rect(0,h*.8f,end,h*.2f),Opacity(Ink,.43f),true);
            SlopedFill(new Rect(cut-12,0,w-cut+12,h),slope,Opacity(Chalk,.42f));
            SlopedFill(new Rect(cut,0,w-cut,h),slope,Graphite);
            var line=new Vector2(slope,-h);
            var origin=new Vector2(cut,h)+line*.64f;
            TerminalLine(origin,origin+line*.18f,3,Gilt);
        }
    }
}

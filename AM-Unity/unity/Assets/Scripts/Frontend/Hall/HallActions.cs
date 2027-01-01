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

        void BoardBackdrop(Rect screen)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(boardCity==null)boardCity=Resources.Load<Texture2D>(HallArt+"Board");
            if(boardCity!=null)GUI.DrawTexture(screen,boardCity,ScaleMode.ScaleAndCrop);
            else DeployFill(screen,HallLine);
        }

        void DrawPoster(Rect screen,Texture2D texture)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(hallCity==null)hallCity=Resources.Load<Texture2D>(HallArt+"City");
            if(hallShade==null)hallShade=Resources.Load<Texture2D>(HallArt+"Shade");
            GUI.DrawTexture(screen,hallCity,ScaleMode.ScaleAndCrop);
            var safe=MobileSafe(screen);
            if(texture!=null)
            {
                bool chen=texture==titlePortrait;
                bool compact=!chen && texture!=firstPortrait && texture!=activeCover;
                float w=screen.width,h=screen.height;
                float size=Mathf.Min(safe.width,safe.height*1.92f);
                float width=size*(chen?1.32f:compact?.67f:.98f);
                float height=width*texture.height/texture.width;
                float center=safe.x+safe.width*.338f;
                float x=center-width*(chen?.48f:.5f);
                float y=h*(chen?.365f:.42f)-height*(chen?.4f:.42f);
                if(compact)
                {
                    width=Mathf.Min(w*.73f,h*1.32f);
                    height=h;
                    x=0;y=0;
                }
                if(texture==firstPortrait)x-=width*.145f;
                var poster=new Rect(x,y,width,height);
                if(!chen && HallEffects())
                {
                    var uv=new Rect(0,0,1,1);
                    if(compact)
                    {
                        float aspect=width*texture.height/(height*texture.width);
                        uv.width=Mathf.Min(1,aspect);
                        uv.height=Mathf.Min(1,1/aspect);
                        uv.center=new Vector2(.5f,.5f);
                    }
                    hallSurface.SetVector("_Region",new Vector4(uv.x+.58f*uv.width,uv.xMax,0,0));
                    HallSurface(poster,texture,uv,0);
                }
                else GUI.DrawTexture(poster,texture,ScaleMode.ScaleAndCrop);
            }
            GUI.DrawTexture(screen,hallShade);
        }
    }
}

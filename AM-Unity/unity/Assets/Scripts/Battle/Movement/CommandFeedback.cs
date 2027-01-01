using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        const float CommandLifetime=.39f;
        Texture2D commandGlyphs;
        Vector2 commandGround;
        string commandTarget;
        float commandUntil;
        bool readyRifle,rifleLeft;
        float rifleAt;

        // Begin lifting the rifle on input, then let the first authoritative
        // snapshot take over. A fast attack can fit between two snapshots.
        void PrepareRifle(BattleOrder order)
        {
            var a=followedActor;
            if(order.action!="cursorAttack" || a?.sheet==null || a.pose.row>1)return;
            var u=a.unit;
            if((u.hero!="exusiai" && u.hero!="ray") || !u.alive || u.stun>0 ||
                u.basicAttackCd199>1e-8f || u.attack188?.phase=="windup")return;
            var target=LockedEnemy(u,order.target);
            if(target==null)return;
            rifleLeft=Mathf.Abs(target.x-u.x)>.05f ? target.x<u.x : u.face<0;
            rifleAt=Time.unscaledTime;
            readyRifle=true;
        }

        void DrawRifleAim(Actor a,ref int row,ref float phase)
        {
            if(!readyRifle || row>1 || a.blendDuration>0 || guestMotion?.Active==true)return;
            float age=Time.unscaledTime-rifleAt;
            if(age<0 || age>.075f)
            {
                readyRifle=false;
                a.image.flipX=a.stride.Left;
                return;
            }
            // Stay strictly before the firing key until the VM releases it.
            float limit=Mathf.Max(0,a.sheet.attackPoint-1f/Mathf.Max(1,a.sheet.columns));
            row=2;
            phase=limit*Mathf.Clamp01(age/.10f);
            a.image.flipX=rifleLeft;
        }

        // Acknowledge the local gesture immediately. It never changes the selected
        // unit, moves an actor, or predicts whether the simulation accepts a hit.
        internal void NoteCommand(BattleOrder order)
        {
            // The stick movement queued immediately behind an attack is for
            // after release. A different action replaces the aiming gesture.
            if(order.type!="move")readyRifle=false;
            switch(order.type)
            {
                case "moveTo":
                    commandGround=new Vector2(order.x,order.z);
                    commandTarget=null;
                    break;
                case "attack":
                    if(order.autoAttack199 || string.IsNullOrEmpty(order.target))
                    {
                        ClearCommandFeedback();
                        return;
                    }
                    if(order.action!="cursorAttack")attackRangeUntil=Time.unscaledTime+.6f;
                    else PrepareRifle(order);
                    commandTarget=order.target;
                    break;
                case "move":
                    if(order.x!=0 || order.z!=0)ClearCommandFeedback();
                    return;
                case "recall":
                    attackRangeUntil=0;
                    ClearCommandFeedback();
                    return;
                case "skill":case "summon":case "item160":
                    ClearCommandFeedback();
                    return;
                default:return;
            }
            commandUntil=Time.unscaledTime+CommandLifetime;
        }

        void ClearCommandFeedback()
        {
            commandUntil=0;
            commandTarget=null;
        }

        void DisposeCommandFeedback()
        {
            ClearCommandFeedback();
            DestroyOwned(commandGlyphs);
            commandGlyphs=null;
        }

        // Project the ground point again after the follow camera moves. For
        // attacks use the rendered feet, never a stale roster or order position.
        bool CommandAnchor(Rect area,Rect mini,float now,out Vector2 center,out bool onMini)
        {
            center=default;
            onMini=false;
            if(now>=commandUntil || current==null || !string.IsNullOrEmpty(current.winner))return false;
            Vector2 ground=commandGround;
            if(commandTarget!=null)
            {
                if(!seen.Contains(commandTarget) || !actors.TryGetValue(commandTarget,out var actor) ||
                    !actor.unit.alive || actor.unit.team==lastTeam || !actor.root.activeSelf)
                {
                    ClearCommandFeedback();
                    return false;
                }
                var pos=actor.root.transform.position;
                ground=new Vector2(pos.x,pos.z);
                center=ActorPoint(area,actor,0);
            }
            else center=ScreenPoint(area,ground.x,0,ground.y);
            // Keep the small map legible when a destination is behind it.
            var safeMini=new Rect(mini.x-11,mini.y-11,mini.width+22,mini.height+22);
            if(area.Contains(center) && !safeMini.Contains(center))return true;
            if(halfX<=0 || halfZ<=0 || mini.width<10 || mini.height<10)return false;
            onMini=true;
            center=new Vector2(mini.x+mini.width*Mathf.Clamp01(.5f+.5f*ground.x/halfX),
                               mini.y+mini.height*Mathf.Clamp01(.5f-.5f*ground.y/halfZ));
            return true;
        }

        internal void DrawCommandFeedback(Rect area,Rect mini,bool aiming,string markedTarget=null)
        {
            if(commandUntil<=0 || Event.current.type!=EventType.Repaint)return;
            if(aiming || markedTarget!=null && commandTarget==markedTarget){ClearCommandFeedback();return;}
            float now=Time.unscaledTime;
            if(!CommandAnchor(area,mini,now,out var center,out bool onMini))
            {
                ClearCommandFeedback();
                return;
            }
            if(!commandGlyphs)commandGlyphs=BuildCommandGlyphs();
            float t=Mathf.Clamp01(1-(commandUntil-now)/CommandLifetime);
            bool attack=commandTarget!=null;
            float size=onMini?14:Mathf.Clamp(area.width*.034f,29,38);
            float height=onMini?1:.76f;
            float settle=1-Mathf.Clamp01(t*1.8f);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,t));
            var clip=onMini?mini:area;
            var saved=GUI.color;
            var glow=attack?AimBlue:new Color(.38f,1,.91f,.86f);
            glow.a*=1-t;
            DrawCommandGlyph(clip,center,size*(.58f+1.09f*t),height,0,glow);
            var marker=attack?AimBlue:Color.white;
            marker.a*=fade;
            DrawCommandGlyph(clip,center,size*(.86f+.58f*settle*settle),height,attack?2:1,marker);
            GUI.color=saved;
        }

        void DrawCommandGlyph(Rect clip,Vector2 center,float width,float aspect,int tile,Color tint)
        {
            float height=width*aspect,x=center.x-width*.5f,y=center.y-height*.5f;
            var dst=Rect.MinMaxRect(Mathf.Max(x,clip.xMin),Mathf.Max(y,clip.yMin),
                Mathf.Min(x+width,clip.xMax),Mathf.Min(y+height,clip.yMax));
            if(dst.width<=0 || dst.height<=0)return;
            var uv=new Rect((tile+(dst.x-x)/width)/3,1-(dst.yMax-y)/height,dst.width/(3*width),dst.height/height);
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(dst,commandGlyphs,uv);
        }

        // One small immutable atlas per field. Signed distances give a dark keyline
        // on white paving and a bright bevel over water without extra draw calls.
        static Texture2D BuildCommandGlyphs()
        {
            const int size=64;
            var atlas=new Texture2D(3*size,size,TextureFormat.RGBA32,false)
                {name="Command markers",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=atlas.GetRawTextureData<Color32>();
            Color32 gold=new Color32(255,226,144,255),cyan=new Color32(64,249,229,255);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                int i=y*size*3+x;
                float u=Mathf.Abs((x+.5f)*(2f/size)-1),v=Mathf.Abs((y+.5f)*(2f/size)-1);
                float a=Mathf.Max(u,v),b=Mathf.Min(u,v);
                float ring=Mathf.Abs(Mathf.Sqrt(a*a+b*b)-.82f)-.035f;
                pixels[i]=CommandInk(ring,new Color32(255,255,255,255));
                float chevron=Mathf.Max(Mathf.Abs(a-b-.49f)-.12f,Mathf.Max(a-.86f,b-.32f));
                float diamond=(a+b-.19f)*.71f;
                pixels[i+size]=CommandInk(Mathf.Min(chevron,diamond),a<.28f || a>.76f?gold:cyan);
                float corner=Mathf.Max(Mathf.Abs(a-.66f)-.106f,.28f-b);
                float notch=Mathf.Max(Mathf.Abs(a-b)-.10f,Mathf.Abs(a-.34f)-.115f);
                pixels[i+size*2]=CommandInk(Mathf.Min(corner,notch),new Color32(255,255,255,255));
            }
            atlas.Apply(false,true);
            return atlas;
        }

        static Color32 CommandInk(float distance,Color32 ink)
        {
            var outline=new Color32(15,38,47,(byte)(226*Mathf.Clamp01(2.7f-distance*32)));
            return Color32.Lerp(ink,outline,.5f+distance*32);
        }
    }
}

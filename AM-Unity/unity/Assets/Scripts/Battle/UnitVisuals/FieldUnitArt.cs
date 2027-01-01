using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public partial class Unit
    {
        public bool chess23,trainingDummy176,nearlSun167,wisShadow154,duskSummon1517;
        public string color167,support1512;
        public string owner;
        public bool eyjaSummon149f;
        public int eyjaSlot159F;
        public float expires149f;
        // Stage zero is the old protocol. Its unscoped anchor must not arm a cast.
        public int ulpianR;
        public Point anchor;
    }
    public partial class CombatEvent { public string minion; }

    internal static class UlpianRecast
    {
        public const float Radius=6.3f;
        public static bool Allied(Unit u,string team) =>
            (team=="A" || team=="E") && u?.team==team && u.alive && u.kind=="hero" && u.hero=="ulpian";

        public static bool Ready(Unit u,string team) =>
            Allied(u,team) && u.ulpianR==2 && u.anchor!=null &&
            !float.IsNaN(u.anchor.x) && !float.IsInfinity(u.anchor.x) &&
            !float.IsNaN(u.anchor.z) && !float.IsInfinity(u.anchor.z);
    }

    public sealed partial class Battlefield
    {
        readonly Dictionary<string,Sprite> fieldPieces=new Dictionary<string,Sprite>();
        Sprite inesBlade;
        Sprite SentryBlade()
        {
            if(inesBlade!=null)return inesBlade;
            var texture=Resources.Load<Texture2D>("Units/inesBlade149");
            if(texture==null)return null;
            // The source's 0.35 UV offset cancels against its tip compensation.
            inesBlade=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),
                new Vector2(232f/256,1-134f/256),texture.width,0,SpriteMeshType.FullRect);
            return inesBlade;
        }

        static SpriteRenderer AttachSentryBlade(GameObject root,Sprite blade)
        {
            // Orthogonal projection of the original sentryChain onto the billboard.
            root.transform.localScale=new Vector3(8.28f*.60550332f*.8660254f,8.28f*.65f,1);
            var image=root.AddComponent<SpriteRenderer>();
            image.sprite=blade;
            return image;
        }

        static bool HeroDeathVisible(Actor actor,float now) =>
            actor.sheet!=null && now-actor.heroDeathAt<actor.sheet.sourceDurations[6];

        static void TrackHeroDeath(Actor actor,Unit unit,Snapshot snapshot,float previousTime)
        {
            if(unit.alive)actor.heroDeathAt=float.NegativeInfinity;
            else if(actor.observedLivingHero && !float.IsNegativeInfinity(previousTime))
            {
                // The web renderer plays a finite Die clip only for an observed
                // living-to-dead transition. Some sheets have Idle in its place.
                var clips=actor.sheet?.clips;
                if(clips!=null && clips[6].name!=clips[0].name)
                {
                    actor.heroDeathAt=snapshot.time;
                    foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
                        if(e.type=="heroKill36" && e.to==unit.id && e.time>=previousTime && e.time<=snapshot.time)
                            actor.heroDeathAt=e.time;
                }
            }
            actor.observedLivingHero=unit.alive;
        }

        bool FinishHeroDeath(Actor actor,Snapshot snapshot,float previousTime)
        {
            var old=actor.unit;
            foreach(var player in snapshot.roster??Array.Empty<Unit>())
            {
                if(player.id!=old.id)continue;
                if(player.alive || !string.IsNullOrEmpty(player.hero) && player.hero!=old.hero)return false;
                if(actor.observedLivingHero)
                {
                    TrackHeroDeath(actor,player,snapshot,previousTime);
                    actor.unit=new Unit{id=old.id,hero=old.hero,kind=old.kind,team=old.team,x=old.x,z=old.z,face=old.face};
                    actor.blendDuration=0;
                }
                break;
            }
            if(!HeroDeathVisible(actor,snapshot.time) || !CorpseVisible(actor.unit,snapshot.vision))return false;
            actor.pose=actor.motion.Sample(actor.unit,snapshot.events,snapshot.time,actor.sheet.sourceDurations,actor.sheet.attackPoint);
            DrawPose(actor,0);return true;
        }

        bool CorpseVisible(Unit unit,WorldEffect[] sources)
        {
            // Full-visibility replays use an empty source list, as does Battlefield.Fog.
            if(unit.team==lastTeam || sources==null || sources.Length==0)return true;
            if(terrainVision!=null)return terrainVision.Visible(unit.x,unit.z,sources);
            Brush cover=null;
            foreach(var source in sources)
            {
                double dx=unit.x-source.x,dz=unit.z-source.z;
                double squared=dx*dx+dz*dz;
                if(squared>(double)source.r*source.r)continue;
                if(cover==null)
                {
                    foreach(var brush in brushes)if(InsidePlayableBrush(brush,unit.x,unit.z)){cover=brush;break;}
                    if(cover==null)return true;
                }
                if(InsidePlayableBrush(cover,source.x,source.z) || source.detectR>0 && squared<=(double)source.detectR*source.detectR)return true;
            }
            return false;
        }

        internal static bool InsideBrush(Brush brush,double x,double z)
        {
            var points=brush.points28;
            if(points!=null && points.Length>0)
            {
                bool inside=false;
                for(int i=0,j=points.Length-1;i<points.Length;j=i++)
                {
                    var a=points[i];var b=points[j];
                    if((a.z>z)!=(b.z>z) && x<(b.x-a.x)*(z-a.z)/(b.z-a.z)+a.x)inside=!inside;
                }
                return inside;
            }
            if(brush.rx<=0 || brush.rz<=0)return false;
            double c=Math.Cos(brush.a),s=Math.Sin(brush.a),dx=x-brush.x,dz=z-brush.z;
            double xx=(dx*c+dz*s)/brush.rx,zz=(-dx*s+dz*c)/brush.rz;
            return xx*xx+zz*zz<=1;
        }

        bool FinishTroopDeath(Actor actor,Snapshot snapshot,float previousTime)
        {
            if(float.IsNegativeInfinity(actor.troopDeathAt))
            {
                foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
                {
                    if(e.type!="minionDeath" || e.minion!=actor.unit.id || e.time<previousTime || e.time>snapshot.time)continue;
                    actor.troopDeathAt=e.time;
                    var old=actor.unit;
                    actor.unit=new Unit{id=old.id,kind=old.kind,team=old.team,x=old.x,z=old.z,face=old.face};
                    actor.blendDuration=0;
                    break;
                }
            }
            float age=snapshot.time-actor.troopDeathAt,duration=actor.sheet.sourceDurations[6];
            if(age<0 || age>=duration || !CorpseVisible(actor.unit,snapshot.vision))return false;
            actor.root.SetActive(true);
            actor.pose=new OperatorMotion.Pose(6,age/duration,1/duration);
            DrawPose(actor,0);
            return true;
        }

        static bool WithId(Unit u,string prefix) => u.id?.StartsWith(prefix,StringComparison.Ordinal)==true;

        static bool TrainingTarget(Unit u) => u.trainingDummy176 || u.hero=="trainingDummy176" || u.kind=="trainingTarget176";

        static string UnitArt(Unit u)
        {
            if(TrainingTarget(u))return null;
            switch(u.kind)
            {
                case "hero": return string.IsNullOrEmpty(u.hero)?null:u.OperatorArtKey;
                case "minion":
                    switch(u.role)
                    {
                        case "ranged": return u.team=="E"?"Units/rangedE":"Units/rangedA";
                        case "siege": return u.team=="E"?"Units/siegeE":"Units/siegeA";
                        case "bossIshar": return "Neutrals/bossIshar";
                        case "bossSui": return "Neutrals/bossSui";
                        case "bossSami": return "Neutrals/bossSami";
                        case "costSpsbr":return "Units/costSpsbr";
                        case "costSpsbrR":return "Units/costSpsbrR";
                        case "costUrchin":return "Units/costUrchin";
                        case "costBig":return "Units/costBig";
                        case "costLamb":return "Units/costLamb";
                        case "costVagrant":return "Units/costVagrant";
                        case "costStar":return "Units/costStar";
                        case "costStone":return "Units/costStone";
                        case "costCleaner":return "Units/costCleaner";
                        case "costHarvester":return "Units/costHarvester";
                        default: return u.team=="E"?"Units/meleeE":"Units/meleeA";
                    }
                case "amber234": case "spawn234": return u.kind;
                case "theresisClone": return ShadeArt;
                case "silenceDrone1512":return "Units/silenceDrone1512";
                case "wbox1514":return "Units/wbox1514";
                case "instinct24":return "Units/instinct24";
                case "trioSandbeast":return "Units/raysand209";
                case "sandbeast": case "mimic":return "raySand";
                case "trioMimic":
                    var key=NeutralMotion.Key(u);
                    return key==null?null:"Neutrals/"+key;
                case "drone":
                    if(u.mode!=null)return u.mode=="laser"?"magallanDrone2":u.mode=="armed"?"magallanDrone3":"magallanDrone1";
                    return u.role=="laser"?"Units/maglaser209":u.role=="armed"?"Units/magarmed209":"Units/magfrost209";
                case "summon":
                    if(u.role=="kaltsit-mon3tr" || WithId(u,"kaltsit201-pet-"))return PetArt;
                    if(u.wisShadow154 || WithId(u,"ew195-shadow") || WithId(u,"wisShadow154") || u.name=="魂灵之影")return "Units/wward";
                    if(u.duskSummon1517 || WithId(u,"dusk1517-") || u.name=="小自在")return "Units/duskSummon1517";
                    if(u.Ram125)return "Units/costLamb";
                    if(u.role=="costStar" || WithId(u,"eyjaCompanion"))return "Units/costStar";
                    return null;
                case "construct":case "chess167":
                    if(u.kind=="chess167" || u.chess23)
                        return u.color167=="white" || u.name=="白棋"?"Units/stoneWhite167":"Units/stone24";
                    return "Units/reconstruction24";
                case "sentry": return u.nearlSun167 || WithId(u,"sun167-") || u.name=="耀阳"?"Units/nearlSun167":"Units/inesSentry";
                case "support1512": return u.support1512=="drone" || u.name=="医疗探机"?"Units/medicalDrone":"Units/beacon1512";
                case "trialChest": return "Units/trialChest";
                default:return null;
            }
        }

        static string SubstituteArt(Unit u)
        {
            if(TrainingTarget(u))return null;
            switch(u.kind)
            {
                case "minion":
                    switch(u.role)
                    {
                        case "siege":case "costHarvester":case "costBig":return "enemy_trbbox";
                        case "ranged":case "costVagrant":case "costStar":return "enemy_trsmsb";
                        case "costSpsbr":case "costSpsbrR":case "costUrchin":return "enemy_trspsb";
                        case "costStone":return "enemy_trdiam";
                        case "costLamb":return "Neutrals/raptor";
                        case "costCleaner":return "enemy";
                        default:return "enemy_trtrsl";
                    }
                case "summon":
                    switch(UnitArt(u))
                    {
                        case "Units/costStar":return "enemy_trsmsb";
                        case "Units/duskSummon1517":return "Neutrals/dragonwater";
                        case "Units/wward":return "enemy_trbbox";
                        default:return "enemy_trspsb";
                    }
                case "theresisClone":return "theresis";
                case "hero":return "enemy";
                default:return null;
            }
        }

        static Color UnitColor(Unit u)
        {
            return u.kind=="theresisClone"?new Color(.77f,.69f,1f,.82f):Color.white;
        }

        Sprite FieldPiece(Unit u)
        {
            string key=TrainingTarget(u)?"target":UnitArt(u);
            if(key==null || !(key.StartsWith("Units/",StringComparison.Ordinal) || key=="target"))
                key=u.kind=="tower" || u.kind=="base"?"outpost":u.team=="E"?"infantryE":"infantryA";
            return PaintedPiece(key,u.team=="E");
        }

        // Public lineup preparation caches art only. No unit is instantiated
        // before a snapshot actually reveals the sentry or the wave.
        internal void PrepareUnitArt(string key)
        {
            var sheet=Load(key);
            if(sheet?.frames!=null)sheet.Frame(sheet.rows[1],0);
            else if(sheet==null && key=="Units/inesSentry" && SentryBlade()==null)PaintedPiece(key,false);
        }

        Sprite PaintedPiece(string key,bool red)
        {
            if(fieldPieces.TryGetValue(key,out var cached))return cached;
            var paint=new PiecePainter();
            float span=7;
            switch(key)
            {
                case "target":paint.Target();span=6.5f;break;
                case "Units/inesSentry":paint.Blade(false);break;
                case "Units/nearlSun167":paint.Blade(true);span=9;break;
                case "Units/stoneWhite167":case "Units/stone24":paint.Stone(key=="Units/stoneWhite167");span=4;break;
                case "Units/trialChest":paint.Chest();span=6;break;
                case "Units/medicalDrone":paint.Drone();break;
                case "Units/reconstruction24":paint.Crystal();break;
                case "Units/beacon1512":case "outpost":paint.Beacon();span=key=="outpost"?9:6;break;
                default:paint.Infantry(red);break;
            }
            var sprite=paint.Finish(key,span);fieldPieces.Add(key,sprite);return sprite;
        }

        void DisposeFieldPieces()
        {
            if(inesBlade!=null){DestroyOwned(inesBlade);inesBlade=null;}
            foreach(var sprite in fieldPieces.Values){DestroyOwned(sprite.texture);DestroyOwned(sprite);}
            fieldPieces.Clear();
        }

        // Paint small camera-facing battlefield props once per silhouette. Coordinates
        // are authored bottom-up, with the foot on the same baseline as animated sheets.
        sealed class PiecePainter
        {
            const int Size=256;
            const float Pixels=Size/100f;
            const uint Iron=0x25333e,Steel=0x677c87,Edge=0xc9d1c8,Shade=0x101f29,
                Brass=0xbb9150,Gold=0xf1d18a,Sand=0xc9c9bc,Cyan=0x7ce0d3,Ruby=0xce6250;
            readonly Color32[] pixels=new Color32[Size*Size];
            static Color32 ColorOf(uint c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

            void Oval(float cx,float cy,float rx,float ry,uint paint)
            {
                Color32 color=ColorOf(paint);
                for(int y=Mathf.Max(0,(int)((cy-ry)*Pixels));y<Mathf.Min(Size,Mathf.CeilToInt((cy+ry)*Pixels));y++)
                {
                    float dy=((y+.5f)/Pixels-cy)/ry;
                    if(Mathf.Abs(dy)>=1)continue;
                    float width=rx*Mathf.Sqrt(1-dy*dy);
                    int lo=Mathf.Max(0,Mathf.CeilToInt((cx-width)*Pixels-.5f));
                    int hi=Mathf.Min(Size,Mathf.CeilToInt((cx+width)*Pixels-.5f));
                    for(int x=lo;x<hi;x++)pixels[y*Size+x]=color;
                }
            }

            void Face(uint paint,params int[] xy)
            {
                var color=ColorOf(paint);
                var cuts=new float[xy.Length/2];
                for(int y=0;y<Size;y++)
                {
                    float h=(y+.5f)/Pixels;int count=0;
                    for(int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2)
                    {
                        int a=xy[i+1],b=xy[j+1];
                        if((a>h)==(b>h))continue;
                        cuts[count++]=xy[i]+(h-a)*(xy[j]-xy[i])/(b-a);
                    }
                    Array.Sort(cuts,0,count);
                    for(int i=0;i+1<count;i+=2)
                    {
                        int lo=Mathf.Max(0,Mathf.CeilToInt(cuts[i]*Pixels-.5f)),hi=Mathf.Min(Size,Mathf.CeilToInt(cuts[i+1]*Pixels-.5f));
                        for(int x=lo;x<hi;x++)pixels[y*Size+x]=color;
                    }
                }
            }

            void Plinth(float rx)
            {
                Oval(50,13,rx,8,Shade);Oval(50,16,rx,8,Steel);Oval(50,17,rx-3,5,Iron);
            }

            public void Target()
            {
                // Shipped training target: low metal foot, rectangular post, ivory
                // plate, brass target ring and raised vermilion center.
                Plinth(28);Face(Iron,45,16,55,16,55,61,45,61);Face(Steel,45,16,49,18,49,60,45,59);
                Oval(51,58,25,24,Iron);Oval(49,60,24,24,Sand);Oval(49,61,21,21,0xe0dfd0);
                Oval(49,61,14,14,Brass);Oval(49,61,11,11,Sand);Oval(49,61,4,4,Ruby);Oval(48,62,1.3f,1.3f,0xf6bb94);
                foreach(int x in new[]{34,64}){Oval(x,48,1.4f,1.4f,Steel);Oval(x,73,1.4f,1.4f,Steel);}
            }

            public void Blade(bool sun)
            {
                Plinth(18);uint metal=sun?Brass:Steel,light=sun?Gold:Edge,core=sun?0xffe3a7u:0xc67288u;
                if(sun){Oval(50,65,23,21,Brass);Oval(50,65,20,18,0xffdc75);Oval(50,65,17,15,0x514123);}
                Face(Shade,45,20,44,42,29,49,27,56,44,53,48,89,55,96,59,85,55,52,74,58,70,48,56,41,54,20);
                Face(metal,47,23,45,45,31,51,31,54,47,50,51,87,55,93,54,49,67,54,68,50,54,44,52,23);
                Face(light,49,49,53,88,55,93,55,62,52,48);Face(core,47,47,51,53,55,48,51,43);
                Face(Brass,46,26,54,27,54,30,46,29);Oval(50,18,6,3,metal);
            }

            public void Stone(bool white)
            {
                Plinth(35);Oval(50,29,32,17,white?0x9caaabu:0x182531u);
                Oval(49,33,31,18,white?0xd8dfd9u:0x33434fu);
                Oval(47,37,25,11,white?0xf1f0e3u:0x52626bu);
                Oval(41,41,9,2,white?0xfffff3u:0x849391u);
            }

            public void Chest()
            {
                Plinth(31);Face(Shade,19,19,64,12,83,22,83,54,64,68,21,62,16,49);
                Face(0x704a36,21,22,62,16,62,51,20,56);Face(0x473438,64,17,80,25,80,52,64,50);
                Face(0x9b6242,20,53,63,48,80,54,66,65,25,61);Face(Brass,20,35,64,30,81,37,81,41,64,35,20,40);
                foreach(int x in new[]{26,51})Face(Brass,x,23,x+4,22,x+4,57,x,58);
                Face(Gold,39,32,48,31,48,42,39,43);Oval(43,37,1.4f,2,Iron);
                Face(Edge,28,59,31,75,36,59);Face(Steel,56,63,59,78,65,62);Face(Brass,70,56,77,68,77,55);
            }

            public void Drone()
            {
                Plinth(17);
                Face(Steel,15,62,48,54,82,61,84,57,54,47,49,44,14,58);
                foreach(int x in new[]{18,81}){Oval(x,61,14,4,Iron);Oval(x,62,13,2,Edge);Oval(x,59,3,4,Steel);}
                Face(Shade,35,53,44,65,59,63,67,52,58,37,41,36);Face(Edge,37,54,45,63,58,61,65,52,55,46,43,47);
                Face(Steel,43,46,55,45,62,50,57,39,46,37);Oval(52,52,6,5,Iron);Oval(52,52,3,3,Cyan);
                Face(Shade,39,38,34,31,37,30,44,37);Face(Shade,58,40,65,32,69,33,62,41);
            }

            public void Crystal()
            {
                Plinth(28);Face(Iron,22,24,25,64,42,49,49,85,57,89,64,53,79,70,76,30,56,19);
                Face(0x408577,25,58,40,44,48,24,31,32);Face(Cyan,28,55,38,44,42,36);
                Face(0x3a716b,46,27,49,81,55,87,61,51,56,24);Face(0xb3e9c1,49,78,55,85,52,37);
                Face(0x508d7c,61,26,64,47,76,64,72,33);Face(Cyan,65,44,73,58,67,34);
            }

            public void Beacon()
            {
                Plinth(26);Face(Steel,34,19,39,33,43,37,43,67,57,67,57,37,62,33,67,19);
                Face(Edge,40,34,46,37,46,66,51,67,51,26,40,23);
                Face(Shade,36,62,42,78,58,78,65,62,57,56,44,56);
                Face(Brass,40,63,44,74,56,74,60,63,54,59,45,59);Oval(50,65,5,4,Cyan);
                Face(Edge,47,77,48,89,52,89,53,77);
            }

            public void Infantry(bool red)
            {
                uint cloth=red?0x9d4e45u:0x497b96u;
                Face(Shade,30,9,32,36,29,56,36,71,39,86,55,91,65,81,67,70,75,61,72,35,65,28,70,10,55,8,49,29,45,9);
                Face(Iron,32,11,35,36,45,39,43,12);Face(Steel,53,32,63,34,68,12,56,11);
                Face(cloth,31,44,34,64,44,71,60,68,69,59,64,36,47,31);
                Face(Edge,38,49,60,54,61,58,39,54);Face(Steel,36,73,39,84,52,89,62,81,64,75);
                Face(Iron,37,73,64,77,62,69,41,66);Face(Cyan,43,72,58,74,56,72,44,70);
                Face(Steel,63,42,79,73,83,84,84,72,69,39);Face(Brass,59,43,71,38,72,41,60,46);
            }

            public Sprite Finish(string key,float span)
            {
                var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,false){name=key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                texture.SetPixels32(pixels);texture.Apply(false,true);
                var sprite=Sprite.Create(texture,new Rect(0,0,Size,Size),new Vector2(.5f,.05f),Size/span,0,SpriteMeshType.FullRect);
                sprite.name=key;return sprite;
            }
        }
    }
}

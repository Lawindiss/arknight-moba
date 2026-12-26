using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // A Unity scene in server X/Z space. Character sheets use the poses exported
    // from the project's own active skeleton/atlas bindings.
    public sealed partial class Battlefield : IDisposable
    {
        [Serializable] class Clip { public string name; public float duration,pivotX,pivotY,scale,stride; public int sourceRow,cycles; }
        [Serializable] class Clips { public Clip[] clips; public float attackPoint,span,bodyWidth,bodyHeight; public int rows,columns,cellSize; }
        sealed class Sheet
        {
            public Sprite[] frames; public float[] sourceDurations; public float attackPoint;
            public OperatorArt prefab; public Clip[] clips; public bool hasHit,hasStun; public int columns;
            public float span,bodyWidth,bodyHeight;
            public string[] names;
            public Texture2D neutralAtlas;
            public Texture2D atlas;
            public Vector2[] pivots;
            public int cellWidth,cellHeight;
            public readonly int[] rows={0,1,2,3,4,5,6,7};

            public Sprite Frame(int row,int column)
            {
                int index=row*columns+column;
                if(frames[index]==null)
                {
                    var rect=new Rect(column*cellWidth,(pivots.Length-1-row)*cellHeight,cellWidth,cellHeight);
                    frames[index]=Sprite.Create(atlas,rect,pivots[row],cellHeight,0,SpriteMeshType.FullRect);
                }
                return frames[index];
            }
        }
        sealed class Actor
        {
            public GameObject root;
            public SpriteRenderer image;
            public SpriteRenderer shadow;
            public string art;
            public readonly OperatorMotion motion=new OperatorMotion();
            public NeutralMotion neutral;
            public int spawnVersion;
            public Unit unit;
            public Sheet sheet;
            public OperatorMotion.Pose pose;
            public Vector3 baseScale;
            public float towerHeight;
            public GameObject standing,ruin;
            public bool hudStacked;
            public float healthBeforeHit,healthLostAt=float.NegativeInfinity;
            public Color baseColor;
            public int lastDrawnRow=-1;
            public int lastDrawnFrame=-1;
            public float drawnScale=float.NaN;
            public Color drawnColor;
            public int sortOrder=int.MinValue;
            public ConfirmedMotion path;
            public RemoteTrack remote;
            public OperatorStride stride;
            public float walkDistance;
            public float blendDuration;
            public bool shadowAlive=true;
            public float troopDeathAt=float.NegativeInfinity;
            public float heroDeathAt=float.NegativeInfinity;
            public bool observedLivingHero;
        }
        [Serializable] class StructureSize { public float span,pivot; }
        readonly Dictionary<string,Sprite> buildings=new Dictionary<string,Sprite>();
        readonly string artMap;
        readonly Brush[] brushes;
        readonly Camera camera;
        Camera background;
        readonly GameObject scene;
        readonly Sprite floorSprite;
        readonly bool ownsFloor;
        readonly ArenaArt layout;
        readonly Transform defences;
        readonly ArenaRelief relief;
        readonly Dictionary<string,Sheet> sheets=new Dictionary<string,Sheet>();
        // A live match and a replay may own distinct sprites over the same imported atlas.
        static readonly Dictionary<Texture2D,int> neutralAtlasUsers=new Dictionary<Texture2D,int>();
        readonly Dictionary<string,Actor> actors=new Dictionary<string,Actor>();
        readonly HashSet<string> seen=new HashSet<string>();
        readonly List<string> removed=new List<string>();
        readonly Quaternion viewAngle=Quaternion.Euler(56,0,0);
        Vector3 followPoint;
        Actor followedActor;
        float firstFrame;
        int movementFrame=-1;
        public bool SmoothMovement { get; set; }
        bool followAlive;
        readonly Vector3 previousPos;
        readonly Quaternion previousRot;
        readonly bool previousOrtho,previousHDR,previousMSAA;
        readonly Rect previousRect;
        readonly Color previousColor;
        readonly CameraClearFlags previousClearFlags;
        readonly float previousSize;
        readonly float extent;
        readonly float halfX,halfZ;
        const int FogSize=192;
        readonly Texture2D fog;
        readonly Sprite fogSprite;
        Sprite contactShadow;
        readonly Color32[] fogPixels=new Color32[FogSize*FogSize];
        readonly float[] fogDistanceX=new float[FogSize];
        readonly float[] fogLight=new float[FogSize*FogSize];
        float nextFog;
        Vector2 fogOrigin;
        bool selfInBrush;
        float attackRangeUntil;
        float lastCursorShot=float.NegativeInfinity;
        Snapshot current;
        string lastTeam;
        readonly VivianaPresentation effects;
        readonly SkillPresentation skills;
        readonly BattleEffectPool impacts;
        readonly List<CombatEvent> hits=new List<CombatEvent>();
        readonly HashSet<int> hitIds=new HashSet<int>();
        readonly HashSet<string> recentVictims=new HashSet<string>();

        public Battlefield(Camera camera,MapData map,Texture2D floor) : this(camera,map,floor,null) {}

        internal Battlefield(Camera camera,MapData map,Texture2D floor,ArenaArt prepared)
        {
            this.camera=camera;artMap=map.id;
            brushes=map.brushes??Array.Empty<Brush>();
            campSites=map.camps??Array.Empty<CampSite>();
            pitSites=map.objectives??Array.Empty<CampSite>();
            riverSites=map.crabs??Array.Empty<CampSite>();
            previousPos=camera.transform.position; previousRot=camera.transform.rotation;
            previousOrtho=camera.orthographic;previousSize=camera.orthographicSize;
            previousRect=camera.rect;previousColor=camera.backgroundColor;previousClearFlags=camera.clearFlags;
            previousHDR=camera.allowHDR;previousMSAA=camera.allowMSAA;
            // The battle uses an unlit SDR palette and has no HDR post-processing.
            // Avoid a full-size floating-point target and multisample resolve.
            camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.allowHDR=false;camera.allowMSAA=false;
            scene=new GameObject("Battlefield");
            var light=new GameObject("Daylight").AddComponent<Light>();
            light.transform.SetParent(scene.transform,false);light.transform.rotation=Quaternion.Euler(50,-30,0);
            light.type=LightType.Directional;light.intensity=.95f;
            UpdateBackground(previousRect);
            float hx=map.halfX>0?map.halfX:map.half, hz=map.halfZ>0?map.halfZ:map.half;
            extent=Mathf.Max(hx,hz);
            halfX=hx;halfZ=hz;
            if((map.id=="sanctuary-forest-185" || map.id=="summoners-rift-14-1") && map.walls23!=null)
                foreach(var wall in map.walls23)
                    if(wall.points?.Length>=3)skillWalls.Add(new SkillWall(wall));
            SpriteRenderer ground;
            // Web matches and earlier replays share this id with different geometry.
            bool sanctuary=map.id=="sanctuary-forest-185";
            bool legacySanctuary=sanctuary && map.unityJungle!=MapData.SanctuaryLayout && !map.GrandSanctuary;
            var asset=legacySanctuary || string.IsNullOrEmpty(map.id)?null:Resources.Load<GameObject>("Battlefields/"+map.id);
            var prefab=asset==null?null:asset.GetComponent<ArenaArt>();
            if(prefab!=null)
            {
                if(prepared!=null && prepared.mapId==map.id)
                {
                    layout=prepared;
                    layout.transform.SetParent(scene.transform,false);
                }
                else layout=UnityEngine.Object.Instantiate(prefab,scene.transform,false);
                relief=layout.GetComponentInChildren<ArenaRelief>(true);
                // Earlier 5v5 recordings and LAN rooms carry the previous lane
                // coordinates. Keep their floor markings under the recorded towers.
                if(map.GrandSanctuary && relief!=null)
                {
                    float factor=hx/relief.halfX;
                    layout.transform.localScale*=factor;
                    relief.ScaleTerrain(factor);
                    // Structure markers move with the terrain. The sentinels keep
                    // their combat silhouette and the original screen-space size.
                    foreach(Transform marker in layout.structures)marker.localScale/=factor;
                    // Preserve the pavilion footprints only in layout 5 recordings.
                    var kit=Resources.Load<GameObject>(map.Tideworks?"Relief/Tideworks":map.WideMid?"Relief/WideFord":map.ReedFord?"Relief/ReedFord":"Relief/Sundial");
                    if(kit!=null)
                    {
                        var details=UnityEngine.Object.Instantiate(kit,relief.transform,false);
                        details.transform.localScale=Vector3.one/factor;
                        if(map.Tideworks)defences=details.transform.Find("Defences");
                    }
                    if(map.ReedFord)
                    {
                        foreach(var bed in brushes)
                            if(bed.id?.StartsWith("bank-reeds-",StringComparison.Ordinal)==true)riverReeds.Add(bed);
                    }
                    else foreach(var wall in map.walls23)
                    {
                        if(wall.kind!="bridgePier" && wall.kind!="riverCourt")continue;
                        Vector2 center=Vector2.zero;
                        foreach(var pt in wall.points)center+=new Vector2(pt.x,pt.z);
                        sundialMarkers.Add(center/wall.points.Length);
                    }
                }
                else if(relief!=null && map.towersA?.Length>0 && layout.Structure("towerA0") is SpriteRenderer first)
                {
                    var site=map.towersA[0];
                    var marker=first.transform.localPosition;
                    if(Mathf.Abs(site.x-marker.x)>.1f || Mathf.Abs(site.z-marker.z)>.1f)
                        relief.UseLegacyTowerSurface(map.id);
                }
                ground=layout.ground;floorSprite=ground.sprite;
                foreach(Transform marker in layout.structures)marker.gameObject.SetActive(false);
            }
            else
            {
                // The authored layout may already be gone when OnDestroy runs.
                // Only the procedural fallback creates a disposable sprite.
                ownsFloor=true;
                ground=new GameObject("Terrain").AddComponent<SpriteRenderer>();
                ground.transform.SetParent(scene.transform,false);
                // The old Arenas export predates the river pit changes. Use the
                // matching baked surface for both the ground and the minimap.
                if(sanctuary)
                {
                    string surface=map.unityJungle==3 ? "Legacy/Ivory" :
                        map.unityJungle==2 ? "Legacy/TwinMoon" :
                        map.unityJungle==1 ? "Legacy/SanctuaryCourtyards" :
                        legacySanctuary ? "Legacy/Sanctuary185" : "Relief/"+map.id+"/Surface";
                    // Layout 1 was also shipped before lane offsets. The old
                    // first gate marker identifies recordings from that build.
                    if(map.unityJungle==1 && map.towersA?.Length>0 &&
                       Mathf.Abs(map.towersA[0].x+125.59946f)<.01f && Mathf.Abs(map.towersA[0].z+73.3996f)<.01f)
                        surface="Legacy/sanctuary-forest-185-towers";
                    floor=Resources.Load<Texture2D>(surface)??floor;
                }
                else if(!string.IsNullOrEmpty(map.id))floor=Resources.Load<Texture2D>("Arenas/"+map.id)??floor;
                floorSprite=Sprite.Create(floor,new Rect(0,0,floor.width,floor.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                ground.sprite=floorSprite;
                ground.transform.rotation=Quaternion.Euler(90,0,0);
                ground.transform.localScale=new Vector3(2*hx/floor.width,2*hz/floor.height,1);
                ground.sortingOrder=-30000;
            }
            effects=new VivianaPresentation(scene.transform,camera,Height);
            skills=new SkillPresentation(scene.transform,camera,Height);
            impacts=new BattleEffectPool(scene.transform,"Hit sparks",overlay:true);
            leashPool=new BattleEffectPool(scene.transform,"Camp boundary",overlay:true);
            leashHeight=Height;
            fog=new Texture2D(FogSize,FogSize,TextureFormat.RGBA32,false);
            fog.wrapMode=TextureWrapMode.Clamp;
            if(relief!=null)
            {
                if(sanctuary && !legacySanctuary)
                    minimapChart=Resources.Load<Texture2D>(map.Tideworks?"Relief/Tideworks/Minimap":map.WideMid?"Relief/WideFord/Minimap":"Relief/"+map.id+"/Minimap");
                relief.BindFog(fog,map.WideMid,map.Tideworks);
                return;
            }
            fogSprite=Sprite.Create(fog,new Rect(0,0,FogSize,FogSize),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            var mist=new GameObject("Team vision").AddComponent<SpriteRenderer>();
            mist.transform.SetParent(scene.transform,false);
            mist.transform.rotation=ground.transform.rotation;mist.sprite=fogSprite;mist.sortingOrder=-29000;
            mist.transform.localScale=new Vector3(2*hx/FogSize,2*hz/FogSize,1);
        }

        // Blend the soft edges before mapping them to opacity. Nearby allied
        // sources form a continuous neck. The server still decides unit visibility.
        void Fog(WorldEffect[] sources)
        {
            bool revealAll=sources==null || sources.Length==0;
            Array.Clear(fogLight,0,fogLight.Length);
            float stepX=2*halfX/FogSize, stepZ=2*halfZ/FogSize;
            foreach(var s in sources??Array.Empty<WorldEffect>())
            {
                if(s.r<=0)continue;
                float feather=Mathf.Min(10,s.r*.65f);
                float outer=s.r+.65f*feather, inner=s.r-.35f*feather;
                float cx=(s.x+halfX)/stepX-.5f,cy=(s.z+halfZ)/stepZ-.5f;
                int x0=Mathf.Max(0,Mathf.CeilToInt(cx-outer/stepX)),x1=Mathf.Min(FogSize-1,Mathf.FloorToInt(cx+outer/stepX));
                int y0=Mathf.Max(0,Mathf.CeilToInt(cy-outer/stepZ)),y1=Mathf.Min(FogSize-1,Mathf.FloorToInt(cy+outer/stepZ));
                for(int x=x0;x<=x1;x++)
                {
                    float dx=(x-cx)*stepX;
                    fogDistanceX[x]=dx*dx;
                }
                for(int y=y0;y<=y1;y++)
                {
                    float dy=(y-cy)*stepZ,dy2=dy*dy;
                    int i=y*FogSize+x0;
                    for(int x=x0;x<=x1;x++,i++)
                    {
                        if(fogLight[i]>=1)continue;
                        float d2=fogDistanceX[x]+dy2;
                        if(d2>=outer*outer)continue;
                        if(d2<=inner*inner){fogLight[i]=1;continue;}
                        float light=(outer-Mathf.Sqrt(d2))/feather;
                        fogLight[i]+=light*light;
                    }
                }
            }
            for(int i=0;i<fogPixels.Length;i++)
            {
                float t=revealAll?1:Mathf.Min(1,fogLight[i]);
                fogPixels[i]=new Color32(10,17,30,(byte)Mathf.RoundToInt(164*(1-t*t*(3-2*t))));
            }
            fog.SetPixels32(fogPixels);fog.Apply(false,false);
        }

        Sheet Load(string key,bool neutral=false)
        {
            if(neutral)key="Neutrals/"+key;
            if(sheets.TryGetValue(key,out var sheet))return sheet;
            bool compactSheet=neutral || key.StartsWith("Units/",StringComparison.Ordinal) || key.StartsWith("Neutrals/",StringComparison.Ordinal);
            string path=compactSheet?key:"Actors/"+key;
            var prefab=compactSheet?null:Resources.Load<GameObject>("Operators/"+key);
            var rig=prefab==null?null:prefab.GetComponent<OperatorArt>();
            var data=Resources.Load<TextAsset>(path);
            Clips info=null;
            if(data!=null)
            {
                try {info=JsonUtility.FromJson<Clips>(data.text);}
                catch(ArgumentException) {Debug.LogWarning("Invalid animation sheet metadata: "+path);}
            }
            sheet=new Sheet {attackPoint=info!=null && info.attackPoint>0?info.attackPoint:.35f};
            if(info?.clips!=null && info.clips.Length==8 && Array.TrueForAll(info.clips,c=>c!=null))
            {
                sheet.clips=info.clips;
                sheet.sourceDurations=Array.ConvertAll(info.clips,clip=>Mathf.Max(.01f,clip.duration));
                // Older atlases baked missing skills as a duplicate idle. Use that
                // operator's own attack silhouette for those three event-driven rows.
                for(int i=3;i<=5;i++)
                    if(!compactSheet && info.clips[i].name==info.clips[0].name && info.clips[2].name!=info.clips[0].name)
                    {sheet.rows[i]=2;sheet.sourceDurations[i]=sheet.sourceDurations[2];}
                string reaction=(info.clips[7].name??"").ToLowerInvariant();
                sheet.hasHit=reaction.Contains("hurt") || reaction.Contains("hit") || reaction.Contains("damage");
                sheet.hasStun=reaction.Contains("stun");
                if(compactSheet)
                {
                    sheet.names=Array.ConvertAll(info.clips,c=>c.name);
                    sheet.span=info.span>0?info.span:4;
                    sheet.bodyWidth=info.bodyWidth;
                    sheet.bodyHeight=info.bodyHeight;
                }
            }
            if(rig!=null && rig.motions!=null && rig.motions.Length==8 && rig.GetComponent<Animator>()!=null &&
                Array.TrueForAll(rig.motions,clip=>clip!=null && !clip.legacy))
            {
                sheet.prefab=rig;
                var firstFrame=rig.GetComponent<SpriteRenderer>().sprite;
                if(firstFrame!=null && !firstFrame.packed)
                    sheet.columns=Mathf.Max(1,Mathf.RoundToInt(firstFrame.texture.width/firstFrame.rect.width));
                if(sheet.sourceDurations==null)sheet.sourceDurations=Array.ConvertAll(rig.motions,clip=>clip.length);
                sheets[key]=sheet;return sheet;
            }
            if(sheet.sourceDurations==null){sheets[key]=null;return null;}
            var tex=Resources.Load<Texture2D>(path);
            if(tex==null){sheets[key]=null;return null;}
            int rows=compactSheet && info.rows>0?info.rows:8;
            if(rows>8 || tex.height<rows || tex.height%rows!=0){sheets[key]=null;return null;}
            int h=tex.height/rows;
            sheet.columns=compactSheet && info.columns>0?info.columns:Mathf.Max(1,tex.width/h);
            if(tex.width%sheet.columns!=0){sheets[key]=null;return null;}
            bool compact=compactSheet && info.rows>0;
            if(compact && Array.Exists(info.clips,c=>c.sourceRow<0 || c.sourceRow>=rows)){sheets[key]=null;return null;}
            sheet.frames=new Sprite[rows*sheet.columns];
            sheet.atlas=tex;sheet.cellWidth=tex.width/sheet.columns;sheet.cellHeight=h;
            sheet.pivots=new Vector2[rows];
            // A logical fallback can alias another physical row. Match the pivot
            // of its first logical clip, as when rows were sliced eagerly.
            for(int row=7;row>=0;row--)
            {
                var clip=sheet.clips[row];
                int physical=compact?clip.sourceRow:row;
                sheet.pivots[physical]=clip.scale>0?new Vector2(clip.pivotX,clip.pivotY):new Vector2(.5f,.03f);
            }
            if(compact)for(int i=0;i<8;i++)sheet.rows[i]=info.clips[i].sourceRow;
            if(compactSheet)
            {
                sheet.neutralAtlas=tex;
                neutralAtlasUsers.TryGetValue(tex,out int users);neutralAtlasUsers[tex]=users+1;
            }
            sheets[key]=sheet;return sheet;
        }

        static string Art(Unit u)
        {
            if(NeutralMotion.IsNeutral(u))return NeutralMotion.Key(u);
            return UnitArt(u);
        }

        Sprite Building(Unit u)
        {
            if(u.kind!="tower" && u.kind!="base" || string.IsNullOrEmpty(artMap))return null;
            string key="Arenas/"+artMap+"-"+(u.inner?"inner":u.kind)+u.team;
            // Reuse the imported, tightly cropped tower in legacy rooms too.
            // Only sprites created below belong to the battle's disposal cache.
            if(u.kind=="tower" && Resources.Load<Sprite>(key) is Sprite tower)return tower;
            if(buildings.TryGetValue(key,out var image))return image;
            var tex=Resources.Load<Texture2D>(key);
            var metadata=Resources.Load<TextAsset>(key);
            if(tex!=null && metadata!=null)
            {
                var size=JsonUtility.FromJson<StructureSize>(metadata.text);
                if(u.kind=="tower")size.span*=ArenaArt.TowerSpanMultiplier;
                image=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,size.pivot),tex.height/size.span,0,SpriteMeshType.FullRect);
            }
            buildings[key]=image;return image;
        }

        SpriteRenderer HeroShadow(Transform parent)
        {
            if(contactShadow==null)
            {
                var texture=new Texture2D(64,32,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color32[64*32];
                for(int y=0;y<32;y++)
                for(int x=0;x<64;x++)
                {
                    float dx=(x-31.5f)/32,dz=(y-15.5f)/16;
                    float shade=Mathf.Clamp01(1-dx*dx-dz*dz);
                    pixels[y*64+x]=new Color32(29,34,44,(byte)(108*shade*shade));
                }
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                contactShadow=Sprite.Create(texture,new Rect(0,0,64,32),Vector2.one*.5f,13,0,SpriteMeshType.FullRect);
            }
            var shadow=new GameObject("Foot shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(parent,false);
            shadow.transform.localRotation=Quaternion.Inverse(viewAngle)*Quaternion.Euler(90,0,0);
            shadow.sprite=contactShadow;
            return shadow;
        }

        Actor Spawn(Unit u,string team)
        {
            string art=Art(u);
            bool neutral=NeutralMotion.IsNeutral(u);
            Sheet sheet=art==null?null:Load(art,neutral);
            string fallback=null;
            if(sheet==null && !neutral)
            {
                fallback=SubstituteArt(u);
                if(fallback!=null)sheet=Load(fallback);
            }
            var a=new Actor {art=art,sheet=sheet,neutral=neutral?new NeutralMotion():null,spawnVersion=u.spawnVersion163};
            if(u.kind=="hero" && sheet!=null)
            {
                var move=sheet.clips?[1];
                a.walkDistance=OperatorStride.ClipDistance(move?.stride??0,move?.cycles??1);
            }
            if(layout!=null && (u.kind=="tower" || u.kind=="base"))
            {
                var model=defences!=null?defences.Find(u.id):null;
                if(model!=null)
                {
                    a.root=model.gameObject;
                    a.standing=model.Find("Standing").gameObject;
                    a.ruin=model.Find("Ruin").gameObject;
                    // The marker records the crown projected along the fixed game camera.
                    a.towerHeight=model.Find("Plate").localPosition.y;
                    a.sheet=null;
                    return a;
                }
                var authored=layout.Structure(u.id);
                if(authored!=null){a.root=authored.gameObject;a.image=authored;return a;}
            }
            var building=Building(u);
            if(building!=null)
            {
                a.root=new GameObject(u.id);a.image=a.root.AddComponent<SpriteRenderer>();a.image.sprite=building;
            }
            else if(sheet!=null)
            {
                if(sheet.prefab!=null)
                {
                    a.root=UnityEngine.Object.Instantiate(sheet.prefab.gameObject);
                    a.root.name=u.id;a.image=a.root.GetComponent<SpriteRenderer>();
                }
                else
                {
                    a.root=new GameObject(u.id);a.image=a.root.AddComponent<SpriteRenderer>();
                    a.root.transform.localScale=Vector3.one*(sheet.span>0?sheet.span:u.kind=="hero"?7.5f:4);
                }
                // Keep the operator silhouette readable in dense waves. This
                // affects only the sprite, never the authoritative body radius.
                if(u.kind=="minion" && sheet.bodyHeight>0)
                    a.root.transform.localScale*=Mathf.Min(1,(u.role=="siege"?4.25f:3.45f)/sheet.bodyHeight);
                else if(fallback!=null && fallback.StartsWith("Neutrals/",StringComparison.Ordinal))
                    a.root.transform.localScale*=Mathf.Min(1,5.2f/Mathf.Max(1,sheet.bodyHeight));
                a.image.color=UnitColor(u);
            }
            else
            {
                a.root=new GameObject(u.id);
                a.image=a.root.AddComponent<SpriteRenderer>();
                a.image.sprite=FieldPiece(u);
                if(u.kind=="tower")a.root.transform.localScale=Vector3.one*1.6875f;
            }
            a.root.transform.SetParent(scene.transform,false);
            if(sheet!=null && (neutral || u.kind=="hero"))a.shadow=HeroShadow(a.root.transform);
            a.baseScale=a.root.transform.localScale;
            if(a.image!=null)a.drawnColor=a.baseColor=a.image.color;
            return a;
        }
        internal static void DestroyOwned(UnityEngine.Object item)
        {
            if(item==null)return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }

        void RemoveActor(Actor a)
        {
            a.root.SetActive(false);
            if(a.standing==null && (layout==null || a.root.transform.parent!=layout.structures))DestroyOwned(a.root);
        }

        bool FinishObservedDeath(Actor actor,Snapshot view,float previousTime)
        {
            if(actor.sheet==null || float.IsNegativeInfinity(previousTime))return false;
            if(actor.unit.kind=="minion")return FinishTroopDeath(actor,view,previousTime);
            if(actor.unit.kind=="hero")return FinishHeroDeath(actor,view,previousTime);
            if(actor.neutral==null)return false;
            var u=actor.unit;
            if(u.alive)
            {
                // Vision can vanish in the same tick as a confirmed kill. Animate only
                // an already visible actor at its last known position. Never spawn a
                // body, or use coordinates supplied by an event outside vision.
                var reward=Array.Find(view.events??Array.Empty<CombatEvent>(),e=>e.type=="combatReward1517" &&
                    e.killedId==u.id && e.time>=previousTime && e.time<=view.time);
                if(reward==null)return false;
                actor.unit=new Unit {id=u.id,kind=u.kind,x=u.x,z=u.z};
            }
            actor.pose=actor.neutral.Sample(actor.unit,view.events,view.time,actor.sheet.sourceDurations,actor.sheet.names,actor.sheet.hasHit);
            if(!actor.neutral.Visible(view.time,actor.sheet.sourceDurations[6]))return false;
            DrawPose(actor,0);return true;
        }

        public void ResetPresentation()
        {
            ResetGuestMotion();
            remoteClock=null;
            ClearHover();HeroesOnly=false;
            hudPlates.Clear();current=null;nextFog=0;lastTeam=null;followedActor=null;attackRangeUntil=0;lastCursorShot=float.NegativeInfinity;
            hits.Clear();shieldBreaks.Clear();hitIds.Clear();hudHitsDirty=true;minimapDirty=true;effects.Reset();skills.Reset();impacts.Reset();leashPool.Reset();
            mapDeaths.Clear();
            mapPortraits.Clear();
            mapPings.Clear();
            CancelMapPing();
            ClearCommandFeedback();
            foreach(var actor in actors.Values)
            {
                actor.motion.Reset();actor.neutral?.Reset();
                actor.remote=null;actor.path=default;actor.stride=default;actor.blendDuration=0;
                actor.troopDeathAt=actor.heroDeathAt=float.NegativeInfinity;
                actor.healthLostAt=float.NegativeInfinity;
                actor.observedLivingHero=false;
            }
        }

        const float ShatterDuration=.46f;
        readonly List<CombatEvent> shieldBreaks=new List<CombatEvent>();

        void SyncHits(Snapshot view)
        {
            recentVictims.Clear();
            ExpireMapDeaths(view);
            var jungle=view.jungle163;
            hasNeutralEffects=jungle!=null && (jungle.shots?.Length>0 || jungle.zones?.Length>0);
            for(int i=shieldBreaks.Count-1;i>=0;i--)
            {
                if(view.time-shieldBreaks[i].time<ShatterDuration)continue;
                hitIds.Remove(shieldBreaks[i].id);
                shieldBreaks.RemoveAt(i);
            }
            for(int i=hits.Count-1;i>=0;i--)
            {
                if(view.time-hits[i].time<=.7f)continue;
                hitIds.Remove(hits[i].id);hits.RemoveAt(i);hudHitsDirty=true;
            }
            foreach(var hit in view.events??Array.Empty<CombatEvent>())
            {
                float age=view.time-hit.time;
                if(hit.type=="heroKill36" && age>=0 && age<MapDeathDuration)RecordMapDeath(view,hit);
                if(!hasNeutralEffects && jungle!=null && age>=0 && age<=.32f &&
                   (hit.type=="neutralImpact163" || hit.type=="neutralChain163" && hit.ids!=null && age<.18f))
                    hasNeutralEffects=true;
                if(hit.type=="combatReward1517" && age>=0 && !string.IsNullOrEmpty(hit.killedId))recentVictims.Add(hit.killedId);
                if(hit.type=="shieldBreak" && age>=0 && age<ShatterDuration && !string.IsNullOrEmpty(hit.to) && hitIds.Add(hit.id))
                    shieldBreaks.Add(hit);
                if(hit.type=="hit" && age>=0 && age<=.7f && (hit.n>0 || hit.absorbed171>0) && !string.IsNullOrEmpty(hit.to) && hitIds.Add(hit.id))
                {
                    hits.Add(hit);
                    hudHitsDirty=true;
                }
            }
            // Replay seeks can include a last hit without a kill reward.
            foreach(var hit in hits)recentVictims.Add(hit.to);
        }

        // The loading screen may span several frames. Avoid rendering the
        // entire level behind it or putting actors at the origin before Sync.
        internal void PrepareCamera(Snapshot view,string self)
        {
            foreach(var unit in view.units)
                if(unit.id==self)
                {
                    followPoint=new Vector3(unit.x,Height(unit.x,unit.z),unit.z);
                    FrameCamera();
                    break;
                }
        }

        internal void PrepareEffects() => skills.PrepareRenderer(followPoint);

        // Cache public art and clips only. Enemy transforms and visibility
        // still come exclusively from units in the authoritative snapshot.
        internal bool HasArt(string key)=>sheets.ContainsKey(key);

        internal void PrepareHeroArt(string hero)
        {
            Load(hero);
            skills.Prepare(hero);
        }

        internal System.Collections.IEnumerator PrepareCommonFrames(string path)
        {
            PrepareUnitArt(path);
            if(!sheets.TryGetValue(path,out var sheet) || sheet?.frames==null)yield break;
            double start=Time.realtimeSinceStartupAsDouble;
            // Idle, walk and attack. Other rows can stay lazy.
            for(int pose=0;pose<3;pose++)
            for(int column=0;column<sheet.columns;column++)
            {
                sheet.Frame(sheet.rows[pose],column);
                if(Time.realtimeSinceStartupAsDouble-start<.001)continue;
                yield return null;
                start=Time.realtimeSinceStartupAsDouble;
            }
        }

        internal void PrepareHero(Unit u,string team)
        {
            if(current!=null || actors.ContainsKey(u.id))return;
            skills.Prepare(u.hero);
            var actor=Spawn(u,team);
            actor.root.SetActive(false);
            actor.unit=u;
            actors.Add(u.id,actor);
        }

        public void Sync(Snapshot view,string team,string self)
        {
            bool teamChanged=lastTeam!=team;
            if(current!=null && (teamChanged || view.time<current.time))ResetPresentation();
            lastTeam=team;
            SyncHits(view);
            RefreshDamageBursts(self);
            Unit me=null;
            foreach(var unit in view.units)if(unit.id==self){me=unit;break;}
            var origin=me==null?Vector2.zero:new Vector2(me.x,me.z);
            // Don't leave a dark frame at the destination of a recall or blink.
            if(current==null || view.time>=nextFog || view.time<current.time || (origin-fogOrigin).sqrMagnitude>16)
            { Fog(view.vision);fogOrigin=origin;nextFog=view.time+.15f; }
            if(current==null || current.time!=view.time)poseReceivedAt=Time.unscaledTime;
            float previousTime=current==null?float.NegativeInfinity:current.time;
            var previousUnits=current?.units;
            current=view;
            selfDead=me?.kind=="hero" && !me.alive;
            UpdateDeathView();
            minimapDirty=true;
            followAlive=me!=null && me.alive && me.kind=="hero";
            selfInBrush=false;
            if(followAlive && me.team==team)
                foreach(var brush in brushes)
                    if(InsideBrush(brush,me.x,me.z)){selfInBrush=true;break;}
            followPoint=me==null?Vector3.zero:new Vector3(me.x,Height(me.x,me.z),me.z);
            followedActor=null;
            float span=view.time-previousTime;
            if(span!=0)
            {
                firstFrame=SmoothMovement && movementFrame!=Time.frameCount?Mathf.Min(.15f,Time.unscaledDeltaTime):0;
                movementFrame=Time.frameCount;
            }
            seen.Clear();
            foreach(var u in view.units)
            {
                if(!hasNeutralEffects && view.jungle163!=null && u.alive && u.nativeCast170!=null)
                    hasNeutralEffects=true;
                seen.Add(u.id);
                actors.TryGetValue(u.id,out var a);
                bool changed=a!=null && (a.unit.kind!=u.kind || a.art!=Art(u));
                if(changed)
                {
                    RemoveActor(a);
                    actors.Remove(u.id);a=null;
                }
                if(a==null)
                {
                    // Joining before an encounter spawns must not load an invisible
                    // atlas. A recorded kill can still introduce its death pose.
                    if(!u.alive && NeutralMotion.IsNeutral(u) && !recentVictims.Contains(u.id))continue;
                    if(u.kind=="hero")skills.Prepare(u.hero);
                    actors.Add(u.id,a=Spawn(u,team));
                    if(u.kind=="tower" && a.image!=null && a.image.sprite!=null)
                    {
                        // Sprite.bounds includes transparent margins. Read the tight
                        // mesh once at spawn so bars sit just above the visible crown.
                        foreach(var v in a.image.sprite.vertices)a.towerHeight=Mathf.Max(a.towerHeight,v.y);
                        a.towerHeight*=a.image.transform.lossyScale.y;
                    }
                    if(changed)a.neutral?.Reset(previousTime);
                    else if(a.neutral!=null && u.alive && previousUnits!=null)
                    {
                        // An unsummoned neutral has no renderer or motion object.
                        // Discard its previous life's attacks on the first live view.
                        foreach(var old in previousUnits)
                        {
                            if(old.id!=u.id || old.alive)continue;
                            bool sameLife=old.spawnVersion163==u.spawnVersion163 && Art(old)==a.art;
                            a.neutral.Reset(sameLife?view.time-.0001f:previousTime);break;
                        }
                    }
                }
                else if(a.neutral!=null && a.spawnVersion!=u.spawnVersion163)a.neutral.Reset(previousTime);
                // A delayed loss segment uses observed HP, never the nominal damage before shields.
                if(a.unit==null || !a.unit.alive || a.spawnVersion!=u.spawnVersion163 || a.unit.maxHp!=u.maxHp)
                    a.healthLostAt=float.NegativeInfinity;
                else if(u.hp<a.unit.hp && hudHits.TryGetValue(u.id,out var recent) && recent.personal && recent.last>previousTime)
                {
                    a.healthBeforeHit=Mathf.Max(a.unit.hp,TrailingHealth(a,view.time));
                    a.healthLostAt=view.time;
                }
                a.spawnVersion=u.spawnVersion163;
                if(u.kind=="hero")TrackHeroDeath(a,u,view,previousTime);
                if(u.kind=="hero" && !u.alive && !float.IsNegativeInfinity(a.heroDeathAt)){a.remote=null;a.blendDuration=0;}
                else PlaceActor(a,u,span,followAlive && u.id==self);
                if(followAlive && u.id==self){followedActor=a;followPoint=a.root.transform.position;}
                bool hero=a.walkDistance>0;
                bool travelling=hero && a.stride.Observe(a.unit,u,span);
                a.unit=u;
                if(a.standing!=null)
                {
                    // Authoritative life state also handles replay seeking and rematches.
                    if(a.standing.activeSelf!=u.alive)a.standing.SetActive(u.alive);
                    if(a.ruin.activeSelf==u.alive)a.ruin.SetActive(!u.alive);
                    if(!a.root.activeSelf)a.root.SetActive(true);
                    continue;
                }
                if(a.neutral==null || a.sheet==null)
                {
                    bool visible=u.alive || (u.kind=="hero" && HeroDeathVisible(a,view.time));
                    if(a.root.activeSelf!=visible)a.root.SetActive(visible);
                }
                if(a.image==null)continue;
                if(a.root.transform.rotation!=viewAngle)a.root.transform.rotation=viewAngle;
                int sortOrder=5000-Mathf.RoundToInt(u.z*10);
                if(a.sortOrder!=sortOrder)
                {
                    a.sortOrder=a.image.sortingOrder=sortOrder;
                    if(a.shadow!=null)a.shadow.sortingOrder=sortOrder-1;
                }
                if(a.sheet==null)continue;
                var sheet=a.sheet;
                if(u.kind=="minion" && !u.alive){FinishTroopDeath(a,view,previousTime);continue;}
                a.troopDeathAt=float.NegativeInfinity;
                if(a.neutral!=null)
                {
                    a.pose=a.neutral.Sample(u,view.events,view.time,sheet.sourceDurations,sheet.names,sheet.hasHit);
                    bool visible=a.neutral.Visible(view.time,sheet.sourceDurations[6]);
                    if(a.root.activeSelf!=visible)a.root.SetActive(visible);
                }
                else a.pose=a.motion.Sample(u,view.events,view.time,sheet.sourceDurations,sheet.attackPoint,sheet.hasHit,sheet.hasStun,travelling);
                DrawPose(a,0);
                if(hero && a.pose.row==2)a.motion.RecoverAim(u,view.units);
                if(hero && a.pose.row>1)a.stride.ActionFacing(a.pose.row==2?a.motion.AttackLeft(u):u.face<0);
                bool left=hero?a.stride.Left:u.face<0;
                if(a.image.flipX!=left)a.image.flipX=left;
            }
            removed.Clear();
            foreach(var pair in actors)
                if(!seen.Contains(pair.Key) && !FinishObservedDeath(pair.Value,view,previousTime))removed.Add(pair.Key);
            foreach(var id in removed)
            {
                RemoveActor(actors[id]);
                actors.Remove(id);
            }
            FrameCamera();
            effects.Sync(view,team);
            skills.Sync(view,team,self);
            SyncLeashes(view,me);
            DrawImpacts(view.time);
            lastAnimatedElapsed=0;
        }

        // Positions used by abilities and orders always remain authoritative.
        // Only blend short continuous moves; never slide across a teleport,
        // spawn, fog reveal, death or a discontinuous time jump.
        void PlaceActor(Actor a,Unit u,float span,bool player)
        {
            if(player && guestMotion?.Active==true)return;
            var t=a.root.transform;
            var target=new Vector3(u.x,Height(u.x,u.z)+(a.image==null && a.standing==null?t.localScale.y:0),u.z);
            if(!player && PlaceRemote(a,u,span,target))return;
            a.remote=null;
            if(SmoothMovement && span>=0 && span<=.151f && u.alive && a.unit!=null && a.unit.alive
                && a.unit.spawnVersion163==u.spawnVersion163 && a.unit.team==u.team && u.kind!="base" && u.kind!="tower")
            {
                float dx=u.x-a.unit.x,dz=u.z-a.unit.z;
                float distance=dx*dx+dz*dz;
                if(span==0 && distance==0)return;
                float limit=Mathf.Clamp(u.speed*span*2.5f,1.5f,4);
                if(span>0 && ConfirmedMotion.HasIntermediateFrame(Time.unscaledDeltaTime,span) &&
                    distance>.0000001f && distance<limit*limit && (target-t.position).sqrMagnitude<limit*limit)
                {
                    a.path.Begin(t.position,target,span,firstFrame,player);
                    a.blendDuration=span;
                    BlendActor(a,firstFrame);
                    return;
                }
            }
            a.path=default;
            a.blendDuration=0;
            if(!t.position.Equals(target))t.position=target;
        }

        static void BlendActor(Actor a,float time)
        {
            a.root.transform.position=a.path.Sample(time);
            if(a.path.AtEnd)a.blendDuration=0;
        }

        float poseReceivedAt;
        float lastAnimatedElapsed;
        public void AnimateOperators(float? replayTime)
        {
            if(current==null)return;
            if(!replayTime.HasValue)RenderGuestMotion();
            remoteClock?.Advance(Time.unscaledTime);
            // Animate only the current pose between authoritative samples. Hold on
            // a stalled feed. Replays use their own clock, including pause and seek.
            float elapsed=replayTime.HasValue?replayTime.Value-current.time:Time.unscaledTime-poseReceivedAt;
            // At most the remainder of one preceding segment and one current
            // segment are pending. Let them reach their endpoint on a lost feed.
            elapsed=Mathf.Clamp(elapsed,0,.31f);
            if(elapsed==lastAnimatedElapsed)
            {
                if(guestMotion?.Active==true && followedActor?.sheet!=null)DrawPose(followedActor,elapsed);
                return;
            }
            float poseElapsed=Mathf.Min(elapsed,.15f);
            lastAnimatedElapsed=elapsed;
            skills.Animate(poseElapsed);
            if(followedActor!=null && followedActor.blendDuration>0)
            {
                BlendActor(followedActor,elapsed+firstFrame);
                followPoint=followedActor.root.transform.position;
                if(CameraLocked && !Overview)FrameCamera();
            }
            foreach(var a in actors.Values)
            {
                if(a.remote!=null)a.root.transform.position=a.remote.At(remoteClock.Cursor);
                else if(a!=followedActor && a.blendDuration>0)BlendActor(a,elapsed+firstFrame);
                if(a.sheet!=null)DrawPose(a,poseElapsed);
            }
            DrawImpacts(current.time+poseElapsed);
        }

        void DrawPose(Actor actor,float elapsed)
        {
            var sheet=actor.sheet;
            if(actor.neutral!=null && !actor.neutral.Visible(current.time+elapsed,sheet.sourceDurations[6]) ||
                actor.unit.kind=="hero" && !actor.unit.alive && !HeroDeathVisible(actor,current.time+elapsed))
            {
                if(actor.root.activeSelf)actor.root.SetActive(false);
                return;
            }
            int poseRow=actor.pose.row;
            if(actor==followedActor && guestMotion?.Active==true && poseRow<=1)
                poseRow=guestMotion.Direction.sqrMagnitude>0?1:0;
            float phase=actor.pose.At(elapsed);
            if(actor==followedActor)previewCast.Draw(guestAck,Time.unscaledTime,ref poseRow,ref phase);
            int row=sheet.rows[poseRow];
            if(actor.walkDistance>0)
            {
                bool walking=poseRow==1;
                if(walking || elapsed==0)
                {
                    float step=actor.stride.Sample(actor.root.transform.position,actor.walkDistance,walking);
                    if(walking)phase=step;
                }
            }
            int frame=Mathf.Min(sheet.columns-1,Mathf.FloorToInt(phase*sheet.columns));
            bool differentFrame=actor.lastDrawnRow!=row || actor.lastDrawnFrame!=frame;
            if(sheet.prefab!=null)
            {
                var clip=sheet.prefab.motions[row];
                if(sheet.columns==0 || differentFrame)
                {
                    // Sample inside the discrete key's interval. Rounding at its
                    // leading edge can otherwise leave the preceding sprite cached.
                    float sample=sheet.columns>0?(frame+.5f)/sheet.columns:Mathf.Min(phase,.999999f);
                    clip.SampleAnimation(actor.root,sample*clip.length);
                }
            }
            else if(differentFrame)
            {
                actor.image.sprite=sheet.Frame(row,frame);
            }
            int metadataRow=actor.neutral!=null?actor.pose.row:row;
            float scale=sheet.clips!=null?sheet.clips[metadataRow].scale:1;
            scale=scale>0?scale:1;
            if(actor.drawnScale!=scale)
            {
                actor.drawnScale=scale;
                actor.root.transform.localScale=actor.baseScale*scale;
                if(actor.shadow!=null)
                {
                    float inverse=1/Mathf.Max(.01f,actor.baseScale.x*scale);
                    float width=actor.neutral!=null?Mathf.Clamp(sheet.bodyWidth*.5f,.95f,6f)/4.92f:1;
                    actor.shadow.transform.localScale=Vector3.one*(inverse*width);
                    actor.shadow.transform.localPosition=Quaternion.Inverse(viewAngle)*new Vector3(.16f,.085f,.08f)*inverse;
                }
            }
            if(actor.shadow!=null && actor.shadowAlive!=actor.unit.alive)
                actor.shadow.enabled=actor.shadowAlive=actor.unit.alive;
            actor.lastDrawnRow=row;actor.lastDrawnFrame=frame;
            float hit=actor.neutral!=null?actor.neutral.Hit(current.time+elapsed):actor.motion.HitIntensity(current.time+elapsed);
            var tint=actor.baseColor;
            if(hit>0 && hudHits.TryGetValue(actor.unit.id,out var flash) && flash.personal)
            {
                float pulse=Mathf.Min(1,hit*1.85f);
                tint.g*=1-.71f*pulse;tint.b*=1-.83f*pulse;
            }
            else {tint.g*=1-.38f*hit;tint.b*=1-.48f*hit;}
            if(actor==followedActor && selfInBrush)tint.a*=.55f;
            // Only soften a foreground boss overlapping the local operator.
            // Use the idle body, since a wide attack effect is mostly transparent.
            if(actor.neutral!=null && followAlive && NeutralMotion.IsEpic(actor.unit))
            {
                var delta=followPoint-actor.root.transform.position;
                if(delta.z>0)
                {
                    float center=Vector3.Dot(delta,viewAngle*Vector3.up)+2.8f;
                    float across=sheet.bodyWidth*.5f-Mathf.Abs(delta.x);
                    float above=sheet.bodyHeight-center;
                    float overlap=Mathf.Clamp01((Mathf.Min(across,above)+1.2f)/3f);
                    tint.a*=Mathf.SmoothStep(1,.45f,overlap);
                }
            }
            if(actor.pose.row==6)
            {
                float tone=tint.grayscale*.68f;
                tint=Color.Lerp(tint,new Color(tone,tone,tone,tint.a),phase);
            }
            if(!actor.drawnColor.Equals(tint))actor.image.color=actor.drawnColor=tint;
        }

        internal Vector2 MinimapGround(Rect rect,Vector2 pixel)=>new Vector2(
            ((pixel.x-rect.x)/rect.width*2-1)*halfX,(1-(pixel.y-rect.y)/rect.height*2)*halfZ);

        public Point MinimapPoint(Rect rect,Vector2 pixel)
        {
            var p=MinimapGround(rect,pixel);
            return new Point{x=p.x,z=p.y};
        }
        struct MinimapMarker
        {
            public Rect bounds,uv;
            public Color color;
        }
        readonly Texture2D minimapChart;
        Texture2D minimapSymbols;
        // Draw waves, buildings and camps under the operator portraits.
        readonly List<MinimapMarker>[] minimapLayers={
            new List<MinimapMarker>(64),new List<MinimapMarker>(48)
        };
        bool minimapDirty=true,hasNeutralEffects;
        Rect minimapBounds;
        string minimapSelf,minimapTeam;

        readonly List<Brush> riverReeds=new List<Brush>(2);
        readonly List<Vector2> sundialMarkers=new List<Vector2>(6);
        readonly CampSite[] campSites,pitSites,riverSites;
        enum Symbol { Circle, Square, Diamond, Player, Ring, Pit, Gem, Boss }
        const int SymbolCount=8;
        static Rect SymbolUV(Symbol shape)=>new Rect((int)shape/(float)SymbolCount,0,1f/SymbolCount,1);
        static readonly Color32 BlueCamp=new Color32(85,169,255,255), RedCamp=new Color32(255,109,54,255),
            DragonCamp=new Color32(255,197,79,255), BossCamp=new Color32(211,147,255,255),
            RiverCamp=new Color32(100,246,186,255);

        static Color CampColor(string kind,string epic,bool river)
        {
            if(epic=="dragon")return DragonCamp;
            if(epic=="baron")return BossCamp;
            if(kind=="red")return RedCamp;
            if(kind=="blue")return BlueCamp;
            return river?RiverCamp:HudNeutral;
        }

        void AddSiteMarkers(Rect rect,CampSite[] sites,bool pit=false,bool river=false)
        {
            // Hollow rings mark public spawn locations. Only the team snapshot
            // can supply a filled marker at a monster's current position.
            foreach(var site in sites)
            {
                float size=pit?9:river?5:site.kind=="red" || site.kind=="blue"?7:5;
                float x=rect.center.x+site.x/halfX*rect.width*.5f;
                float y=rect.center.y-site.z/halfZ*rect.height*.5f;
                var color=CampColor(site.kind,site.epic163,river);
                color.a=pit?.98f:.83f;
                minimapLayers[0].Add(new MinimapMarker{bounds=new Rect(x-size*.5f,y-size*.5f,size,size),
                    uv=SymbolUV(pit?Symbol.Pit:Symbol.Ring),color=color});
            }
        }

        struct PitCaption
        {
            int seconds;
            string text;
            public string Read(ObjectiveClock clock)
            {
                int left=clock.alive?-1:Mathf.CeilToInt(clock.remaining);
                if(text==null || left!=seconds)
                {
                    seconds=left;
                    text=left<0?"在场":(left/60)+":"+(left%60).ToString("00");
                }
                return text;
            }
        }
        PitCaption dragonClock,bossClock;
        GUIStyle clockStyle;
        bool ShowClocks => current?.jungle163?.timers?.Length>0 && current.training176?.controls?.jungle!=false;
        void DrawPitTimers(Rect rect)
        {
            if(!ShowClocks || rect.width<98)return;
            if(clockStyle==null){clockStyle=HudStyle(TextAnchor.MiddleCenter);clockStyle.fontSize=10;}
            foreach(var clock in current.jungle163.timers)
            {
                bool dragon=clock.epic=="dragon";
                if(!dragon && clock.epic!="baron")continue;
                float width=(rect.width+3)*.5f;
                var slot=new Rect(rect.x-2+(dragon?0:width+1),rect.yMax+3,width,14);
                HudRect(slot,HudInk);
                var tint=dragon?DragonCamp:BossCamp;
                HudLabel(new Rect(slot.x+1,slot.y,22,14),dragon?"小龙":"首领",clockStyle,tint);
                var value=dragon?dragonClock.Read(clock):bossClock.Read(clock);
                HudLabel(new Rect(slot.x+22,slot.y,width-22,14),value,clockStyle,
                    clock.alive || clock.remaining<=30?tint:HudText);
            }
        }

        // Bake the dark keyline into the same glyph to keep one draw per unit.
        static Texture2D MinimapSymbols()
        {
            const int side=16,width=side*SymbolCount;
            var atlas=new Texture2D(width,side,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[width*side];
            for(int k=0;k<SymbolCount;k++)
            for(int j=0;j<side;j++)
            for(int i=0;i<side;i++)
            {
                float x=Mathf.Abs(i-7.5f),y=Mathf.Abs(j-7.5f);
                var shape=(Symbol)k;
                float d=shape==Symbol.Square ? Mathf.Max(x,y) :
                    shape==Symbol.Diamond || shape==Symbol.Pit || shape==Symbol.Boss ? (x+y)*.91f : Mathf.Sqrt(x*x+y*y);
                if((shape==Symbol.Ring || shape==Symbol.Pit) && d<3.3f)continue;
                bool ring=k==(int)Symbol.Player && d>2.6f && d<4.2f;
                byte tone=(byte)(d>6 || ring || ((shape==Symbol.Ring || shape==Symbol.Pit) && d<4) ? 24 : 255);
                if((shape==Symbol.Gem || shape==Symbol.Boss) && d<2)tone=85;
                pixels[j*width+k*side+i]=new Color32(tone,tone,tone,(byte)(255*Mathf.Clamp01(7.8f-d)));
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(false,true);
            return atlas;
        }

        public void DrawMinimap(Rect rect,string team,string self)
        {
            if(Event.current.type!=EventType.Repaint || current?.units==null)return;
            if(minimapSymbols==null)minimapSymbols=MinimapSymbols();
            var previous=GUI.color;
            GUI.color=new Color(.06f,.13f,.16f,.95f);
            GUI.DrawTexture(new Rect(rect.x-2,rect.y-2,rect.width+4,rect.height+4),Texture2D.whiteTexture);
            GUI.color=minimapChart!=null?Color.white:new Color(.79f,.79f,.79f,1);
            var surface=relief==null?floorSprite.texture:relief.surface;
            GUI.DrawTexture(rect,minimapChart!=null?minimapChart:surface);
            GUI.color=new Color(1,1,1,.38f);
            GUI.DrawTexture(rect,fog);
            DrawCameraBounds(rect);
            if(minimapDirty || !rect.Equals(minimapBounds) || team!=minimapTeam || self!=minimapSelf)
                RefreshMinimapMarkers(rect,team,self);
            var tint=GUI.color;
            foreach(var layer in minimapLayers)
            foreach(var marker in layer)
            {
                if(!tint.Equals(marker.color))GUI.color=tint=marker.color;
                GUI.DrawTextureWithTexCoords(marker.bounds,minimapSymbols,marker.uv);
            }
            DrawCampTimers();
            DrawMapPortraits();
            DrawMinimapPings(rect);
            DrawPitTimers(rect);
            GUI.color=previous;
        }

        void RefreshMinimapMarkers(Rect rect,string team,string self)
        {
            minimapDirty=false;minimapBounds=rect;minimapTeam=team;minimapSelf=self;
            foreach(var layer in minimapLayers)layer.Clear();
            // Match the elongated brush footprint on both minimap scales.
            foreach(var bed in riverReeds)
            {
                float size=Mathf.Max(2,rect.width*bed.rz/halfX);
                for(int step=-2;step<=2;step++)
                {
                    float along=(bed.rx-bed.rz)*step*.5f;
                    float x=bed.x+along*Mathf.Cos(bed.a),z=bed.z+along*Mathf.Sin(bed.a);
                    var center=rect.center+new Vector2(x/halfX*rect.width,-z/halfZ*rect.height)*.5f;
                    minimapLayers[0].Add(new MinimapMarker{bounds=new Rect(center.x-size*.5f,center.y-size*.5f,size,size),
                        uv=SymbolUV(Symbol.Circle),color=new Color32(43,91,61,255)});
                }
            }
            foreach(var site in sundialMarkers)
            {
                float size=Mathf.Max(2.5f,rect.width*.015f);
                var center=rect.center+new Vector2(site.x/halfX*rect.width,-site.y/halfZ*rect.height)*.5f;
                minimapLayers[0].Add(new MinimapMarker{bounds=new Rect(center.x-size*.5f,center.y-size*.5f,size,size),
                    uv=SymbolUV(Symbol.Diamond),color=new Color32(247,211,130,255)});
            }
            if(current.training176?.controls?.jungle!=false)
            {
                AddSiteMarkers(rect,campSites);
                AddSiteMarkers(rect,pitSites,pit:true);
                AddSiteMarkers(rect,riverSites,river:true);
            }
            mapPortraits.Clear();
            foreach(var u in current.units)
            {
                if(!u.alive)continue;
                if(IsMapHero(u))
                {
                    AddMapHero(rect,u,team,!string.IsNullOrEmpty(self) && u.id==self);
                    continue;
                }
                bool neutral=NeutralMotion.IsNeutral(u);
                int layer=1;
                var shape=Symbol.Circle;
                var color=u.team==team ? new Color(.22f,.91f,1) : new Color(1,.37f,.31f);
                float size;
                if(u.kind=="hero"){shape=Symbol.Player;size=7;}
                else if(u.kind=="tower"){shape=Symbol.Square;size=4.6f;}
                else if(u.kind=="base"){shape=Symbol.Diamond;size=8;}
                else if(neutral && NeutralMotion.IsEpic(u))
                {
                    shape=Symbol.Boss;size=9;color=CampColor(u.camp,u.epic163,false);
                }
                else if(neutral)
                {
                    color=CampColor(u.camp,null,u.kind=="crab");
                    bool buff=u.camp=="red" || u.camp=="blue";
                    shape=buff?Symbol.Gem:Symbol.Circle;
                    size=buff?7:5;
                }
                else {layer=0;size=2.7f;}
                float r=size*.5f;
                float x=Mathf.Clamp(rect.center.x+u.x/halfX*rect.width*.5f,rect.x+r,rect.xMax-r);
                float y=Mathf.Clamp(rect.center.y-u.z/halfZ*rect.height*.5f,rect.y+r,rect.yMax-r);
                minimapLayers[layer].Add(new MinimapMarker{bounds=new Rect(x-r,y-r,size,size),
                    uv=SymbolUV(shape),color=color});
            }
            LayoutMapPortraits(rect,team);
            LayoutCampTimers(rect);
        }

        struct TimerBadge
        {
            public Rect bounds;
            public Vector2 anchor;
            public Color color;
            public string label;
            public bool soon;
        }
        readonly List<TimerBadge> campBadges=new List<TimerBadge>(16);
        readonly List<Rect> timerSpace=new List<Rect>(26);
        readonly Dictionary<int,string> timerLabels=new Dictionary<int,string>();
        GUIStyle campClockStyle;

        void LayoutCampTimers(Rect rect)
        {
            campBadges.Clear();
            if(current.training176?.controls?.jungle==false || current.campTimers163==null)return;
            timerSpace.Clear();
            // Keep all heroes legible, especially the player standing on a kill.
            foreach(var marker in mapPortraits)timerSpace.Add(marker.bounds);
            foreach(var clock in current.campTimers163)
            {
                int left=clock.seconds;
                if(left<=0)continue;
                var at=new Vector2(rect.center.x+clock.x/halfX*rect.width*.5f,rect.center.y-clock.z/halfZ*rect.height*.5f);
                if(!rect.Contains(at))continue;
                if(!timerLabels.TryGetValue(left,out var text))
                    timerLabels[left]=text=left<60?left.ToString():(left/60)+":"+(left%60).ToString("00");
                float width=left<60?11:19;
                var wanted=new Rect(at.x-width*.5f,at.y-4.5f,width,9);
                if(!FindHudSpace(rect,wanted,.5f,timerSpace,out var bounds))continue;
                timerSpace.Add(bounds);
                campBadges.Add(new TimerBadge{anchor=at,bounds=bounds,label=text,soon=left<=10,
                    color=CampColor(clock.kind,clock.kind,clock.kind=="crab")});
            }
        }

        void DrawCampTimers()
        {
            if(campBadges.Count==0)return;
            if(campClockStyle==null)
            {
                campClockStyle=HudStyle(TextAnchor.MiddleCenter);
                campClockStyle.fontSize=7;
                campClockStyle.fontStyle=FontStyle.Bold;
            }
            foreach(var item in campBadges)
            {
                var r=item.bounds;
                if(!r.Contains(item.anchor))
                {
                    var end=new Vector2(Mathf.Clamp(item.anchor.x,r.xMin,r.xMax),Mathf.Clamp(item.anchor.y,r.yMin,r.yMax));
                    Outline(item.anchor,end,item.color,.75f);
                }
                HudRect(r,new Color32(9,20,29,245));
                HudRect(new Rect(r.x,r.yMax-1,r.width,1),item.color);
                HudLabel(new Rect(r.x,r.y-.5f,r.width,r.height),item.label,campClockStyle,
                    item.soon?new Color32(255,226,95,255):Color.white);
            }
        }

        public void TouchPoint(Rect area,Vector2 pixel,string team,bool targetAll,Action<Point,Unit> command,bool groundOnly=false)
        {
            IssuePoint(area,pixel,team,targetAll,command,false,groundOnly);
        }

        public bool IssuePoint(Rect area,Vector2 pixel,string team,bool targetAll,Action<Point,Unit> command,bool desktop,bool groundOnly,
            string caster=null,int skillSlot=-1)
        {
            Unit best=null;
            if(skillSlot>=0 && caster!=null && actors.TryGetValue(caster,out var source))
                best=SkillBody(area,pixel,source.unit,skillSlot,desktop);
            if(best==null && !groundOnly)best=PickTarget(area,pixel,team,targetAll,desktop);
            if(best!=null){command(new Point{x=best.x,z=best.z},best);return true;}
            if(!TryGroundPoint(area,pixel,out var p))return false;
            command(new Point{x=p.x,z=p.z},null);
            return true;
        }

        internal bool TryGroundPoint(Rect area,Vector2 pixel,out Vector3 point)
        {
            var ray=camera.ViewportPointToRay(new Vector3((pixel.x-area.x)/area.width,1-(pixel.y-area.y)/area.height));
            return GroundPoint(ray,out point);
        }

        // Use confirmed positions for attack reach, but the drawn body for cursor distance.
        // Unlike a click, A has no pixel cutoff and never falls back to a chase order.
        internal Unit CursorAttack(Rect area,Vector2 cursor,string self,bool repeat,out bool waiting,bool bufferedHeroesOnly=false)
        {
            waiting=false;
            if(!area.Contains(cursor) || !actors.TryGetValue(self,out var player))return null;
            var me=player.unit;
            if(!me.alive || me.range<=0 || !seen.Contains(self))return null;
            attackRangeUntil=Time.unscaledTime+.6f;
            waiting=me.basicAttackCd199>1e-8f || me.attack188?.phase=="windup";
            if(waiting)
            {
                lastCursorShot=float.NegativeInfinity;
                return null;
            }
            // Several render frames may share one snapshot. Re-arm on an
            // observed cooldown or a later server frame after a rejected order.
            if(me.stun>0 || repeat && current.time-lastCursorShot<.15f)return null;
            float reach=AttackReach(me);
            // Match the red outline first. If it is beyond attack range, keep
            // the usual nearest-to-cursor search among valid in-range targets.
            var pointed=PickTarget(area,cursor,me.team,false,true);
            float bestDistance=float.PositiveInfinity;
            Unit best=null;
            foreach(var actor in actors.Values)
            {
                var u=actor.unit;
                if(!u.alive || !CanCatchCamp(me,u) || !EnemyTarget(u,me.team,HeroesOnly || bufferedHeroesOnly) ||
                    !actor.root.activeSelf || !seen.Contains(u.id))continue;
                float dx=u.x-me.x,dz=u.z-me.z;
                if(dx*dx+dz*dz>reach*reach)continue;
                if(u==pointed){best=u;break;}
                var feet=ActorPoint(area,actor,0);
                var top=ActorPoint(area,actor,1);
                if(feet.x<area.xMin || feet.x>=area.xMax || feet.y<area.yMin || top.y>=area.yMax)continue;
                // Use the visible body, including the feet. A tall enemy under
                // the mouse should not lose to a minion beside its head.
                float height=Mathf.Max(0,feet.y-top.y);
                float offset=cursor.y-Mathf.Clamp(cursor.y,top.y+.08f*height,feet.y-.08f*height);
                float side=cursor.x-feet.x;
                float distance=side*side+offset*offset;
                if(distance>bestDistance || (distance==bestDistance && best!=null &&
                    string.CompareOrdinal(u.id,best.id)>=0))continue;
                bestDistance=distance;
                best=u;
            }
            if(best!=null)lastCursorShot=current.time;
            return best;
        }

        static float AttackReach(Unit me)=>me.range+1; // Match.attack and DuelMatch.InRange

        void DrawAttackRange(Rect area,string self)
        {
            if(attackRangeUntil<=0)return;
            if(!actors.TryGetValue(self,out var actor) || !actor.unit.alive || actor.unit.range<=0)
            { attackRangeUntil=0;return; }
            if(Input.GetKey(KeyCode.A))attackRangeUntil=Mathf.Max(attackRangeUntil,Time.unscaledTime+.2f);
            float fade=Mathf.Clamp01((attackRangeUntil-Time.unscaledTime)*5);
            if(fade<=0){attackRangeUntil=0;return;}
            float reach=AttackReach(actor.unit);
            var center=actor.root.transform.position;
            var edge=Opacity(AimBlue,.38f*fade);
            var dim=Opacity(AimBlue,.21f*fade);
            var swing=actor.unit.attack188;
            float duration=swing==null?0:swing.endAt-swing.startedAt;
            float progress=duration>0?1-Mathf.Clamp01(actor.unit.basicAttackCd199/duration):1;
            GUI.BeginGroup(area);
            try
            {
                var local=new Rect(Vector2.zero,area.size);
                Vector2 At(float a)=>GroundScreen(local,center.x+reach*Mathf.Cos(a),center.z+reach*Mathf.Sin(a));
                var last=At(Mathf.PI*.5f);
                for(int i=1;i<=72;i++)
                {
                    var next=At(Mathf.PI*.5f-i*Mathf.PI/36);
                    Outline(last,next,i<=72*progress?edge:dim,1f);
                    last=next;
                }
            }
            finally { GUI.EndGroup(); }
        }

        static bool CanCatchCamp(Unit me,Unit target)
        {
            var leash=target.leash170;
            if(leash?.returning!=true)return true;
            float dx=me.x-leash.x,dz=me.z-leash.z;
            return dx*dx+dz*dz<=leash.r*leash.r;
        }

        // Use the final, collision-adjusted health bar that was actually drawn.
        Actor PointedPlate(Vector2 pixel)
        {
            foreach(var plate in hudPlates)
                if(plate.bounds.width>0 && plate.bounds.Contains(pixel))return plate.actor;
            return null;
        }

        internal Unit PickTarget(Rect area,Vector2 pixel,string team,bool targetAll,bool desktop)
        {
            var pointed=PointedPlate(pixel);
            Unit best=null;float distance=desktop?22:25;
            foreach(var a in actors.Values)
            {
                var u=a.unit;
                if(!u.alive || !seen.Contains(u.id) || !a.root.activeSelf)continue;
                if((HeroesOnly || !targetAll) && !EnemyTarget(u,team,HeroesOnly))continue;
                if(a==pointed)return u;
                var top=ActorPoint(area,a,1);
                if(desktop && (top.y>=area.yMax || top.y<area.yMin && ActorPoint(area,a,0).y<area.yMin))continue;
                float d=TargetDistance(area,pixel,a,top);
                if(d<distance){distance=d;best=u;}
            }
            return best;
        }

        // Keep the direction relative to the rendered feet when the actor is
        // midway between two confirmed positions. World targets stay absolute.
        internal void AlignDirection(Point ground,string self,AimShape shape)
        {
            if((shape?.shape!="cone" && shape?.shape!="line" && shape?.shape!="capsule") || self==null ||
                !actors.TryGetValue(self,out var actor))return;
            var shown=actor.root.transform.position;
            ground.x+=actor.unit.x-shown.x;
            ground.z+=actor.unit.z-shown.z;
        }

        static float BodyHeight(Actor a)
        {
            if(a.sheet!=null && a.sheet.bodyHeight>0)
            {
                if(a.neutral!=null)return a.sheet.bodyHeight;
                if(a.sheet.span>0)return a.sheet.bodyHeight*a.baseScale.x/a.sheet.span;
            }
            return a.towerHeight>0?a.towerHeight:a.unit.kind=="hero"?5.75f:2;
        }

        Vector2 ActorPoint(Rect area,Actor a,float heightFraction)
        {
            var point=a.root.transform.position+viewAngle*Vector3.up*(BodyHeight(a)*heightFraction);
            var p=camera.WorldToViewportPoint(point);
            return new Vector2(area.x+p.x*area.width,area.y+(1-p.y)*area.height);
        }

        float TargetDistance(Rect area,Vector2 pixel,Actor a,Vector2 top)
        {
            if(a.towerHeight>0)
            {
                // Keep the base selectable when the crown rises above the viewport.
                var bottom=ActorPoint(area,a,0);
                float height=Mathf.Max(1,bottom.y-top.y);
                float lateral=pixel.x-top.x;
                float beyond=pixel.y-Mathf.Clamp(pixel.y,top.y,bottom.y);
                // Scale the central hit strip at high resolutions. Give nearby
                // units priority over the tower behind them.
                return 4+new Vector2(lateral*Mathf.Min(1,48/height),beyond).magnitude;
            }
            // A vertical capsule reaches the feet even on tall sprites. Keep
            // a slight torso bias to separate units whose silhouettes overlap.
            var foot=ActorPoint(area,a,0);
            float heightPixels=Mathf.Max(1,foot.y-top.y);
            float halfWidth=heightPixels*(a.unit.kind=="hero"?.34f:.29f);
            if(a.neutral!=null && a.sheet!=null && a.sheet.bodyWidth>0)
                halfWidth=area.height*a.sheet.bodyWidth/(camera.orthographicSize*4);
            float reach=Mathf.Max(a.neutral!=null?25:22,halfWidth+5);
            float dx=Mathf.Abs(pixel.x-foot.x);
            float dy=pixel.y-Mathf.Clamp(pixel.y,top.y,foot.y);
            float edge=Mathf.Sqrt(dx*dx+dy*dy);
            float torso=Mathf.Abs(pixel.y-(foot.y+top.y)*.5f);
            return edge*(20/reach)+Mathf.Min(3,torso*.08f);
        }
        void Outline(Rect area,Vector3 p,Vector3 q,Color color)
        {
            Outline(ScreenPoint(area,p.x,.15f,p.z),ScreenPoint(area,q.x,.15f,q.z),color);
        }
        internal static void Outline(Vector2 a,Vector2 b,Color color,float stroke=1.8f)
        {
            var delta=b-a;
            float length=delta.magnitude;
            if(length<.22f)return;
            var matrix=GUI.matrix;
            var tint=GUI.color;
            try
            {
                // Resolve the unscaled origin of the current nested GUI group.
                // Apply the original HUD matrix to the line and group offset
                // together. Starting the quad inside the clip keeps reversed
                // and vertical segments visible before the rotation.
                GUI.matrix=Matrix4x4.identity;
                Vector3 offset=GUIUtility.GUIToScreenPoint(Vector2.zero);
                var angle=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                var place=offset+(Vector3)a-angle*new Vector3(.3f,stroke*.5f,0);
                GUI.matrix=matrix*Matrix4x4.TRS(place,angle,new Vector3(length+.6f,stroke,1))*
                    Matrix4x4.Translate(-offset);
                GUI.color=color;
                GUI.DrawTexture(new Rect(0,0,1,1),Texture2D.whiteTexture);
            }
            finally {GUI.matrix=matrix;GUI.color=tint;}
        }
        Vector3[] capsulePoints;
        Vector3[] AimCapsule(Vector3 origin,Vector3 ground,AimShape shape)
        {
            // Project short edges along the terrain and reuse the same buffer
            // while aiming. A click at the caster's feet leaves two half circles.
            const int cap=24,edge=8,half=cap+edge;
            var points=capsulePoints??=new Vector3[2*half];
            var axis=Vector3.ClampMagnitude(ground-origin,Mathf.Clamp(shape.range,0,90));
            var end=origin+axis;
            var side=Vector3.Cross(Vector3.up,axis==Vector3.zero?Vector3.right:axis.normalized)*shape.radius;
            for(int i=0;i<cap;i++)
            {
                var offset=Quaternion.AngleAxis(180f*i/cap,Vector3.up)*side;
                points[i]=origin+offset;
                points[half+i]=end-offset;
            }
            for(int i=0;i<edge;i++)
            {
                var step=axis*((float)i/edge);
                points[cap+i]=origin-side+step;
                points[half+cap+i]=end+side-step;
            }
            return points;
        }

        void AimGuide(Rect area,Actor actor,AimShape shape,Vector2 pointer)
        {
            var ray=camera.ViewportPointToRay(new Vector3((pointer.x-area.x)/area.width,1-(pointer.y-area.y)/area.height));
            if(!GroundPoint(ray,out var ground))return;
            ground.y=0;
            var origin=actor.root.transform.position;
            origin.y=0;
            var color=HitBlue;
            if(shape.shape=="capsule")
            {
                var shell=AimCapsule(origin,ground,shape);
                var previous=GroundScreen(area,shell[shell.Length-1].x,shell[shell.Length-1].z);
                foreach(var point in shell)
                {
                    var next=GroundScreen(area,point.x,point.z);
                    Outline(previous,next,color);
                    previous=next;
                }
                return;
            }
            var direction=(ground-origin).normalized;
            if(direction==Vector3.zero)direction=actor.unit.face<0?Vector3.left:Vector3.right;
            float range=Mathf.Clamp(shape.range,0,90);
            var end=origin+Vector3.ClampMagnitude(ground-origin,range);
            if(shape.shape=="rectangle")
            {
                // C# line sweeps have a fixed length and a full collision width.
                var far=origin+direction*range;
                var side=Vector3.Cross(Vector3.up,direction)*shape.radius;
                Outline(area,origin-side,origin+side,color);
                Outline(area,origin+side,far+side,color);
                Outline(area,far+side,far-side,color);
                Outline(area,far-side,origin-side,color);
                Outline(area,origin,far,new Color(color.r,color.g,color.b,.4f));
                return;
            }
            if(shape.shape=="line" || shape.shape=="target"){Outline(area,origin,origin+direction*range,AimBlue);return;}
            bool cone=shape.shape=="cone";
            var center=cone || shape.shape=="self"||shape.shape=="buff"||shape.shape=="selfCircle"?origin:end;
            float radius=cone?range:Mathf.Max(1,shape.radius>0?shape.radius:center==origin?range:2);
            if(shape.shape=="square")
            {
                var x=Vector3.right*radius;
                var z=Vector3.forward*radius;
                Outline(area,center-x-z,center+x-z,color);
                Outline(area,center+x-z,center+x+z,color);
                Outline(area,center+x+z,center-x+z,color);
                Outline(area,center-x+z,center-x-z,color);
                return;
            }
            float angle=shape.angle;
            if(angle>0 && angle<=Mathf.PI*2)angle*=Mathf.Rad2Deg;
            float arc=cone?Mathf.Clamp(angle==0?75:angle,5,360):360;
            var first=center+Quaternion.AngleAxis(-arc/2,Vector3.up)*direction*radius;
            var last=first;
            for(int i=1;i<=32;i++)
            {
                var next=center+Quaternion.AngleAxis(-arc/2+arc*i/32,Vector3.up)*direction*radius;
                Outline(area,last,next,color);last=next;
            }
            if(cone){Outline(area,origin,first,color);Outline(area,last,origin,color);}
        }
        public void Overlay(Rect area,string team,string self,string selected,bool targetAll,Action<Point,Unit> command,
            AimShape guide=null,bool groundOnly=false,Rect blocked=default,Rect minimap=default,Vector2? touchAim=null,int skillSlot=-1,string summon=null,
            bool touchControls=false,Vector2? attackStick=null,Unit suggestion=null)
        {
            var e=Event.current;
            if(e.type!=EventType.Repaint)
            {
                if(!Application.isMobilePlatform && e.type==EventType.MouseDown && e.button<=1 && area.Contains(e.mousePosition) &&
                    !blocked.Contains(e.mousePosition) && !minimap.Contains(e.mousePosition) &&
                    IssuePoint(area,e.mousePosition,team,targetAll,command,true,groundOnly,self,e.button==0?skillSlot:-1))e.Use();
                return;
            }
            if(current!=null)
            {
                if(hasNeutralEffects)DrawNeutralEffects(area,current);
                GUI.color=Color.white;
            }
            touchControls|=Application.isMobilePlatform;
            bool preview=suggestion!=null || touchAim.HasValue || touchControls && summon!=null || (!touchControls && area.Contains(e.mousePosition) &&
                !blocked.Contains(e.mousePosition) && !minimap.Contains(e.mousePosition));
            IndicatorHint=null;
            skillPrimary=null;
            bool pulse=guide==null && !targetAll && Time.unscaledTime<skillPulseUntil;
            if((pulse || (guide!=null || summon!=null) && preview) && actors.TryGetValue(self,out var aimingActor) && aimingActor.unit.alive)
            {
                var pointer=suggestion==null?touchAim??e.mousePosition:GroundScreen(area,suggestion.x,suggestion.z);
                if(!DrawSkillIndicator(area,aimingActor,pulse?skillPulseSlot:skillSlot,pulse?skillPulseGuide:guide,pointer,pulse,
                    pulse?pulseSummoner:summon,touchAim.HasValue,touchControls,suggestion) && !pulse && guide!=null)
                {
                    GUI.BeginGroup(area);
                    try { AimGuide(new Rect(Vector2.zero,area.size),aimingActor,guide,pointer-area.position); }
                    finally { GUI.EndGroup(); }
                }
            }
            if(guide==null && summon==null && !pulse && string.IsNullOrEmpty(current?.winner))
            {
                if(attackStick.HasValue)attackRangeUntil=Time.unscaledTime+.2f;
                DrawAttackRange(area,self);
                if(!targetAll && attackStick.HasValue)DrawTouchAttackPointer(area,self,attackStick.Value);
            }
            else attackRangeUntil=0;
            DrawCombatHud(area,team,self,IndicatorHint==null?selected:null,minimap,blocked);
            DrawWorldPings(area,blocked);
            if(minimap.width>0)DrawMinimap(minimap,team,self);
        }

        // Only inset views (replays and the rules preview) need the margins cleared.
        // The regular full-screen battle already clears its own color and depth.
        void UpdateBackground(Rect display)
        {
            bool inset=display.xMin>0 || display.yMin>0 || display.xMax<1 || display.yMax<1;
            if(background==null)
            {
                if(!inset)return;
                background=new GameObject("Background").AddComponent<Camera>();
                background.transform.SetParent(scene.transform,false);
                background.depth=camera.depth-1;
                background.targetDisplay=camera.targetDisplay;
                background.clearFlags=CameraClearFlags.SolidColor;
                background.backgroundColor=new Color(.055f,.085f,.095f);
                background.cullingMask=0;
                background.allowHDR=false; background.allowMSAA=false;
            }
            if(background.enabled!=inset)background.enabled=inset;
        }

        float coveredBottom;
        public void Viewport(Rect display,float bottomFraction=0)
        {
            coveredBottom=Mathf.Clamp(bottomFraction,0,.5f);
            if(camera.rect!=display)camera.rect=display;
            UpdateBackground(display);
            var color=new Color(.12f,.17f,.16f);
            if(!camera.backgroundColor.Equals(color))camera.backgroundColor=color;
            FrameCamera();
        }

        float Height(float x,float z) => relief==null?0:relief.Height(x,z);

        bool GroundPoint(Ray ray,out Vector3 point)
        {
            if(relief!=null)return relief.Pick(ray,out point);
            bool hit=new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance);
            point=ray.GetPoint(distance);
            return hit && (!playerCamera || Mathf.Abs(point.x)<=halfX && Mathf.Abs(point.z)<=halfZ);
        }

        internal Vector2 GroundScreen(Rect area,float x,float z) => ScreenPoint(area,x,0,z);

        Vector2 ScreenPoint(Rect area,float x,float y,float z)
        {
            var p=camera.WorldToViewportPoint(new Vector3(x,Height(x,z)+y,z));
            return new Vector2(area.x+p.x*area.width,area.y+(1-p.y)*area.height);
        }

        public void Dispose()
        {
            if(deathView){deathView.enabled=false;DestroyOwned(deathView);}
            DestroyOwned(horizonMaterial);
            DestroyOwned(horizonMesh);
            DestroyOwned(hoverMaterial);
            DestroyOwned(indicatorMaterial);
            DisposeCommandFeedback();
            DestroyOwned(pingGlyphs);
            leashPool.Dispose();
            foreach(var boundary in leashShapes)boundary.Dispose();
            impacts.Dispose();
            skills.Dispose();
            effects.Dispose();
            DisposeFieldPieces();
            if(relief!=null)relief.ReleaseFog();
            if(background!=null)background.enabled=false;
            DestroyOwned(scene); if(ownsFloor)DestroyOwned(floorSprite);
            DestroyOwned(fogSprite);
            DestroyOwned(minimapSymbols);
            if(contactShadow!=null)
            {
                DestroyOwned(contactShadow.texture);
                DestroyOwned(contactShadow);
            }
            DestroyOwned(fog);
            foreach(var s in sheets.Values)
            {
                if(s?.frames==null)continue;
                foreach(var frame in s.frames)if(frame!=null)DestroyOwned(frame);
                var atlas=s.neutralAtlas;
                if(atlas==null)continue;
                if(--neutralAtlasUsers[atlas]>0)continue;
                neutralAtlasUsers.Remove(atlas);Resources.UnloadAsset(atlas);
            }
            sheets.Clear();actors.Clear();
            foreach(var sprite in buildings.Values)DestroyOwned(sprite);
            if(camera==null)return;
            camera.rect=previousRect;camera.backgroundColor=previousColor;camera.clearFlags=previousClearFlags;
            camera.allowHDR=previousHDR;camera.allowMSAA=previousMSAA;
            camera.transform.SetPositionAndRotation(previousPos,previousRot);
            camera.orthographic=previousOrtho;camera.orthographicSize=previousSize;
        }
    }
}

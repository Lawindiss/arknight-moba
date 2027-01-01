using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Only live player fields opt in. Replays and lane observation use separate fields.
        bool playerCamera, overview;
        public bool Overview
        {
            get => overview;
            set => overview=!playerCamera && value;
        }
        public bool CameraLocked { get; private set; } = true;
        public float CameraScale { get; private set; } = 1;
        Vector3 cameraCenter;
        NorthState aimingSpear;
        float aimLens,returnLens,returnStart;

        // Orthographic pullback is transient. Never write to the player's
        // saved wheel scale, lock state or spectator/replay cameras.
        void SetSpearCamera(Unit me,Snapshot view,bool replay,float lastTime)
        {
            if(!playerCamera || replay || !string.IsNullOrEmpty(view.winner) || view.time<lastTime || me?.alive!=true)
            {
                aimingSpear=null;
                aimLens=returnLens=0;
                return;
            }
            var state=me.PatriotState;
            if(state?.channel=="throw")
            {
                aimingSpear=state;
                returnLens=0;
            }
            else if(aimingSpear!=null)
            {
                returnLens=aimLens;
                returnStart=view.time;
                aimingSpear=null;
            }
        }

        bool AdvanceSpearCamera(float now)
        {
            var last=aimLens;
            if(aimingSpear!=null)
                aimLens=Mathf.Max(last,Mathf.SmoothStep(0,1,aimingSpear.Power(now)));
            else if(returnLens>0)
            {
                aimLens=Mathf.SmoothStep(returnLens,0,(now-returnStart)/.4f);
                if(aimLens<=.0001f)aimLens=returnLens=0;
            }
            return !Mathf.Approximately(aimLens,last);
        }
        // Feet in the playable part of the screen, measured from the top left.
        // Both teams use the same framing. Free inspection remains point-centred.
        const float PlayerX=.45f,PlayerY=.59f;
        Mesh horizonMesh;
        Material horizonMaterial;

        void CreateHorizon()
        {
            // Below the playing surface and quays, with no colliders. A narrow
            // overlap also covers seams under the south edge at camera pitch.
            var shader=Resources.Load<Shader>("MapHorizon");
            if(shader==null)return;
            var edge=new GameObject("Distant water");
            edge.transform.SetParent(scene.transform,false);
            horizonMesh=new Mesh{name="Battle horizon"};
            float x=halfX+180,z=halfZ+180;
            horizonMesh.vertices=new[]{new Vector3(-x,-7,-z),new Vector3(-x,-7,z),
                new Vector3(x,-7,z),new Vector3(x,-7,-z)};
            horizonMesh.triangles=new[]{0,1,2,0,2,3};
            edge.AddComponent<MeshFilter>().sharedMesh=horizonMesh;
            horizonMaterial=new Material(shader){hideFlags=HideFlags.DontSave};
            horizonMaterial.SetVector("_Limits",new Vector4(halfX,halfZ,0,0));
            var renderer=edge.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=horizonMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }


        public void ConfigurePlayerCamera(bool follow)
        {
            #if UNITY_STANDALONE_WIN
            // ConfigurePlayerCamera runs after the first public snapshot.
            // An extra horizon would cover the city below this suspended deck.
            if(!playerCamera && !skyVisible && sanctuaryChart92==null)CreateHorizon();
#else
            if(!playerCamera)CreateHorizon();
#endif
            playerCamera=true;
            UpdateDeathView();
            CameraScale=.82f;
            cameraCenter=followPoint;
            SetCameraLock(follow);
        }

        public void SetCameraLock(bool locked)
        {
            if(!locked && CameraLocked && Overview)cameraCenter=followPoint;
            CameraLocked=locked;
            Overview=false;
            FrameCamera();
        }

        public void RecenterCamera()
        {
            cameraCenter=followPoint;
            Overview=false;
            FrameCamera();
        }

        public void LookAtGround(float x,float z)
        {
            CameraLocked=false;
            Overview=false;
            cameraCenter.x=x;
            cameraCenter.z=z;
            FrameCamera();
        }

        public void PanCamera(Vector2 viewportDelta)
        {
            if(Overview || viewportDelta==Vector2.zero)return;
            float span=2*camera.orthographicSize;
            LookAtGround(cameraCenter.x+viewportDelta.x*span*camera.aspect,
                cameraCenter.z+viewportDelta.y*span/Mathf.Abs((viewAngle*Vector3.forward).y));
        }

        public void SetCameraScale(float scale)
        {
            if(playerCamera)return;
            CameraScale=Mathf.Clamp(scale,.55f,1.35f);
            FrameCamera();
        }

        // In free view the pointer represents a world position. Keep that
        // position under the pointer, including the offset for the bottom HUD.
        public void ZoomCameraAt(Vector2 viewport,float scale)
        {
            if(Overview)return;
            if(CameraLocked){SetCameraScale(scale);return;}
            var anchor=camera.ViewportPointToRay(viewport).origin;
            float previous=camera.orthographicSize;
            SetCameraScale(scale);
            if(camera.orthographicSize==previous)return;
            // Orthographic rays are parallel. The same correction works at
            // any depth and needs no terrain raycast. Recheck once on slopes.
            for(int i=0;i<(relief==null?1:2);i++)
            {
                var offset=(Vector2)camera.WorldToViewportPoint(anchor)-viewport;
                if(offset.sqrMagnitude<1e-10f)break;
                PanCamera(offset);
            }
        }

        void FrameCamera()
        {
            var forward=viewAngle*Vector3.forward;
            float vertical=Mathf.Abs(forward.y);
            // Overview temporarily replaces the view without overwriting the
            // previous free center, lock mode or zoom.
            var center=Overview?Vector3.zero:CameraLocked?followPoint:cameraCenter;
            float size=(Overview?extent:25)/(1-coveredBottom);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(Overview && webRelief30!=null)size*=1.10f;
#endif
            if(!Overview)
            {
                if(coveredBottom>0)size=playerCamera?31:Mathf.Max(size,31);
                size*=CameraScale;
                if(aimLens>0)
                {
                    // Keep the pullback usable from either wheel limit. The normal
                    // map and aspect clamps below still constrain the view.
                    float full=Mathf.Max(size,54f+(size-25f)*.42f);
                    size=Mathf.Lerp(size,full,aimLens);
                }
                // Resizing to an ultrawide window must not expose extra map on either side.
                if(playerCamera && camera.aspect>16f/9)size*=16f/(9*camera.aspect);
                if((playerCamera || relief!=null || !CameraLocked) && halfX>1 && halfZ>1)
                {
                    float aspect=Mathf.Max(.01f,camera.aspect);
                    size=Mathf.Min(size,(halfX-.5f)/aspect);
                    size=Mathf.Min(size,(halfZ-1)*vertical/(1-coveredBottom));
                    if(playerCamera)
                    {
                        float leadX=(1-2*PlayerX)*size*aspect;
                        float leadZ=(2*PlayerY-1)*size*(1-coveredBottom)/vertical;
                        if(CameraLocked)
                        {
                            center.x+=leadX;
                            center.z+=leadZ;
                        }
                        else
                        {
                            // Allow a drag to start from the offset follow point,
                            // including at the northeast corner, without snapping.
                            center.x=Mathf.Clamp(center.x,-halfX,halfX+leadX);
                            center.z=Mathf.Clamp(center.z,-halfZ,halfZ+leadZ);
                        }
                    }
                    else
                    {
                        float limitX=Mathf.Max(0,halfX-size*aspect-.25f);
                        float limitZ=Mathf.Max(0,halfZ-size*(1-coveredBottom)/vertical-1);
                        center.x=Mathf.Clamp(center.x,-limitX,limitX);
                        center.z=Mathf.Clamp(center.z,-limitZ,limitZ);
                    }
                }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if(boundWebCamera30)
                {
                    // Fit both ends of the pitched frustum. The usual camera
                    // centre is measured before the desktop dock's shift.
                    size=Mathf.Min(size,(halfX-.25f)/Mathf.Max(.01f,camera.aspect));
                    size=Mathf.Min(size,(halfZ-.25f)*vertical);
                    float spanX=Mathf.Max(0,halfX-.25f-size*camera.aspect);
                    float rim=webRelief30==null?0:Rim30;
                    float spanZ=Mathf.Max(0,halfZ+rim-.25f-size/vertical);
                    float offset=size*coveredBottom/vertical;
                    center.x=Mathf.Clamp(center.x,-spanX,spanX);
                    center.z=offset+Mathf.Clamp(center.z-offset,-spanZ,spanZ);
                }
#endif
                if(!CameraLocked)center.y=Height(center.x,center.z);
                cameraCenter=center;
            }
            center.z-=size*coveredBottom/vertical;
            var position=center-forward*(extent+60);
            if(camera.orthographicSize!=size)camera.orthographicSize=size;
            if(!camera.transform.position.Equals(position) || !camera.transform.rotation.Equals(viewAngle))
                camera.transform.SetPositionAndRotation(position,viewAngle);
        }

        void DrawCameraBounds(Rect mini)
        {
            if(Overview || halfX<=0 || halfZ<=0)return;
            float size=camera.orthographicSize;
            float x=size*camera.aspect;
            float z=size*(1-coveredBottom)/Mathf.Abs((viewAngle*Vector3.forward).y);
            float dx=mini.width/(2*halfX),dy=mini.height/(2*halfZ);
            float left=mini.center.x+(cameraCenter.x-x)*dx;
            float top=mini.center.y-(cameraCenter.z+z)*dy;
            var bounds=Rect.MinMaxRect(Mathf.Max(left,mini.x),Mathf.Max(top,mini.y),
                Mathf.Min(left+2*x*dx,mini.xMax),Mathf.Min(top+2*z*dy,mini.yMax));
            if(bounds.width<=0 || bounds.height<=0)return;
            GUI.color=new Color(1,1,1,CameraLocked ? .52f : .9f);
            GUI.DrawTexture(bounds,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Color.white,1,0);
            GUI.color=Color.white;
        }
    }
}

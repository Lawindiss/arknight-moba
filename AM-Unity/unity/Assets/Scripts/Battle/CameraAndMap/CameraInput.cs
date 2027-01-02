using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        string cameraPrefsKey="ash.camera.free.v2";
        int cameraPreference=-1;
        bool lookingAtMap, draggingCamera, touchPanning;
        Vector2 lastCameraPointer;

        bool FreeCamera
        {
            get
            {
                if(Application.isMobilePlatform)return false;
                if(cameraPreference<0)cameraPreference=PlayerPrefs.GetInt(cameraPrefsKey,0);
                return cameraPreference==1;
            }
        }

        void ConfigureBattleCamera()
        {
            largeMini=false;
            ResetTouchAttack();
            lastTouchShot=float.NegativeInfinity;
            touchPanning=false;
            lookingAtMap=draggingCamera=false;
            ResetCursorAttack();
            CancelPointerDrag();
            battlefield.ConfigurePlayerCamera(!FreeCamera);
        }

        void SelectCameraMode(bool free)
        {
            cameraPreference=free?1:0;
            PlayerPrefs.SetInt(cameraPrefsKey,cameraPreference);
            PlayerPrefs.Save();
            lookingAtMap=draggingCamera=false;
            battlefield?.SetCameraLock(!free);
        }

        // Map inspection and Space are temporary overrides, never saved modes.
        void EndTouchPan()
        {
            if(!touchPanning)return;
            touchPanning=false;
            battlefield?.SetCameraLock(true);
        }

        void ApplyTouchPan(Rect area)
        {
            if(!mobileTouches.Panning){EndTouchPan();return;}
            lookingAtMap=false;
            touchPanning=true;
            var delta=mobileTouches.PanDelta*(fastTouchPan?1.4f:1f);
            // The ground follows the finger. PanCamera accounts for camera pitch.
            battlefield.PanCamera(new Vector2(-delta.x/area.width,delta.y/area.height));
        }

        void EndCameraGesture()
        {
            touchPanning=lookingAtMap=draggingCamera=false;
            bool follow=!FreeCamera;
            if(battlefield!=null && battlefield.CameraLocked!=follow)battlefield.SetCameraLock(follow);
        }

        void LookAtMinimap(Point point)
        {
            CancelPointerDrag();
            draggingCamera=false;
            lookingAtMap=true;
            battlefield.LookAtGround(point.x,point.z);
        }

        void ReadBattleCamera(bool blocked,bool training=false)
        {
            if(Application.isMobilePlatform)
            {
                if(blocked){EndTouchPan();battlefield?.CancelMapPing();}
                return;
            }
            if(battlefield==null)return;
            if(blocked || !Application.isFocused)
            {
                battlefield.CancelMapPing();
                EndCameraGesture();
                return;
            }
            if(Input.GetKeyDown(KeyCode.F6))ShowBattleTip(battlefield.ToggleUlpianSpine());
            if(Input.GetKeyDown(KeyCode.F2))
            {
                battlefield.CancelMapPing();
                SelectCameraMode(!FreeCamera);
                return;
            }
            Rect area;
            Vector2 cursor;
            if(training)area=TrainingPointerArea(out cursor);
            else area=DesktopBattleArea(out cursor);
            // Unity reports y=0 on the last pixel. In top-left coordinates this
            // is yMax, excluded by Rect.Contains. Keep clicks and aiming unchanged.
            cursor=CameraCursor(area,cursor,training?12:0);
            var mini=training?DuelMini(area):BattleMini(area);
            bool canPan=training ? !DuelAiming && (rulesDuel==null || !DuelHotbar(area).Contains(cursor))
                : !dockMenu && aiming==null && WorldInput(area,cursor);
            if(ReadMapPing(area,mini,cursor,canPan && !lookingAtMap && !draggingCamera,training))return;
            UpdateCameraGesture(area,mini,cursor,Input.GetMouseButton(0),Input.GetMouseButtonDown(2),
                Input.GetMouseButton(2),(training || MouseScheme || !FourSkills(InputCaster()?.hero)) &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKey(KeyCode.Space)),
                canPan,Time.unscaledDeltaTime);
        }

        internal static Vector2 CameraCursor(Rect area,Vector2 cursor,float bottomInset=0)
        {
            // The training viewport leaves a 12-unit margin below the field.
            if(cursor.y>=area.yMax && cursor.y<=area.yMax+bottomInset)
                cursor.y=area.yMax-.01f;
            return cursor;
        }

        void UpdateCameraGesture(Rect area,Rect mini,Vector2 cursor,bool left,bool middleDown,
            bool middle,bool space,bool canPan,float elapsed)
        {
            if(space)
            {
                lookingAtMap=draggingCamera=false;
                if(!battlefield.CameraLocked)battlefield.SetCameraLock(true);
                return;
            }
            if(lookingAtMap)
            {
                if(!left)EndCameraGesture();
                else if(mini.Contains(cursor))
                {
                    var p=battlefield.MinimapGround(mini,cursor);
                    battlefield.LookAtGround(p.x,p.y);
                }
                return;
            }
            if(!FreeCamera)return;
            // Unlock at the last displayed center, even if the hero keeps walking.
            if(battlefield.CameraLocked)
            {
                battlefield.SetCameraLock(false);
                return;
            }
            if(!canPan || left || !area.Contains(cursor) || mini.Contains(cursor))
            {
                draggingCamera=false;
                return;
            }
            if(middleDown)
            {
                draggingCamera=true;
                lastCameraPointer=cursor;
            }
            if(!middle)draggingCamera=false;
            if(draggingCamera)
            {
                var delta=cursor-lastCameraPointer;
                lastCameraPointer=cursor;
                battlefield.PanCamera(new Vector2(-delta.x/area.width,delta.y/area.height));
                return;
            }
            var pan=EdgeDirection(area,cursor);
            if(pan==Vector2.zero)return;
            pan=pan.normalized*(.95f*Mathf.Min(elapsed,.05f));
            pan.x*=area.height/area.width;
            battlefield.PanCamera(pan);
        }

        internal static Vector2 EdgeDirection(Rect area,Vector2 cursor)
        {
            const float edge=10;
            var pan=Vector2.zero;
            if(cursor.x-area.xMin<edge)pan.x=-1;
            else if(area.xMax-cursor.x<edge)pan.x=1;
            if(cursor.y-area.yMin<edge)pan.y=1;
            else if(area.yMax-cursor.y<edge)pan.y=-1;
            return pan;
        }
    }
}

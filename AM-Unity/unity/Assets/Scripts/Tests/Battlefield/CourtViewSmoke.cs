#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal string CheckCourtView(Unit tower)
        {
            if(!courtVisible || !courtRoom || !courtRoom.activeInHierarchy || !courtChart || ordinaryGround.enabled)
                return "court visibility";
            if(tower==null || !PoolVisible(tower) || !poolStanding.activeInHierarchy || poolRuin.activeInHierarchy)
                return "pool tower";
            var meshes=courtRoom.GetComponentsInChildren<MeshRenderer>();
            var pool=poolStanding.GetComponentsInChildren<MeshRenderer>();
            if(meshes.Length!=8 || pool.Length!=3)return "layers "+meshes.Length+"/"+pool.Length;
            foreach(var group in new[]{meshes,pool})
                foreach(var item in group)
                    if(!item.sharedMaterial.shader.isSupported || item.bounds.size.sqrMagnitude<1)
                        return "court shader or bounds "+item.name;
            foreach(var key in new[]{"Units/dukeChest234","Units/dukeTouch234","Units/dukeGift234"})
                if(Load(key)?.atlas==null)return "trial atlas "+key;
            return null;
        }
    }

    public sealed partial class LanClient
    {
        IEnumerator CourtViewSmoke(string folder)
        {
            var tower=Array.Find(localView.units,u=>u.kind=="tower" && u.team=="E");
            string error=battlefield.CheckCourtView(tower);
            if(error!=null){FailSmoke("court view "+error);yield break;}
            int oldPreference=cameraPreference;
            bool oldLock=battlefield.CameraLocked;
            cameraPreference=1;
            try
            {
                battlefield.LookAtGround(tower.x,tower.z);
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"13-court-tower");
                battlefield.LookAtGround(0,0);
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"14-court-mid");
                Debug.Log("PORT_COURT_PASS layers=8 pool=3 atlases=3 tower="+tower.id+" x="+tower.x+" z="+tower.z);
            }
            finally
            {
                cameraPreference=oldPreference;
                if(battlefield!=null)battlefield.SetCameraLock(oldLock);
            }
        }
    }
}
#endif
using UnityEngine;

namespace AshLan
{
    public sealed class ArenaLane : MonoBehaviour
    {
        public Vector3[] waypoints;
        void OnDrawGizmosSelected()
        {
            if(waypoints==null)return;
            Gizmos.color=new Color(.3f,.94f,.77f);
            for(int i=0;i<waypoints.Length;i++)
            {
                var p=transform.TransformPoint(waypoints[i]);
                Gizmos.DrawSphere(p,.45f);
                if(i>0)Gizmos.DrawLine(transform.TransformPoint(waypoints[i-1]),p);
            }
        }
    }
}

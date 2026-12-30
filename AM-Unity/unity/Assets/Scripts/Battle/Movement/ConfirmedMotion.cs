using UnityEngine;

namespace AshLan
{
    // A negative cursor is still on the preceding confirmed segment. Keeping it
    // across packet arrivals makes the displayed speed independent of delivery jitter.
    internal struct ConfirmedMotion
    {
        Vector3 previous, start, end;
        float previousSpan, span, cursor, lastSample, reserve;
        bool cruising;
        public bool AtEnd => cursor>=span;

        // When the renderer itself runs at rule frequency (or slower) there is
        // no intermediate frame to show. Present the current authority directly.
        public static bool HasIntermediateFrame(float renderDelta,float sampleSpan) =>
            renderDelta<.04f || renderDelta<sampleSpan*.95f;

        public void Begin(Vector3 displayed,Vector3 target,float seconds,float frameSeconds,bool player)
        {
            var origin=span>0?end:displayed;
            var incoming=target-origin;
            var outgoing=end-start;
            float alignment=Vector3.Dot(incoming,outgoing);
            bool continues=span>0 && alignment>0 &&
                alignment*alignment>=.81f*incoming.sqrMagnitude*outgoing.sqrMagnitude;
            if(continues)
            {
                previous=start;previousSpan=span;
                cursor=Mathf.Clamp(cursor,0,span)-span;
                if(!cruising)reserve=Mathf.Min(frameSeconds,1f/60);
            }
            else
            {
                previous=origin;previousSpan=0;cursor=reserve=0;
                // On a straight reversal the displayed player can already be
                // on the return path. Spread the remaining distance over the
                // whole tick so the player and camera don't stop mid-turn.
                // Corners and other actors still use the confirmed pivot.
                if(player && alignment<0)
                {
                    var path=new Vector2(incoming.x,incoming.z);
                    var offset=new Vector2(displayed.x-origin.x,displayed.z-origin.z);
                    float along=Vector2.Dot(offset,path);
                    if(along>0 && along*along>=.9999f*path.sqrMagnitude*offset.sqrMagnitude)
                    {
                        if(along<path.sqrMagnitude)origin=displayed;
                        else cursor=seconds; // The shorter return has already ended.
                    }
                }
            }
            cruising=continues;
            start=origin;end=target;span=seconds;
            lastSample=0;
        }

        public Vector3 Sample(float sinceArrival)
        {
            float delta=Mathf.Max(0,sinceArrival-lastSample);
            lastSample=Mathf.Max(lastSample,sinceArrival);
            // Build at most one display frame of headroom over several frames,
            // only after a second move confirms the actor is travelling straight.
            float hold=Mathf.Min(reserve,delta*.15f);
            reserve-=hold;
            cursor=Mathf.Min(span,cursor+delta-hold);
            if(cursor<0 && previousSpan>0)
                return Vector3.Lerp(previous,start,1+cursor/previousSpan);
            return Vector3.Lerp(start,end,cursor/span);
        }
    }
}

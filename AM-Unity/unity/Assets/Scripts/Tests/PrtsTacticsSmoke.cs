#if UNITY_STANDALONE_WIN
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Use the dock action and the fee switch's order route. Read back both
        // transitions from new battle snapshots rather than assigning local flags.
        IEnumerator PrtsTacticsSmoke(string folder)
        {
            if(TouchInterface || localView?.cost?.aiEnabled159G==null || InputCaster()==null)
            {FailSmoke("PC tactics missing operator/team cost");yield break;}
            bool original=TeamTacticalAi(localView.cost.aiEnabled159G);
            SwitchPanel(BattlePanel.Tactics);
            yield return null;
            yield return new WaitForEndOfFrame();
            if(!tactics || store || score || tacticFigure==null || media.VisibleIcon(InputCaster().hero)==null)
            {FailSmoke("PC tactics did not render");yield break;}
            SaveFrontFrame(folder,"79-prts-tactics");
            for(int step=0;step<2;step++)
            {
                bool target=step==0?!original:original;
                SetTeamTacticalAi(target);
                float timeout=Time.realtimeSinceStartup+5;
                while(localView?.cost?.aiEnabled159G!=null &&
                    TeamTacticalAi(localView.cost.aiEnabled159G)!=target && Time.realtimeSinceStartup<timeout)
                    yield return null;
                yield return new WaitForEndOfFrame();
                if(!tactics || localView?.cost?.aiEnabled159G==null || TeamTacticalAi(localView.cost.aiEnabled159G)!=target)
                {FailSmoke("PC tactics AI permission step "+step+" "+notice);yield break;}
                if(step==0)SaveFrontFrame(folder,"79-prts-tactics-ai");
            }
            SwitchPanel(BattlePanel.Tactics);
            if(tactics || store || score){FailSmoke("PC tactics toggle close");yield break;}
            SwitchPanel(BattlePanel.Tactics);
            yield return null;
            ReadPanelKeys(true,false,false);
            if(tactics || store || score){FailSmoke("PC tactics Escape");yield break;}
            Debug.Log($"PORT_PRTS_TACTICS_PASS team={options.team} ai={original} toggled=1 restored=1 escape=1");
        }
    }
}
#endif

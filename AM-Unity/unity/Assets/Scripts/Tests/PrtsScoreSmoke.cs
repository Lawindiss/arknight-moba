#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Same panel-key dispatch as LocalPlay; no injected roster, items or combat state.
        IEnumerator PrtsScoreSmoke(string folder)
        {
            if(TouchInterface || localView?.roster==null || localView.roster.Length<2)
            {FailSmoke("PC score missing roster");yield break;}
            ReadPanelKeys(false,true,false);
            float timeout=Time.realtimeSinceStartup+6;
            bool ready;
            do
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                if(!score || store || tactics || scoreHead==null || localView?.roster==null)
                {FailSmoke("PC Tab did not open");yield break;}
                ready=true;
                foreach(var u in localView.roster)
                    if(media.VisibleIcon(u.hero)==null)ready=false;
            }while(!ready && Time.realtimeSinceStartup<timeout);
            int a=0,e=0,me=0,items=0;
            var roster=localView.roster;
            for(int i=0;i<roster.Length;i++)
            {
                var u=roster[i];
                if(u.id==LocalId)me++;
                if(ScoreOperatorName(u.hero)==u.hero || (u.hero=="duke234" && ScoreOperatorName(u.hero)!="血魔大君"))
                {FailSmoke("PC score raw hero id "+u.hero);yield break;}
                if(u.team=="A")a++;
                if(u.team=="E")e++;
                items+=u.items?.Length??0;
                if(scoreEntries[i].total!=ScoreTotalGold(u) || media.VisibleIcon(u.hero)==null)
                {FailSmoke("PC score economy/portrait "+u.hero);yield break;}
            }
            if(a+e!=roster.Length || me!=1 || !ready)
            {FailSmoke("PC score invalid seats");yield break;}
            SaveFrontFrame(folder,$"77-prts-score-{a}v{e}");
            ReadPanelKeys(false,true,false);
            if(score){FailSmoke("Tab did not close score");yield break;}
            ReadPanelKeys(false,true,false);
            yield return null;
            ReadPanelKeys(true,false,false);
            if(score || store || tactics){FailSmoke("Escape did not close score");yield break;}
            Debug.Log($"PORT_PRTS_SCORE_PASS rows={a}v{e} portraits={roster.Length} items={items} tab=1 escape=1");
        }
    }
}
#endif

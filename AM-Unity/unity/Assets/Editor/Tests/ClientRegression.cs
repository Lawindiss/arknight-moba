using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch-only because several existing fixtures create or replace a scene.
// Keep the cross-platform resource and TCP tests in BuildLanClient.VerifyClient.
public static class ClientRegression
{
    public static void Verify()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Run on an isolated batch project");
        var cases=new Action[]
        {
            RoomAliasSmoke.Run, RosterBrowserSmoke.Run, ShopCatalogSmoke.Run, ShopControlsSmoke.Run,
            BattleCommandSmoke.Run, BattleDockIconsSmoke.Run, BattleHudEquivalenceSmoke.Run,
            DesktopBattlePointerSmoke.Run, FreeCameraSmoke.Run, HandlingAimSmoke.Run,
            CommandFeedbackSmoke.Run, MotionCadenceSmoke.Run, BattleSetupSmoke.Run,
            BattleLifecycleSmoke.Run, LocalSnapshotSmoke.Run, ScheduledMatchSmoke.Run,
            UnitAppearanceSmoke.Run, BattlefieldHudSmoke.Run, UiEffectCacheSmoke.Run,
            NeutralSmoke.Run, NeutralCombatSmoke.Run, AshLan.SkillSignalSmoke.Run
        };
        MatchResources.Sync();
        var failures=new List<Exception>();
        foreach(var test in cases)
        {
            var name=test.Method.DeclaringType.Name;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                test();
                Debug.Log("CLIENT_CASE_PASS "+name);
            }
            catch(Exception error)
            {
                Debug.LogError("CLIENT_CASE_FAIL "+name+" "+error);
                failures.Add(new InvalidOperationException(name,error));
            }
        }
        if(failures.Count>0)throw new AggregateException("One or more client regressions failed",failures);
        Debug.Log("CLIENT_REGRESSION_PASS cases="+cases.Length);
    }
}

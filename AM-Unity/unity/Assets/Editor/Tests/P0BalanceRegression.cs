using System;
using System.Collections.Generic;
using AshLan;
using UnityEngine;

// Keep the networking run separate. This suite never opens a public room.
public static class P0BalanceRegression
{
    public static void Verify()
    {
        RequireBatch();
        MatchResources.Sync();
        Run(
            ("vision and purchases",WardInteractionP0Smoke.Run),
            ("arena geometry",ArenaCoverP0Smoke.Run),
            ("desktop and mobile targeting",DesktopBattlePointerSmoke.Run),
            ("mobile gestures",()=>Debug.Log(MobileBattleInputSmoke.Verify())),
            ("battle commands",BattleCommandSmoke.Run),
            ("shop catalogue",ShopCatalogSmoke.Run),
            ("shop controls",ShopControlsSmoke.Run),
            ("battle HUD",BattlefieldHudSmoke.Run),
            ("legacy recordings",SanctuaryReplaySmoke.Verify)
        );
    }

    public static void VerifyRooms()
    {
        RequireBatch();
        MatchResources.Sync();
        Run(
            ("20/40 Hz and delta snapshots",RoomRateSmoke.Verify),
            ("guest movement, framing and loopback",UnityRoomSmoke.Verify),
            ("ten seats on loopback",UnityRoomSmoke.VerifyFiveVsFive),
            ("room reconnect",UnityRoomSmoke.VerifyResilience)
        );
    }

    static void RequireBatch()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use an isolated batch editor.");
    }

    static void Run(params (string label,Action verify)[] cases)
    {
        var failed=new List<string>();
        foreach(var item in cases)
        {
            try
            {
                item.verify();
                Debug.Log("P0_OK "+item.label);
            }
            catch(Exception error)
            {
                failed.Add(item.label);
                Debug.LogError("P0_FAIL "+item.label+" "+error);
            }
        }
        if(failed.Count>0)throw new InvalidOperationException("P0 failed "+string.Join(", ",failed));
        Debug.Log("P0_REGRESSION_PASS "+cases.Length);
    }
}

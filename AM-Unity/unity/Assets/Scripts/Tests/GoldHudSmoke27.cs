#if UNITY_EDITOR_WIN
using System;
using UnityEngine;

namespace AshLan
{
    // The same JSON binder and receipt queue used by the Windows player.
    public static class GoldHudSmoke27
    {
        static void CheckBountyCaptions()
        {
            const string json=@"{""roster"":[{""bounty1953"":{""base"":300,""bonus"":183,""total"":483,""display"":150}},{}],
                ""units"":[],""events"":[{""type"":""heroKill36"",""audioSlot"":-1,""killerKind"":""hero"",
                ""bounty1953"":{""base"":300,""bonus"":183,""total"":483}}]}";
            var local=new LocalSnapshotDecoder().Decode("{\"sequence\":1,\"frame\":"+json+"}");
            foreach(var frame in new[]{local,NetworkProjection.Native(json)})
            {
                if(frame?.roster?.Length!=2 || frame.events?.Length!=1 ||
                    frame.roster[0].bounty1953.Score("1234")!="1234\n+150 赏金" ||
                    frame.roster[1].bounty1953.Score("1234")!="1234")
                    throw new InvalidOperationException("Public bounty on the scoreboard");
                var hit=frame.events[0];
                if(Bounty35.Reward(hit)!=183)throw new InvalidOperationException("Actual bonus on the kill notice");
                hit.execution170=true;
                if(Bounty35.Reward(hit)!=0)throw new InvalidOperationException("Execution with a bonus");
                hit.execution170=false;
                hit.bounty1953.total=300;
                if(Bounty35.Reward(hit)!=0)throw new InvalidOperationException("Inconsistent kill receipt");
                var row=frame.roster[0].bounty1953;
                foreach(int displayed in new[]{0,149,200})
                {
                    row.display=displayed;
                    if(row.Score("1234")!="1234")throw new InvalidOperationException("Invalid bounty on the scoreboard");
                }
            }
            Debug.Log("BOUNTY_HUD_PASS local and guest, public 150, paid 183, execution and invalid receipts");
        }

        public static void Run()
        {
            CheckBountyCaptions();
            var g=new GoldPayouts27();
            int checks=0;
            void Expect(string expected)
            {
                string value="";
                for(int i=0;i<g.Count;i++)value+=(i==0?"":",")+g[i].amount;
                if(value!=expected)throw new InvalidOperationException("Gold HUD expected ["+expected+"] but got ["+value+"]");
                checks++;
            }
            CombatEvent Income(int id,int n,string player="p")=>new CombatEvent
                {type="gold",team="A",to=player,n=n,id=id,time=3,x=6,z=1};
            CombatEvent Marker(int id,string type,string kind="minion")=>new CombatEvent
                {type=type,team="A",to="p",kind=kind,id=id,time=3,x=6,z=1};
            var kill=JsonUtility.FromJson<CombatEvent>("{\"type\":\"heroKill36\",\"from\":\"p\",\"to\":\"v\",\"team\":\"A\",\"killerKind\":\"hero\",\"id\":9,\"time\":3,\"bounty1953\":{\"base\":300,\"bonus\":183,\"total\":483}}");
            var batch=new[]{Income(1,24),Marker(2,"lastHit"),Marker(3,"combatReward1517"),
                Income(4,300),Income(5,183),Income(6,150,"ally"),kill,Income(10,20),Marker(11,"lastHit")};
            g.Sync(batch,3,"A","p",0);
            Expect("24,483,20");
            g.Sync(batch,3.1f,"A","p",0);
            Expect("24,483,20");
            g.Sync(batch,3.1f,"A","ally",0);
            Expect("");
            g.Sync(batch,3.1f,"A","p",0);
            g.Sync(Array.Empty<CombatEvent>(),4.5f,"A","p",0);
            Expect("");
            g.Clear();
            // When a kill interrupts a full wave, coalesce farm only.
            var wave=new System.Collections.Generic.List<CombatEvent>();
            for(int a=0;a<8;a++)
            {
                wave.Add(Income(a*2+1,24));
                wave.Add(Marker(a*2+2,"lastHit"));
            }
            kill.id=17;
            wave.Add(kill);
            g.Clear();
            g.Sync(wave.ToArray(),3,"A","p",0);
            Expect("192,483");
            g.Sync(wave.ToArray(),3.1f,"A","p",0);
            Expect("192,483");
            g.Clear();
            // Eight spaced last hits never fit three in the 180 ms window.
            // Preserve the overflow test and expire each component at its own time.
            for(int a=0;a<8;a++)wave[2*a].time=wave[2*a+1].time=3+.125f*a;
            kill.time=3.9f;
            g.Sync(wave.ToArray(),3.9f,"A","p",0);
            Expect("48,24,24,24,24,24,24,483");
            g.Sync(wave.ToArray(),4,"A","p",0);
            Expect("48,24,24,24,24,24,24,483");
            g.Sync(Array.Empty<CombatEvent>(),4.1f,"A","p",0);
            Expect("24,24,24,24,24,24,24,483");
            kill.time=3;
            g.Clear();
            // Private rows can be the only visible events in a fight outside vision.
            var hidden=JsonUtility.FromJson<Snapshot>(@"{""time"":3.15,""events"":[],""lateIncome29"":[
                {""time"":3.05,""source"":5,""id"":6,""amount"":60,""extra"":351,""owner"":""p"",""team"":""A""},
                {""time"":3.05,""source"":12,""id"":12,""hero"":true,""amount"":550,""extra"":25,""owner"":""p"",""team"":""A""}]}");
            g.SyncView57(hidden,"A","p",0,null,hidden.lateIncome29);
            Expect("411,575");
            g.SyncView57(hidden,"A","p",0,null,hidden.lateIncome29);
            Expect("411,575");
            g.SyncView57(hidden,"A","ally",0,null,hidden.lateIncome29);
            Expect("");
            g.SyncView57(hidden,"A","p",0,"A",hidden.lateIncome29);
            Expect("");
            hidden.time=4.2f;
            g.SyncView57(hidden,"A","p",0,null,hidden.lateIncome29);
            Expect("");
            g.Clear();
            var paid=Marker(2,"lastHit");
            paid.itemGold27=351;
            kill.id=3;
            kill.itemGold27=25;
            g.Sync(new[]{Income(1,24),paid,kill},3,"A","p",0);
            Expect("375,508");
            g.Clear();
            kill.itemGold27=0;
            kill.id=9;
            kill.bounty1953=default;
            g.Sync(new[]{kill,Income(10,8,"ally"),Income(11,230)},3,"A","p",0);
            Expect("230");
            g.Clear();
            kill.execution170=true;
            g.Sync(new[]{kill,Income(10,300)},3,"A","p",0);
            Expect("");
            var site=Marker(1,"combatReward1517","camp");
            var objective=Marker(5,"objective163");
            objective.action="kill";objective.objective="baron";objective.from="p";
            g.Sync(new[]{site,Income(2,150),Income(3,150,"ally"),Income(4,100),objective},3,"A","p",0);
            Expect("250");
            g.Clear();
            var contract=Marker(5,"hex206","contract");
            contract.from="p";contract.cardId="A01";contract.stacks=3;
            g.Sync(new[]{Income(1,24),Marker(2,"lastHit"),Marker(3,"combatReward1517"),
                Income(4,40),contract},3,"A","p",0);
            Expect("64");
            g.Clear();
            var chain=new[]{Income(1,24),Marker(2,"lastHit"),kill,Income(10,40),contract};
            kill.execution170=false;
            kill.bounty1953.@base=300;
            kill.bounty1953.total=300;
            contract.id=11;
            g.Sync(chain,3,"A","p",0);
            Expect("64,300");
            g.Sync(chain,3.1f,"A","p",0);
            Expect("64,300");
            g.Clear();
            g.Sync(new[]{Income(1,24),Marker(2,"lastHit"),Income(3,20),Marker(4,"lastHit"),
                Income(10,40),contract},3,"A","p",0);
            Expect("24,20,40");
            g.Clear();
            var passive=Income(2,3);passive.passive=true;
            g.Sync(new[]{Income(1,500),passive,Income(3,8),Income(4,150)},3,"A","p",0);
            Expect("");
            Debug.Log("GOLD_HUD_PASS "+checks+" player receipts, training, assists, objectives, duplicates, reset");
        }
    }
}
#endif

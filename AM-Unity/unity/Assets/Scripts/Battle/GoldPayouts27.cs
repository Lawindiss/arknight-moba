#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Globalization;
using System.Collections.Generic;

namespace AshLan
{
    // Omitted from ordinary snapshots. Native hosts may retain an evicted
    // personal settlement briefly; it is never replayed as a combat event.
    [Serializable] public sealed class LateGold29
    {
        public int id,source,amount,extra;
        public float time;
        public string team,owner,kind69;
        public bool hero;
    }

    public partial class CombatEvent
    {
        public bool passive;
        public string objective;
        public int stacks,itemGold27;
    }

    // Read the host's settlement, never a wallet delta. Events are repeated
    // across snapshots. A hit, an assist or nearby XP alone is not a last hit.
    internal sealed class GoldPayouts27
    {
        internal const float Duration=1.08f;
        internal struct Flight
        {
            public int id,amount;
            public float time;
            public string target,label;
            public bool hero;
            // Only consecutive lane kills share a short wave. Camp, objective,
            // contract and hero rewards still keep their own settlement.
            internal bool lane,wave,shared;
            internal float opened;

            // Allocate only when different ticks share one of the eight labels.
            // Keep the original expiration of each contribution, not just the
            // newest timestamp. The older flight leaves the array on merge.
            List<(float time,int amount)> history;
            internal void Merge(Flight older)
            {
                int latest=older.amount;
                if(older.history!=null)
                {
                    foreach(var p in older.history)latest-=p.amount;
                    if(history==null)history=older.history;
                    else history.AddRange(older.history);
                }
                if(older.time!=time)
                    (history??=new List<(float,int)>()).Add((older.time,latest));
                target=null;
                Add(older.amount);
            }
            internal Flight At(float now,bool prune=false)
            {
                if(history==null)return this;
                int expired=0;
                for(int i=history.Count-1;i>=0;i--)
                    if(now-history[i].time>=Duration)
                    {
                        expired+=history[i].amount;
                        if(prune)history.RemoveAt(i);
                    }
                var visible=this;
                if(expired>0)visible.Add(-expired);
                return visible;
            }

            public void Add(int gain)
            {
                amount+=gain;
                label=(shared?"兵线补偿 +":"+")+amount.ToString(CultureInfo.InvariantCulture)+" 源石锭";
            }
        }

        const int Limit=8;
        readonly Flight[] flights=new Flight[Limit];
        int count,lastId;
        string owner;
        internal int Count=>count;
        internal Flight this[int i]=>flights[i];
        internal void Clear()
        {
            count=lastId=0;
            owner=null;
            Array.Clear(flights,0,flights.Length);
        }

        static int Credit(CombatEvent e,CombatEvent marker,string self)
        {
            if(e.type!="gold" || e.to!=self || e.team!=marker.team || e.passive ||
                e.time!=marker.time || e.x!=marker.x || e.z!=marker.z ||
                !(e.n>0 && e.n<=1000000) || (int)e.n!=e.n)return 0;
            return (int)e.n;
        }

        // Death rewards for waves, camps and crabs precede their marker.
        // A baron pays both shares AFTER combatReward1517, before objective163.
        static int Paid(CombatEvent[] events,int index,string self,bool baron=false)
        {
            var marker=events[index];
            int total=0;
            for(int j=index-1;j>=0;j--)
            {
                var e=events[j];
                if(e.time!=marker.time || e.type=="lastHit" || e.type=="heroKill36" ||
                    e.type=="combatReward1517" || e.type=="objective163")break;
                int n=Credit(e,marker,self);
                if(n<=0)continue;
                if(!baron)return n;
                total+=n;
            }
            return total;
        }

        // Training uses the legacy settlement. Its single credit follows
        // the hero death marker instead of preceding it as a bounty does.
        static int TrainingKill(CombatEvent[] events,int index,string self)
        {
            var death=events[index];
            if(death.killerKind!="hero")return 0;
            for(int j=index+1;j<events.Length;j++)
            {
                var e=events[j];
                if(e.time!=death.time || e.type=="hit" || e.type=="heroKill36" ||
                    e.type=="lastHit" || e.type=="combatReward1517" || e.type=="objective163" ||
                    e.type=="towerDestroyed" || e.type=="shop" || e.type=="end")break;
                if(e.type=="gold" && !e.passive && e.to==self && e.team==death.team)
                    return e.n>0 && e.n<=1000000 && (int)e.n==e.n ? (int)e.n : 0;
            }
            return 0;
        }

        internal void SyncView57(Snapshot view,string team,string self,int skip,string replayPerspective,LateGold29[] delayed=null)
        {
            // Camera changes reuse the current frame. Its prefix was consumed by
            // the previous viewer, so let the new owner evaluate it once.
            if(replayPerspective!=null && owner!=self)skip=0;
            if(replayPerspective=="all")
            {
                // The overview's default HUD color is blue. Only a followed
                // hero in the frame can identify the recipient's actual team.
                team=null;
                if(!string.IsNullOrEmpty(self) && view.units!=null)
                    foreach(var u in view.units)
                        if(u!=null && u.id==self && u.kind=="hero"){team=u.team;break;}
            }
            Sync(view.events,view.time,team,self,skip,replayPerspective==null?delayed:null);
        }

        // An epic splits its payout. If only the earlier share was evicted,
        // confirm the surviving marker so its remaining share is not added twice.
        static bool ConfirmFarm69(LateGold29 r,CombatEvent[] events)
        {
            if(r.hero || r.extra!=0 || r.source>=r.id || r.id-r.source>=240)return false;
            if(r.kind69=="contract"){if(r.source!=r.id-1)return false;}
            else if(r.kind69!="camp" && r.kind69!="crab" && r.kind69!="baron")return false;
            if(events.Length==0 || r.id<events[0].id)return true;
            foreach(var e in events)
            {
                if(e==null || e.id>r.id)return false;
                if(e.id<r.id)continue;
                if(e.team!=r.team || e.time!=r.time)return false;
                if(r.kind69=="baron")return e.type=="objective163" && e.from==r.owner &&
                    e.action=="kill" && e.objective=="baron";
                if(r.kind69=="contract")return e.type=="hex206" && e.from==r.owner &&
                    e.kind=="contract" && e.cardId=="A01" && e.stacks>0 && e.stacks<=12 && e.stacks%3==0;
                return e.type=="combatReward1517" && e.kind==r.kind69 && e.to==r.owner;
            }
            return false;
        }

        internal void Sync(CombatEvent[] events,float now,string team,string self,int skip,LateGold29[] delayed=null)
        {
            if(owner!=self)
            {
                Clear();
                owner=self;
            }
            if(count!=0)
            {
                int kept=0;
                for(int j=0;j<count;j++)
                    if(now-flights[j].time<Duration)flights[kept++]=flights[j].At(now,true);
                count=kept;
            }
            if(events==null || string.IsNullOrEmpty(self) ||
                (team!="A" && team!="E"))return;
            if(delayed!=null && delayed.Length>0 && delayed.Length<=64 && (events.Length==0 || events[0]!=null))
            {
                // The team visibility filter can remove every public row.
            // Only this seat's confirmed receipts may remain in that frame.
            var head=events.Length>0?events[0]:null;
                foreach(var r in delayed)
                {
                    if(r==null || r.owner!=self || r.team!=team || r.id<=lastId ||
                        r.amount<1 || r.amount>1000000 || r.extra<0 || r.extra>1000000 ||
                        r.source<=0 || (head!=null && r.source>=head.id) ||
                        !(r.time>=0 && r.time<=now && now-r.time<Duration))continue;
                    if(!string.IsNullOrEmpty(r.kind69))
                    {
                        if(!ConfirmFarm69(r,events))continue;
                        lastId=r.id;
                        Append(r.id,r.time,r.amount,false,null,false);
                        continue;
                    }
                    if(r.source!=(r.hero?r.id:r.id-1))continue;
                    // The first retained row may be the last-hit marker with
                    // its preceding credit already gone. No other overlap.
                    if(head!=null && r.id==head.id && (head.type!="lastHit" || head.to!=self ||
                        head.team!=team || head.time!=r.time))continue;
                    lastId=r.id;
                    Append(r.id,r.time,r.amount+r.extra,r.hero,null,!r.hero);
                }
            }
            if(skip>=events.Length)return;
            for(int i=skip;i<events.Length;i++)
            {
                var e=events[i];
                if(e.id<=lastId || e.team!=team || !(e.time<=now && now-e.time<Duration))continue;
                int n;
                bool hero=false;
                string target=null;
                if(e.type=="laneShare256" && e.to==self && e.n>0 && e.n<=30 && (int)e.n==e.n)
                {
                    int paid=(int)e.n;
                    lastId=e.id;
                    Append(e.id,e.time,paid,false,null,true,true);
                    continue;
                }
                if(e.type=="heroKill36" && e.from==self && !e.execution170)
                {
                    // A single confirmed total includes base reward and shutdown.
                    // Never count the assist pool or the two preceding credits again.
                    var b=e.bounty1953;
                    if(b.@base==0 && b.total==0 && b.bonus==0)
                        n=TrainingKill(events,i,self);
                    else
                    {
                        if(b.@base<=0 || b.bonus<0 || b.total!=(long)b.@base+b.bonus)continue;
                        n=b.total;
                    }
                    hero=true;
                    target=e.to;
                }
                else if(e.type=="lastHit" && e.to==self)
                {
                    n=Paid(events,i,self);
                    for(int j=i+1;j<events.Length && events[j].time==e.time;j++)
                    {
                        var reward=events[j];
                        if(reward.type=="lastHit")break;
                        if(reward.type=="combatReward1517" && reward.kind=="minion" &&
                            reward.to==self && reward.x==e.x && reward.z==e.z)
                        {target=reward.killedId;break;}
                    }
                }
                else if(e.type=="combatReward1517" && e.to==self &&
                    (e.kind=="camp" || e.kind=="crab"))
                {
                    n=Paid(events,i,self);
                    target=e.killedId;
                }
                else if(e.type=="objective163" && e.action=="kill" && e.objective=="baron" && e.from==self)
                    n=Paid(events,i,self,true);
                else if(e.type=="hex206" && e.kind=="contract" && e.cardId=="A01" &&
                    e.from==self && e.stacks>0 && e.stacks%3==0 && count>0)
                {
                    // A secondary kill may settle between a last hit and its
                    // contract. Never award the contract to that hero kill.
                    int farm=-1,choices=0;
                    for(int j=count-1;j>=0 && flights[j].time==e.time;j--)
                        if(!flights[j].hero && !flights[j].shared)
                        {
                            if(farm<0)farm=j;
                            choices++;
                        }
                    if(farm<0)continue;
                    n=Paid(events,i,self);
                    if(n<=0)continue;
                    if(choices==1)
                    {
                        flights[farm].Add(n);
                        lastId=e.id;
                        continue;
                    }
                    // With multiple simultaneous deaths the marker has no
                    // victim id. Show the bonus once at the recipient.
                }
                else continue;
                if(n<=0 || n>1000000)continue;
                if((hero || e.type=="lastHit") && e.itemGold27>0 && e.itemGold27<=1000000)
                    n+=e.itemGold27;
                lastId=e.id;
                Append(e.id,e.time,n,hero,target,e.type=="lastHit");
            }
        }

        void Append(int id,float time,int n,bool hero,string target,bool lane,bool shared=false)
        {
            var next=new Flight{id=id,time=time,opened=time,hero=hero,
                target=target,lane=lane,shared=shared};
            next.Add(n);
            // Three quick last hits form a single rising total. Anchor the
            // window to the first credit so continuous farming cannot keep
            // resetting that total. Never defer either of the first two.
            if(next.lane && count>0 && flights[count-1].lane && flights[count-1].shared==shared)
            {
                int first=flights[count-1].wave?count-1:count-2;
                if(first>=0 && flights[first].lane && flights[first].shared==shared && !flights[first].hero &&
                    next.time>=flights[count-1].time && next.time-flights[first].opened<=.18f)
                {
                    next.opened=flights[first].opened;
                    next.wave=true;
                    for(int j=first;j<count;j++)next.Merge(flights[j]);
                    flights[first]=next;
                    count=first+1;
                    return;
                }
            }
            if(count==Limit)
            {
                // Keep simultaneous wave clears legible without dropping income.
                if(!hero && !flights[count-1].hero && flights[count-1].time==time)
                {
                    flights[count-1].Add(n);
                    flights[count-1].target=null;
                    flights[count-1].lane=false;
                    return;
                }
                // Prefer the two oldest farm groups. Only if seven or
                // more hero rewards are showing can two hero labels merge.
                int drop=-1;
                for(int pass=0;pass<2 && drop<0;pass++)
                {
                    int first=-1;
                    for(int j=0;j<count;j++)
                    {
                        if(flights[j].hero!=(pass==1))continue;
                        if(first<0){first=j;continue;}
                        flights[j].Merge(flights[first]);
                        flights[j].lane=false;
                        drop=first;
                        break;
                    }
                }
                count--;
                Array.Copy(flights,drop+1,flights,drop,count-drop);
            }
            flights[count++]=next;
        }
    }
}
#endif

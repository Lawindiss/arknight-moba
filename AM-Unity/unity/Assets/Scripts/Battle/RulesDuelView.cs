using System;
using AshRules;

namespace AshLan
{
    // This adapter receives only the current side's projection. In particular,
    // neither the hit overlay nor a projectile trail reconstructs a hidden hero.
    internal static class RulesDuelView
    {
        static DuelUnit Find(DuelSnapshot frame, string id) =>
            id == null ? null : Array.Find(frame.Units, u => u.Id == id);

        static Unit Project(DuelLaneUnit u, DuelLaneView previous)
        {
            int last = previous == null ? -1 : Array.FindIndex(previous.Units, v => v.Id == u.Id);
            double dx = last < 0 ? 0 : u.X - previous.Units[last].X;
            double dz = last < 0 ? 0 : u.Z - previous.Units[last].Z;
            string label = u.Kind == "base" ? "核心" : u.Kind == "tower" ? "防御塔" :
                u.Role == "siege" ? "攻城兵" : u.Role == "ranged" ? "远程兵" : "近战兵";
            return new Unit {
                id = u.Id, team = u.Team, kind = u.Kind, role = u.Role, name = label, alive = u.Alive, protectedObjective = u.Protected,
                x = (float)u.X, z = (float)u.Z, hp = (float)u.Hp, maxHp = (float)u.MaxHp,
                stun = (float)u.Stun, speed = (float)u.Speed,
                face = Math.Abs(dx) > .001 ? Math.Sign(dx) : u.Team == "A" ? 1 : -1,
                anim = !u.Alive ? "die" : u.Attacking ? "attack" : dx * dx + dz * dz > .000001 ? "move" : "idle"
            };
        }

        internal static Snapshot Convert(DuelSnapshot state, string team, DuelSnapshot previous)
        {
            var stars = state.Companions ?? Array.Empty<DuelCompanion>();
            int starIndex = state.Units.Length + (state.Lane?.Units.Length ?? 0);
            var units = new Unit[starIndex + stars.Length];
            for (int i = 0; i < stars.Length; i++)
            {
                var star = stars[i];
                var prior = previous?.Companions == null ? null : Array.Find(previous.Companions, s => s.Id == star.Id);
                double dx = prior == null ? 0 : star.X - prior.X;
                double dz = prior == null ? 0 : star.Z - prior.Z;
                units[starIndex + i] = new Unit {
                    id = star.Id, team = star.Team, kind = "summon", role = "costStar", name = "艾雅法拉的星术师",
                    alive = true, x = (float)star.X, z = (float)star.Z, hp = (float)star.Hp, maxHp = (float)star.MaxHp,
                    speed = (float)star.Speed, stun = (float)star.Stun, owner = Find(state, star.Owner)?.Id,
                    eyjaSummon149f = true, eyjaSlot159F = star.Slot, expires149f = (float)star.Expires,
                    face = Math.Abs(dx) > .001 ? Math.Sign(dx) : star.Team == "A" ? 1 : -1,
                    anim = star.Attacking ? "attack" : dx * dx + dz * dz > .000001 ? "move" : "idle"
                };
            }
            if (state.Lane != null)
                for (int i = 0; i < state.Lane.Units.Length; i++)
                    units[state.Units.Length + i] = Project(state.Lane.Units[i], previous?.Lane);
            for (int i = 0; i < state.Units.Length; i++)
            {
                var p = state.Units[i];
                var gear = state.Private?.Player == p.Id ? state.Private.Loadout : null;
                var skills = state.Private?.Player == p.Id ? state.Private.Skills : null;
                var target = Find(state, p.ChaseTarget);
                var old = previous == null ? null : Find(previous, p.Id);
                int other = state.Lane == null || p.ChaseTarget == null ? -1 :
                    Array.FindIndex(state.Lane.Units, u => u.Id == p.ChaseTarget);
                var starTarget = p.ChaseTarget == null ? null : Array.Find(stars, s => s.Id == p.ChaseTarget);
                double facing = target != null ? target.X - p.X : other >= 0 ? state.Lane.Units[other].X - p.X :
                    starTarget != null ? starTarget.X - p.X : old != null ? p.X - old.X : 0;
                units[i] = new Unit {
                    id = p.Id, team = p.Team, hero = p.Hero, kind = "hero", name = p.Hero == "chen" ? "陈" : "艾雅法拉",
                    alive = p.Alive, x = (float)p.X, z = (float)p.Z, speed = (float)p.Speed,
                    face = Math.Abs(p.Cast?.Dx ?? 0) > .001 ? Math.Sign(p.Cast.Dx) :
                        Math.Abs(facing) > .001 ? Math.Sign(facing) : p.Team == "A" ? 1 : -1,
                    anim = !p.Alive ? "die" : p.Walking && p.AttackPhase != "windup" ? "move" : "idle",
                    level = p.Level, gold = p.Gold, kills = p.Kills, deaths = p.Deaths, cs = p.Cs ?? 0, stun = (float)p.Stun,
                    hp = (float)p.Hp, maxHp = (float)p.MaxHp, mp = (float)p.Mp, maxMp = (float)p.MaxMp,
                    shield = (float)(gear?.Shield ?? state.Private?.VisibleEnemyShield ?? 0),
                    items = gear == null ? null : (string[])gear.Items.Clone(),
                    buffs = p.Eyja == null || p.Eyja.QRemaining <= 0 && p.Eyja.RRemaining <= 0 ? null : new AudioBuffs {
                        eyja0 = p.Eyja.QRemaining <= 0 ? null : new TimedAudioBuff { t = (float)p.Eyja.QRemaining },
                        eyja2 = p.Eyja.RRemaining <= 0 ? null : new TimedAudioBuff { t = (float)p.Eyja.RRemaining }
                    },
                    points = skills?.Points ?? 0,
                    skillLv = skills == null ? null : (int[])skills.Ranks.Clone(),
                    skillCd = skills == null ? null : Array.ConvertAll(skills.Cooldowns, v => (float)v),
                    sumCd = gear == null ? null : Array.ConvertAll(gear.SummonCooldowns, v => (float)v),
                    respawn = (float)p.Respawn, basicAttackCd199 = (float)p.AttackCooldown,
                    attackDuration153 = (float)(Math.Min(1.4, (p.AttackEnd - p.AttackStart) * .9) * .9),
                    attack188 = p.AttackPhase == "idle" ? null : new AttackMotion188 {
                        id = p.AttackId, phase = p.AttackPhase, startedAt = (float)p.AttackStart,
                        launchAt = (float)p.AttackLaunch, endAt = (float)p.AttackEnd
                    },
                    chen152 = p.CastRemaining <= 0 ? null : new SkillMotionState {
                        cast = new SkillMotionCast { slot = p.Cast?.Slot ?? 0, remaining = (float)p.CastRemaining,
                            duration = (float)p.CastDuration }
                    }
                };
            }
            Unit Visible(string id) => id == null ? null : Array.Find(units, u => u.id == id);
            var events = new CombatEvent[state.Events.Length];
            for (int i = 0; i < events.Length; i++)
            {
                var e = state.Events[i];
                var actor = Visible(e.From);
                var target = Visible(e.To);
                float ox = actor?.x ?? 0, oz = actor?.z ?? 0;
                float tx = (float)(e.AimX ?? target?.x ?? (ox + e.Dx * e.Range) ?? ox);
                float tz = (float)(e.AimZ ?? target?.z ?? (oz + e.Dz * e.Range) ?? oz);
                bool cast = e.Type == "chen152" && e.Action == "cast";
                // Duel hit events have no swing id. Only Chen's unskilled
                // physical contact is synchronous with a confirmed release.
                bool contact = e.Type == "hit" && e.Slot < 0 && e.DamageType == "physical" &&
                    actor?.hero == "chen" && actor.attack188?.phase == "recovery" &&
                    actor.attack188.launchAt == (float)e.TimeSeconds;
                events[i] = new CombatEvent {
                    id = (int)e.Id, time = (float)e.TimeSeconds, type = e.Type, hero = actor?.hero, action = e.Action, minion = e.Minion,
                    kind = e.Type == "equipment160" || e.Type == "summon" ? e.Action : null,
                    from = e.From, to = e.To, n = (float)e.Amount, attack188Id = contact ? actor.attack188.id : e.AttackId,
                    attackLaunched188 = contact || e.Type == "attack" && e.AttackId > 0,
                    ox = ox, oz = oz, tx = tx, tz = tz, x = cast ? ox : tx, z = cast ? oz : tz,
                    slot = e.Slot, audioSlot = e.Slot, final = e.Final, index = e.Strike ?? 0,
                    dirX = (float)(e.Dx ?? 0), dirZ = (float)(e.Dz ?? 0)
                };
            }
            var shots = new WorldEffect[state.Projectiles.Length];
            for (int i = 0; i < shots.Length; i++)
            {
                var q = state.Projectiles[i];
                var owner = Visible(q.From);
                var last = previous == null ? null : Array.Find(previous.Projectiles, p => p.Id == q.Id);
                shots[i] = new WorldEffect {
                    id = q.Id, hero = owner?.hero ?? (owner?.eyjaSummon149f == true ? "eyja" : ""), slot = -1,
                    owner = q.From, team = owner?.team ?? (team == "A" ? "E" : "A"),
                    x = (float)q.X, z = (float)q.Z, ox = (float)(last?.X ?? q.X), oz = (float)(last?.Z ?? q.Z)
                };
            }
            return new Snapshot {
                time = (float)state.TimeSeconds, winner = state.Lane?.Winner, units = units, events = events,
                flyingProjectiles195 = shots,
                vision = Array.ConvertAll(state.Vision, eye => new WorldEffect {
                    x = (float)eye.X, z = (float)eye.Z, r = (float)eye.Radius, detectR = (float)eye.Detection
                })
            };
        }
    }
}

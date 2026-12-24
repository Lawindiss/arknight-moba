using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    // One path and one movement budget per hero. The map's Navigator is shared
    // by the two seats, but no route, fountain boost or vision state is shared.
    internal sealed class DuelBody
    {
        const double Dt = FixedStepClock.TickMilliseconds / 1000.0;
        const double Epsilon = 1e-8;
        readonly DuelNavigation navigation;
        readonly JToken map;
        readonly DuelVision[] staticVision;
        readonly List<(double X, double Z)> path = new List<(double, double)>();
        (double X, double Z) pathGoal;
        int waypoint;
        double destinationAt, stall, pathUntil, inputTime, x, z, dx, dz;
        readonly double fountainX, fountainZ, radius, cosine, sine, speedBonus, linger, combatLock;
        readonly double openingSeconds, rawSpeed, moveCap, spawnX, spawnZ;
        readonly Func<double, double, bool> openingFountain;
        double boostedUntil, boostBlocked, baseSpeed, speedPercent;

        internal double X => x;
        internal double Z => z;
        internal double Speed { get; private set; }
        internal bool Walked { get; private set; }
        internal bool InFountain => Contains(x, z);
        internal (double X, double Z)? Destination { get; private set; }

        // FOUNTAIN18 terrace polygon in the local (side, forward) axes.
        static readonly double[,] FountainOutline = {
            {-1.03,-.72},{1.03,-.72},{1.35,-.49},{1.52,-.12},{1.52,.27},{1.34,.70},{.98,1.08},
            {.51,1.32},{0,1.40},{-.51,1.32},{-.98,1.08},{-1.34,.70},{-1.52,.27},{-1.52,-.12},{-1.35,-.49}
        };

        internal DuelBody(RuleCatalog catalog, JToken map, DuelNavigation navigation, string team, JToken stats)
        {
            this.map = map;
            this.navigation = navigation;
            var towers = map[team == "A" ? "towersA" : "towersE"];
            var core = map[team == "A" ? "allyBase" : "enemyBase"];
            staticVision = new DuelVision[1 + towers.Count()];
            staticVision[0] = new DuelVision { Kind = "base", X = (double)core["x"], Z = (double)core["z"],
                Radius = 32, Detection = 16 };
            int i = 1;
            foreach (var tower in towers)
                staticVision[i++] = new DuelVision { Kind = "tower", X = (double)tower["x"], Z = (double)tower["z"],
                    Radius = 25, Detection = (double?)tower["range"] ?? 19 };
            var fountain = map["fountains28"].First(v => (string)v["team"] == team);
            fountainX = (double)fountain["x"];
            fountainZ = (double)fountain["z"];
            radius = (double)fountain["radius"];
            var angle = (double)fountain["angle166"];
            cosine = Math.Cos(angle);
            sine = Math.Sin(angle);
            bool solo = (int)map["teamSize"] == 1;
            double u = solo ? 0 : -.95 * radius;
            double vOffset = (solo ? .25 : -.08) * radius;
            x = spawnX = fountainX - sine * u + cosine * vOffset;
            z = spawnZ = fountainZ + cosine * u + sine * vOffset;

            var opening = catalog.GetSection("openingFountain171");
            openingSeconds = (bool?)opening?["enabled"] == false ? 0 : (double?)opening?["duration"] ?? 5;
            openingFountain = Contains;
            var world = catalog.GetSection("world1517");
            var balance = catalog.GetSection("balance");
            var boost = balance["fountainSpeed159g"];
            // JUNGLE6.speed supplies the default for operators without a speed field.
            rawSpeed = ((double?)stats["speed"] ?? 15.7) * (.9405 * .85) * (double)world["walkSpeedMultiplier"];
            moveCap = (double?)balance["moveCap"] ?? 28;
            Speed = baseSpeed = Math.Min(moveCap, rawSpeed);
            speedBonus = (double)boost["bonus"];
            linger = (double)boost["linger"];
            combatLock = (double)boost["combatLock"];
        }

        internal static double Distance(double a, double b) => Math.Sqrt(a * a + b * b);

        internal void ClearDestination()
        {
            Destination = null;
            path.Clear();
            waypoint = 0;
            pathUntil = stall = 0;
        }

        internal void Stop(double time)
        {
            ClearDestination();
            destinationAt = time;
            dx = dz = 0;
        }

        internal void MoveTo(double time, double tx, double tz)
        {
            Stop(time);
            Destination = navigation.Resolve(tx, tz);
        }

        internal void Follow(double time, double tx, double tz)
        {
            Destination = (tx, tz);
            destinationAt = Math.Max(destinationAt, time - 24);
        }

        internal void Move(double time, double directionX, double directionZ)
        {
            double length = Distance(directionX, directionZ);
            if (length > .05) ClearDestination();
            double divisor = Math.Max(1, length);
            inputTime = time;
            dx = directionX / divisor;
            dz = directionZ / divisor;
        }

        internal (double X, double Z)? HeldDirection(double time) =>
            time - inputTime < .8 && dx * dx + dz * dz > .05 * .05 ? (dx, dz) : ((double, double)?)null;

        internal void Respawn(double time)
        {
            Stop(time);
            x = spawnX;
            z = spawnZ;
            Walked = false;
        }

        internal void Flash(double time, double tx, double tz)
        {
            double d = Distance(tx - x, tz - z);
            double range = Math.Min(9, d);
            var at = d == 0 ? navigation.Resolve(x, z) :
                navigation.Resolve(x + (tx - x) / d * range, z + (tz - z) / d * range);
            bool opening = time + Epsilon < openingSeconds;
            x = opening && !Contains(at.X, z) ? DuelNavigation.ClipAxis(x, z, at.X, true, openingFountain) : at.X;
            z = opening && !Contains(x, at.Z) ? DuelNavigation.ClipAxis(x, z, at.Z, false, openingFountain) : at.Z;
        }

        internal void EquipSpeed(double time, double flat, double percent)
        {
            baseSpeed = Math.Min(moveCap, rawSpeed + flat);
            speedPercent = percent;
            UpdateSpeed(time);
        }

        void UpdateSpeed(double time) =>
            Speed = Math.Min(moveCap, baseSpeed * (time + Epsilon < boostedUntil ? 1 + speedBonus : 1) * (1 + speedPercent));

        // The temporary opening barrier must not expire a pending route.
        internal void RefreshBoost(double time, bool alive)
        {
            if (time + Epsilon < openingSeconds) stall = 0;
            if (!alive) boostedUntil = 0;
            else if (InFountain && time + Epsilon >= boostBlocked) boostedUntil = time + linger;
            UpdateSpeed(time);
        }

        internal void CancelBoost(double time)
        {
            boostedUntil = 0;
            boostBlocked = time + combatLock;
            UpdateSpeed(time);
        }

        internal void Step(double time, bool canMove, double movementFactor = 1)
        {
            Walked = false;
            if (!canMove) return;
            var allowed = time + Epsilon < openingSeconds ? openingFountain : null;
            double startX = x, startZ = z;
            double budget = Speed * movementFactor * Dt;
            if (Destination.HasValue) Navigate(time, budget, allowed);
            else if (HeldDirection(time).HasValue)
                navigation.Walk(ref x, ref z, x + dx * 30, z + dz * 30, budget, allowed);
            Walked = Distance(x - startX, z - startZ) > .001;
        }

        void Navigate(double time, double budget, Func<double, double, bool> allowed)
        {
            var goal = Destination.Value;
            if (Distance(goal.X - x, goal.Z - z) <= 1.1 || time - destinationAt > 25)
            {
                ClearDestination();
                return;
            }
            if (time > pathUntil || Distance(goal.X - pathGoal.X, goal.Z - pathGoal.Z) > 3)
            {
                navigation.FindPath(x, z, goal.X, goal.Z, path);
                pathUntil = time + 1.2;
                pathGoal = goal;
                waypoint = 0;
            }
            while (waypoint < path.Count && Distance(x - path[waypoint].X, z - path[waypoint].Z) < .25)
                waypoint++;
            while (waypoint + 1 < path.Count && navigation.WalkLine(x, z, path[waypoint + 1].X, path[waypoint + 1].Z))
                waypoint++;
            double startX = x, startZ = z;
            if (waypoint < path.Count || navigation.WalkLine(x, z, goal.X, goal.Z))
            {
                var next = waypoint < path.Count ? path[waypoint] : goal;
                navigation.Walk(ref x, ref z, next.X, next.Z, budget, allowed);
                if (Distance(x - startX, z - startZ) <= .001) pathUntil = 0;
            }
            stall = Distance(x - startX, z - startZ) < .004 ? stall + Dt : 0;
            if (stall > .7) ClearDestination();
        }

        bool Contains(double positionX, double positionZ)
        {
            double a = positionX - fountainX, b = positionZ - fountainZ;
            double u = (-sine * a + cosine * b) / radius;
            double v = (cosine * a + sine * b) / radius;
            int n = FountainOutline.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                double ax = FountainOutline[i, 0], ay = FountainOutline[i, 1];
                if ((FountainOutline[j, 0] - ax) * (v - ay) - (FountainOutline[j, 1] - ay) * (u - ax) < -1e-7 / (radius * radius)) return false;
            }
            return true;
        }

        // BRUSH9. The lane-free duel has one possible living hero and fixed
        // structure sources per side. A dead hero grants no vision.
        internal DuelVision[] Vision(bool alive)
        {
            var sources = new DuelVision[staticVision.Length + (alive ? 1 : 0)];
            staticVision.CopyTo(sources, 0);
            if (alive) sources[staticVision.Length] = new DuelVision { Kind = "hero", X = x, Z = z, Radius = 26 };
            return sources;
        }

        internal bool Sees(bool alive, double tx, double tz)
        {
            JToken brush = null;
            foreach (var b in map["brushes"])
                if (InBrush(b, tx, tz)) { brush = b; break; }
            if (alive && Distance(x - tx, z - tz) <= 26 && (brush == null || InBrush(brush, x, z))) return true;
            foreach (var eye in staticVision)
            {
                double d = Distance(eye.X - tx, eye.Z - tz);
                if (d <= eye.Radius && (brush == null || d <= eye.Detection || InBrush(brush, eye.X, eye.Z))) return true;
            }
            return false;
        }

        static bool InBrush(JToken brush, double x, double z)
        {
            double angle = (double)brush["a"], c = Math.Cos(angle), s = Math.Sin(angle);
            double a = x - (double)brush["x"], b = z - (double)brush["z"];
            double u = a * c + b * s, v = b * c - a * s;
            double rx = (double)brush["rx"], rz = (double)brush["rz"];
            return u * u / (rx * rx) + v * v / (rz * rz) <= 1;
        }
    }
}

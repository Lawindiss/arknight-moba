using System;
using System.Collections.Generic;
using System.Linq;
using Point = AshRules.LaneMatch.Point;

namespace AshRules
{
    public sealed partial class DuelNavigation
    {
        internal ArenaGeometry Arena { get; }
        short[] edgeMasks;
        readonly List<(int Cell, double Score)> heap = new List<(int, double)>();

        (double X, double Z) ResolveArena(double x, double z)
        {
            if (Walkable(x, z)) return (x, z);
            var p = new Point(x, z);
            foreach (var q in Arena.Projections(p, .76, 1e-6).OrderBy(q => (q - p).Squared))
                if (Walkable(q.X, q.Z)) return (q.X, q.Z);
            var result = (x, z);
            double best = double.PositiveInfinity;
            for (int i = 0; i < blocked.Length; i++)
            {
                if (blocked[i]) continue;
                var q = GridPoint(i);
                double d = Squared(q.X - x, q.Z - z);
                if (d < best) { best = d; result = q; }
            }
            return result;
        }

        int OpenCell(double x, double z)
        {
            int cx = GridIndex(x), cz = GridIndex(z), best = -1;
            double distance = double.PositiveInfinity;
            for (int r = 0; r <= 5 && best < 0; r++)
            for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                int xx = cx + dx, zz = cz + dz, id = zz * size + xx;
                if (xx < 1 || zz < 1 || xx >= size - 1 || zz >= size - 1 || blocked[id]) continue;
                var q = GridPoint(id);
                double d = Hypot(q.X - x, q.Z - z);
                if (d < distance && WalkLine(x, z, q.X, q.Z)) { best = id; distance = d; }
            }
            return best;
        }

        // A duplicate is inserted whenever a score improves. The parent wins
        // ties during insertion and the left child wins ties during removal.
        void Enqueue(int cell, double score)
        {
            int i = heap.Count;
            heap.Add(default);
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (heap[parent].Score <= score) break;
                heap[i] = heap[parent];
                i = parent;
            }
            heap[i] = (cell, score);
        }

        int Dequeue()
        {
            int cell = heap[0].Cell;
            var last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            if (heap.Count == 0) return cell;
            int i = 0;
            while (i * 2 + 1 < heap.Count)
            {
                int child = i * 2 + 1;
                if (child + 1 < heap.Count && heap[child + 1].Score < heap[child].Score) ++child;
                if (heap[child].Score >= last.Score) break;
                heap[i] = heap[child];
                i = child;
            }
            heap[i] = last;
            return cell;
        }

        // The arena's immutable polygons allow caching the eight legal edges
        // of a grid cell. Diagonals cannot squeeze through blocked corners.
        int LegalEdges(int cell)
        {
            if (edgeMasks[cell] >= 0) return edgeMasks[cell];
            int mask = 0;
            var p = GridPoint(cell);
            for (int i = 0; i < Directions.Length; i++)
            {
                var d = Directions[i];
                int x = cell % size + d.X, z = cell / size + d.Z, next = z * size + x;
                if (x < 1 || z < 1 || x >= size - 1 || z >= size - 1 || blocked[next] ||
                    d.X != 0 && d.Z != 0 && (blocked[cell + d.X] || blocked[cell + d.Z * size])) continue;
                var q = GridPoint(next);
                if (WalkLine(p.X, p.Z, q.X, q.Z)) mask |= 1 << i;
            }
            edgeMasks[cell] = (short)mask;
            return mask;
        }

        void ArenaPath(double x, double z, double tx, double tz, List<(double X, double Z)> route)
        {
            var goal = Resolve(tx, tz);
            if (WalkLine(x, z, goal.X, goal.Z)) { route.Add(goal); return; }
            int start = OpenCell(x, z), end = OpenCell(goal.X, goal.Z);
            if (start < 0 || end < 0) return;
            if (start == end) { route.Add(goal); return; }
            if (edgeMasks == null) edgeMasks = Enumerable.Repeat((short)-1, blocked.Length).ToArray();
            Array.Clear(closed, 0, closed.Length);
            Array.Clear(cost, 0, cost.Length);
            heap.Clear();
            var center = GridPoint(end);
            Enqueue(start, Hypot(x - center.X, z - center.Z));
            while (heap.Count != 0)
            {
                int cell = Dequeue();
                if (closed[cell]) continue;
                if (cell == end)
                {
                    route.Add(goal);
                    for (; cell != start; cell = previous[cell]) route.Add(GridPoint(cell));
                    route.Add(GridPoint(start));
                    route.Reverse();
                    return;
                }
                closed[cell] = true;
                int edges = LegalEdges(cell);
                for (int i = 0; i < Directions.Length; i++)
                {
                    if ((edges & (1 << i)) == 0) continue;
                    var d = Directions[i];
                    int next = cell + d.X + d.Z * size;
                    if (closed[next]) continue;
                    double score = cost[cell] + Step * (d.X != 0 && d.Z != 0 ? Diagonal : 1);
                    if (cost[next] > 0 && score >= cost[next]) continue;
                    cost[next] = score;
                    previous[next] = cell;
                    var q = GridPoint(next);
                    Enqueue(next, score + Hypot(q.X - center.X, q.Z - center.Z));
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Point = AshRules.LaneMatch.Point;

namespace AshRules
{
    // The circular samples in a map pack are for the original navigator.
    // Arena160 tests the closed polygon and a 0.65-unit margin on every edge.
    internal sealed class ArenaGeometry
    {
        internal readonly struct Edge
        {
            internal readonly Point A, B, Delta;
            internal readonly double Length;
            internal Edge(Point a, Point b)
            {
                A = a; B = b;
                Delta = b - a;
                Length = Delta.Length;
            }

            internal double Fraction(Point p, bool normalized)
            {
                double d = normalized ? Length * Length : Delta.Squared;
                return Math.Max(0, Math.Min(1, (p - A).Dot(Delta) / (d > 0 ? d : 1)));
            }
        }

        internal sealed class Polygon
        {
            readonly Point[] points;
            internal readonly Edge[] Edges;
            internal readonly double Left, Right, Bottom, Top;
            const double Margin = .65, Pad = 1e-9;
            readonly Dictionary<int, List<int>> rows = new Dictionary<int, List<int>>();
            readonly Dictionary<(int, int), List<int>> cells = new Dictionary<(int, int), List<int>>();
            static int Index(double n) => (int)Math.Floor(n / 4);

            internal Polygon(JToken vertices, bool collision = false)
            {
                points = vertices.Select(p => new Point(p)).ToArray();
                Left = points.Min(p => p.X);
                Right = points.Max(p => p.X);
                Bottom = points.Min(p => p.Z);
                Top = points.Max(p => p.Z);
                Edges = new Edge[points.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    var a = points[i];
                    var b = points[(i + 1) % points.Length];
                    Edges[i] = new Edge(a, b);
                    double lo = Math.Min(a.Z, b.Z), hi = Math.Max(a.Z, b.Z);
                    for (int z = Index(lo); z <= Index(hi); z++)
                    {
                        if (!rows.TryGetValue(z, out var row)) rows[z] = row = new List<int>();
                        row.Add(i);
                    }
                    if (!collision) continue;
                    int x0 = Index(Math.Min(a.X, b.X) - Margin - Pad);
                    int x1 = Index(Math.Max(a.X, b.X) + Margin + Pad);
                    for (int x = x0; x <= x1; x++)
                    for (int z = Index(lo - Margin - Pad); z <= Index(hi + Margin + Pad); z++)
                    {
                        if (!cells.TryGetValue((x, z), out var cell)) cells[(x, z)] = cell = new List<int>();
                        cell.Add(i);
                    }
                }
            }

            internal bool Contains(Point p)
            {
                if (p.X < Left || p.X > Right || p.Z < Bottom || p.Z > Top) return false;
                bool inside = false;
                if (!rows.TryGetValue(Index(p.Z), out var row)) return false;
                foreach (int i in row)
                {
                    // Keep the same endpoint order as the ray crossing in Arena160.inside.
                    var a = Edges[i].B;
                    var b = Edges[i].A;
                    if ((a.Z > p.Z) != (b.Z > p.Z) && p.X < (b.X - a.X) * (p.Z - a.Z) / (b.Z - a.Z) + a.X)
                        inside = !inside;
                }
                return inside;
            }

            internal bool Blocks(Point p)
            {
                if (p.X < Left - Margin || p.X > Right + Margin || p.Z < Bottom - Margin || p.Z > Top + Margin)
                    return false;
                if (Contains(p)) return true;
                if (!cells.TryGetValue((Index(p.X), Index(p.Z)), out var cell)) return false;
                foreach (int i in cell)
                {
                    var edge = Edges[i];
                    var d = p - edge.A;
                    if ((d - edge.Delta * edge.Fraction(p, false)).Length < Margin) return true;
                }
                return false;
            }

            internal (double Area, double Radius) Measure(Point center)
            {
                double cross = 0, radius = 0;
                for (int i = 0; i < points.Length; i++)
                {
                    var a = points[i];
                    var b = points[(i + 1) % points.Length];
                    radius = Math.Max(radius, (a - center).Length);
                    cross += a.X * b.Z - b.X * a.Z;
                }
                return (Math.Abs(cross) / 2, radius);
            }
        }

        readonly Dictionary<(int, int), List<Polygon>> bins = new Dictionary<(int, int), List<Polygon>>();
        static readonly List<Polygon> Empty = new List<Polygon>();
        static int Bucket(double n) => (int)Math.Floor(n / 6);
        List<Polygon> Near(Point p) => bins.TryGetValue((Bucket(p.X), Bucket(p.Z)), out var walls) ? walls : Empty;

        internal ArenaGeometry(JToken map)
        {
            foreach (var wall in map["walls23"])
            {
                if ((bool?)wall["collision"] == false || (bool?)wall["blocking28"] == false) continue;
                var polygon = new Polygon(wall["points"], true);
                for (int x = Bucket(polygon.Left - 1); x <= Bucket(polygon.Right + 1); x++)
                    for (int z = Bucket(polygon.Bottom - 1); z <= Bucket(polygon.Top + 1); z++)
                    {
                        if (!bins.TryGetValue((x, z), out var list)) bins[(x, z)] = list = new List<Polygon>();
                        list.Add(polygon);
                    }
            }
        }

        internal bool Clear(double x, double z)
        {
            var p = new Point(x, z);
            foreach (var polygon in Near(p)) if (polygon.Blocks(p)) return false;
            return true;
        }

        internal IEnumerable<Point> Projections(Point p, double offset, double minimum)
        {
            foreach (var polygon in Near(p))
            foreach (var edge in polygon.Edges)
            {
                if (edge.Length < minimum) continue;
                Point b = edge.A + edge.Delta * edge.Fraction(p, true);
                var normal = new Point(-edge.Delta.Z, edge.Delta.X) / edge.Length * offset;
                yield return b - normal;
                yield return b + normal;
            }
        }

        // Exclude long perimeter walls even if they enclose the core.
        internal Polygon Footprint(Point center) => Near(center)
            .Where(p => p.Contains(center))
            .Select(p => (Wall: p, Size: p.Measure(center)))
            .Where(p => p.Size.Radius <= 10 && p.Size.Area >= .5)
            .OrderBy(p => p.Size.Area).ThenBy(p => p.Size.Radius)
            .Select(p => p.Wall).FirstOrDefault();
    }
}

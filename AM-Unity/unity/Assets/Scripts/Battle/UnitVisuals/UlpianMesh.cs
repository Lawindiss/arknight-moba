using System;
using System.Collections.Generic;
using Spine;
using UnityEngine;

namespace AshLan
{
    // Shared scratch space. Each actor owns its output mesh, including clipped eye geometry.
    internal sealed class UlpianMesh
    {
        // The original 256 px sprite frames use 240 px of skeleton space per local unit.
        const float Unit = 1f / 240f;
        static readonly int[] Quad = { 0, 1, 2, 2, 3, 0 };
        readonly SkeletonClipping clipper = new SkeletonClipping();
        readonly List<Vector3> positions = new List<Vector3>(2048);
        readonly List<Vector2> uv = new List<Vector2>(2048);
        readonly List<Color32> colors = new List<Color32>(2048);
        readonly List<int> indices = new List<int>(8192);
        float[] world = new float[512];

        internal void Write(Skeleton skeleton, Mesh mesh)
        {
            positions.Clear();
            uv.Clear();
            colors.Clear();
            indices.Clear();
            var slots = skeleton.DrawOrder;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots.Items[i];
                if (slot.Bone.Active)
                {
                    if (slot.Attachment is ClippingAttachment mask)
                    {
                        clipper.ClipStart(slot, mask);
                        continue;
                    }
                    if (slot.A > 0) Append(slot);
                }
                clipper.ClipEnd(slot);
            }
            clipper.ClipEnd();

            mesh.Clear();
            if (indices.Count == 0) return;
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
        }

        void Append(Slot slot)
        {
            int count;
            int[] triangles;
            float[] coords;
            Color tint;
            if (slot.Attachment is RegionAttachment region)
            {
                count = 8;
                region.ComputeWorldVertices(slot.Bone, world, 0);
                triangles = Quad;
                coords = region.UVs;
                tint = new Color(region.R, region.G, region.B, region.A);
            }
            else if (slot.Attachment is MeshAttachment part)
            {
                count = part.WorldVerticesLength;
                if (world.Length < count) Array.Resize(ref world, count);
                part.ComputeWorldVertices(slot, world);
                triangles = part.Triangles;
                coords = part.UVs;
                tint = new Color(part.R, part.G, part.B, part.A);
            }
            else return;

            int indexCount = triangles.Length;
            var vertices = world;
            if (clipper.IsClipping)
            {
                clipper.ClipTriangles(world, count, triangles, indexCount, coords);
                count = clipper.ClippedVertices.Count;
                vertices = clipper.ClippedVertices.Items;
                coords = clipper.ClippedUVs.Items;
                triangles = clipper.ClippedTriangles.Items;
                indexCount = clipper.ClippedTriangles.Count;
            }

            int start = positions.Count;
            Color32 color = tint * new Color(slot.R, slot.G, slot.B, slot.A);
            for (int i = 0; i < count; i += 2)
            {
                positions.Add(new Vector3(vertices[i] * Unit, vertices[i + 1] * Unit, 0));
                uv.Add(new Vector2(coords[i], coords[i + 1]));
                colors.Add(color);
            }
            for (int i = 0; i < indexCount; i++) indices.Add(start + triangles[i]);
        }
    }
}

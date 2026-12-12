using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// Editor-only meshes with world-metric UVs (one texture tile = tileMeters) and lightmap UVs,
    /// so textures never stretch the way they do on scaled Unity cubes.
    /// Pass the object's world position as uvOrigin to keep UVs continuous across neighbouring pieces.
    /// </summary>
    public static class ArtMeshBuilder
    {
        public enum ColliderKind { None, Box, Mesh }

        private const StaticEditorFlags ArtStatic = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                                    StaticEditorFlags.ReflectionProbeStatic |
                                                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;

        private class Builder
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
            public float Tile = 1f;
            public Vector3 UvOrigin;

            /// <summary>A rectangle around centre facing "normal", with "up" as its V direction.</summary>
            public void Quad(Vector3 center, Vector3 normal, Vector3 up, float halfU, float halfV)
            {
                Vector3 right = Vector3.Cross(normal, up);
                int start = Vertices.Count;
                Vector3[] corners =
                {
                    center - right * halfU - up * halfV,
                    center - right * halfU + up * halfV,
                    center + right * halfU + up * halfV,
                    center + right * halfU - up * halfV
                };
                foreach (Vector3 corner in corners)
                {
                    Vertices.Add(corner);
                    Normals.Add(normal);
                    Vector3 world = corner + UvOrigin;
                    Uvs.Add(new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, up)) / Tile);
                }
                Triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            /// <summary>A quad a-b-c-d (any winding; it is flipped to face along its normals). d may equal a for a triangle.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud,
                Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
            {
                // Unity draws clockwise triangles; flip the quad if it would face away from its normals.
                Vector3 facing = Vector3.Cross(b - a, c - a);
                if (facing.sqrMagnitude < 1e-12f) facing = Vector3.Cross(c - a, d - a);
                if (Vector3.Dot(facing, na + nb + nc + nd) < 0f)
                {
                    (b, d) = (d, b);
                    (ub, ud) = (ud, ub);
                    (nb, nd) = (nd, nb);
                }
                int start = Vertices.Count;
                Vertices.AddRange(new[] { a, b, c, d });
                Normals.AddRange(new[] { na, nb, nc, nd });
                Uvs.AddRange(new[] { ua / Tile, ub / Tile, uc / Tile, ud / Tile });
                Triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                if (Vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(Vertices);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Uvs);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                Unwrapping.GenerateSecondaryUVSet(mesh);
                return mesh;
            }
        }

        // ---------- Shapes ----------

        /// <summary>A box centred on its origin.</summary>
        public static Mesh Box(Vector3 size, float tileMeters, Vector3 uvOrigin = default, string name = "ArtBox")
        {
            var b = new Builder { Tile = tileMeters, UvOrigin = uvOrigin };
            Vector3 h = size * 0.5f;
            b.Quad(new Vector3(h.x, 0, 0), Vector3.right, Vector3.up, h.z, h.y);
            b.Quad(new Vector3(-h.x, 0, 0), Vector3.left, Vector3.up, h.z, h.y);
            b.Quad(new Vector3(0, 0, h.z), Vector3.forward, Vector3.up, h.x, h.y);
            b.Quad(new Vector3(0, 0, -h.z), Vector3.back, Vector3.up, h.x, h.y);
            b.Quad(new Vector3(0, h.y, 0), Vector3.up, Vector3.forward, h.x, h.z);
            b.Quad(new Vector3(0, -h.y, 0), Vector3.down, Vector3.forward, h.x, h.z);
            return b.Build(name);
        }

        /// <summary>A flat panel facing -Z (towards a viewer standing in front of it), centred on its origin.</summary>
        public static Mesh Panel(float width, float height, float tileMeters, Vector3 uvOrigin = default, string name = "ArtPanel")
        {
            var b = new Builder { Tile = tileMeters, UvOrigin = uvOrigin };
            b.Quad(Vector3.zero, Vector3.back, Vector3.up, width * 0.5f, height * 0.5f);
            return b.Build(name);
        }

        /// <summary>
        /// A cylinder standing on Y, centred on its origin. faceted = flat sides (fluted columns, bolts);
        /// otherwise smooth.
        /// </summary>
        public static Mesh Cylinder(float radius, float height, int sides, float tileMeters, bool caps = true,
            bool faceted = false, string name = "ArtCylinder")
        {
            var b = new Builder { Tile = tileMeters };
            float halfHeight = height * 0.5f;
            float step = Mathf.PI * 2f / sides;
            float arc = radius * step;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * step, a1 = (i + 1) * step;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 n0 = faceted ? (d0 + d1).normalized : d0;
                Vector3 n1 = faceted ? n0 : d1;
                float u0 = i * arc, u1 = (i + 1) * arc;
                b.Quad(d1 * radius + Vector3.down * halfHeight, d1 * radius + Vector3.up * halfHeight,
                    d0 * radius + Vector3.up * halfHeight, d0 * radius + Vector3.down * halfHeight,
                    new Vector2(u1, -halfHeight), new Vector2(u1, halfHeight), new Vector2(u0, halfHeight), new Vector2(u0, -halfHeight),
                    n1, n1, n0, n0);
                if (!caps) continue;
                Vector3 top = Vector3.up * halfHeight, bottom = Vector3.down * halfHeight;
                b.Quad(top, top + d0 * radius, top + d1 * radius, top,
                    Flat(top), Flat(top + d0 * radius), Flat(top + d1 * radius), Flat(top),
                    Vector3.up, Vector3.up, Vector3.up, Vector3.up);
                b.Quad(bottom, bottom + d1 * radius, bottom + d0 * radius, bottom,
                    Flat(bottom), Flat(bottom + d1 * radius), Flat(bottom + d0 * radius), Flat(bottom),
                    Vector3.down, Vector3.down, Vector3.down, Vector3.down);
            }
            return b.Build(name);
        }

        /// <summary>An open cone or tapered tube standing on Y (light shafts, lamp shades), no caps.</summary>
        public static Mesh Cone(float topRadius, float bottomRadius, float height, int sides, string name = "ArtCone")
        {
            var b = new Builder { Tile = 1f };
            float halfHeight = height * 0.5f;
            float step = Mathf.PI * 2f / sides;
            float slope = (bottomRadius - topRadius) / height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * step, a1 = (i + 1) * step;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 n0 = (d0 + Vector3.up * slope).normalized, n1 = (d1 + Vector3.up * slope).normalized;
                Vector3 top = Vector3.up * halfHeight, bottom = Vector3.down * halfHeight;
                b.Quad(d0 * bottomRadius + bottom, d0 * topRadius + top, d1 * topRadius + top, d1 * bottomRadius + bottom,
                    new Vector2(i / (float)sides, 0f), new Vector2(i / (float)sides, 1f),
                    new Vector2((i + 1) / (float)sides, 1f), new Vector2((i + 1) / (float)sides, 0f), n0, n0, n1, n1);
            }
            return b.Build(name);
        }

        /// <summary>
        /// Part of a thick ring in the XY plane (facing -Z), extruded along Z. Angles in degrees,
        /// counter-clockwise from +X. Use 0-180 for an arch band, 0-360 for a vault door ring.
        /// </summary>
        public static Mesh Ring(float innerRadius, float outerRadius, float depth, float startDegrees, float endDegrees,
            int segments, float tileMeters, string name = "ArtRing")
        {
            var b = new Builder { Tile = tileMeters };
            float hz = depth * 0.5f;
            float start = startDegrees * Mathf.Deg2Rad, end = endDegrees * Mathf.Deg2Rad;
            float step = (end - start) / segments;
            for (int i = 0; i < segments; i++)
            {
                float a0 = start + i * step, a1 = a0 + step;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                Vector3 i0 = d0 * innerRadius, i1 = d1 * innerRadius, o0 = d0 * outerRadius, o1 = d1 * outerRadius;
                Vector3 front = Vector3.back * hz, back = Vector3.forward * hz;

                // Front (-Z) and back (+Z) faces, UVs straight from X/Y.
                b.Quad(i0 + front, o0 + front, o1 + front, i1 + front, XY(i0), XY(o0), XY(o1), XY(i1),
                    Vector3.back, Vector3.back, Vector3.back, Vector3.back);
                b.Quad(i1 + back, o1 + back, o0 + back, i0 + back, XY(i1), XY(o1), XY(o0), XY(i0),
                    Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward);
                // Outer and inner curved faces, UVs along the arc and the depth.
                float outerU0 = a0 * outerRadius, outerU1 = a1 * outerRadius;
                b.Quad(o0 + front, o0 + back, o1 + back, o1 + front,
                    new Vector2(outerU0, -hz), new Vector2(outerU0, hz), new Vector2(outerU1, hz), new Vector2(outerU1, -hz),
                    d0, d0, d1, d1);
                float innerU0 = a0 * innerRadius, innerU1 = a1 * innerRadius;
                b.Quad(i1 + front, i1 + back, i0 + back, i0 + front,
                    new Vector2(innerU1, -hz), new Vector2(innerU1, hz), new Vector2(innerU0, hz), new Vector2(innerU0, -hz),
                    -d1, -d1, -d0, -d0);
            }
            if (endDegrees - startDegrees < 359.9f)
            {
                EndCap(b, start, innerRadius, outerRadius, hz, false);
                EndCap(b, end, innerRadius, outerRadius, hz, true);
            }
            return b.Build(name);
        }

        private static void EndCap(Builder b, float angle, float inner, float outer, float hz, bool atEnd)
        {
            Vector3 d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Vector3 tangent = new Vector3(-d.y, d.x, 0f);
            Vector3 normal = atEnd ? tangent : -tangent;
            Vector3 i = d * inner, o = d * outer, f = Vector3.back * hz, k = Vector3.forward * hz;
            if (atEnd)
                b.Quad(i + f, i + k, o + k, o + f, new Vector2(inner, -hz), new Vector2(inner, hz), new Vector2(outer, hz),
                    new Vector2(outer, -hz), normal, normal, normal, normal);
            else
                b.Quad(o + f, o + k, i + k, i + f, new Vector2(outer, -hz), new Vector2(outer, hz), new Vector2(inner, hz),
                    new Vector2(inner, -hz), normal, normal, normal, normal);
        }

        /// <summary>An archway frame: two posts and a half-ring band on top, standing on y = 0, facing -Z.</summary>
        public static Mesh Arch(float openingWidth, float postHeight, float thickness, float depth, int segments,
            float tileMeters, string name = "ArtArch")
        {
            float inner = openingWidth * 0.5f, outer = inner + thickness;
            Mesh band = Ring(inner, outer, depth, 0f, 180f, segments, tileMeters);
            Mesh post = Box(new Vector3(thickness, postHeight, depth), tileMeters);
            float postX = inner + thickness * 0.5f;
            Mesh arch = Combine(name,
                (band, Matrix4x4.Translate(new Vector3(0f, postHeight, 0f))),
                (post, Matrix4x4.Translate(new Vector3(-postX, postHeight * 0.5f, 0f))),
                (post, Matrix4x4.Translate(new Vector3(postX, postHeight * 0.5f, 0f))));
            Object.DestroyImmediate(band);
            Object.DestroyImmediate(post);
            return arch;
        }

        /// <summary>Merges meshes that share one material into a single mesh.</summary>
        public static Mesh Combine(string name, params (Mesh mesh, Matrix4x4 transform)[] parts)
        {
            var combine = new CombineInstance[parts.Length];
            int vertices = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                combine[i] = new CombineInstance { mesh = parts[i].mesh, transform = parts[i].transform };
                vertices += parts[i].mesh.vertexCount;
            }
            var mesh = new Mesh { name = name };
            if (vertices > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(combine, true, true);
            mesh.RecalculateBounds();
            Unwrapping.GenerateSecondaryUVSet(mesh);
            return mesh;
        }

        // ---------- Placing ----------

        /// <summary>Creates a static art object. Structural pieces go on Environment, decoration on Default.</summary>
        public static GameObject Place(Transform parent, string name, Mesh mesh, Material material, Vector3 position,
            Quaternion rotation, int layer, ColliderKind collider = ColliderKind.None)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.layer = layer;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider == ColliderKind.Box)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
            }
            else if (collider == ColliderKind.Mesh)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            GameObjectUtility.SetStaticEditorFlags(go, ArtStatic);
            return go;
        }

        /// <summary>A box placed with world-continuous UVs for its material's tile size.</summary>
        public static GameObject PlaceBox(Transform parent, string name, Vector3 center, Vector3 size, Material material,
            int layer, ColliderKind collider = ColliderKind.None)
        {
            Mesh mesh = Box(size, ArtMaterials.TileMeters(material), center, name);
            return Place(parent, name, mesh, material, center, Quaternion.identity, layer, collider);
        }

        private static Vector2 XY(Vector3 p) => new Vector2(p.x, p.y);
        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
    }
}

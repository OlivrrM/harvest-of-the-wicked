using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Keeps the meshes of every loaded chunk up to date. Dirty chunks are rebuilt nearest first, within a small
    /// time budget per frame so streaming in a new area never causes a hitch. Chunks further than the render
    /// distance are hidden. WebGL keeps their tiles but releases their meshes until they come back into range.
    /// A chunk is usually one mesh; one full of detailed world models is split over several. Its props' contact
    /// shadows are one more mesh, drawn over the ground with their own material.
    /// </summary>
    public sealed class ChunkRenderer
    {
        /// <summary>Render distance in chunks (square radius around the focus chunk). The server streams 2.</summary>
        public const int RenderChunkRadius = 3;

        sealed class ChunkView
        {
            public GameObject Root;
            public readonly List<MeshFilter> Filters = new List<MeshFilter>(1);
            public readonly List<MeshRenderer> Renderers = new List<MeshRenderer>(1);
            /// <summary>The contact shadows under its props, or null until it has had some.</summary>
            public MeshFilter Shadows;
            public MeshRenderer ShadowRenderer;
            public int Vertices;
        }

        readonly ClientWorld _world;
        readonly BuildingModels _buildings;
        readonly Transform _root;
        readonly ChunkMeshBuilder _builder = new ChunkMeshBuilder();
        readonly ChunkView[] _views;
        readonly List<int> _order = new List<int>();
        readonly Stopwatch _watch = new Stopwatch();
        readonly Comparison<int> _byDistance;
        float _fx, _fz;
        int _cullCx = int.MinValue, _cullCz = int.MinValue;

        public int Built;
        public int Vertices;

        public ChunkRenderer(ClientWorld world, BuildingModels buildings, Transform parent)
        {
            _world = world;
            _buildings = buildings;
            GameObject go = new GameObject("Chunks");
            _root = go.transform;
            _root.SetParent(parent, false);
            _views = new ChunkView[world.Map.ChunksX * world.Map.ChunksZ];
            _byDistance = CompareDistance;
        }

        int CompareDistance(int a, int b)
        {
            return DistanceSq(a).CompareTo(DistanceSq(b));
        }

        float DistanceSq(int index)
        {
            int cs = TileMap.ChunkSize;
            float cx = (index % _world.Map.ChunksX) * cs + cs * 0.5f;
            float cz = (index / _world.Map.ChunksX) * cs + cs * 0.5f;
            float dx = cx - _fx, dz = cz - _fz;
            return dx * dx + dz * dz;
        }

        public static int ChunkOf(float coordinate)
        {
            return Mathf.FloorToInt(coordinate / TileMap.ChunkSize);
        }

        public static bool InRange(int cx, int cz, int focusCx, int focusCz)
        {
            return Math.Abs(cx - focusCx) <= RenderChunkRadius && Math.Abs(cz - focusCz) <= RenderChunkRadius;
        }

        /// <summary>True when every chunk under the building lies within the render distance.</summary>
        public static bool FootprintInRange(BuildingInfo b, int focusCx, int focusCz)
        {
            int cs = TileMap.ChunkSize;
            return InRange(b.X / cs, b.Z / cs, focusCx, focusCz) && InRange((b.X + b.W - 1) / cs, (b.Z + b.H - 1) / cs, focusCx, focusCz);
        }

        public void Update(float focusX, float focusZ, float budgetMs)
        {
            UpdateCulling(focusX, focusZ);
            if (_world.DirtyChunks.Count == 0) return;
            _fx = focusX;
            _fz = focusZ;
            _order.Clear();
            foreach (int i in _world.DirtyChunks) _order.Add(i);
            _order.Sort(_byDistance);
            _watch.Reset();
            _watch.Start();
            for (int k = 0; k < _order.Count; k++)
            {
                int index = _order[k];
                _world.DirtyChunks.Remove(index);
#if UNITY_WEBGL && !UNITY_EDITOR
                // A streamed neighbour or tile edit can dirty an off-screen chunk.
                if (!Visible(index)) continue;
#endif
                Rebuild(index);
                if (_watch.Elapsed.TotalMilliseconds > budgetMs) break;
            }
            _watch.Stop();
        }

        void UpdateCulling(float focusX, float focusZ)
        {
            int cx = ChunkOf(focusX), cz = ChunkOf(focusZ);
            if (cx == _cullCx && cz == _cullCz) return;
            _cullCx = cx;
            _cullCz = cz;
            for (int i = 0; i < _views.Length; i++)
            {
                ChunkView v = _views[i];
#if UNITY_WEBGL && !UNITY_EDITOR
                // Only run on a chunk crossing. Rebuild from the existing tile cache
                // even if the server has already sent this chunk on an earlier visit.
                if (v == null)
                {
                    if (Visible(i)) _world.MarkChunkDirty(i % _world.Map.ChunksX, i / _world.Map.ChunksX);
                    continue;
                }
                if (!Visible(i))
                {
                    v.Root.SetActive(false);
                    DestroyMeshes(v);
                    UnityEngine.Object.Destroy(v.Root);
                    Vertices -= v.Vertices;
                    _views[i] = null;
                }
#else
                if (v == null) continue;
                bool visible = Visible(i);
                for (int p = 0; p < v.Renderers.Count; p++) v.Renderers[p].enabled = visible;
                if (v.ShadowRenderer != null) v.ShadowRenderer.enabled = visible;
#endif
            }
        }

        bool Visible(int index)
        {
            return InRange(index % _world.Map.ChunksX, index / _world.Map.ChunksX, _cullCx, _cullCz);
        }

        void Rebuild(int index)
        {
            int cx = index % _world.Map.ChunksX, cz = index / _world.Map.ChunksX;
            ChunkView view = _views[index];
            if (view == null)
            {
                view = new ChunkView();
                view.Root = new GameObject("Chunk " + cx + "," + cz);
                view.Root.transform.SetParent(_root, false);
                _views[index] = view;
            }
            _builder.Build(_world, _buildings, cx, cz);
            GeometryBuffer g = _builder.Geometry;
            int parts = g.PartCount;
            while (view.Filters.Count < parts) AddPart(view, index);
            for (int p = 0; p < view.Filters.Count; p++)
            {
                if (p < parts) g.ApplyTo(p, view.Filters[p].sharedMesh);
                else view.Filters[p].sharedMesh.Clear();
            }
            GeometryBuffer s = _builder.ContactShadows;
            int shadowVertices = 0;
            if (HotWMaterials.ContactShadow != null && (s.VertexCount > 0 || view.Shadows != null))
            {
                if (view.Shadows == null) AddShadows(view, index);
                s.ApplyTo(0, view.Shadows.sharedMesh);
                shadowVertices = s.VertexCount;
            }
            Vertices += g.VertexCount + shadowVertices - view.Vertices;
            view.Vertices = g.VertexCount + shadowVertices;
            Built++;
        }

        void AddShadows(ChunkView view, int index)
        {
            GameObject go = new GameObject("Shadows");
            go.transform.SetParent(view.Root.transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = HotWMaterials.ContactShadow;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Mesh mesh = new Mesh();
            mesh.name = view.Root.name + " shadows";
            mf.sharedMesh = mesh;
            mr.enabled = Visible(index);
            view.Shadows = mf;
            view.ShadowRenderer = mr;
        }

        void AddPart(ChunkView view, int index)
        {
            GameObject go = view.Filters.Count == 0 ? view.Root : new GameObject("Part " + view.Filters.Count);
            if (go != view.Root) go.transform.SetParent(view.Root.transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = HotWMaterials.ForWorld;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Mesh mesh = new Mesh();
            mesh.name = view.Root.name + (view.Filters.Count > 0 ? " part " + view.Filters.Count : "");
            mf.sharedMesh = mesh;
            mr.enabled = Visible(index);
            view.Filters.Add(mf);
            view.Renderers.Add(mr);
        }

        static void DestroyMeshes(ChunkView view)
        {
            for (int p = 0; p < view.Filters.Count; p++) UnityEngine.Object.Destroy(view.Filters[p].sharedMesh);
            if (view.Shadows != null) UnityEngine.Object.Destroy(view.Shadows.sharedMesh);
        }

        public void Dispose()
        {
            for (int i = 0; i < _views.Length; i++)
            {
                if (_views[i] == null) continue;
                DestroyMeshes(_views[i]);
            }
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }
    }
}

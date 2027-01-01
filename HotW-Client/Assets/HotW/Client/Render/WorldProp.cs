using UnityEngine;

namespace HotW.Client
{
    /// <summary>One reusable mesh per movable prop, using the same atlas and lighting as the terrain.</summary>
    static class WorldProp
    {
        public static Mesh Bake(string key)
        {
            if (!WorldArt.Enabled) return null;
            WorldArt.Model m = WorldArt.Attachment(key, 0);
            if (m == null) return null;
            return Bake(key, m, 0);
        }

        public static Mesh Bake(string key, WorldArt.Model m, int turns)
        {
            GeometryBuffer g = new GeometryBuffer();
            g.Textured = true;
            WorldArt.Emit(g, m, Vector3.zero, turns, false, false, Color.white, 1f);
            Mesh mesh = new Mesh();
            mesh.name = key;
            g.ApplyTo(0, mesh);
            return mesh;
        }

        public static Transform Attach(Transform parent, Mesh mesh)
        {
            GameObject obj = new GameObject(mesh.name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = HotWMaterials.ForWorld;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }
    }
}

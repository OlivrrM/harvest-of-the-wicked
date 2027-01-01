using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// The outside of generated buildings. A building with a model (see WorldArt) is drawn as that model, turned
    /// and mirrored so its door is on the door tile; the rest get a pitched roof over walls drawn from their
    /// tiles. Both take the owning faction's colour, char as the building burns and disappear when it is
    /// destroyed. A building is only drawn once every chunk under it has streamed in and lies within the render
    /// distance, so nothing floats over terrain the client has not loaded or is not drawing.
    /// </summary>
    public sealed class BuildingRenderer
    {
        // Sign mount on the face of the door tile. The centre of the glass in
        // works_pawn is halfway up the shade (y 1.43..1.59), .578 out from it.
        static Vector3 SignMount(BuildingInfo b)
        {
            return new Vector3(b.DoorX+.5f,0,b.DoorZ+.5f)+
                WorldArt.TurnQuarter(new Vector3(0,0,-.5f),HouseStyle.Turns(b));
        }

        public static Vector3 PawnLamp(BuildingInfo b)
        {
            return SignMount(b)+WorldArt.TurnQuarter(new Vector3(0,1.51f,-.578f),HouseStyle.Turns(b));
        }

        const float Overhang = 0.18f;

        readonly ClientWorld _world;
        readonly BuildingModels _models;
        readonly GameObject _go;
        readonly GeometryBuffer _g = new GeometryBuffer();
        readonly List<MeshFilter> _filters = new List<MeshFilter>();
        int _builtHp = -1, _builtChunks = -1;
        int _builtCx = int.MinValue, _builtCz = int.MinValue;

        public BuildingRenderer(ClientWorld world, BuildingModels models, Transform parent)
        {
            _world = world;
            _models = models;
            _go = new GameObject("Buildings");
            _go.transform.SetParent(parent, false);
        }

        static float EaveHeight { get { return ChunkMeshBuilder.BlockHeight(BlockType.BuildingWall); } }

        static float RidgeRise(BuildingInfo b)
        {
            float span = Mathf.Min(b.W, b.H);
            float rise = Mathf.Clamp(span * 0.32f, 0.7f, 2.2f);
            if (b.Kind == BuildingKind.Keep) rise *= 1.25f;
            return rise;
        }

        /// <summary>Height of the roof (or the building model's top) above a point of the footprint: fires sit on it.</summary>
        public static float RoofHeightAt(BuildingModels models, BuildingInfo b, float x, float z)
        {
            WorldArt.BuildingPlacement p = models != null ? models.For(b) : null;
            if (p != null) return WorldArt.RoofHeight(p, x, z);
            float rise = RidgeRise(b);
            float t;
            if (b.W >= b.H) t = 1f - Mathf.Abs((z - b.Z) / b.H - 0.5f) * 2f;
            else t = 1f - Mathf.Abs((x - b.X) / b.W - 0.5f) * 2f;
            return EaveHeight + rise * Mathf.Clamp01(t);
        }

        /// <summary>Rebuilds the mesh when building health, the loaded chunks or the focus chunk change.</summary>
        public void Update(float focusX, float focusZ)
        {
            int cx = ChunkRenderer.ChunkOf(focusX), cz = ChunkRenderer.ChunkOf(focusZ);
            if (_builtHp == _world.BuildingHpVersion && _builtChunks == _world.ChunksLoaded && cx == _builtCx && cz == _builtCz) return;
            _builtHp = _world.BuildingHpVersion;
            _builtChunks = _world.ChunksLoaded;
            _builtCx = cx;
            _builtCz = cz;
            _g.Clear();
            _g.Textured = WorldArt.Enabled;
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                BuildingInfo b = _world.Buildings[i];
                if (b.Destroyed || !_world.FootprintLoaded(b)) continue;
                if (!ChunkRenderer.FootprintInRange(b, cx, cz)) continue;
                WorldArt.BuildingPlacement p = _models.For(b);
                if (p != null)
                {
                    Color tint = b.Faction > 0 ? TilePalette.Faction(b.Faction) : Color.white;
                    WorldArt.Emit(_g, p.Model, p.Origin, p.Turns, p.MirrorX, p.MirrorZ, tint, Burn(b), p.Scale, Vector3.zero);
                    if (b.Kind == BuildingKind.House && b.Style == HouseStyle.Box && b!=HousePlan.PawnHouse(_world.Buildings))
                    {
                        WorldArt.Model detail = WorldArt.Attachment("den_ac", 0);
                        Vector3 door = new Vector3(b.DoorX + 0.5f, 0f, b.DoorZ + 0.5f);
                        Vector3 offset = new Vector3(1.4f, 0.46f, -0.58f);
                        int turns = HouseStyle.Turns(b);
                        if (detail != null) WorldArt.Emit(_g, detail, door + WorldArt.TurnQuarter(offset, turns),
                            turns, false, false, Color.white, Burn(b) * .53f);
                    }
                    if (b == HousePlan.PawnHouse(_world.Buildings))
                    {
                        WorldArt.Model sign=WorldArt.Attachment("works_pawn",0);
                        int facing=HouseStyle.Turns(b);
                        WorldArt.Model money=WorldArt.Attachment("works_money",0);
                        if(money!=null)WorldArt.Emit(_g,money,new Vector3(b.DoorX+.5f,0,b.DoorZ+.5f)+
                            WorldArt.TurnQuarter(new Vector3(-.69f,0,-.5f),facing),facing,false,false,Color.white,Burn(b));
                        if(sign!=null)WorldArt.Emit(_g,sign,SignMount(b),facing,false,false,Color.white,Burn(b));
                    }
                    if (b == HousePlan.Workshop(_world.Buildings))
                    {
                        WorldArt.Model rack = WorldArt.Attachment("yard_wood",0);
                        int facing = HouseStyle.Turns(b);
                        Vector3 stoop = new Vector3(b.DoorX+.5f,0,b.DoorZ+.5f);
                        if (rack != null) WorldArt.Emit(_g,rack,stoop + WorldArt.TurnQuarter(
                            new Vector3(-1.50f,0,-1f),facing),facing,false,false,Color.white,Burn(b));
                    }
                    if (b == HousePlan.Workshop(_world.Buildings) && b.Style == HouseStyle.Ell)
                    {
                        WorldArt.Model fascia = WorldArt.Attachment("yard_sign",0);
                        int turn = HouseStyle.Turns(b);
                        Vector3 anchor = new Vector3(b.DoorX+.5f,0,b.DoorZ+.5f);
                        if (fascia != null) WorldArt.Emit(_g,fascia,anchor + WorldArt.TurnQuarter(
                            new Vector3(1.55f,0,1.27f),turn),turn,false,false,Color.white,Burn(b));
                    }
                    HollowWarning.Emit(_g, b, p, _world.Cycle.Seed, Burn(b), _world.Map);
                    if (BuildingKind.HasOpenDeck(b.Kind, b.Faction))
                    {
                        // The saw bench on the open deck, where the art notes put it.
                        WorldArt.Model bench = WorldArt.Attachment("sawbench", b.Faction);
                        if (bench != null)
                            WorldArt.Emit(_g, bench, p.Origin, p.Turns, p.MirrorX, p.MirrorZ, tint, Burn(b), 1f, BenchOrigin(p));
                    }
                }
                else
                {
                    _g.Reserve(256);
                    _g.PenPlaceholder();
                    Roof(_g, b);
                }
            }
            while (_filters.Count < _g.PartCount) AddPart();
            for (int i = 0; i < _filters.Count; i++)
            {
                if (i < _g.PartCount) _g.ApplyTo(i, _filters[i].sharedMesh);
                else _filters[i].sharedMesh.Clear();
            }
        }

        /// <summary>Where the saw bench stands in the sawmill model's own frame (from the art notes).</summary>
        public static Vector3 BenchOrigin(WorldArt.BuildingPlacement p)
        {
            return p.End ? new Vector3(-1.6278f, 0.068f, -2.38f) : new Vector3(-2.3338f, 0.068f, -1.38f);
        }

        void AddPart()
        {
            GameObject go = _filters.Count == 0 ? _go : new GameObject("Part " + _filters.Count);
            if (go != _go) go.transform.SetParent(_go.transform, false);
            Mesh mesh = new Mesh();
            mesh.name = "Buildings " + _filters.Count;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = HotWMaterials.ForWorld;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _filters.Add(mf);
        }

        /// <summary>How light a building model stays as it burns: it chars from half health down.</summary>
        static float Burn(BuildingInfo b)
        {
            if (b.MaxHp <= 0 || !b.OnFire) return 1f;
            float burnt = 1f - Mathf.Clamp01(b.Hp / (b.MaxHp * 0.5f));
            return 1f - 0.8f * (0.35f + 0.6f * burnt);
        }

        /// <summary>The generated pitched roof over a building without a model (also used for model templates).</summary>
        public static void Roof(GeometryBuffer g, BuildingInfo b)
        {
            // The medic is whitewashed (and carries a red cross sign) so it stands out among the other buildings.
            Color baseCol = b.Kind == BuildingKind.Medic
                ? TilePalette.Mix(new Color(0.76f, 0.73f, 0.68f), TilePalette.Faction(b.Faction), 0.22f)
                : TilePalette.Mix(new Color(0.38f, 0.24f, 0.17f), TilePalette.Faction(b.Faction), 0.38f);
            float v = g.Unshaded ? 1f : 0.9f + MathUtil.Hash01(5u, b.Id, 0) * 0.2f;
            baseCol = TilePalette.Scale(baseCol, v);
            if (b.MaxHp > 0 && b.OnFire)
            {
                float burnt = 1f - Mathf.Clamp01(b.Hp / (b.MaxHp * 0.5f));
                baseCol = Color.Lerp(baseCol, new Color(0.13f, 0.1f, 0.09f), 0.35f + 0.6f * burnt);
            }
            Color gable = TilePalette.Mix(new Color(0.6f, 0.53f, 0.42f), TilePalette.Faction(b.Faction), 0.18f);

            float x0 = b.X - Overhang, x1 = b.X + b.W + Overhang;
            float z0 = b.Z - Overhang, z1 = b.Z + b.H + Overhang;
            float y0 = EaveHeight - 0.05f;
            float rise = RidgeRise(b);

            if (b.W >= b.H)
            {
                // Ridge runs east-west.
                float zm = b.Z + b.H * 0.5f, yr = EaveHeight + rise;
                // South slope (faces -z and up), listed clockwise from outside/above.
                g.Quad(new Vector3(x0, y0, z0), new Vector3(x0, yr, zm), new Vector3(x1, yr, zm), new Vector3(x1, y0, z0), C(g, baseCol, 1f));
                // North slope.
                g.Quad(new Vector3(x1, y0, z1), new Vector3(x1, yr, zm), new Vector3(x0, yr, zm), new Vector3(x0, y0, z1), C(g, baseCol, 0.68f));
                // Gables (east and west triangles).
                float gx0 = b.X, gx1 = b.X + b.W;
                g.Tri(new Vector3(gx1, EaveHeight, b.Z), new Vector3(gx1, yr, zm), new Vector3(gx1, EaveHeight, b.Z + b.H), C(g, gable, 0.74f));
                g.Tri(new Vector3(gx0, EaveHeight, b.Z + b.H), new Vector3(gx0, yr, zm), new Vector3(gx0, EaveHeight, b.Z), C(g, gable, 0.68f));
                // Ridge beam.
                RidgeBeam(g, new Vector3(x0, yr, zm), new Vector3(x1, yr, zm), true, baseCol);
            }
            else
            {
                // Ridge runs north-south.
                float xm = b.X + b.W * 0.5f, yr = EaveHeight + rise;
                // West slope (faces -x).
                g.Quad(new Vector3(x0, y0, z1), new Vector3(xm, yr, z1), new Vector3(xm, yr, z0), new Vector3(x0, y0, z0), C(g, baseCol, 0.78f));
                // East slope (faces +x).
                g.Quad(new Vector3(x1, y0, z0), new Vector3(xm, yr, z0), new Vector3(xm, yr, z1), new Vector3(x1, y0, z1), C(g, baseCol, 0.9f));
                // Gables (south and north).
                float gz0 = b.Z, gz1 = b.Z + b.H;
                g.Tri(new Vector3(b.X, EaveHeight, gz0), new Vector3(xm, yr, gz0), new Vector3(b.X + b.W, EaveHeight, gz0), C(g, gable, 0.84f));
                g.Tri(new Vector3(b.X + b.W, EaveHeight, gz1), new Vector3(xm, yr, gz1), new Vector3(b.X, EaveHeight, gz1), C(g, gable, 0.6f));
                RidgeBeam(g, new Vector3(xm, yr, z0), new Vector3(xm, yr, z1), false, baseCol);
            }
            if (b.Kind == BuildingKind.Medic) MedicSign(g, b);
        }

        /// <summary>A white board with a red cross stands on the medic's ridge, so the place to wake up is easy to find.</summary>
        static void MedicSign(GeometryBuffer g, BuildingInfo b)
        {
            float cx = b.X + b.W * 0.5f, cz = b.Z + b.H * 0.5f;
            float y0 = EaveHeight + RidgeRise(b) - 0.05f, y1 = y0 + 0.62f;
            const float hw = 0.32f, t = 0.04f;
            Color white = new Color(0.93f, 0.92f, 0.88f);
            Color32 board = C(g, white, 1f), edge = C(g, white, 0.72f);
            Color32 red = C(g, new Color(0.8f, 0.13f, 0.12f), 1f);
            g.Quad(new Vector3(cx - hw, y0, cz - t), new Vector3(cx - hw, y1, cz - t), new Vector3(cx + hw, y1, cz - t), new Vector3(cx + hw, y0, cz - t), board, board, board, board);
            g.Quad(new Vector3(cx + hw, y0, cz + t), new Vector3(cx + hw, y1, cz + t), new Vector3(cx - hw, y1, cz + t), new Vector3(cx - hw, y0, cz + t), board, board, board, board);
            g.Quad(new Vector3(cx + hw, y0, cz - t), new Vector3(cx + hw, y1, cz - t), new Vector3(cx + hw, y1, cz + t), new Vector3(cx + hw, y0, cz + t), edge, edge, edge, edge);
            g.Quad(new Vector3(cx - hw, y0, cz + t), new Vector3(cx - hw, y1, cz + t), new Vector3(cx - hw, y1, cz - t), new Vector3(cx - hw, y0, cz - t), edge, edge, edge, edge);
            g.Quad(new Vector3(cx - hw, y1, cz - t), new Vector3(cx - hw, y1, cz + t), new Vector3(cx + hw, y1, cz + t), new Vector3(cx + hw, y1, cz - t), edge, edge, edge, edge);
            float ym = (y0 + y1) * 0.5f + 0.02f;
            const float arm = 0.2f, half = 0.065f;
            for (int s = 0; s < 2; s++)
            {
                bool south = s == 0;
                float z = south ? cz - t - 0.006f : cz + t + 0.006f;
                Plate(g, cx - half, cx + half, ym - arm, ym + arm, z, south, red);
                Plate(g, cx - arm, cx + arm, ym - half, ym + half, z, south, red);
            }
        }

        /// <summary>A flat rectangle facing south (-z) or north (+z).</summary>
        static void Plate(GeometryBuffer g, float x0, float x1, float y0, float y1, float z, bool south, Color32 col)
        {
            if (south) g.Quad(new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), col, col, col, col);
            else g.Quad(new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), new Vector3(x0, y0, z), col, col, col, col);
        }

        static void RidgeBeam(GeometryBuffer g, Vector3 a, Vector3 b, bool alongX, Color roof)
        {
            Color32 c = C(g, TilePalette.Scale(roof, g.Unshaded ? 1f : 0.75f), 1f);
            const float w = 0.08f, h = 0.08f;
            if (alongX)
            {
                g.Quad(new Vector3(a.x, a.y + h, a.z - w), new Vector3(a.x, a.y + h, a.z + w), new Vector3(b.x, b.y + h, b.z + w), new Vector3(b.x, b.y + h, b.z - w), c, c, c, c);
                g.Quad(new Vector3(a.x, a.y - 0.02f, a.z - w), new Vector3(a.x, a.y + h, a.z - w), new Vector3(b.x, b.y + h, b.z - w), new Vector3(b.x, b.y - 0.02f, b.z - w), c, c, c, c);
                g.Quad(new Vector3(b.x, b.y - 0.02f, b.z + w), new Vector3(b.x, b.y + h, b.z + w), new Vector3(a.x, a.y + h, a.z + w), new Vector3(a.x, a.y - 0.02f, a.z + w), c, c, c, c);
            }
            else
            {
                g.Quad(new Vector3(a.x - w, a.y + h, a.z), new Vector3(b.x - w, b.y + h, b.z), new Vector3(b.x + w, b.y + h, b.z), new Vector3(a.x + w, a.y + h, a.z), c, c, c, c);
                g.Quad(new Vector3(a.x + w, a.y - 0.02f, a.z), new Vector3(a.x + w, a.y + h, a.z), new Vector3(b.x + w, b.y + h, b.z), new Vector3(b.x + w, b.y - 0.02f, b.z), c, c, c, c);
                g.Quad(new Vector3(b.x - w, b.y - 0.02f, b.z), new Vector3(b.x - w, b.y + h, b.z), new Vector3(a.x - w, a.y + h, a.z), new Vector3(a.x - w, a.y - 0.02f, a.z), c, c, c, c);
            }
        }

        /// <summary>A colour darkened by k (face shading); exported templates keep the flat colour.</summary>
        static Color32 C(GeometryBuffer g, Color c, float k)
        {
            if (g.Unshaded) k = 1f;
            return new Color32((byte)Mathf.Clamp(c.r * k * 255f, 0f, 255f), (byte)Mathf.Clamp(c.g * k * 255f, 0f, 255f),
                (byte)Mathf.Clamp(c.b * k * 255f, 0f, 255f), 255);
        }

        public void Dispose()
        {
            for (int i = 0; i < _filters.Count; i++) Object.Destroy(_filters[i].sharedMesh);
            if (_go != null) Object.Destroy(_go);
        }
    }
}

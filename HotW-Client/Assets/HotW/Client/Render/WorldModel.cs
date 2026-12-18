using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// One world model: a block (a wall, a wall piece, a tree, a door...) or a whole building. Save a model file
    /// (FBX or OBJ) in Assets/HotW/Art/World and one of these is made or updated in
    /// Resources/HotW/WorldArt/Models, where the game loads it (see Editor/WorldArtTools.cs and the README).
    ///
    /// The model is baked into plain arrays, so the game never reads the model file itself. The settings at the
    /// top can be tuned in the inspector; re-importing the model keeps them.
    /// </summary>
    public sealed class WorldModel : ScriptableObject
    {
        public enum TurnMode
        {
            /// <summary>Natural props (trees, boulders, stumps, crates, rubble) get a random quarter turn; nothing else does.</summary>
            Auto,
            /// <summary>Always a random quarter turn (unless the block needs to face a particular way).</summary>
            Random,
            /// <summary>Never turned at random.</summary>
            Fixed
        }

        [Tooltip("The file name the model came from, which says what it is (see the README), e.g. tree, basewall_corner or building_house.")]
        public string Key = "";

        [Header("Placement")]
        [Tooltip("Multiplies the model's size. 1 model unit is meant to be 1 tile.")]
        public float Scale = 1f;
        [Tooltip("Moves the model, in tiles, after scaling.")]
        public Vector3 Offset;
        [Tooltip("Quarter turns clockwise (seen from above) for a model that was exported facing the wrong way.")]
        [Range(0, 3)]
        public int QuarterTurns;
        [Tooltip("Random quarter turns for variety. Walls, doors, beds and buildings always face the way they must.")]
        public TurnMode Turn = TurnMode.Auto;
        [Tooltip("Mirror the model east to west, for a model that came in back to front.")]
        public bool MirrorX;
        [Tooltip("Turn every face the other way, for a model that came in inside out (you see its far walls through the near ones).")]
        public bool FlipFaces;

        [Header("Shading")]
        [Tooltip("Shade the model with the game's fixed sun (sides darker than tops). Turn off if the lighting is painted into the texture or the vertex colours.")]
        public bool SunShading = true;

        [Header("Textures (found by name; see the README)")]
        public Texture2D Texture;
        [Tooltip("Optional <texture>_mask.png: red shows the owning faction's colour, green glows in the dark.")]
        public Texture2D Mask;

        [Header("Baked from the model file")]
        public Vector3 BoundsMin;
        public Vector3 BoundsMax;
        [HideInInspector] public Vector3[] Positions = new Vector3[0];
        [HideInInspector] public Vector3[] Normals = new Vector3[0];
        [HideInInspector] public Vector2[] Uvs = new Vector2[0];
        /// <summary>Vertex colours, or empty when the model has none.</summary>
        [HideInInspector] public Color32[] Colors = new Color32[0];
        [HideInInspector] public int[] Triangles = new int[0];

        /// <summary>
        /// The height of the model's top surface over a grid covering its bounds (model units, before Scale),
        /// so flames on a burning building sit on its roof.
        /// </summary>
        [HideInInspector] public float[] Heights = new float[0];
        [HideInInspector] public int HeightCols;
        [HideInInspector] public int HeightRows;
        public const float HeightCell = 0.25f;

        /// <summary>Top surface height at a point in model units (before Scale), or BoundsMax.y off the grid.</summary>
        public float HeightAt(float x, float z)
        {
            if (Heights == null || Heights.Length == 0 || HeightCols <= 0) return BoundsMax.y;
            int cx = Mathf.FloorToInt((x - BoundsMin.x) / HeightCell), cz = Mathf.FloorToInt((z - BoundsMin.z) / HeightCell);
            if (cx < 0 || cz < 0 || cx >= HeightCols || cz >= HeightRows) return BoundsMax.y;
            return Heights[cz * HeightCols + cx];
        }
    }
}

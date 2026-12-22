using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// A ground texture: save ground_grass.png (or any ground's name) in Assets/HotW/Art/World and one of these
    /// is made in Resources/HotW/WorldArt/Ground. ground_blend.png is special: it shapes the ragged edges where
    /// grounds meet. The settings can be tuned in the inspector; re-importing the texture keeps them.
    ///
    /// The same asset holds a wall surface (Resources/HotW/WorldArt/Surfaces): stonewall.png, the texture the
    /// faces of a wall the game shapes repeat across. Only Key, Texture and TilesAcross matter for those.
    /// </summary>
    public sealed class WorldGround : ScriptableObject
    {
        /// <summary>Texture pixels per tile when TilesAcross is 0.</summary>
        public const int DefaultPixelsPerTile = 32;

        [Tooltip("The ground's name (grass, dirt, sand, snow, ash, mud, blight, stone, woodfloor, water, road), or blend; for a wall surface, the wall's name (stonewall).")]
        public string Key = "";
        public Texture2D Texture;

        [Tooltip("How many tiles one copy of the texture covers. 0 means the texture's width divided by 32 pixels per tile.")]
        public float TilesAcross;
        [Tooltip("Where two grounds meet, the higher priority spills over the lower one.")]
        public int Priority;
        [Tooltip("Spill over lower-priority neighbours with a ragged edge. Off keeps straight edges along the tiles on every side: nothing spills over this ground either.")]
        public bool BlendEdges = true;

        public float Tiles
        {
            get
            {
                if (TilesAcross > 0f) return TilesAcross;
                return Texture != null ? Mathf.Max(1f, Texture.width / (float)DefaultPixelsPerTile) : 1f;
            }
        }
    }
}

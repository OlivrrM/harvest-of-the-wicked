using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// One billboarded SpriteRenderer per entity. Billboards rotate only around the vertical axis and are
    /// stretched by 1/cos(pitch) so they look upright through the 45 degree camera, like RotMG.
    /// Players also show their equipment: armour shifts the hue of the clothing (through the sprite set's
    /// clothing mask) and a hat is drawn as a child sprite at the head anchor of the current frame.
    /// </summary>
    public sealed class EntityViews
    {
        sealed class View
        {
            public GameObject Go;
            public Transform T;
            public SpriteRenderer Sr;
            public SpriteSet Set;
            public float Scale;
            /// <summary>Colour the sprites are multiplied by (biome tint for borrowed template art).</summary>
            public Color Base = Color.white;

            // Armour hue (players with a masked sprite set).
            public MaterialPropertyBlock Block;
            public Texture BlockTexture;
            public int Armour = -1;
            public float Hue;

            // Hat (players).
            public int Hat = -1;
            public Sprite[] HatSprites;
            public SpriteRenderer HatSr;
            public Transform HatT;
        }

        static readonly Color HitColor = new Color(1f, 0.38f, 0.38f);
        static readonly Color DeathColor = new Color(0.55f, 0.25f, 0.25f);
        /// <summary>How far hats sit in front of the head (towards the camera), in sprite units.</summary>
        const float HatDepth = 0.03f;

        static int _mainTexId = -1, _maskTexId, _hueId;

        readonly Transform _root;
        readonly Dictionary<int, View> _views = new Dictionary<int, View>();
        readonly List<int> _remove = new List<int>();

        public EntityViews(Transform parent)
        {
            GameObject go = new GameObject("Entities");
            _root = go.transform;
            _root.SetParent(parent, false);
            if (_mainTexId < 0)
            {
                _mainTexId = Shader.PropertyToID("_MainTex");
                _maskTexId = Shader.PropertyToID("_MaskTex");
                _hueId = Shader.PropertyToID("_Hue");
            }
        }

        public int Count { get { return _views.Count; } }

        public void Update(ClientWorld world, CameraRig rig, double now, bool localAttackHeld)
        {
            Quaternion rot = rig.BillboardRotation;
            float stretch = CameraRig.BillboardStretch;
            foreach (ClientEntity e in world.Entities.Values)
            {
                View v;
                if (!_views.TryGetValue(e.Id, out v))
                {
                    v = Create(e);
                    _views[e.Id] = v;
                }
                CharacterAnimator.Pose pose = CharacterAnimator.Pick(v.Set, e, now, rig.Yaw, e.IsLocal && localAttackHeld);
                Sprite s = v.Set.Get(pose.Row, pose.Direction, pose.Frame);
                if (v.Sr.sprite != s) v.Sr.sprite = s;

                float scale = v.Scale;
                float y = 0f;
                Color tint = v.Base;
                if (e.Dying)
                {
                    float t = (float)(now - e.DeathTime);
                    y = -t * 1.1f;
                    scale *= Mathf.Max(0.05f, 1f - t * 1.2f);
                    tint = DeathColor;
                }
                else if (now - e.LastHitTime < 0.1)
                {
                    tint = HitColor;
                }
                if (v.Sr.color != tint) v.Sr.color = tint;
                v.T.localPosition = new Vector3(e.X, y, e.Z);
                v.T.localRotation = rot;
                v.T.localScale = new Vector3(pose.Flip ? -scale : scale, scale * stretch, scale);

                if (e.IsPlayer)
                {
                    ApplyArmour(v, e, s);
                    ApplyHat(v, e, s, pose, tint);
                }
            }

            _remove.Clear();
            foreach (KeyValuePair<int, View> kv in _views)
                if (!world.Entities.ContainsKey(kv.Key)) _remove.Add(kv.Key);
            for (int i = 0; i < _remove.Count; i++)
            {
                View v = _views[_remove[i]];
                Object.Destroy(v.Go);
                _views.Remove(_remove[i]);
            }
        }

        /// <summary>Armour rotates the hue of the clothing pixels: each tier its own shift, varied per faction.</summary>
        static void ApplyArmour(View v, ClientEntity e, Sprite s)
        {
            if (v.Set.Mask == null || s == null) return;
            bool changed = false;
            if (v.Armour != e.Armour)
            {
                v.Armour = e.Armour;
                ItemDef a = Items.Get(e.Armour);
                v.Hue = a != null && a.Category == ItemCategory.Armour ? Balance.ArmourHue(e.Faction, a.Tier) : 0f;
                changed = true;
            }
            // The block also carries the sprite texture (a block replaces the renderer's own one in Unity 5).
            if (v.BlockTexture != s.texture)
            {
                v.BlockTexture = s.texture;
                changed = true;
            }
            if (!changed) return;
            if (v.Block == null) v.Block = new MaterialPropertyBlock();
            float rad = v.Hue * Mathf.Deg2Rad;
            v.Block.SetTexture(_mainTexId, s.texture);
            v.Block.SetTexture(_maskTexId, v.Set.Mask);
            v.Block.SetVector(_hueId, new Vector4(Mathf.Cos(rad), Mathf.Sin(rad), v.Hue != 0f ? 1f : 0f, 0f));
            v.Sr.SetPropertyBlock(v.Block);
        }

        /// <summary>The hat: a child sprite facing the same way as the body, placed at this frame's head anchor.</summary>
        void ApplyHat(View v, ClientEntity e, Sprite body, CharacterAnimator.Pose pose, Color tint)
        {
            if (v.Hat != e.Hat)
            {
                v.Hat = e.Hat;
                v.HatSprites = SpriteLibrary.Hat(e.Hat);
                if (v.HatSprites != null && v.HatSr == null)
                {
                    GameObject go = new GameObject("Hat");
                    v.HatT = go.transform;
                    v.HatT.SetParent(v.T, false);
                    v.HatSr = go.AddComponent<SpriteRenderer>();
                    v.HatSr.sharedMaterial = HotWMaterials.Sprite;
                    v.HatSr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    v.HatSr.receiveShadows = false;
                }
                if (v.HatSr != null) v.HatSr.enabled = v.HatSprites != null;
            }
            if (v.HatSprites == null || v.HatSr == null) return;
            Sprite hat = v.HatSprites[Mathf.Clamp(pose.Direction, 0, 3)];
            if (v.HatSr.sprite != hat) v.HatSr.sprite = hat;
            Vector2 anchor = v.Set.HeadAnchor(body);
            v.HatT.localPosition = new Vector3(anchor.x, anchor.y, -HatDepth);
            if (v.HatSr.color != tint) v.HatSr.color = tint;
        }

        View Create(ClientEntity e)
        {
            View v = new View();
            v.Go = new GameObject(e.DisplayName + " #" + e.Id);
            v.T = v.Go.transform;
            v.T.SetParent(_root, false);
            v.Sr = v.Go.AddComponent<SpriteRenderer>();
            v.Sr.sharedMaterial = HotWMaterials.Sprite;
            v.Sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.Sr.receiveShadows = false;
            v.Set = SpriteLibrary.For(e.Def, e.Faction, out v.Base);
            float typeScale = e.Def != null ? e.Def.SpriteScale : 1f;
            v.Scale = Mathf.Max(0.05f, v.Set.Scale * typeScale);
            return v;
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            _views.Clear();
        }
    }
}

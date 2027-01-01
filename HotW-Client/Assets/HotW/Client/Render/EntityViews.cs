using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// One billboarded SpriteRenderer per entity. Billboards rotate only around the vertical axis and are
    /// stretched by 1/cos(pitch) so they look upright through the 45 degree camera, like RotMG.
    /// Hat sprites follow the head anchor of each pose. Armour colours are parked for now.
    /// The Wicked always use black cloth, including the extended action atlas.
    /// In water (TileMap.Wading) players sink to the lower quarter of their robes. Other figures sink halfway
    /// (the water writes depth, so whatever goes below the ground is simply not drawn), as in RotMG.
    /// </summary>
    public sealed class EntityViews
    {
        sealed class View
        {
            public GameObject Go;
            public Transform T;
            public SpriteRenderer Sr;
            public LarvaView Larva;
            public SpriteSet Set;
            public float Scale;
            public double Arrival;
            public Vector3 LastPosition;
            /// <summary>Colour the sprites are multiplied by (biome tint for borrowed template art).</summary>
            public Color Base = Color.white;

            // Armour (players with a masked sprite set).
            public MaterialPropertyBlock Block;
            public Texture BlockTexture;
            public int Armour = -1;
            /// <summary>The set drawn while no armour is worn (white-clothing art), or null.</summary>
            public SpriteSet Unarmoured;
            /// <summary>No armour is worn.</summary>
            public bool Bare = true;
            /// <summary>Hue shift in degrees for art without an unarmoured set.</summary>
            public float Hue;
            /// <summary>Colour the white clothing is multiplied by (rgb) and whether it is (a).</summary>
            public Vector4 Dye = new Vector4(1f, 1f, 1f, 0f);

            // Hat (players).
            public Vector2 Head;
            public double RaisedAt, NextIdle, StoppedAt;
            public int PalmPose = -1;
            public int Hat = -1;
            public Sprite[] HatSprites;
            public SpriteRenderer HatSr;
            public Transform HatT;
            public CharacterAnimator.Pose Pose;
        }

        static readonly Color HitColor = new Color(1f, 0.38f, 0.38f);
        /// <summary>How far hats sit in front of the head (towards the camera), in sprite units.</summary>
        static readonly bool ArmourColours = false;
        const float HatDepth = 0.03f;
        /// <summary>How much of a wading figure's height (pivot to the top of its head) is under the water.</summary>
        const float WadeDepth = 0.5f;

        static int _mainTexId = -1, _maskTexId, _hueId, _dyeId;

        readonly Transform _root;
        float _opacity=1f;
        public void SetOpacity(float opacity)
        {
            _opacity=opacity;
            bool visible=opacity>0f;
            if (_root.gameObject.activeSelf != visible) _root.gameObject.SetActive(visible);
        }
        Mesh _remains, _satchel, _timber;
        Material _escaped;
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
                _dyeId = Shader.PropertyToID("_Dye");
            }
        }

        public void LarvaContact(EffectBatch batch,ClientEntity e,TileMap map,float opacity)
        {
            View v;
            if(_views.TryGetValue(e.Id,out v) && v.Larva!=null)
                v.Larva.GroundContact(batch,e,map,opacity);
        }

        // Map the pointer through the same posed sprite, flip, camera and
        // vertical stretch that drew it. Pad the silhouette by a few pixels.
        public bool UnderPointer(ClientEntity e,Camera cam,Vector2 mouse,out float score)
        {
            score=float.MaxValue;
            View v;
            if(!_views.TryGetValue(e.Id,out v) || v.Sr==null || v.Sr.sprite==null) return false;
            if(v.Larva!=null)return v.Larva.Hover(cam,mouse,out score);
            return OnSprite(v.Sr,cam,mouse,out score);
        }

        internal static bool OnSprite(SpriteRenderer sr,Camera cam,Vector2 mouse,out float score)
        {
            score=float.MaxValue;
            Sprite frame=sr.sprite;
            Bounds bounds=frame.bounds;
            Vector3 a=cam.WorldToScreenPoint(sr.transform.TransformPoint(bounds.min));
            Vector3 b=cam.WorldToScreenPoint(sr.transform.TransformPoint(bounds.max));
            if(a.z<0 || Mathf.Abs(b.x-a.x)<1 || b.y-a.y<1) return false;
            float u=(mouse.x-a.x)/(b.x-a.x), h=(mouse.y-a.y)/(b.y-a.y);
            float px=5/Mathf.Abs(b.x-a.x), py=5/(b.y-a.y);
            if(u< -px || u>1+px || h< -py || h>1+py) return false;
            score=(mouse-new Vector2((a.x+b.x)*.5f,(a.y+b.y)*.5f)).sqrMagnitude;
            return CreatureMotion.Contains(frame,u,h,px,py);
        }

        public int Count { get { return _views.Count; } }

        public void Update(ClientWorld world, CameraRig rig, double now, bool localAttackHeld)
        {
            Quaternion rot = rig.BillboardRotation;
            foreach (ClientEntity e in world.Entities.Values)
            {
                View v;
                if (!_views.TryGetValue(e.Id, out v))
                {
                    v = Create(e);
                    _views[e.Id] = v;
                }
                if (v.Go.activeSelf == e.Dying) v.Go.SetActive(!e.Dying);
                if (e.Dying) continue;
                if (e.TypeId == EntityTypes.LostCube)
                {
                    float t = Mathf.Clamp01((float)(now-v.Arrival)/1.05f);
                    Vector3 pos = new Vector3(e.X,.36f+6*(1-t*t),e.Z);
                    Vector3 move=pos-v.LastPosition;
                    if(move.sqrMagnitude<1f)
                        v.T.Rotate(new Vector3(move.z*140,0,-move.x*140),Space.World);
                    if(t<1)v.T.localRotation=Quaternion.Euler(360*t,25*t,180*t);
                    v.LastPosition=pos;
                    v.T.localPosition=pos;
                    continue;
                }
                if (v.Sr == null)
                {
                    // World drops sit on the ground and keep their orientation as the camera rotates.
                    v.T.localPosition = new Vector3(e.X, 0f, e.Z);
                    continue;
                }
                if(v.Larva!=null)
                {
                    Color skin=now-e.LastHitTime<.1 ? HitColor : v.Base;
                    skin.a*=_opacity;
                    v.Larva.Draw(e,rig,(float)now,world.Map.Wading(e.X,e.Z)?-.26f:0f,_opacity,skin);
                    continue;
                }
                CharacterAnimator.Pose pose = CharacterAnimator.Pick(v.Set, e, now, rig.Yaw, e.IsLocal && localAttackHeld);
                if (pose.Row == SpriteSet.RowCast && pose.Frame == 0 &&
                    (v.Pose.Row != SpriteSet.RowCast || v.Pose.Frame != 0)) v.RaisedAt = now;
                v.Pose = pose;
                bool armourChanged = e.IsPlayer && UpdateArmour(v, e);
                // Same layout, so the pose picks the same cell from whichever sheet is drawn.
                SpriteSet frames = v.Bare && v.Unarmoured != null ? v.Unarmoured : v.Set;
                // Unfinished factions retain their own placeholder body and colours.
                if (pose.Row == SpriteSet.RowFirearm && e.Def != null && frames.name.StartsWith("Placeholder "))
                {
                    int gun = WickedMotion.Firearm(e.IsPlayer ? e.WeaponId : e.Def.Weapon);
                    if (gun != WickedMotion.Pistol)
                        frames = PlaceholderArt.Get(e.Def.SpriteKey, e.Faction, frames.Directional, gun);
                }
                Sprite s = frames.Get(pose.Row, pose.Direction, pose.Frame);
                bool creature = frames.Key == "ditch_heron" || frames.Key == "maggot" || frames.Key == "rat";
                Sprite drawn = creature || e.TypeId == EntityTypes.StrayDog ? CreatureMotion.Sample(e, now, frames) ?? s : s;
                if (creature && e.Warning != null)
                    pose.Flip = CharacterAnimator.FacesScreenLeft(MathUtil.DequantizeAngle(e.Warning.Angle), rig.Yaw);
                else if ((frames.Key == "rat" && now - e.SwingAt < MeleeSim.SwingDuration(e.Cooldown)) ||
                         (frames.Key == "ditch_heron" && CreatureMotion.Striking(e,now)))
                    pose.Flip = CharacterAnimator.FacesScreenLeft(e.ActionAngle, rig.Yaw);
                if (e.IsPlayer)
                {
                    v.Head = v.Set.HeadAnchorAt(frames.CellOf(s));
                    if (e.IsWickedPlayer && v.Bare)
                        drawn = WickedMotion.Sample(e, pose, frames, now, v.RaisedAt, ref v.NextIdle, ref v.Head, out v.PalmPose) ?? s;
                }
                if (EntityTypes.IsResident(e.TypeId))
                {
                    // Firing events arrive before the interpolated facing catches up.
                    float facing = e.LastAction == EntityActionType.Fire && now - e.ShotAt < ResidentMotion.ShotPoseTime
                        ? e.ActionAngle : e.Facing;
                    // Residents always mirror the side profile, including the shop carry loops.
                    pose.Flip = CharacterAnimator.FacesScreenLeft(facing, rig.Yaw);
                    drawn = ResidentMotion.Sample(e, now, ref v.StoppedAt) ?? s;
                }
                if (v.Sr.sprite != drawn) v.Sr.sprite = drawn;

                // A wind-up compresses only the attacker, regardless of draw order.
                float stretch = CameraRig.BillboardStretch;
                if (e.Warning != null && frames.Key != "maggot" && e.Warning.Action != EntityActionType.MeleeWindup)
                {
                    float wind = Mathf.Clamp01((float)(now - e.WarningStart) / e.Warning.Param);
                    float dip = e.Warning.Action == EntityActionType.Lunge ? .2f : .1f;
                    stretch *= 1f - dip * Mathf.Min(1f, Mathf.Floor(wind * 6) * .33f);
                }
                float scale = v.Scale;
                float y = -Sunk(v, e, world.Map, frames, s) * scale * stretch;
                if (frames.Key == "ditch_heron" && e.Warning != null && e.Warning.Action == EntityActionType.MeleeWindup)
                {
                    float t = Mathf.Clamp01((float)(now - e.WarningStart) / e.Warning.Param);
                    y += .64f * Mathf.Sin(Mathf.PI * (.07f + .86f * t));
                }
                Color tint = v.Base;
                if (now - e.LastHitTime < 0.1)
                {
                    tint = HitColor;
                }
                // Remote observers lose the entity entirely. Keep a faint silhouette for its owner.
                float opacity = _opacity * (e.VanishedUntil > now ? .43f : 1f);
                Material spriteMaterial = opacity < 1f ? HotWMaterials.FadingSprite : HotWMaterials.Sprite;
                if (v.Sr.sharedMaterial != spriteMaterial) v.Sr.sharedMaterial = spriteMaterial;
                tint.a *= opacity;
                if (v.Sr.color != tint) v.Sr.color = tint;
                v.T.localPosition = new Vector3(e.X, y, e.Z);
                v.T.localRotation = rot;
                v.T.localScale = new Vector3(pose.Flip ? -scale : scale, scale * stretch, scale);

                if (e.IsPlayer)
                {
                    ApplyArmour(v, drawn, armourChanged);
                    ApplyHat(v, e, pose, tint);
                    if (v.HatSr != null && v.HatSr.sharedMaterial != spriteMaterial) v.HatSr.sharedMaterial = spriteMaterial;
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

        /// <summary>
        /// How far below the ground a sprite is drawn, in its own units: while wading, WadeDepth of its figure's
        /// height (the head anchor where the set has them, else most of the sprite's height), else nothing. It snaps
        /// in and out at the waterline: eased, a figure leaving the water looked sunk into the land.
        /// </summary>
        static float Sunk(View v, ClientEntity e, TileMap map, SpriteSet frames, Sprite s)
        {
            if (map == null || s == null || !map.Wading(e.X, e.Z)) return 0f;
            float figure = v.Set.HeadAnchors != null && v.Set.HeadAnchors.Length > 0
                ? (e.IsPlayer ? v.Head.y : v.Set.HeadAnchorAt(frames.CellOf(s)).y)
                : s.bounds.max.y * 0.85f;
            return (e.IsPlayer ? .25f : WadeDepth) * Mathf.Max(0f, figure);
        }

        /// <summary>
        /// Works out how worn armour looks when it changes; true if it did. Each tier has its own colour, varied per
        /// faction: a dye for white-clothing art (Balance.ArmourDye), otherwise a hue shift (Balance.ArmourHue).
        /// </summary>
        static bool UpdateArmour(View v, ClientEntity e)
        {
            if (v.Armour == e.Armour) return false;
            v.Armour = e.Armour;
            ItemDef a = Items.Get(e.Armour);
            int tier = ArmourColours && a != null && a.Category == ItemCategory.Armour ? Mathf.Max(1, a.Tier) : 0;
            v.Bare = tier == 0;
            v.Hue = 0f;
            v.Dye = new Vector4(1f, 1f, 1f, 0f);
            if (tier > 0 && v.Unarmoured != null)
            {
                Color c = TilePalette.FromHex(Balance.ArmourDye(e.Faction, tier));
                v.Dye = new Vector4(c.r, c.g, c.b, 1f);
            }
            else if (tier > 0)
            {
                v.Hue = Balance.ArmourHue(e.Faction, tier);
            }
            return true;
        }

        /// <summary>Hands the clothing mask and the armour's colour to the sprite shader.</summary>
        static void ApplyArmour(View v, Sprite s, bool changed)
        {
            if (v.Set.Mask == null || s == null) return;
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
            v.Block.SetVector(_dyeId, v.Dye);
            v.Sr.SetPropertyBlock(v.Block);
        }

        /// <summary>
        /// The hat: a child sprite facing the same way as the body, placed at this frame's head anchor. Anchors come
        /// from the main set's mask, found by cell, whichever of the two sheets (frames) the body was drawn from.
        /// </summary>
        void ApplyHat(View v, ClientEntity e, CharacterAnimator.Pose pose, Color tint)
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
            Vector2 anchor = v.Head;
            v.HatT.localPosition = new Vector3(anchor.x, anchor.y, -HatDepth);
            if (v.HatSr.color != tint) v.HatSr.color = tint;
        }

        public void DrawHandMagic(EffectBatch batch, ClientEntity e, float progress)
        {
            View v;
            if (!_views.TryGetValue(e.Id, out v) || v.PalmPose < 0 || v.Pose.Row != SpriteSet.RowCast || v.Pose.Frame != 0) return;
            for (int i = 0; i < 2; i++)
            {
                Vector2 hand;
                if (!WickedMotion.Palm(v.PalmPose, i, out hand)) return;
                Vector3 p = v.T.TransformPoint(new Vector3(hand.x / 64f, hand.y / 64f, 0f)) - batch.CameraForward * 0.12f;
                float t = Time.time * 1.7f + i * 0.5f;
                float size = 0.35f + 0.16f * progress + 0.05f * Mathf.Sin(t * 7f);
                batch.Billboard(p, size, EffectBatch.CellGlow, new Color32(255, 5, 18, 166), EffectBatch.Additive);
                for (int k = 0; k < 3; k++)
                {
                    // Pull sparks into each palm from opposite directions as the charge builds.
                    float f = Mathf.Repeat(t + k / 3f, 1f);
                    float angle = (i == 0 ? 1f : -1f) * (t + k / 3f) * Mathf.PI * 2f;
                    float radius = (0.19f - 0.04f * progress) * (1f - f);
                    Vector3 spark = p + radius * (batch.CameraRight * Mathf.Cos(angle) + batch.CameraUp * Mathf.Sin(angle));
                    batch.Billboard(spark, 0.065f * Mathf.Sin(f * Mathf.PI), EffectBatch.CellDot, new Color32(255, 41, 56, 240), EffectBatch.Additive);
                }
            }
        }

        View Create(ClientEntity e)
        {
            View v = new View();
            v.Go = new GameObject(e.DisplayName + " #" + e.Id);
            v.T = v.Go.transform;
            v.T.SetParent(_root, false);
            if (e.TypeId == EntityTypes.LostCube)
            {
                GameObject body=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(v.T,false);
                body.transform.localScale=Vector3.one*.68f;
                if(_escaped==null)_escaped=new Material(Resources.Load<Shader>("HotW/Arcade/LostCube"));
                body.GetComponent<Renderer>().sharedMaterial=_escaped;
                v.Arrival=Time.time;
                return v;
            }
            if (e.TypeId == EntityTypes.Timber)
            {
                if (_timber == null) _timber = WorldProp.Bake("yard_drop");
                if (_timber != null)
                {
                    WorldProp.Attach(v.T, _timber);
                    v.T.localRotation = Quaternion.Euler(0, (e.Id*97)%360, 0);
                    return v;
                }
            }
            if (e.TypeId == EntityTypes.LootBag)
            {
                if (_satchel == null) _satchel = WorldProp.Bake("carry_satchel");
                if (_satchel != null)
                {
                    WorldProp.Attach(v.T, _satchel);
                    v.T.localRotation = Quaternion.Euler(0, 19 + e.Id % 23, 0);
                    return v;
                }
            }
            if (e.TypeId == EntityTypes.Corpse)
            {
                if (_remains == null) _remains = WorldProp.Bake("hush_remains");
                if (_remains != null)
                {
                    WorldProp.Attach(v.T, _remains);
                    v.T.localRotation = Quaternion.Euler(0, (e.Id * 137) % 360, 0);
                    return v;
                }
            }
            v.Sr = v.Go.AddComponent<SpriteRenderer>();
            v.Sr.sharedMaterial = HotWMaterials.Sprite;
            v.Sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.Sr.receiveShadows = false;
            if(e.TypeId==EntityTypes.WashedLarvae) v.Larva=new LarvaView(v.Sr);
            v.Set = SpriteLibrary.For(e.Def, e.Faction, out v.Base);
            if (e.IsPlayer) v.Unarmoured = SpriteLibrary.Unarmoured(v.Set);
            float typeScale = e.Def != null ? e.Def.SpriteScale : 1f;
            v.Scale = Mathf.Max(0.05f, v.Set.Scale * typeScale);
            return v;
        }

        public void Dispose()
        {
            if (_escaped != null) Object.Destroy(_escaped);
            if (_remains != null) Object.Destroy(_remains);
            if (_satchel != null) Object.Destroy(_satchel);
            if (_timber != null) Object.Destroy(_timber);
            if (_root != null) Object.Destroy(_root.gameObject);
            _views.Clear();
        }
    }
}

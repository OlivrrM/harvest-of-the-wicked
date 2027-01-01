using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    /// <summary>One tick of player (or AI) intent. Values are quantized so client and server simulate identically.</summary>
    public struct PlayerInput
    {
        public const byte Primary = 1;
        public const byte Secondary = 2;
        /// <summary>Pistol whip with a firearm.</summary>
        public const byte Whip = 4;
        public const byte ButtonMask = 7;

        // Pointer distance in 1/64 tiles. Zero means directional input (controller).
        public byte AimDistance;
        public uint Seq;
        public sbyte MoveX;
        public sbyte MoveZ;
        public ushort Aim;
        public byte Buttons;

        public bool HasPrimary { get { return (Buttons & Primary) != 0; } }
        public bool HasSecondary { get { return (Buttons & Secondary) != 0; } }
        public bool HasWhip { get { return (Buttons & Whip) != 0; } }
        public bool HasMove { get { return MoveX != 0 || MoveZ != 0; } }

        public static PlayerInput Make(uint seq, float moveX, float moveZ, float aimAngle, bool primary, bool secondary)
        {
            return Make(seq, moveX, moveZ, aimAngle, primary, secondary, false);
        }

        public static PlayerInput Make(uint seq, float moveX, float moveZ, float aimAngle, bool primary, bool secondary, bool whip)
        {
            PlayerInput i = new PlayerInput();
            i.Seq = seq;
            i.MoveX = MathUtil.QuantizeAxis(moveX);
            i.MoveZ = MathUtil.QuantizeAxis(moveZ);
            i.Aim = MathUtil.QuantizeAngle(aimAngle);
            i.Buttons = (byte)((primary ? (int)Primary : 0) | (secondary ? (int)Secondary : 0) | (whip ? (int)Whip : 0));
            return i;
        }

        public void Write(PacketWriter w)
        {
            w.WriteUInt(Seq);
            w.WriteSByte(MoveX);
            w.WriteSByte(MoveZ);
            w.WriteUShort(Aim);
            w.WriteByte(Buttons);
            if ((Buttons & Primary) != 0) w.WriteByte(AimDistance);
        }

        public static PlayerInput Read(PacketReader r)
        {
            PlayerInput i = new PlayerInput();
            i.Seq = r.ReadUInt();
            i.MoveX = r.ReadSByte();
            i.MoveZ = r.ReadSByte();
            i.Aim = r.ReadUShort();
            i.Buttons = (byte)(r.ReadByte() & ButtonMask);
            if ((i.Buttons & Primary) != 0) i.AimDistance = r.ReadByte();
            return i;
        }
    }

    /// <summary>Everything about a combatant that the shared step function needs to advance it.</summary>
    public struct PlayerSimState
    {
        public const byte FlagMoving = 1;
        public const byte FlagAiming = 2;
        public const byte FlagCasting = 4;
        public const byte FlagDashing = 8;
        public const byte FlagStunned = 16;

        public float X, Z;
        public float Facing;
        public float AttackCooldown;
        public float DashCooldown;
        public float DashTime;
        public float DashAngle;
        public float CastProgress;
        public ushort ShotSeq;
        public byte Flags;
        /// <summary>Invocation left to spend (orbs).</summary>
        public float Mana;
        /// <summary>Seconds until Invocation starts regenerating.</summary>
        public float ManaWait;
        /// <summary>Finesse left to spend (melee dashes).</summary>
        public float Finesse;
        /// <summary>How well aimed the firearm is, 0 (widest arc) to 1 (narrowest).</summary>
        public float Focus;
        /// <summary>Seconds of stun left: a stunned combatant can neither move nor attack.</summary>
        public float Stun;
        public float ReloadLeft, ReloadTotal;
        public float HitSlow, PushX, PushZ;
        /// <summary>Right click has been held since the last dash: a player must release it before dashing again.</summary>
        public bool DashLatch;
        // Weapon owed a return stroke while primary stays down. Replayed with unacknowledged inputs.
        public ushort BackhandWeapon;
        /// <summary>Seconds left of the slow Finesse recovery after a dash.</summary>
        public float FinesseWait;

        public bool IsDashing { get { return DashTime > 0f; } }

        public void Write(PacketWriter w)
        {
            w.WriteFloat(X);
            w.WriteFloat(Z);
            w.WriteUShort(MathUtil.QuantizeAngle(Facing));
            w.WriteFloat(AttackCooldown);
            w.WriteFloat(DashCooldown);
            w.WriteFloat(DashTime);
            w.WriteUShort(MathUtil.QuantizeAngle(DashAngle));
            w.WriteFloat(CastProgress);
            w.WriteUShort(ShotSeq);
            w.WriteByte(Flags);
            w.WriteFloat(Mana);
            w.WriteFloat(ManaWait);
            w.WriteFloat(Finesse);
            w.WriteFloat(Focus);
            w.WriteFloat(Stun);
            w.WriteFloat(PushZ);
            w.WriteFloat(PushX);
            w.WriteFloat(HitSlow);
            w.WriteFloat(ReloadTotal);
            w.WriteFloat(ReloadLeft);
            w.WriteByte((byte)(DashLatch ? 1 : 0));
            w.WriteUShort(BackhandWeapon);
            w.WriteFloat(FinesseWait);
        }

        public static PlayerSimState Read(PacketReader r)
        {
            PlayerSimState s = new PlayerSimState();
            s.X = r.ReadFiniteFloat();
            s.Z = r.ReadFiniteFloat();
            s.Facing = MathUtil.DequantizeAngle(r.ReadUShort());
            s.AttackCooldown = r.ReadFiniteFloat();
            s.DashCooldown = r.ReadFiniteFloat();
            s.DashTime = r.ReadFiniteFloat();
            s.DashAngle = MathUtil.DequantizeAngle(r.ReadUShort());
            s.CastProgress = r.ReadFiniteFloat();
            s.ShotSeq = r.ReadUShort();
            s.Flags = r.ReadByte();
            s.Mana = r.ReadFiniteFloat();
            s.ManaWait = r.ReadFiniteFloat();
            s.Finesse = r.ReadFiniteFloat();
            s.Focus = r.ReadFiniteFloat();
            s.Stun = r.ReadFiniteFloat();
            s.PushZ = r.ReadFiniteFloat();
            s.PushX = r.ReadFiniteFloat();
            s.HitSlow = r.ReadFiniteFloat();
            s.ReloadTotal = r.ReadFiniteFloat();
            s.ReloadLeft = r.ReadFiniteFloat();
            s.DashLatch = r.ReadByte() != 0;
            s.BackhandWeapon = r.ReadUShort();
            s.FinesseWait = r.ReadFiniteFloat();
            return s;
        }
    }

    public sealed class SimContext
    {
        public TileMap Map;
        public int Faction;
        /// <summary>Equipped weapon, or null when unarmed.</summary>
        public ItemDef Weapon;
        public float MoveSpeed = Balance.PlayerSpeed;
        public float Radius = Balance.PlayerRadius;
        /// <summary>Firearms only fire while this is true.</summary>
        public bool HasAmmo = true;
        public bool CanAttack = true;
        /// <summary>Players spend Invocation and Finesse and have a shot arc; NPCs do not.</summary>
        public bool UsesResources;
        public float ManaMax;
        public float FinesseMax;
        /// <summary>Total Precision (narrows the shot arc).</summary>
        public int Precision;
        public int Haste;
        public int Quickness;
        /// <summary>Seed for the shot arc (the entity id), shared by client and server.</summary>
        public int Seed;
    }

    public enum SimEventType : byte
    {
        None = 0,
        MeleeSwing = 1,
        Fire = 2,
        OrbBolt = 3,
        CastRelease = 4,
        DashStart = 5,
        DashEnd = 6,
        PistolWhip = 7,
        Backhand = 8
    }

    public struct SimEvent
    {
        public SimEventType Type;
        public float Angle;
        public ushort ShotSeq;
        public float X, Z;
    }

    /// <summary>
    /// The single step function for every combatant. The client runs it for prediction, the server runs it
    /// authoritatively for players and, driven by AI-generated input, for every NPC. This is what makes the
    /// three weapon types behave identically for players and enemies.
    /// </summary>
    public static class PlayerSim
    {
        public static void Step(ref PlayerSimState s, PlayerInput input, SimContext ctx, float dt, List<SimEvent> events)
        {
            float aim = MathUtil.DequantizeAngle(input.Aim);
            float mx = MathUtil.DequantizeAxis(input.MoveX);
            float mz = MathUtil.DequantizeAxis(input.MoveZ);
            float ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (ml > 1f)
            {
                mx /= ml;
                mz /= ml;
                ml = 1f;
            }
            bool moving = ml > 0.05f;

            s.AttackCooldown = Math.Max(0f, s.AttackCooldown - dt);
            s.DashCooldown = Math.Max(0f, s.DashCooldown - dt);
            s.Flags = 0;
            if (!input.HasSecondary) s.DashLatch = false;
            if (!input.HasPrimary || s.Stun > 0f || !ctx.CanAttack || ctx.Weapon == null ||
                ctx.Weapon.Id != s.BackhandWeapon) s.BackhandWeapon = 0;

            // Impulses move through the same wall and doorway collision as walking, even during a stun.
            float speed = ctx.MoveSpeed;
            if (s.HitSlow > 0f && dt > 0f)
            {
                float step = Math.Min(dt, s.HitSlow);
                // Include the first tick and only the affected fraction of the last one.
                speed *= 1f - Balance.HitSlowFraction * Balance.SlowTaken(ctx.Quickness) * (step / dt);
                Collision.Move(ctx.Map, ref s.X, ref s.Z, s.PushX * step, s.PushZ * step, ctx.Radius, ctx.Faction);
                float decay = Math.Max(0, 1f - 9f * step);
                s.PushX *= decay;
                s.PushZ *= decay;
                s.HitSlow = Math.Max(0, s.HitSlow - dt);
            }

            if (s.Stun > 0f)
            {
                // Stunned: nothing happens but recovery.
                s.Stun = Math.Max(0f, s.Stun - dt);
                s.Flags |= PlayerSimState.FlagStunned;
                s.DashTime = 0f;
                s.CastProgress = 0f;
                LoseFocus(ref s, dt);
                Regenerate(ref s, ctx, false, dt);
                return;
            }

            if (s.DashTime > 0f)
            {
                DashStep(ref s, ctx, dt, events);
                Regenerate(ref s, ctx, false, dt);
                return;
            }

            bool secondary = input.HasSecondary && (ctx.Weapon == null ||
                ctx.Weapon.Weapon != WeaponType.Melee || ctx.Weapon.CanDash);
            bool attacking = input.HasPrimary || secondary || input.HasWhip;
            if (attacking) s.Facing = aim;
            else if (moving) s.Facing = (float)Math.Atan2(mz, mx);

            // Only the server clock can finish a reload, even when inputs arrive in a burst.
            if (s.ReloadLeft > 0f) speed *= Balance.ReloadMoveScale(ctx.Precision);
            ItemDef w = ctx.CanAttack && s.ReloadLeft <= 0f ? ctx.Weapon : null;
            bool casting = false, swinging = false;
            bool usesFocus = false;

            if (w != null && w.IsWeapon)
            {
                switch (w.Weapon)
                {
                    case WeaponType.Melee:
                    {
                        float dashCost = Balance.DashCost(w.Tier);
                        // Players press right click once per dash; holding it does not repeat (NPC AI is exempt).
                        bool dashPressed = input.HasSecondary && !(ctx.UsesResources && s.DashLatch);
                        if (dashPressed && w.CanDash && s.DashCooldown <= 0f && (!ctx.UsesResources || s.Finesse >= dashCost))
                        {
                            if (ctx.UsesResources)
                            {
                                s.Finesse -= dashCost;
                                s.DashLatch = true;
                                s.FinesseWait = Balance.FinesseDashRecovery;
                            }
                            s.BackhandWeapon = 0;
                            s.DashTime = Balance.DashDuration;
                            s.DashAngle = aim;
                            s.DashCooldown = Balance.DashCooldownFor(w.Cooldown);
                            s.Facing = aim;
                            s.CastProgress = 0f;
                            Emit(events, SimEventType.DashStart, aim, s);
                            DashStep(ref s, ctx, dt, events);
                            Regenerate(ref s, ctx, false, dt);
                            return;
                        }
                        swinging = input.HasPrimary;
                        if (input.HasPrimary && s.AttackCooldown <= 0f)
                        {
                            s.AttackCooldown = Balance.AttackCooldown(w, ctx.Haste);
                            bool chopping = w.IsTool && MeleeSim.TreeTarget(ctx.Map,s.X,s.Z,aim,w.Range) >= 0;
                            bool alternate = !chopping && ctx.UsesResources && w.Style == MeleeStyle.Swing;
                            bool backhand = alternate && s.BackhandWeapon != 0;
                            s.BackhandWeapon = alternate && !backhand ? w.Id : (ushort)0;
                            Emit(events, backhand ? SimEventType.Backhand : SimEventType.MeleeSwing, aim, s);
                        }
                        break;
                    }

                    case WeaponType.Firearm:
                    {
                        bool aiming = input.HasSecondary;
                        if (aiming)
                        {
                            speed *= Balance.ScopeSpeedMultiplier;
                            s.Flags |= PlayerSimState.FlagAiming;
                        }
                        if (ctx.UsesResources)
                        {
                            usesFocus = true;
                            if (aiming)
                            {
                                int surplus = Balance.PrecisionSurplus(ctx.Precision, w.Tier);
                                float rate = 1f / Math.Max(0.05f, Balance.GunFocusTime(w.GunClass, surplus));
                                if (!moving) rate *= Balance.StillFocusMultiplier;
                                s.Focus = Math.Min(1f, s.Focus + rate * dt);
                            }
                            else
                            {
                                LoseFocus(ref s, dt);
                            }
                            // Apply before firing, including the first walking tick and a shot on scope release.
                            if (moving) s.Focus = Math.Min(s.Focus, Balance.WalkingFocusLimit);
                        }
                        // Out of ammunition, left click becomes a pistol whip.
                        bool whip = input.HasWhip || (input.HasPrimary && !ctx.HasAmmo && w.Ammo != AmmoType.None);
                        if (whip)
                        {
                            if (s.AttackCooldown <= 0f)
                            {
                                s.AttackCooldown = Balance.WhipCooldown;
                                Emit(events, SimEventType.PistolWhip, aim, s);
                            }
                        }
                        else if (input.HasPrimary && s.AttackCooldown <= 0f && ctx.HasAmmo)
                        {
                            s.AttackCooldown = Balance.AttackCooldown(w, ctx.Haste);
                            s.ShotSeq++;
                            float shot = aim;
                            if (ctx.UsesResources)
                            {
                                // Shots fly somewhere within the current arc; aiming narrows it.
                                int surplus = Balance.PrecisionSurplus(ctx.Precision, w.Tier);
                                float arc = Balance.GunArc(w.GunClass, surplus, s.Focus) * MathUtil.Deg2Rad;
                                shot += Balance.ShotSpread(ctx.Seed, s.ShotSeq) * arc;
                                s.Focus = Math.Max(0f, s.Focus - Balance.GunRecoil(w.GunClass));
                            }
                            Emit(events, SimEventType.Fire, shot, s);
                        }
                        break;
                    }

                    case WeaponType.Orb:
                    {
                        float castTime = Balance.CastDuration(w, ctx.Haste);
                        float castCost = Balance.OrbCastCost(w.Tier), boltCost = Balance.OrbBoltCost(w.Tier);
                        bool canCast = w.CanChargeOrb && (!ctx.UsesResources || s.Mana >= castCost);
                        if (input.HasSecondary && !moving && canCast)
                        {
                            casting = true;
                            s.Flags |= PlayerSimState.FlagCasting;
                            s.ManaWait = Balance.ManaRegenDelay;
                            s.CastProgress += dt / castTime;
                            if (s.CastProgress >= 1f)
                            {
                                s.CastProgress = 0f;
                                if (ctx.UsesResources) s.Mana -= castCost;
                                s.ShotSeq++;
                                Emit(events, SimEventType.CastRelease, aim, s);
                            }
                        }
                        else if (moving || !w.CanChargeOrb)
                        {
                            // Moving or equipping a starter orb cancels a charge immediately.
                            s.CastProgress = 0f;
                        }
                        else
                        {
                            s.CastProgress = Math.Max(0f, s.CastProgress - dt * Balance.CastDrainMultiplier / castTime);
                        }
                        if (!casting && input.HasPrimary && s.AttackCooldown <= 0f && (!ctx.UsesResources || s.Mana >= boltCost))
                        {
                            if (ctx.UsesResources) s.Mana -= boltCost;
                            s.ManaWait = Balance.ManaRegenDelay;
                            s.AttackCooldown = Balance.AttackCooldown(w, ctx.Haste);
                            s.ShotSeq++;
                            Emit(events, SimEventType.OrbBolt, aim, s);
                        }
                        break;
                    }
                }
            }
            else
            {
                s.CastProgress = 0f;
            }
            if (!usesFocus) LoseFocus(ref s, dt);

            if (moving && !casting)
            {
                speed *= ctx.Map.SpeedAt(s.X, s.Z);
                Collision.Move(ctx.Map, ref s.X, ref s.Z, mx * speed * dt, mz * speed * dt, ctx.Radius, ctx.Faction);
                s.Flags |= PlayerSimState.FlagMoving;
            }
            Regenerate(ref s, ctx, swinging, dt);
        }

        static void LoseFocus(ref PlayerSimState s, float dt)
        {
            s.Focus = Math.Max(0f, s.Focus - dt / Balance.FocusLossTime);
        }

        /// <summary>
        /// Invocation comes back a second after the last orb shot. Finesse comes back slower while swiping, and much
        /// slower for a few seconds after a dash.
        /// </summary>
        static void Regenerate(ref PlayerSimState s, SimContext ctx, bool swinging, float dt)
        {
            if (!ctx.UsesResources) return;
            if (s.ManaWait > 0f) s.ManaWait = Math.Max(0f, s.ManaWait - dt);
            else s.Mana += ctx.ManaMax * Balance.ManaRegenFraction * dt;
            float fin = ctx.FinesseMax * Balance.FinesseRegenFraction * dt;
            if (swinging) fin *= Balance.FinesseRegenWhileSwinging;
            if (s.FinesseWait > 0f)
            {
                s.FinesseWait = Math.Max(0f, s.FinesseWait - dt);
                fin *= Balance.FinesseRegenAfterDash;
            }
            s.Finesse += fin;
            if (s.Mana > ctx.ManaMax) s.Mana = ctx.ManaMax;
            if (s.Finesse > ctx.FinesseMax) s.Finesse = ctx.FinesseMax;
            if (s.Mana < 0f) s.Mana = 0f;
            if (s.Finesse < 0f) s.Finesse = 0f;
        }

        static void DashStep(ref PlayerSimState s, SimContext ctx, float dt, List<SimEvent> events)
        {
            float step = Math.Min(dt, s.DashTime);
            float dash = Balance.DashSpeed * ctx.Map.SpeedAt(s.X, s.Z);
            float dx = (float)Math.Cos(s.DashAngle) * dash * step;
            float dz = (float)Math.Sin(s.DashAngle) * dash * step;
            Collision.Move(ctx.Map, ref s.X, ref s.Z, dx, dz, ctx.Radius, ctx.Faction);
            s.DashTime -= dt;
            s.Facing = s.DashAngle;
            s.Flags |= PlayerSimState.FlagDashing | PlayerSimState.FlagMoving;
            if (s.DashTime <= 0f)
            {
                s.DashTime = 0f;
                Emit(events, SimEventType.DashEnd, s.DashAngle, s);
            }
        }

        static void Emit(List<SimEvent> events, SimEventType type, float angle, PlayerSimState s)
        {
            if (events == null) return;
            SimEvent e = new SimEvent();
            e.Type = type;
            e.Angle = angle;
            e.ShotSeq = s.ShotSeq;
            e.X = s.X;
            e.Z = s.Z;
            events.Add(e);
        }
    }
}

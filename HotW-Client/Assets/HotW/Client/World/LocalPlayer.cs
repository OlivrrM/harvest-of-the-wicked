using System;
using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Client-side prediction for the local character. Every 1/30 s the current input is applied locally with
    /// the same PlayerSim the server uses and sent to the server. When the server reports its authoritative
    /// state, the inputs it has not processed yet are replayed on top of it, so the character responds
    /// instantly yet always ends up exactly where the server says it is.
    /// </summary>
    public sealed class LocalPlayer
    {
        const int MaxPending = 300;
        const float TickDt = Protocol.TickDt;

        readonly ClientWorld _world;
        readonly NetClient _net;
        readonly SimContext _ctx = new SimContext();
        readonly List<SimEvent> _events = new List<SimEvent>(8);
        readonly List<PlayerInput> _pending = new List<PlayerInput>(MaxPending + 8);
        readonly InputMsg _inputMsg = new InputMsg();

        public PlayerSimState State;
        public PlayerSimState PrevState;
        public bool Initialized;
        public int Hp = 1;
        public int MaxHp = 1;
        public byte Biome;
        public float SlowTimer;
        /// <summary>Seconds until the equipped ability is ready, as of AbilityCooldownAt (Time.time).</summary>
        public float AbilityCooldown;
        public float AbilityCooldownAt;
        public float AbilityDuration;
        public float RenderX, RenderZ;
        public int Corrections;
        public float LastCorrection;
        public int PendingCount { get { return _pending.Count; } }

        /// <summary>Raised for locally predicted attacks so effects can play without waiting for the server.</summary>
        public Action<SimEvent, ItemDef> SimEventRaised;

        uint _seq;
        float _acc;
        byte _teleportSeq;
        ushort _serverShotSeq;
        float _corrX, _corrZ;
        bool _teleported;

        /// <summary>True once after the character appeared or was teleported (doors), so the camera can snap.</summary>
        public bool ConsumeTeleport()
        {
            bool t = _teleported;
            _teleported = false;
            return t;
        }

        public LocalPlayer(ClientWorld world, NetClient net)
        {
            _world = world;
            _net = net;
        }

        public float HpFraction { get { return MaxHp > 0 ? Mathf.Clamp01(Hp / (float)MaxHp) : 0f; } }
        public bool IsDashing { get { return (State.Flags & PlayerSimState.FlagDashing) != 0; } }
        public bool IsCasting { get { return (State.Flags & PlayerSimState.FlagCasting) != 0; } }
        public bool IsAiming { get { return (State.Flags & PlayerSimState.FlagAiming) != 0; } }

        public byte AnimByte
        {
            get
            {
                ItemDef w = _world.UsableWeapon();
                bool civilian = _world.Stats != null && _world.Stats.CivState == CivilianState.Civilian;
                return EntityAnim.Pack(State.Flags, w != null ? w.Weapon : WeaponType.None, civilian);
            }
        }

        /// <summary>Rounds left in the equipped gun, minus shots fired that the server has not confirmed yet.</summary>
        public int PredictedAmmo
        {
            get
            {
                if (_world.Inventory == null) return 0;
                int unconfirmed = (ushort)(State.ShotSeq - _serverShotSeq);
                return Math.Max(0, _world.Inventory.Weapon.Ammo - unconfirmed);
            }
        }

        void UpdateContext()
        {
            _ctx.Map = _world.Map;
            _ctx.Faction = _world.MyFaction;
            _ctx.Radius = Balance.PlayerRadius;
            ItemDef w = _world.UsableWeapon();
            _ctx.Weapon = w;
            _ctx.HasAmmo = w == null || w.Weapon != WeaponType.Firearm || w.Ammo == AmmoType.None || PredictedAmmo > 0;
            _ctx.CanAttack = true;
            float speed = _world.Stats != null ? _world.Stats.MoveSpeed : Balance.PlayerSpeed;
            StatsMsg st = _world.Stats;
            _ctx.UsesResources = true;
            _ctx.ManaMax = Balance.ResourceMax(st != null ? st.Invocation : 0);
            _ctx.FinesseMax = Balance.ResourceMax(st != null ? st.Finesse : 0);
            _ctx.Precision = st != null ? st.Precision : 0;
            _ctx.Haste = st != null ? st.Haste : 0;
            _ctx.Quickness = st != null ? st.Quickness : 0;
            _ctx.MoveSpeed = speed * (SlowTimer > 0f ? Balance.ProjectileSpeedFactor(_ctx.Quickness) : 1f);
            _ctx.Seed = _world.MyId;
        }

        /// <summary>Seconds left until the equipped ability can be used again.</summary>
        public float AbilityCooldownLeft { get { return Mathf.Max(0f, AbilityCooldown - (Time.time - AbilityCooldownAt)); } }

        public bool IsStunned { get { return (State.Flags & PlayerSimState.FlagStunned) != 0; } }

        public void OnPlayerState(PlayerStateMsg m)
        {
            Hp = m.Hp;
            MaxHp = m.MaxHp;
            Biome = m.Biome;
            SlowTimer = m.SlowTimer;
            AbilityCooldown = m.AbilityCooldown;
            AbilityDuration = Balance.AbilityCooldown(m.LastAbility);
            AbilityCooldownAt = Time.time;
            _serverShotSeq = m.State.ShotSeq;
            _world.Clock.Observe(m.Time);

            int drop = 0;
            while (drop < _pending.Count && _pending[drop].Seq <= m.LastInputSeq) drop++;
            if (drop > 0) _pending.RemoveRange(0, drop);

            PlayerSimState replay = m.State;
            UpdateContext();
            for (int i = 0; i < _pending.Count; i++) PlayerSim.Step(ref replay, _pending[i], _ctx, TickDt, null);

            if (!Initialized || m.TeleportSeq != _teleportSeq)
            {
                State = replay;
                PrevState = replay;
                _corrX = 0f;
                _corrZ = 0f;
                _teleportSeq = m.TeleportSeq;
                _teleported = true;
                Initialized = true;
                RenderX = State.X;
                RenderZ = State.Z;
                return;
            }

            float ex = State.X - replay.X, ez = State.Z - replay.Z;
            float err2 = ex * ex + ez * ez;
            if (err2 > 1e-8f)
            {
                Corrections++;
                LastCorrection = Mathf.Sqrt(err2);
                if (err2 < 9f)
                {
                    // Hide small corrections by blending them out over a few frames.
                    _corrX += ex;
                    _corrZ += ez;
                    PrevState.X -= ex;
                    PrevState.Z -= ez;
                }
                else
                {
                    PrevState = replay;
                }
            }
            State = replay;
        }

        public void Update(float dt, InputState input, bool inputEnabled)
        {
            if (!Initialized) return;
            _acc += dt;
            int steps = 0;
            while (_acc >= TickDt && steps < 5)
            {
                _acc -= TickDt;
                Tick(input, inputEnabled);
                steps++;
            }
            if (_acc > TickDt) _acc = 0f; // after a long hitch, do not try to catch up

            float decay = Mathf.Exp(-dt * 14f);
            _corrX *= decay;
            _corrZ *= decay;
            if (Mathf.Abs(_corrX) < 1e-4f) _corrX = 0f;
            if (Mathf.Abs(_corrZ) < 1e-4f) _corrZ = 0f;
            float a = Mathf.Clamp01(_acc / TickDt);
            RenderX = Mathf.Lerp(PrevState.X, State.X, a) + _corrX;
            RenderZ = Mathf.Lerp(PrevState.Z, State.Z, a) + _corrZ;
        }

        void Tick(InputState input, bool inputEnabled)
        {
            float mx = 0f, mz = 0f;
            bool primary = false, secondary = false, whip = false;
            if (inputEnabled)
            {
                mx = input.MoveX;
                mz = input.MoveZ;
                primary = input.Primary;
                secondary = input.Secondary;
                whip = input.Whip;
            }
            PlayerInput pi = PlayerInput.Make(++_seq, mx, mz, input.AimAngle, primary, secondary, whip);
            if (primary && !input.UsingController)
            {
                float dx = input.AimPoint.x-RenderX, dz = input.AimPoint.z-RenderZ;
                pi.AimDistance = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(dx*dx+dz*dz)*64),1,255);
            }
            UpdateContext();
            PrevState = State;
            _events.Clear();
            PlayerSim.Step(ref State, pi, _ctx, TickDt, _events);
            SlowTimer = Mathf.Max(0f, SlowTimer - TickDt);

            _pending.Add(pi);
            if (_pending.Count > MaxPending) _pending.RemoveRange(0, _pending.Count - MaxPending);
            _inputMsg.Input = pi;
            _net.Send(_inputMsg);

            if (SimEventRaised != null)
                for (int i = 0; i < _events.Count; i++) SimEventRaised(_events[i], _ctx.Weapon);
        }
    }
}

using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Plays the character for automated test runs (-hotw-autoplay): wanders, and fights the nearest pest
    /// or Hollow creature in sight. Only overrides movement and attack input.
    /// </summary>
    public sealed class AutoPilot
    {
        readonly WorldView _view;
        float _wanderAngle;
        float _turnTimer;
        float _time;

        public AutoPilot(WorldView view)
        {
            _view = view;
            _wanderAngle = Random.Range(0f, Mathf.PI * 2f);
        }

        public void Update(float dt)
        {
            _time += dt;
            _turnTimer -= dt;
            if (_turnTimer <= 0f)
            {
                _turnTimer = Random.Range(2f, 5f);
                _wanderAngle += Random.Range(-1.4f, 1.4f);
            }
        }

        public void Apply(InputState s)
        {
            if (!_view.Local.Initialized) return;
            float px = _view.PlayerX, pz = _view.PlayerZ;
            ClientEntity target = null;
            float best = 9f * 9f;
            foreach (ClientEntity e in _view.World.Entities.Values)
            {
                if (e.IsLocal || e.Dying) continue;
                if (e.Faction != FactionId.Pests && e.Faction != FactionId.Hollow) continue;
                float dx = e.X - px, dz = e.Z - pz;
                float d = dx * dx + dz * dz;
                if (d < best)
                {
                    best = d;
                    target = e;
                }
            }
            ItemDef w = _view.World.UsableWeapon();
            if (target != null && w != null)
            {
                float dx = target.X - px, dz = target.Z - pz;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                s.AimAngle = Mathf.Atan2(dz, dx);
                s.AimPoint = new Vector3(target.X, InputMapper.AimPlaneHeight, target.Z);
                s.Primary = true;
                s.Secondary = false;
                float want = w.Weapon == WeaponType.Melee ? w.Range * 0.7f : 5f;
                float move = dist > want ? 1f : (dist < want * 0.6f ? -1f : 0f);
                float strafe = Mathf.Sin(_time * 0.9f) * 0.6f;
                s.MoveX = dx / Mathf.Max(0.01f, dist) * move - dz / Mathf.Max(0.01f, dist) * strafe;
                s.MoveZ = dz / Mathf.Max(0.01f, dist) * move + dx / Mathf.Max(0.01f, dist) * strafe;
                return;
            }
            // Wander, turning away from walls.
            float ax = Mathf.Cos(_wanderAngle), az = Mathf.Sin(_wanderAngle);
            if (_view.World.Map.BlocksMovement(Mathf.FloorToInt(px + ax * 1.2f), Mathf.FloorToInt(pz + az * 1.2f), _view.World.MyFaction))
            {
                _wanderAngle += Mathf.PI * 0.5f + Random.Range(0f, 1f);
                ax = Mathf.Cos(_wanderAngle);
                az = Mathf.Sin(_wanderAngle);
            }
            s.MoveX = ax * 0.8f;
            s.MoveZ = az * 0.8f;
            s.Primary = false;
            s.Secondary = false;
        }
    }
}

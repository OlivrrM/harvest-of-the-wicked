using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// Orthographic camera looking down at 45 degrees (Realm of the Mad God style). Q/E (LB/RB) rotate it
    /// around the player, X (right stick click) turns it back to its starting angle; the mouse wheel zooms.
    /// While scoping a firearm the view snaps quickly towards the mouse.
    /// The bottom of the screen can be reserved for the status panel (Doom style), the world renders above.
    /// </summary>
    public sealed class CameraRig
    {
        public const float Pitch = 45f;
        public const float RotateSpeed = 120f;
        public const float MinZoom = 4.5f;
        public const float MaxZoom = 14f;
        const float Distance = 60f;
        const float MaxScopeOffset = 9f;
        /// <summary>How quickly the scoped view follows the mouse (higher = sharper).</summary>
        const float ScopeSharpness = 30f;
        /// <summary>How quickly X turns the camera back to its starting angle.</summary>
        const float ResetSharpness = 14f;

        public readonly Camera Cam;
        public float Yaw;
        public float Zoom;
        readonly float _homeYaw;
        bool _resetting;
        Vector2 _scope;
        public Vector3 Focus { get; private set; }

        /// <summary>Scale applied to billboard heights so sprites look upright through the pitched camera.</summary>
        public static float BillboardStretch { get { return 1f / Mathf.Cos(Pitch * Mathf.Deg2Rad); } }

        public Quaternion BillboardRotation { get { return Quaternion.Euler(0f, Yaw, 0f); } }

        public CameraRig(Camera cam, float yaw, float zoom)
        {
            Cam = cam;
            Yaw = yaw;
            _homeYaw = yaw;
            Zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            cam.orthographic = true;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = Distance * 2.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        /// <summary>Fraction of the screen height (from the bottom) covered by the status panel.</summary>
        public void SetPanel(float fraction)
        {
            fraction = Mathf.Clamp(fraction, 0f, 0.5f);
            Cam.rect = new Rect(0f, fraction, 1f, 1f - fraction);
        }

        public void Update(float dt, float x, float z, InputState input, bool scoping, bool snap)
        {
            if (input.ResetCamera) _resetting = true;
            if (input.RotateCamera != 0f) _resetting = false;
            if (_resetting)
            {
                Yaw = Mathf.LerpAngle(Yaw, _homeYaw, snap ? 1f : 1f - Mathf.Exp(-dt * ResetSharpness));
                if (Mathf.Abs(Mathf.DeltaAngle(Yaw, _homeYaw)) < 0.05f)
                {
                    Yaw = _homeYaw;
                    _resetting = false;
                }
            }
            Yaw += input.RotateCamera * RotateSpeed * dt;
            if (Yaw > 360f) Yaw -= 360f;
            else if (Yaw < 0f) Yaw += 360f;
            if (input.Zoom != 0f) Zoom = Mathf.Clamp(Zoom - input.Zoom * 0.7f, MinZoom, MaxZoom);

            Vector2 target = Vector2.zero;
            if (scoping)
            {
                Vector2 d = new Vector2(input.AimPoint.x - x, input.AimPoint.z - z);
                target = Vector2.ClampMagnitude(d * 0.5f, MaxScopeOffset);
            }
            float k = snap ? 1f : 1f - Mathf.Exp(-dt * ScopeSharpness);
            _scope = Vector2.Lerp(_scope, target, k);

            Focus = new Vector3(x + _scope.x, 0.5f, z + _scope.y);
            Place();
        }

        public void Place()
        {
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Cam.transform.rotation = rot;
            Cam.transform.position = Focus - rot * Vector3.forward * Distance;
            Cam.orthographicSize = Zoom;
        }
    }
}

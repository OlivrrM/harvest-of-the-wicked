using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// Orthographic camera looking down at 45 degrees (Realm of the Mad God style). Q/E (LB/RB) rotate it
    /// around the player, X (right stick click) turns it back to its starting angle; the mouse wheel zooms.
    /// Tab puts the player lower in the view. Scoping snaps to the cursor.
    /// The bottom of the screen can be reserved for the status panel (Doom style), the world renders above.
    /// </summary>
    public sealed class CameraRig
    {
        public const float Pitch = 45f;
        public const float RotateSpeed = 120f;
        public const float MinZoom = 2.5f;
        public const float MaxZoom = 14f;
        const float Distance = 60f;
        const float MaxScopeOffset = 9f;
        public readonly Camera Cam;
        public float Yaw;
        public float Zoom;
        readonly float _homeYaw;
        public bool LookAhead { get; private set; }
        Vector2 _offset;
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

        public void Update(float dt, float x, float z, InputState input, bool scoping, bool console)
        {
            if(input.ToggleLookAhead && !console) LookAhead=!LookAhead;
            if(input.ResetCamera) Yaw=_homeYaw;
            else Yaw=Mathf.Repeat(Yaw+input.RotateCamera*RotateSpeed*dt,360f);
            if(input.Zoom!=0) Zoom=Mathf.Clamp(Zoom-input.Zoom*.7f,MinZoom,MaxZoom);

            float angle=Yaw*Mathf.Deg2Rad;
            Vector2 forward=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            float tilt=Mathf.Sin(Pitch*Mathf.Deg2Rad);
            _offset=LookAhead && !console ? forward*(.39f*Zoom/tilt) : Vector2.zero;
            if(scoping && !console)
            {
                if(input.UsingController)
                    _offset=new Vector2(Mathf.Cos(input.AimAngle),Mathf.Sin(input.AimAngle))*2f;
                else
                {
                    // Measure from viewport centre, never from last frame's
                    // shifted aim point. A stationary cursor cannot drift.
                    Rect r=Cam.pixelRect;
                    float unit=2*Zoom/Mathf.Max(1,r.height);
                    Vector2 delta=((Vector2)Input.mousePosition-r.center)*unit;
                    delta.x=Mathf.Clamp(delta.x,-.8f*Zoom*Cam.aspect,.8f*Zoom*Cam.aspect);
                    delta.y=Mathf.Clamp(delta.y,-.8f*Zoom,.8f*Zoom);
                    _offset=Vector2.ClampMagnitude(new Vector2(forward.y,-forward.x)*delta.x+
                        forward*(delta.y/tilt),MaxScopeOffset);
                }
            }
            Follow(x,z);
        }

        public void Follow(float x,float z)
        {
            Focus=new Vector3(x+_offset.x,.5f,z+_offset.y);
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

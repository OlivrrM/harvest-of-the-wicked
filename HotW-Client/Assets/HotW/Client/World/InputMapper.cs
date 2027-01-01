using System;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>What the player wants to do this frame, already converted to world space.</summary>
    public sealed class InputState
    {
        public float MoveX, MoveZ;
        public float AimAngle;
        public Vector3 AimPoint;
        public bool Primary;
        public bool Secondary;
        public float RotateCamera;
        public float Zoom;
        public bool Interact;
        public bool Cancel;
        public bool UsingController;
        /// <summary>Pistol whip (held).</summary>
        public bool Whip, Reload;
        /// <summary>Use the equipped ability at the aim point (pressed this frame).</summary>
        public bool Ability;
        /// <summary>Turn the camera back to its starting angle (pressed this frame).</summary>
        public bool ResetCamera, ToggleLookAhead;
        /// <summary>Show or hide every bag and belt slot (pressed this frame).</summary>
        public bool ToggleBags;
    }

    /// <summary>
    /// Keyboard + mouse and controller input. Movement is relative to the camera's rotation so W always walks
    /// "up the screen". Controller axes are registered in the Input Manager by HotW > Setup Project.
    ///   Keyboard: WASD move, Q/E rotate camera, X reset camera, LMB/RMB attack, V pistol whip, Shift ability,
    ///             F interact, B all bags, 1-9 use slot, wheel zoom.
    ///   Controller: left stick move, right stick aim, RT/LT attack, X pistol whip, Y ability, LB/RB rotate
    ///             camera, right stick click reset camera, A interact, B cancel, Back all bags.
    /// </summary>
    public sealed class InputMapper
    {
        public const float AimPlaneHeight = 0.5f;
        const float Deadzone = 0.25f;

        public readonly InputState State = new InputState();
        /// <summary>Set by the UI while a text field has focus or the pointer is over a window.</summary>
        public bool KeyboardCaptured;
        public bool PointerOverUi;
        // Closing a window never hands its held mouse gesture to combat.
        bool _uiLeft, _uiRight;
        public void CapturePointer()
        {
            _uiLeft |= Input.GetMouseButton(0);
            _uiRight |= Input.GetMouseButton(1);
        }

        /// <summary>The mouse is over the chat: the wheel scrolls the chat instead of zooming.</summary>
        public bool PointerOverChat;
        /// <summary>Set while placing blocks: the left mouse button places instead of attacking.</summary>
        public bool BuildMode;

        bool _axesChecked;
        bool _hasAxes;
        Vector3 _lastMouse;
        float _controllerAimAngle;
        bool _controllerAiming;

        public bool ControllerAvailable { get { return _hasAxes; } }

        void CheckAxes()
        {
            _axesChecked = true;
            try
            {
                Input.GetAxisRaw("HotW Move X");
                Input.GetAxisRaw("HotW Move Y");
                Input.GetAxisRaw("HotW Aim X");
                Input.GetAxisRaw("HotW Aim Y");
                Input.GetAxisRaw("HotW LT");
                Input.GetAxisRaw("HotW RT");
                _hasAxes = true;
            }
            catch (ArgumentException)
            {
                _hasAxes = false;
                Debug.Log("HotW: controller axes are not set up (run HotW > Setup Project). Keyboard and mouse only.");
            }
        }

        float Axis(string name)
        {
            float v = Input.GetAxisRaw(name);
            return Mathf.Abs(v) < Deadzone ? 0f : v;
        }

        /// <param name="yawDegrees">Camera rotation around the vertical axis.</param>
        public void Update(Camera cam, float yawDegrees, float playerX, float playerZ)
        {
            if (!_axesChecked) CheckAxes();
            InputState s = State;
            bool keys = !KeyboardCaptured;

            float h = 0f, v = 0f;
            if (keys)
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            }

            float aimX = 0f, aimY = 0f, lt = 0f, rt = 0f;
            bool lb = false, rb = false;
            if (_hasAxes)
            {
                float jx = Axis("HotW Move X"), jy = -Axis("HotW Move Y");
                if (jx != 0f || jy != 0f)
                {
                    h = jx;
                    v = jy;
                    s.UsingController = true;
                }
                aimX = Axis("HotW Aim X");
                aimY = -Axis("HotW Aim Y");
                lt = Input.GetAxisRaw("HotW LT");
                rt = Input.GetAxisRaw("HotW RT");
                lb = Input.GetKey(KeyCode.JoystickButton4);
                rb = Input.GetKey(KeyCode.JoystickButton5);
                if (aimX != 0f || aimY != 0f || lt > 0.4f || rt > 0.4f || lb || rb) s.UsingController = true;
            }

            float yaw = yawDegrees * Mathf.Deg2Rad;
            float fx = Mathf.Sin(yaw), fz = Mathf.Cos(yaw);   // screen-up on the ground
            float rx = Mathf.Cos(yaw), rz = -Mathf.Sin(yaw);  // screen-right on the ground
            float mx = rx * h + fx * v, mz = rz * h + fz * v;
            float ml = Mathf.Sqrt(mx * mx + mz * mz);
            if (ml > 1f)
            {
                mx /= ml;
                mz /= ml;
            }
            s.MoveX = mx;
            s.MoveZ = mz;

            // Mouse moved? Then the mouse is in charge of aiming again.
            Vector3 mouse = Input.mousePosition;
            if ((mouse - _lastMouse).sqrMagnitude > 4f || Input.GetMouseButton(0) || Input.GetMouseButton(1)) s.UsingController = false;
            _lastMouse = mouse;

            if (aimX != 0f || aimY != 0f)
            {
                _controllerAimAngle = Mathf.Atan2(rz * aimX + fz * aimY, rx * aimX + fx * aimY);
                _controllerAiming = true;
            }
            else if (ml > 0.1f && !_controllerAiming)
            {
                _controllerAimAngle = Mathf.Atan2(mz, mx);
            }
            if (aimX == 0f && aimY == 0f && rt < 0.4f && lt < 0.4f) _controllerAiming = false;

            if (s.UsingController)
            {
                s.AimAngle = _controllerAimAngle;
                s.AimPoint = new Vector3(playerX + Mathf.Cos(s.AimAngle) * 4f, AimPlaneHeight, playerZ + Mathf.Sin(s.AimAngle) * 4f);
            }
            else if(cam!=null) AimMouse(cam,playerX,playerZ);

            if(!Input.GetMouseButton(0)) _uiLeft=false;
            if(!Input.GetMouseButton(1)) _uiRight=false;
            bool mouseAllowed = !PointerOverUi && !BuildMode;
            if(!mouseAllowed) CapturePointer();
            s.Primary = (mouseAllowed && !_uiLeft && Input.GetMouseButton(0)) || rt > 0.4f;
            s.Secondary = (mouseAllowed && !_uiRight && Input.GetMouseButton(1)) || lt > 0.4f;

            float rot = 0f;
            if (keys)
            {
                if (Input.GetKey(KeyCode.Q)) rot -= 1f;
                if (Input.GetKey(KeyCode.E)) rot += 1f;
            }
            if (lb) rot -= 1f;
            if (rb) rot += 1f;
            s.RotateCamera = Mathf.Clamp(rot, -1f, 1f);

            s.Zoom = PointerOverUi || PointerOverChat ? 0f : Input.mouseScrollDelta.y;
            s.Interact = (keys && Input.GetKeyDown(KeyCode.F)) || Input.GetKeyDown(KeyCode.JoystickButton0);
            s.Cancel = (keys && Input.GetKeyDown(KeyCode.Escape)) || Input.GetKeyDown(KeyCode.JoystickButton1);
            s.Reload = keys && (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton8));
            s.Whip = (keys && Input.GetKey(KeyCode.V)) || Input.GetKey(KeyCode.JoystickButton2);
            s.Ability = keys && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)
                || Input.GetKeyDown(KeyCode.JoystickButton3));
            s.ToggleLookAhead = keys && Input.GetKeyDown(KeyCode.Tab);
            s.ResetCamera = (keys && Input.GetKeyDown(KeyCode.X)) || Input.GetKeyDown(KeyCode.JoystickButton9);
            s.ToggleBags = (keys && Input.GetKeyDown(KeyCode.B)) || Input.GetKeyDown(KeyCode.JoystickButton6);
        }

        public void AimMouse(Camera cam,float x,float z)
        {
            Ray ray=cam.ScreenPointToRay(Input.mousePosition);
            Plane plane=new Plane(Vector3.up,new Vector3(0,AimPlaneHeight,0));
            float distance;
            if(!plane.Raycast(ray,out distance)) return;
            State.AimPoint=ray.GetPoint(distance);
            State.AimAngle=Mathf.Atan2(State.AimPoint.z-z,State.AimPoint.x-x);
        }

        public void Clear()
        {
            State.MoveX = 0f;
            State.MoveZ = 0f;
            State.Primary = false;
            State.Secondary = false;
            State.RotateCamera = 0f;
            State.Zoom = 0f;
            State.Interact = false;
            State.Cancel = false;
            State.Whip = State.Reload = false;
            State.Ability = false;
            State.ResetCamera = State.ToggleLookAhead = false;
            State.ToggleBags = false;
        }
    }
}

using System.Collections.Generic;
using SmartTriage.Anatomy;
using SmartTriage.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SmartTriage.Cam
{
    /// <summary>
    /// Smooth orbital camera + raycast selector supporting both multi-touch (kiosk/tablet)
    /// and desktop mouse input via Unity Input System.
    /// - 1-finger drag / mouse drag: orbit 3D model
    /// - 2-finger pinch / scroll wheel: smooth zoom
    /// - Tap / click: select anatomical part (with fingertip SphereCast forgiveness on touch)
    /// - Respects UI raycasts per finger so scrolling or tapping UI never rotates the 3D body.
    /// </summary>
    public class TriageCameraController : MonoBehaviour
    {
        [SerializeField] private AnatomyBodyController bodyController;
        [SerializeField] private LayerMask anatomyLayerMask = ~0;

        private Vector3 _overviewPivot = new Vector3(0f, 0.87f, 0f);
        private float _overviewDistance = 3.25f;
        private float _yaw = 10f;
        private float _pitch = 7f;
        private float _distance = 3.25f;
        private Vector3 _pivot = new Vector3(0f, 0.87f, 0f);

        private float _targetYaw = 10f;
        private float _targetPitch = 7f;
        private float _targetDistance = 3.25f;
        private Vector3 _targetPivot = new Vector3(0f, 0.87f, 0f);

        // Mouse state
        private bool _pointerDownOn3D;
        private float _totalDragPixels;

        // Multi-touch state
        private readonly HashSet<int> _uiOwnedTouchIds = new HashSet<int>();
        private int _orbitTouchId = -1;
        private Vector2 _orbitLastPos;
        private float _touchTotalDragPx;
        private float _touchDownTime;
        private bool _wasPinching;
        private float _prevPinchDist;
        private float _lastTouchActiveTime = -10f;

        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>(8);
        private readonly List<TouchControl> _activeWorldTouches = new List<TouchControl>(4);

        public void SetBodyController(AnatomyBodyController controller)
        {
            bodyController = controller;
        }

        private void Awake()
        {
            if (bodyController == null)
                bodyController = FindAnyObjectByType<AnatomyBodyController>();
            if (TryGetComponent<Camera>(out var cam))
                cam.nearClipPlane = 0.05f;
            ApplyCameraTransformImmediate();
        }

        private void Update()
        {
            bool handledTouch = HandleTouchInput();
            if (!handledTouch && Time.unscaledTime - _lastTouchActiveTime > 0.25f)
            {
                HandleMouseInput();
            }
            SmoothUpdateCamera();
        }

        private bool HandleTouchInput()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return false;

            _activeWorldTouches.Clear();
            bool anyTouchPresent = false;
            TouchControl endedOrbitTouch = null;

            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                var phase = t.phase.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.None)
                    continue;

                anyTouchPresent = true;
                int id = t.touchId.ReadValue();
                Vector2 pos = t.position.ReadValue();

                if (phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (IsScreenPosOverUI(pos))
                    {
                        _uiOwnedTouchIds.Add(id);
                    }
                    else
                    {
                        _uiOwnedTouchIds.Remove(id);
                    }
                }

                bool isUiTouch = _uiOwnedTouchIds.Contains(id);

                if (phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                    phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    if (!isUiTouch && id == _orbitTouchId && phase == UnityEngine.InputSystem.TouchPhase.Ended)
                    {
                        endedOrbitTouch = t;
                    }
                    _uiOwnedTouchIds.Remove(id);
                    continue;
                }

                if (!isUiTouch)
                {
                    _activeWorldTouches.Add(t);
                }
            }

            if (anyTouchPresent)
                _lastTouchActiveTime = Time.unscaledTime;

            // Handle single-finger tap release
            if (endedOrbitTouch != null)
            {
                Vector2 endPos = endedOrbitTouch.position.ReadValue();
                bool isTap = !_wasPinching
                    && _touchTotalDragPx < 22f
                    && (Time.unscaledTime - _touchDownTime) < 0.48f
                    && !IsScreenPosOverUI(endPos);

                _orbitTouchId = -1;
                if (isTap)
                {
                    TrySelectAtScreenPos(endPos, isTouch: true);
                }
            }

            // Two-finger pinch zoom
            if (_activeWorldTouches.Count >= 2)
            {
                Vector2 p0 = _activeWorldTouches[0].position.ReadValue();
                Vector2 p1 = _activeWorldTouches[1].position.ReadValue();
                float dist = Vector2.Distance(p0, p1);

                if (!_wasPinching)
                {
                    _wasPinching = true;
                    _prevPinchDist = dist;
                    _orbitTouchId = -1;
                }
                else
                {
                    float pinchDelta = dist - _prevPinchDist;
                    _prevPinchDist = dist;
                    if (Mathf.Abs(pinchDelta) > 0.25f)
                    {
                        _targetDistance = Mathf.Clamp(_targetDistance - pinchDelta * 0.0042f, 0.45f, 3.85f);
                    }
                }

                if (bodyController != null)
                    bodyController.SetHoveredPart(null);
                return true;
            }

            // Single-finger drag orbit
            if (_activeWorldTouches.Count == 1)
            {
                var t = _activeWorldTouches[0];
                int id = t.touchId.ReadValue();
                Vector2 pos = t.position.ReadValue();

                if (_wasPinching)
                {
                    // Wait until all fingers lift after a pinch before starting a fresh tap/orbit
                    _orbitTouchId = -1;
                    return true;
                }

                if (_orbitTouchId != id)
                {
                    _orbitTouchId = id;
                    _orbitLastPos = pos;
                    _touchTotalDragPx = 0f;
                    _touchDownTime = Time.unscaledTime;
                }
                else
                {
                    Vector2 delta = pos - _orbitLastPos;
                    _orbitLastPos = pos;
                    _touchTotalDragPx += delta.magnitude;
                    _targetYaw += delta.x * 0.28f;
                    _targetPitch = Mathf.Clamp(_targetPitch - delta.y * 0.24f, -32f, 62f);
                }
                return true;
            }

            // All world touches lifted
            if (_activeWorldTouches.Count == 0)
            {
                _wasPinching = false;
                _orbitTouchId = -1;
            }

            return anyTouchPresent;
        }

        private void HandleMouseInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pointerPos = mouse.position.ReadValue();
            bool overUI = IsScreenPosOverUI(pointerPos);

            // Zoom with scroll wheel (only when not hovering over UI scroll views)
            if (!overUI)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float step = Mathf.Sign(scrollY) * 0.18f;
                    _targetDistance = Mathf.Clamp(_targetDistance - step, 0.45f, 3.85f);
                }
            }

            // Left or right drag to orbit
            if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                _pointerDownOn3D = !overUI;
                _totalDragPixels = 0f;
            }

            if (_pointerDownOn3D && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                Vector2 delta = mouse.delta.ReadValue();
                _totalDragPixels += delta.magnitude;
                _targetYaw += delta.x * 0.28f;
                _targetPitch = Mathf.Clamp(_targetPitch - delta.y * 0.24f, -32f, 62f);
            }

            if (_pointerDownOn3D && mouse.leftButton.wasReleasedThisFrame)
            {
                _pointerDownOn3D = false;
                if (_totalDragPixels < 10f && !overUI)
                {
                    TrySelectAtScreenPos(pointerPos, isTouch: false);
                }
            }
            else if (mouse.rightButton.wasReleasedThisFrame)
            {
                _pointerDownOn3D = false;
            }

            // Hover highlight when not dragging
            if (!overUI && !mouse.leftButton.isPressed && !mouse.rightButton.isPressed)
            {
                TryHoverAtScreenPos(pointerPos);
            }
            else if (overUI && bodyController != null)
            {
                bodyController.SetHoveredPart(null);
            }
        }

        private bool IsScreenPosOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            _uiRaycastResults.Clear();
            EventSystem.current.RaycastAll(ped, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }

        private void TrySelectAtScreenPos(Vector2 screenPos, bool isTouch)
        {
            var cam = GetComponent<Camera>();
            if (cam == null || bodyController == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            var hits = Physics.RaycastAll(ray, 15f, anatomyLayerMask);

            // Fingertip forgiveness on touchscreens: if narrow bone/organ missed by exact center ray, sphere-cast slightly wider
            if ((hits == null || hits.Length == 0) && isTouch)
            {
                hits = Physics.SphereCastAll(ray, 0.028f, 15f, anatomyLayerMask);
            }

            if (hits == null || hits.Length == 0) return;

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            AnatomyPartController picked = null;
            if (bodyController.ExpandedRegion.HasValue)
            {
                foreach (var h in hits)
                {
                    var ctrl = h.collider.GetComponent<AnatomyPartController>();
                    if (ctrl != null && ctrl.Info != null && ctrl.Info.regionId == bodyController.ExpandedRegion.Value)
                    {
                        if (ctrl.Info.layer != AnatomyLayerType.SurfaceSkin)
                        {
                            picked = ctrl;
                            break;
                        }
                        if (picked == null) picked = ctrl;
                    }
                }
            }

            if (picked == null)
            {
                foreach (var h in hits)
                {
                    var ctrl = h.collider.GetComponent<AnatomyPartController>();
                    if (ctrl != null)
                    {
                        picked = ctrl;
                        break;
                    }
                }
            }

            if (picked != null)
            {
                bodyController.HandlePartClicked(picked);
            }
        }

        private void TryHoverAtScreenPos(Vector2 screenPos)
        {
            var cam = GetComponent<Camera>();
            if (cam == null || bodyController == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 15f, anatomyLayerMask))
            {
                var ctrl = hit.collider.GetComponent<AnatomyPartController>();
                bodyController.SetHoveredPart(ctrl);
            }
            else
            {
                bodyController.SetHoveredPart(null);
            }
        }

        public void AdjustZoom(float deltaDistance)
        {
            _targetDistance = Mathf.Clamp(_targetDistance + deltaDistance, 0.45f, 3.85f);
        }

        public void FocusOnRegion(BodyRegionInfo region)
        {
            if (region == null)
            {
                SetOverviewPreset(10f, 8f);
                return;
            }
            _targetYaw = region.focusAngles.y;
            _targetPitch = region.focusAngles.x;
            _targetDistance = Mathf.Clamp(region.focusDistance * 1.48f, 0.55f, 3.85f);
            _targetPivot = region.focusPoint;
        }

        public void SetOverviewPreset(float yawDeg, float pitchDeg)
        {
            _targetYaw = yawDeg;
            _targetPitch = pitchDeg;
            _targetDistance = _overviewDistance;
            _targetPivot = _overviewPivot;
        }

        private void SmoothUpdateCamera()
        {
            _yaw = Mathf.LerpAngle(_yaw, _targetYaw, Time.deltaTime * 7f);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, Time.deltaTime * 7f);
            _distance = Mathf.Lerp(_distance, _targetDistance, Time.deltaTime * 7f);
            _pivot = Vector3.Lerp(_pivot, _targetPivot, Time.deltaTime * 7f);

            ApplyCameraTransformImmediate();
        }

        private void ApplyCameraTransformImmediate()
        {
            // Negate pitch so positive pitch places the camera above the subject looking slightly down,
            // and dragging mouse UP (delta.y > 0 -> pitch decreases) lowers the camera so the model moves UP with the mouse.
            Quaternion rot = Quaternion.Euler(-_pitch, _yaw, 0f);
            // Camera sits at +Z looking toward _pivot along -Z; viewer's right is rot * Vector3.left.
            // Shifting both camera and look-at target slightly toward viewer's right keeps the body centered
            // inside the left/middle viewport (clear of the 512px right triage drawer) at EVERY orbit angle & zoom.
            Vector3 viewerRight = rot * Vector3.left;
            Vector3 screenShift = viewerRight * (_distance * 0.095f);
            Vector3 shiftedTarget = _pivot + screenShift;
            Vector3 offset = rot * new Vector3(0f, 0f, _distance);
            transform.position = shiftedTarget + offset;
            transform.LookAt(shiftedTarget);
        }
    }
}

using SmartTriage.Anatomy;
using SmartTriage.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SmartTriage.Cam
{
    /// <summary>
    /// Smooth orbital camera + raycast selector using Unity Input System.
    /// Respects UI pointer capture so dragging UI never rotates the 3D body.
    /// </summary>
    public class TriageCameraController : MonoBehaviour
    {
        [SerializeField] private AnatomyBodyController bodyController;
        [SerializeField] private LayerMask anatomyLayerMask = ~0;

        private Vector3 _overviewPivot = new Vector3(-0.36f, 0.88f, 0f);
        private float _overviewDistance = 3.10f;
        private float _yaw = 14f;
        private float _pitch = 10f;
        private float _distance = 3.10f;
        private Vector3 _pivot = new Vector3(-0.36f, 0.88f, 0f);

        private float _targetYaw = 14f;
        private float _targetPitch = 10f;
        private float _targetDistance = 3.10f;
        private Vector3 _targetPivot = new Vector3(-0.36f, 0.88f, 0f);

        private bool _pointerDownOn3D;
        private Vector2 _pointerDownPos;
        private float _totalDragPixels;

        public void SetBodyController(AnatomyBodyController controller)
        {
            bodyController = controller;
        }

        private void Awake()
        {
            if (bodyController == null)
                bodyController = FindAnyObjectByType<AnatomyBodyController>();
            ApplyCameraTransformImmediate();
        }

        private void Update()
        {
            HandlePointerInput();
            SmoothUpdateCamera();
        }

        private void HandlePointerInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pointerPos = mouse.position.ReadValue();
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            // Zoom with scroll wheel (only when not hovering over UI scroll views)
            if (!overUI)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float step = Mathf.Sign(scrollY) * 0.18f;
                    _targetDistance = Mathf.Clamp(_targetDistance - step, 0.45f, 3.6f);
                }
            }

            // Left or right drag to orbit
            if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                _pointerDownOn3D = !overUI;
                _pointerDownPos = pointerPos;
                _totalDragPixels = 0f;
            }

            if (_pointerDownOn3D && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                Vector2 delta = mouse.delta.ReadValue();
                _totalDragPixels += delta.magnitude;
                _targetYaw += delta.x * 0.28f;
                _targetPitch = Mathf.Clamp(_targetPitch - delta.y * 0.24f, -35f, 65f);
            }

            if (_pointerDownOn3D && mouse.leftButton.wasReleasedThisFrame)
            {
                _pointerDownOn3D = false;
                // Click without significant drag -> pick 3D anatomical part
                if (_totalDragPixels < 8f && !overUI)
                {
                    TrySelectAtScreenPos(pointerPos);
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

        private void TrySelectAtScreenPos(Vector2 screenPos)
        {
            var cam = GetComponent<Camera>();
            if (cam == null || bodyController == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            var hits = Physics.RaycastAll(ray, 15f, anatomyLayerMask);
            if (hits == null || hits.Length == 0) return;

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            // If a region is already expanded, prioritize deep/skeletal hits inside that expanded region
            AnatomyPartController picked = null;
            if (bodyController.ExpandedRegion.HasValue)
            {
                foreach (var h in hits)
                {
                    var ctrl = h.collider.GetComponent<AnatomyPartController>();
                    if (ctrl != null && ctrl.Info != null && ctrl.Info.regionId == bodyController.ExpandedRegion.Value)
                    {
                        // If ray hits translucent skin first but also hits an inner organ right behind it in expanded mode, prefer the inner organ unless skin was pulled clear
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

        public void FocusOnRegion(BodyRegionInfo region)
        {
            if (region == null)
            {
                SetOverviewPreset(14f, 10f);
                return;
            }
            _targetYaw = region.focusAngles.y;
            _targetPitch = region.focusAngles.x;
            _targetDistance = region.focusDistance * 1.55f;
            Vector3 camRight = Quaternion.Euler(0f, _targetYaw, 0f) * Vector3.left;
            _targetPivot = region.focusPoint + camRight * 0.10f;
        }

        public void SetOverviewPreset(float yawDeg, float pitchDeg)
        {
            _targetYaw = yawDeg;
            _targetPitch = pitchDeg;
            _targetDistance = _overviewDistance;
            Vector3 camRight = Quaternion.Euler(0f, yawDeg, 0f) * Vector3.left;
            _targetPivot = new Vector3(0f, 0.88f, 0f) + camRight * 0.36f;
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
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, _distance);
            transform.position = _pivot + offset;
            transform.LookAt(_pivot);
        }
    }
}

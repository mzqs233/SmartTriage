using System;
using System.Collections.Generic;
using SmartTriage.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SmartTriage.Hospital
{
    public enum HospitalMapViewMode
    {
        FocusTargetFloor, // Floors above target lift up & fade out for clear cutaway view
        AllFloorsExploded, // All 4 floors fanned vertically
        SingleFloorOnly   // Only selected floor visible
    }

    /// <summary>
    /// Procedural 3D Virtual 4-Story Hospital Wayfinding Map rendered into a dedicated RenderTexture.
    /// Highlights the recommended department room with a glowing beacon, animated 3D route from 1F entrance
    /// via the central elevator core, interactive 360° orbit camera, and screen-space pin projection.
    /// </summary>
    public class Hospital3DMapController : MonoBehaviour
    {
        public RenderTexture MapRenderTexture { get; private set; }
        public Camera MapCamera { get; private set; }
        public HospitalRoomInfo ActiveRoom { get; private set; }
        public HospitalMapViewMode ViewMode { get; private set; } = HospitalMapViewMode.FocusTargetFloor;
        public int IsolatedFloor { get; private set; } = 1;

        private const int FloorCount = 4;
        private const float BaseFloorHeight = 2.6f;
        private const float ExplodedFloorSpacing = 3.8f;
        private static readonly Vector3 MapWorldOrigin = new Vector3(120f, 0f, 0f);

        private Transform _mapRoot;
        private readonly Transform[] _floorRoots = new Transform[FloorCount];
        private readonly float[] _floorTargetY = new float[FloorCount];
        private readonly Dictionary<string, MeshRenderer> _roomRenderers = new Dictionary<string, MeshRenderer>();
        private readonly Dictionary<string, Transform> _roomTransforms = new Dictionary<string, Transform>();

        private Transform _beaconRoot;
        private MeshRenderer _beaconRenderer;
        private LineRenderer _routeLine;

        private Material _slabMat;
        private Material _corridorMat;
        private Material _roomNormalMat;
        private Material _roomHighlightMat;
        private Material _elevatorMat;
        private Material _entranceMat;
        private Material _beaconMat;
        private Material _routeMat;
        private MaterialPropertyBlock _mpb;

        private float _yaw = 32f;
        private float _pitch = 38f;
        private float _distance = 21f;
        private float _targetYaw = 32f;
        private float _targetPitch = 38f;
        private float _targetDistance = 21f;
        private Vector3 _pivot;
        private Vector3 _targetPivot;
        private bool _isEmergencyHighlight;
        private bool _isBuilt;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public void EnsureInitialized()
        {
            if (_isBuilt) return;
            _isBuilt = true;
            _mpb = new MaterialPropertyBlock();

            CreateMaterials();
            Build3DHospitalGeometry();
            SetupMapCameraAndLights();
            SetMapRenderingActive(false);
        }

        private void OnDestroy()
        {
            if (MapRenderTexture != null)
            {
                MapRenderTexture.Release();
                Destroy(MapRenderTexture);
            }
            if (_mapRoot != null)
                Destroy(_mapRoot.gameObject);
        }

        private void CreateMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");

            // Balanced architectural maquette palette calibrated for URP directional + local lighting
            _slabMat = MakeLitMat(lit, TriagePalette.FromHex("#DCEAE8"), 0.30f, 0.04f, false);
            _corridorMat = MakeLitMat(lit, TriagePalette.FromHex("#95B6B4"), 0.35f, 0.04f, false);
            _roomNormalMat = MakeLitMat(lit, TriagePalette.FromHex("#7B9EB2"), 0.38f, 0.05f, false);
            _roomHighlightMat = MakeLitMat(lit, TriagePalette.UiAccentTeal, 0.55f, 0.06f, false);
            _roomHighlightMat.EnableKeyword("_EMISSION");
            _roomHighlightMat.SetColor(EmissionColorId, TriagePalette.UiAccentTeal * 0.38f);

            _elevatorMat = MakeLitMat(lit, TriagePalette.FromHex("#0284C7", 0.52f), 0.80f, 0.10f, true);
            _elevatorMat.EnableKeyword("_EMISSION");
            _elevatorMat.SetColor(EmissionColorId, TriagePalette.FromHex("#0284C7") * 0.18f);

            _entranceMat = MakeLitMat(lit, TriagePalette.UiAccentSky, 0.50f, 0.06f, false);
            _entranceMat.EnableKeyword("_EMISSION");
            _entranceMat.SetColor(EmissionColorId, TriagePalette.UiAccentSky * 0.25f);

            _beaconMat = MakeLitMat(lit, TriagePalette.UiAccentTeal, 0.80f, 0.06f, false);
            _beaconMat.EnableKeyword("_EMISSION");
            _beaconMat.SetColor(EmissionColorId, TriagePalette.UiAccentTeal * 0.65f);

            _routeMat = new Material(unlit);
            _routeMat.color = TriagePalette.UiAccentSky;
        }

        private static Material MakeLitMat(Shader shader, Color col, float smoothness, float metallic, bool transparent)
        {
            var m = new Material(shader);
            m.SetColor(BaseColorId, col);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            return m;
        }

        private void Build3DHospitalGeometry()
        {
            var rootGo = new GameObject("Hospital3DMapWorld");
            rootGo.transform.position = MapWorldOrigin;
            _mapRoot = rootGo.transform;

            // Ground plinth beneath the hospital building
            CreateBox("GroundPlinth", _mapRoot, new Vector3(0f, -0.35f, 0f), new Vector3(19.5f, 0.4f, 12.2f),
                MakeLitMat(Shader.Find("Universal Render Pipeline/Lit"), TriagePalette.FromHex("#B5CECB"), 0.30f, 0.04f, false));

            // Glowing architectural entrance canopy at 1F South-Center
            CreateBox("MainEntranceCanopy", _mapRoot, new Vector3(0f, 0.12f, -4.85f), new Vector3(3.4f, 0.24f, 1.3f), _entranceMat);

            // Central Glass Elevator Shaft spanning all 4 floors at (0, Y, +2.6)
            CreateBox("CentralElevatorShaft", _mapRoot, new Vector3(0f, BaseFloorHeight * 2.0f, 2.6f),
                new Vector3(2.2f, BaseFloorHeight * 4.2f, 2.2f), _elevatorMat);

            // Build 4 floors + 6 rooms per floor
            for (int f = 1; f <= FloorCount; f++)
            {
                var floorGo = new GameObject($"Floor_{f}F");
                floorGo.transform.SetParent(_mapRoot, false);
                float y = (f - 1) * BaseFloorHeight;
                floorGo.transform.localPosition = new Vector3(0f, y, 0f);
                _floorRoots[f - 1] = floorGo.transform;
                _floorTargetY[f - 1] = y;

                // Floor structural slab
                CreateBox("FloorSlab", floorGo.transform, new Vector3(0f, 0f, 0f), new Vector3(16.8f, 0.18f, 9.2f), _slabMat);

                // Central main corridor strip along Z = 0 and North-South atrium connector X = 0
                CreateBox("CorridorEW", floorGo.transform, new Vector3(0f, 0.10f, 0f), new Vector3(15.6f, 0.04f, 2.0f), _corridorMat);
                CreateBox("CorridorNS", floorGo.transform, new Vector3(0f, 0.10f, -0.6f), new Vector3(2.2f, 0.04f, 7.6f), _corridorMat);

                // Subtle perimeter architectural trim rails (glass railing feel)
                CreateBox("TrimNorth", floorGo.transform, new Vector3(0f, 0.22f, 4.52f), new Vector3(16.8f, 0.24f, 0.12f), _corridorMat);
                CreateBox("TrimSouth", floorGo.transform, new Vector3(0f, 0.22f, -4.52f), new Vector3(16.8f, 0.24f, 0.12f), _corridorMat);
                CreateBox("TrimEast", floorGo.transform, new Vector3(8.34f, 0.22f, 0f), new Vector3(0.12f, 0.24f, 9.1f), _corridorMat);
                CreateBox("TrimWest", floorGo.transform, new Vector3(-8.34f, 0.22f, 0f), new Vector3(0.12f, 0.24f, 9.1f), _corridorMat);

                // Corner structural columns
                foreach (float cx in new[] { -8.1f, 8.1f })
                {
                    foreach (float cz in new[] { -4.3f, 4.3f })
                    {
                        CreateBox("Column", floorGo.transform, new Vector3(cx, 1.15f, cz), new Vector3(0.24f, 2.2f, 0.24f), _corridorMat);
                    }
                }
            }

            // Populate all 24 rooms from HospitalDirectory
            foreach (var room in HospitalDirectory.Rooms)
            {
                int fIdx = Mathf.Clamp(room.floor - 1, 0, FloorCount - 1);
                var parentFloor = _floorRoots[fIdx];

                var roomGo = new GameObject($"Room_{room.roomId}_{room.departmentName}");
                roomGo.transform.SetParent(parentFloor, false);
                roomGo.transform.localPosition = new Vector3(room.localPosXZ.x, 0.72f, room.localPosXZ.y);

                // Solid interior bay block (lower architectural partition walls feel)
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "RoomVolume";
                body.transform.SetParent(roomGo.transform, false);
                body.transform.localScale = new Vector3(room.sizeXZ.x, 1.18f, room.sizeXZ.y);
                Destroy(body.GetComponent<Collider>());

                var mr = body.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _roomNormalMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;

                // Subtle roof/ceiling frame lip for crisp architectural readability
                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.name = "RoomTrim";
                cap.transform.SetParent(roomGo.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.61f, 0f);
                cap.transform.localScale = new Vector3(room.sizeXZ.x + 0.08f, 0.06f, room.sizeXZ.y + 0.08f);
                Destroy(cap.GetComponent<Collider>());
                cap.GetComponent<MeshRenderer>().sharedMaterial = _corridorMat;

                _roomRenderers[room.roomId] = mr;
                _roomTransforms[room.roomId] = roomGo.transform;
            }

            // Glowing animated 3D location beacon (diamond pin + vertical light pillar)
            var beaconGo = new GameObject("TargetRoomBeacon");
            beaconGo.transform.SetParent(_mapRoot, false);
            _beaconRoot = beaconGo.transform;

            var pin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pin.name = "PinDiamond";
            pin.transform.SetParent(_beaconRoot, false);
            pin.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            pin.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            pin.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            Destroy(pin.GetComponent<Collider>());
            _beaconRenderer = pin.GetComponent<MeshRenderer>();
            _beaconRenderer.sharedMaterial = _beaconMat;

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "BeaconPillar";
            pillar.transform.SetParent(_beaconRoot, false);
            pillar.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            pillar.transform.localScale = new Vector3(0.12f, 0.72f, 0.12f);
            Destroy(pillar.GetComponent<Collider>());
            pillar.GetComponent<MeshRenderer>().sharedMaterial = _beaconMat;

            // Animated 3D navigation path LineRenderer
            var routeGo = new GameObject("NavigationRouteLine");
            routeGo.transform.SetParent(_mapRoot, false);
            _routeLine = routeGo.AddComponent<LineRenderer>();
            _routeLine.useWorldSpace = false;
            _routeLine.startWidth = 0.22f;
            _routeLine.endWidth = 0.22f;
            _routeLine.numCornerVertices = 4;
            _routeLine.numCapVertices = 4;
            _routeLine.sharedMaterial = _routeMat;
        }

        private void SetupMapCameraAndLights()
        {
            MapRenderTexture = new RenderTexture(1024, 640, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear,
                name = "Hospital3DMapRT"
            };
            MapRenderTexture.Create();

            var camGo = new GameObject("HospitalMapCamera");
            camGo.transform.SetParent(_mapRoot, false);
            MapCamera = camGo.AddComponent<Camera>();
            MapCamera.targetTexture = MapRenderTexture;
            MapCamera.clearFlags = CameraClearFlags.SolidColor;
            MapCamera.backgroundColor = TriagePalette.FromHex("#E2EEEC");
            MapCamera.fieldOfView = 35f;
            MapCamera.nearClipPlane = 0.2f;
            MapCamera.farClipPlane = 120f;
            MapCamera.depth = -10;

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;

            // Gentle architectural fill lights (the scene already has main Directional KeyLight)
            var keyLightGo = new GameObject("MapKeyLight");
            keyLightGo.transform.SetParent(_mapRoot, false);
            keyLightGo.transform.localPosition = new Vector3(12f, 18f, -14f);
            var keyPt = keyLightGo.AddComponent<Light>();
            keyPt.type = LightType.Point;
            keyPt.range = 50f;
            keyPt.intensity = 28f;
            keyPt.color = new Color(1.0f, 0.98f, 0.94f);

            var fillLightGo = new GameObject("MapFillLight");
            fillLightGo.transform.SetParent(_mapRoot, false);
            fillLightGo.transform.localPosition = new Vector3(-14f, 14f, 12f);
            var fillPt = fillLightGo.AddComponent<Light>();
            fillPt.type = LightType.Point;
            fillPt.range = 48f;
            fillPt.intensity = 18f;
            fillPt.color = new Color(0.80f, 0.93f, 0.96f);

            _pivot = new Vector3(0f, 3.6f, 0f);
            _targetPivot = _pivot;
            ApplyMapCameraTransform();
        }

        public void SetMapRenderingActive(bool active)
        {
            if (MapCamera != null)
                MapCamera.enabled = active;
        }

        public void HighlightRoom(HospitalRoomInfo room, bool isEmergency)
        {
            EnsureInitialized();
            ActiveRoom = room ?? HospitalDirectory.Rooms[0];
            _isEmergencyHighlight = isEmergency;
            IsolatedFloor = ActiveRoom.floor;
            ViewMode = HospitalMapViewMode.FocusTargetFloor;

            UpdateRoomHighlights();
            ApplyFloorLayoutAndCamera();
        }

        public void SetViewMode(HospitalMapViewMode mode, int singleFloor = -1)
        {
            EnsureInitialized();
            ViewMode = mode;
            if (singleFloor >= 1 && singleFloor <= FloorCount)
                IsolatedFloor = singleFloor;
            ApplyFloorLayoutAndCamera();
        }

        public void ResetOrbitView()
        {
            ApplyFloorLayoutAndCamera();
        }

        public void OrbitByDelta(Vector2 dragDelta)
        {
            _targetYaw += dragDelta.x * 0.42f;
            _targetPitch = Mathf.Clamp(_targetPitch - dragDelta.y * 0.34f, 14f, 76f);
        }

        public void ZoomByScroll(float scrollDelta)
        {
            _targetDistance = Mathf.Clamp(_targetDistance - scrollDelta * 1.4f, 9f, 34f);
        }

        private void UpdateRoomHighlights()
        {
            Color hiColor = _isEmergencyHighlight ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal;
            Color beaconColor = _isEmergencyHighlight ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal;

            _roomHighlightMat.SetColor(BaseColorId, hiColor);
            _roomHighlightMat.SetColor(EmissionColorId, hiColor * 0.38f);
            _beaconMat.SetColor(BaseColorId, beaconColor);
            _beaconMat.SetColor(EmissionColorId, beaconColor * 0.70f);
            _routeMat.color = _isEmergencyHighlight ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentSky;

            foreach (var kv in _roomRenderers)
            {
                bool isTarget = ActiveRoom != null && kv.Key == ActiveRoom.roomId;
                kv.Value.sharedMaterial = isTarget ? _roomHighlightMat : _roomNormalMat;
            }
        }

        private void ApplyFloorLayoutAndCamera()
        {
            int focusFloor = ActiveRoom != null ? ActiveRoom.floor : 1;

            for (int i = 0; i < FloorCount; i++)
            {
                int floorNum = i + 1;
                bool visible = true;
                float y = i * BaseFloorHeight;

                if (ViewMode == HospitalMapViewMode.FocusTargetFloor)
                {
                    // Keep floors <= focusFloor visible at crisp height; hide upper obstructing roofs cleanly
                    visible = floorNum <= focusFloor;
                    y = i * BaseFloorHeight;
                }
                else if (ViewMode == HospitalMapViewMode.AllFloorsExploded)
                {
                    visible = true;
                    y = i * ExplodedFloorSpacing;
                }
                else if (ViewMode == HospitalMapViewMode.SingleFloorOnly)
                {
                    visible = floorNum == IsolatedFloor;
                    y = i * BaseFloorHeight;
                }

                _floorRoots[i].gameObject.SetActive(visible);
                _floorTargetY[i] = y;
            }

            if (ActiveRoom != null && _roomTransforms.TryGetValue(ActiveRoom.roomId, out var rTrans))
            {
                int fIdx = ActiveRoom.floor - 1;
                float targetY = _floorTargetY[fIdx];

                if (ViewMode == HospitalMapViewMode.AllFloorsExploded)
                {
                    _targetPivot = new Vector3(0f, ExplodedFloorSpacing * 1.55f, 0f);
                    _targetDistance = 26.5f;
                    _targetPitch = 30f;
                    _targetYaw = 34f;
                }
                else
                {
                    // Focus slightly biased toward the highlighted room so it sits prominently in frame
                    Vector3 roomLocal = new Vector3(ActiveRoom.localPosXZ.x, targetY + 0.8f, ActiveRoom.localPosXZ.y);
                    _targetPivot = Vector3.Lerp(new Vector3(0f, targetY + 0.5f, 0f), roomLocal, 0.45f);
                    _targetDistance = 17.5f;
                    _targetPitch = 42f;
                    _targetYaw = ActiveRoom.localPosXZ.x >= 0f ? -28f : 28f;
                }
            }
        }

        private void Update()
        {
            if (!_isBuilt || MapCamera == null || !MapCamera.enabled) return;

            // Smooth floor separation
            for (int i = 0; i < FloorCount; i++)
            {
                var pos = _floorRoots[i].localPosition;
                pos.y = Mathf.Lerp(pos.y, _floorTargetY[i], Time.deltaTime * 8f);
                _floorRoots[i].localPosition = pos;
            }

            // Smooth orbit camera
            _yaw = Mathf.LerpAngle(_yaw, _targetYaw, Time.deltaTime * 8f);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, Time.deltaTime * 8f);
            _distance = Mathf.Lerp(_distance, _targetDistance, Time.deltaTime * 8f);
            _pivot = Vector3.Lerp(_pivot, _targetPivot, Time.deltaTime * 8f);
            ApplyMapCameraTransform();

            // Animate pulsing highlight & beacon pin over target room
            if (ActiveRoom != null && _roomTransforms.TryGetValue(ActiveRoom.roomId, out var roomTf))
            {
                bool floorVisible = _floorRoots[ActiveRoom.floor - 1].gameObject.activeSelf;
                _beaconRoot.gameObject.SetActive(floorVisible);
                if (floorVisible)
                {
                    float bob = 0.22f * Mathf.Sin(Time.time * 4.2f);
                    _beaconRoot.position = roomTf.position + new Vector3(0f, 0.85f + bob, 0f);
                    _beaconRoot.Rotate(0f, 75f * Time.deltaTime, 0f);

                    Color baseHi = _isEmergencyHighlight ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal;
                    float pulse = 0.25f + 0.22f * Mathf.Sin(Time.time * 4.5f);
                    _roomHighlightMat.SetColor(EmissionColorId, baseHi * pulse);
                }
                UpdateNavigationRouteLine();
            }
        }

        private void UpdateNavigationRouteLine()
        {
            if (_routeLine == null || ActiveRoom == null) return;
            bool showRoute = _floorRoots[ActiveRoom.floor - 1].gameObject.activeSelf && ViewMode != HospitalMapViewMode.SingleFloorOnly;
            _routeLine.enabled = showRoute;
            if (!showRoute) return;

            float y1F = _floorRoots[0].localPosition.y + 0.26f;
            float yTarget = _floorRoots[ActiveRoom.floor - 1].localPosition.y + 0.26f;
            Vector2 rxz = ActiveRoom.localPosXZ;
            float doorZ = rxz.y > 0f ? 0.55f : -0.55f;

            var pts = new List<Vector3>
            {
                new Vector3(HospitalDirectory.MainEntranceXZ.x, y1F, HospitalDirectory.MainEntranceXZ.y),
                new Vector3(0f, y1F, 0f)
            };

            if (ActiveRoom.floor > 1)
            {
                pts.Add(new Vector3(HospitalDirectory.ElevatorCoreXZ.x, y1F, HospitalDirectory.ElevatorCoreXZ.y));
                pts.Add(new Vector3(HospitalDirectory.ElevatorCoreXZ.x, yTarget, HospitalDirectory.ElevatorCoreXZ.y));
                pts.Add(new Vector3(0f, yTarget, 0f));
            }

            pts.Add(new Vector3(rxz.x, yTarget, 0f));
            pts.Add(new Vector3(rxz.x, yTarget, doorZ));
            pts.Add(new Vector3(rxz.x, yTarget + 0.55f, rxz.y));

            _routeLine.positionCount = pts.Count;
            _routeLine.SetPositions(pts.ToArray());
        }

        private void ApplyMapCameraTransform()
        {
            if (MapCamera == null) return;
            Vector3 worldPivot = MapWorldOrigin + _pivot;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -_distance);
            MapCamera.transform.position = worldPivot + offset;
            MapCamera.transform.LookAt(worldPivot);
        }

        /// <summary>
        /// Projects the active room beacon into normalized [0..1] viewport coordinates of the MapCamera
        /// so crisp 2D uGUI room callout labels track the 3D highlighted room seamlessly.
        /// </summary>
        public bool TryGetTargetRoomViewportPos(out Vector2 vp01)
        {
            vp01 = Vector2.zero;
            if (MapCamera == null || ActiveRoom == null || !_roomTransforms.TryGetValue(ActiveRoom.roomId, out var tf))
                return false;
            if (!_floorRoots[ActiveRoom.floor - 1].gameObject.activeSelf)
                return false;
            Vector3 wp = tf.position + new Vector3(0f, 2.35f, 0f);
            Vector3 v = MapCamera.WorldToViewportPoint(wp);
            if (v.z <= 0f) return false;
            vp01 = new Vector2(v.x, v.y);
            return true;
        }

        public bool TryGetEntranceViewportPos(out Vector2 vp01)
        {
            vp01 = Vector2.zero;
            if (MapCamera == null || _floorRoots[0] == null || !_floorRoots[0].gameObject.activeSelf)
                return false;
            Vector3 wp = MapWorldOrigin + new Vector3(0f, _floorRoots[0].localPosition.y + 0.65f, -4.9f);
            Vector3 v = MapCamera.WorldToViewportPoint(wp);
            if (v.z <= 0f) return false;
            vp01 = new Vector2(v.x, v.y);
            return true;
        }

        public bool TryGetElevatorViewportPos(out Vector2 vp01)
        {
            vp01 = Vector2.zero;
            int f = ActiveRoom != null ? ActiveRoom.floor : 1;
            int idx = Mathf.Clamp(f - 1, 0, FloorCount - 1);
            if (MapCamera == null || _floorRoots[idx] == null || !_floorRoots[idx].gameObject.activeSelf)
                return false;
            Vector3 wp = MapWorldOrigin + new Vector3(0f, _floorRoots[idx].localPosition.y + 1.45f, 2.6f);
            Vector3 v = MapCamera.WorldToViewportPoint(wp);
            if (v.z <= 0f) return false;
            vp01 = new Vector2(v.x, v.y);
            return true;
        }

        public bool TryGetRoomViewportPos(string roomId, out Vector2 vp01)
        {
            vp01 = Vector2.zero;
            if (MapCamera == null || !_roomTransforms.TryGetValue(roomId, out var tf))
                return false;
            if (!tf.gameObject.activeInHierarchy)
                return false;
            Vector3 wp = tf.position + new Vector3(0f, 0.72f, 0f);
            Vector3 v = MapCamera.WorldToViewportPoint(wp);
            if (v.z <= 0f) return false;
            vp01 = new Vector2(v.x, v.y);
            return true;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}

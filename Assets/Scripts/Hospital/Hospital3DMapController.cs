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
        FocusTargetFloor,   // Target floor & below visible as clean architectural cutaway; upper floors hidden
        AllFloorsExploded,  // All 4 floors + rooftop fanned vertically with glass curtain accents
        SingleFloorOnly     // Isolated single floor plan cutaway
    }

    /// <summary>
    /// Realistic Architectural 3D Virtual 4-Story Hospital Wayfinding Model rendered to RenderTexture.
    /// Features landscaped entrance plaza, portico with medical cross, glass curtain mullions,
    /// central glass elevator + stairwell core, 1F lobby reception desk & seating, rooftop helipad/skylight,
    /// and 24 open-top cutaway clinic rooms complete with partition walls, doorways, consultation desks,
    /// monitors, chairs, and examination beds.
    /// </summary>
    public class Hospital3DMapController : MonoBehaviour
    {
        public RenderTexture MapRenderTexture { get; private set; }
        public Camera MapCamera { get; private set; }
        public HospitalRoomInfo ActiveRoom { get; private set; }
        public HospitalMapViewMode ViewMode { get; private set; } = HospitalMapViewMode.FocusTargetFloor;
        public int IsolatedFloor { get; private set; } = 1;

        private const int FloorCount = 4;
        private const float BaseFloorHeight = 2.85f;
        private const float ExplodedFloorSpacing = 4.15f;
        private static readonly Vector3 MapWorldOrigin = new Vector3(120f, 0f, 0f);

        private Transform _mapRoot;
        private Transform _roofRoot;
        private float _roofTargetY;
        private readonly Transform[] _floorRoots = new Transform[FloorCount];
        private readonly float[] _floorTargetY = new float[FloorCount];

        private class RoomVisuals
        {
            public Transform Root;
            public MeshRenderer FloorRenderer;
            public readonly List<MeshRenderer> WallRenderers = new List<MeshRenderer>();
            public GameObject HighlightFrame;
        }

        private readonly Dictionary<string, RoomVisuals> _roomVisuals = new Dictionary<string, RoomVisuals>();

        private Transform _beaconRoot;
        private Transform _beaconSpinPart;
        private Transform _routeDashContainer;
        private readonly List<Transform> _routeDashes = new List<Transform>();
        private static readonly Color TargetOrangeColor = TriagePalette.FromHex("#F97316");
        private static readonly Color TargetOrangeFloorColor = TriagePalette.FromHex("#FB923C");
        private static readonly Color TargetOrangeDeepColor = TriagePalette.FromHex("#EA580C");
        private static readonly Color RouteGoldColor = TriagePalette.FromHex("#D99600");
        private static readonly Color RouteGoldGlowColor = TriagePalette.FromHex("#C47F00");

        // Architectural Materials
        private Material _plazaMat;
        private Material _roadMat;
        private Material _grassMat;
        private Material _treeFoliageMat;
        private Material _treeTrunkMat;
        private Material _slabMat;
        private Material _corridorMat;
        private Material _exteriorWallMat;
        private Material _mullionMat;
        private Material _glassWallMat;
        private Material _interiorWallMat;
        private Material _interiorWallHighlightMat;
        private Material _roomFloorMat;
        private Material _roomFloorHighlightMat;
        private Material _highlightOverlayMat;
        private Material _woodDeskMat;
        private Material _bedWhiteMat;
        private Material _bedSheetMat;
        private Material _monitorMat;
        private Material _elevatorGlassMat;
        private Material _elevatorCarMat;
        private Material _entranceCanopyMat;
        private Material _medicalCrossMat;
        private Material _beaconMat;
        private Material _routeMat;
        private Material _roofPadMat;

        private float _yaw = 34f;
        private float _pitch = 38f;
        private float _distance = 19.5f;
        private float _targetYaw = 34f;
        private float _targetPitch = 38f;
        private float _targetDistance = 19.5f;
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

            CreateMaterials();
            Build3DHospitalCampus();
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

            // Site & Landscape
            _plazaMat = MakeLitMat(lit, TriagePalette.FromHex("#CBD8D8"), 0.25f, 0.02f, false);
            _roadMat = MakeLitMat(lit, TriagePalette.FromHex("#6B7E8A"), 0.20f, 0.02f, false);
            _grassMat = MakeLitMat(lit, TriagePalette.FromHex("#79B08E"), 0.18f, 0.0f, false);
            _treeFoliageMat = MakeLitMat(lit, TriagePalette.FromHex("#4E8E6E"), 0.22f, 0.0f, false);
            _treeTrunkMat = MakeLitMat(lit, TriagePalette.FromHex("#7C5C47"), 0.15f, 0.0f, false);

            // Architecture
            _slabMat = MakeLitMat(lit, TriagePalette.FromHex("#E6EFEF"), 0.30f, 0.04f, false);
            _corridorMat = MakeLitMat(lit, TriagePalette.FromHex("#D3E3E1"), 0.48f, 0.04f, false);
            _exteriorWallMat = MakeLitMat(lit, TriagePalette.FromHex("#C4D5DA"), 0.35f, 0.06f, false);
            _mullionMat = MakeLitMat(lit, TriagePalette.FromHex("#607D8B"), 0.55f, 0.35f, false);
            _glassWallMat = MakeLitMat(lit, TriagePalette.FromHex("#88C9DF", 0.30f), 0.90f, 0.10f, true);

            // Interior Rooms & Furniture
            _interiorWallMat = MakeLitMat(lit, TriagePalette.FromHex("#B5C9D1"), 0.32f, 0.02f, false);
            _interiorWallHighlightMat = MakeLitMat(lit, TargetOrangeColor, 0.50f, 0.06f, false);
            _interiorWallHighlightMat.EnableKeyword("_EMISSION");
            _interiorWallHighlightMat.SetColor(EmissionColorId, TargetOrangeColor * 0.32f);

            _roomFloorMat = MakeLitMat(lit, TriagePalette.FromHex("#F4F7F6"), 0.35f, 0.02f, false);
            _roomFloorHighlightMat = MakeLitMat(lit, TargetOrangeFloorColor, 0.55f, 0.05f, false);
            _roomFloorHighlightMat.EnableKeyword("_EMISSION");
            _roomFloorHighlightMat.SetColor(EmissionColorId, TargetOrangeColor * 0.48f);

            _highlightOverlayMat = MakeLitMat(lit, new Color(TargetOrangeColor.r, TargetOrangeColor.g, TargetOrangeColor.b, 0.24f), 0.7f, 0.05f, true);
            _highlightOverlayMat.EnableKeyword("_EMISSION");
            _highlightOverlayMat.SetColor(EmissionColorId, TargetOrangeColor * 0.45f);

            _woodDeskMat = MakeLitMat(lit, TriagePalette.FromHex("#C59F76"), 0.42f, 0.02f, false);
            _bedWhiteMat = MakeLitMat(lit, TriagePalette.FromHex("#F9FBFB"), 0.35f, 0.02f, false);
            _bedSheetMat = MakeLitMat(lit, TriagePalette.FromHex("#6CC2BD"), 0.25f, 0.0f, false);
            _monitorMat = MakeLitMat(lit, TriagePalette.FromHex("#273A4A"), 0.70f, 0.20f, false);

            // Elevator, Entrance & Signage
            _elevatorGlassMat = MakeLitMat(lit, TriagePalette.FromHex("#38BDF8", 0.36f), 0.92f, 0.10f, true);
            _elevatorCarMat = MakeLitMat(lit, TriagePalette.FromHex("#45657A"), 0.65f, 0.45f, false);
            _entranceCanopyMat = MakeLitMat(lit, TriagePalette.FromHex("#0284C7"), 0.55f, 0.12f, false);
            _medicalCrossMat = MakeLitMat(lit, TriagePalette.FromHex("#E11D48"), 0.50f, 0.05f, false);
            _medicalCrossMat.EnableKeyword("_EMISSION");
            _medicalCrossMat.SetColor(EmissionColorId, TriagePalette.FromHex("#E11D48") * 0.35f);

            _roofPadMat = MakeLitMat(lit, TriagePalette.FromHex("#516875"), 0.30f, 0.05f, false);

            _beaconMat = MakeLitMat(lit, TargetOrangeColor, 0.75f, 0.08f, false);
            _beaconMat.EnableKeyword("_EMISSION");
            _beaconMat.SetColor(EmissionColorId, TargetOrangeColor * 0.45f);

            // Rich metallic gold material for high-contrast 3D dashed wayfinding path
            _routeMat = MakeLitMat(lit, RouteGoldColor, 0.78f, 0.45f, false);
            _routeMat.EnableKeyword("_EMISSION");
            _routeMat.SetColor(EmissionColorId, RouteGoldGlowColor * 0.42f);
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

        private void Build3DHospitalCampus()
        {
            var rootGo = new GameObject("Hospital3DMapWorld");
            rootGo.transform.position = MapWorldOrigin;
            _mapRoot = rootGo.transform;

            BuildCampusSite();

            // Central Glass Elevator Core + Twin Elevator Cars (spans all 4 floors)
            BuildElevatorAndStairCore();

            // Build 4 realistic architectural cutaway floors
            for (int f = 1; f <= FloorCount; f++)
            {
                BuildFloor(f);
            }

            // Build architectural roof with skylight & helipad (visible in AllFloorsExploded mode)
            BuildRoofStructure();

            // Build all 24 furnished cutaway clinic rooms
            foreach (var room in HospitalDirectory.Rooms)
            {
                BuildFurnishedCutawayRoom(room);
            }

            // Glowing floating location pin + vertical beacon
            BuildBeaconAndRoute();
        }

        private void BuildCampusSite()
        {
            var site = new GameObject("CampusSite");
            site.transform.SetParent(_mapRoot, false);

            // Outer ground base
            CreateBox("SiteBase", site.transform, new Vector3(0f, -0.45f, -0.8f), new Vector3(26.5f, 0.45f, 17.5f), _plazaMat, false);

            // Front hospital driveway & ambulance drop-off loop
            CreateBox("FrontRoad", site.transform, new Vector3(0f, -0.21f, -7.2f), new Vector3(25.5f, 0.05f, 2.8f), _roadMat, false);
            // Crosswalk stripes at main entrance
            for (int i = -2; i <= 2; i++)
            {
                CreateBox($"Crosswalk_{i}", site.transform, new Vector3(i * 0.65f, -0.175f, -6.4f), new Vector3(0.32f, 0.02f, 1.0f), _bedWhiteMat, false);
            }

            // Landscaped green lawn planters flanking entrance plaza
            CreateBox("LawnLeft", site.transform, new Vector3(-8.2f, -0.18f, -5.2f), new Vector3(6.8f, 0.14f, 2.2f), _grassMat, false);
            CreateBox("LawnRight", site.transform, new Vector3(8.2f, -0.18f, -5.2f), new Vector3(6.8f, 0.14f, 2.2f), _grassMat, false);
            CreateBox("LawnNorth", site.transform, new Vector3(0f, -0.18f, 6.2f), new Vector3(22.0f, 0.14f, 2.2f), _grassMat, false);

            // Stylized architectural trees around the hospital campus
            Vector3[] treeSpots =
            {
                new(-10.5f, -0.12f, -5.2f), new(-6.2f, -0.12f, -5.3f),
                new(6.2f, -0.12f, -5.3f), new(10.5f, -0.12f, -5.2f),
                new(-10.8f, -0.12f, 1.5f), new(10.8f, -0.12f, 1.5f),
                new(-7.5f, -0.12f, 6.2f), new(7.5f, -0.12f, 6.2f)
            };
            for (int i = 0; i < treeSpots.Length; i++)
            {
                BuildStylizedTree(site.transform, treeSpots[i], 0.85f + (i % 3) * 0.14f);
            }

            // Main Entrance Architectural Portico Canopy + Pillars + Red Medical Cross Emblem!
            var portico = new GameObject("EntrancePortico");
            portico.transform.SetParent(site.transform, false);
            CreateBox("EntranceSteps", portico.transform, new Vector3(0f, -0.12f, -4.95f), new Vector3(4.6f, 0.18f, 1.6f), _slabMat, false);
            CreateBox("PorticoCanopy", portico.transform, new Vector3(0f, 1.75f, -5.2f), new Vector3(4.8f, 0.24f, 2.1f), _entranceCanopyMat, true);
            CreateBox("PorticoPillarL", portico.transform, new Vector3(-2.05f, 0.82f, -5.95f), new Vector3(0.24f, 1.75f, 0.24f), _mullionMat, true);
            CreateBox("PorticoPillarR", portico.transform, new Vector3(2.05f, 0.82f, -5.95f), new Vector3(0.24f, 1.75f, 0.24f), _mullionMat, true);
            // Iconic Medical Cross Signboard mounted above portico
            CreateBox("CrossBackplate", portico.transform, new Vector3(0f, 2.25f, -6.18f), new Vector3(1.15f, 0.88f, 0.14f), _bedWhiteMat, false);
            CreateBox("CrossBarH", portico.transform, new Vector3(0f, 2.25f, -6.26f), new Vector3(0.62f, 0.18f, 0.06f), _medicalCrossMat, false);
            CreateBox("CrossBarV", portico.transform, new Vector3(0f, 2.25f, -6.26f), new Vector3(0.18f, 0.62f, 0.06f), _medicalCrossMat, false);
        }

        private void BuildStylizedTree(Transform parent, Vector3 pos, float scale)
        {
            var tGo = new GameObject("Tree");
            tGo.transform.SetParent(parent, false);
            tGo.transform.localPosition = pos;
            tGo.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(tGo.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            trunk.transform.localScale = new Vector3(0.16f, 0.45f, 0.16f);
            Destroy(trunk.GetComponent<Collider>());
            trunk.GetComponent<MeshRenderer>().sharedMaterial = _treeTrunkMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.transform.SetParent(tGo.transform, false);
            crown.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            crown.transform.localScale = new Vector3(1.05f, 0.92f, 1.05f);
            Destroy(crown.GetComponent<Collider>());
            crown.GetComponent<MeshRenderer>().sharedMaterial = _treeFoliageMat;
        }

        private void BuildElevatorAndStairCore()
        {
            var core = new GameObject("CentralElevatorCore");
            core.transform.SetParent(_mapRoot, false);
            float totalH = BaseFloorHeight * FloorCount + 0.6f;

            // Glass elevator shaft housing
            CreateBox("ElevatorGlassHousing", core.transform, new Vector3(0f, totalH * 0.5f, 2.75f),
                new Vector3(2.4f, totalH, 2.1f), _elevatorGlassMat, false);

            // 4 crisp steel corner rails on the elevator shaft
            foreach (float sx in new[] { -1.16f, 1.16f })
            {
                foreach (float sz in new[] { 1.74f, 3.76f })
                {
                    CreateBox("ShaftRail", core.transform, new Vector3(sx, totalH * 0.5f, sz),
                        new Vector3(0.12f, totalH, 0.12f), _mullionMat, false);
                }
            }

            // Two realistic elevator cabins visible inside the glass shaft
            CreateBox("ElevatorCarLeft", core.transform, new Vector3(-0.55f, BaseFloorHeight * 1.32f, 2.75f),
                new Vector3(0.88f, 1.35f, 1.45f), _elevatorCarMat, false);
            CreateBox("ElevatorCarRight", core.transform, new Vector3(0.55f, BaseFloorHeight * 2.35f, 2.75f),
                new Vector3(0.88f, 1.35f, 1.45f), _elevatorCarMat, false);
        }

        private void BuildFloor(int floorNum)
        {
            var floorGo = new GameObject($"Floor_{floorNum}F");
            floorGo.transform.SetParent(_mapRoot, false);
            float y = (floorNum - 1) * BaseFloorHeight;
            floorGo.transform.localPosition = new Vector3(0f, y, 0f);
            _floorRoots[floorNum - 1] = floorGo.transform;
            _floorTargetY[floorNum - 1] = y;

            // Thick architectural concrete floor plate with recessed fascia edge
            CreateBox("StructuralSlab", floorGo.transform, new Vector3(0f, 0f, 0f), new Vector3(17.2f, 0.24f, 9.5f), _slabMat, true);
            CreateBox("ExteriorSpandrelN", floorGo.transform, new Vector3(0f, 0.04f, 4.78f), new Vector3(17.4f, 0.34f, 0.14f), _exteriorWallMat, false);
            CreateBox("ExteriorSpandrelS", floorGo.transform, new Vector3(0f, 0.04f, -4.78f), new Vector3(17.4f, 0.34f, 0.14f), _exteriorWallMat, false);
            CreateBox("ExteriorSpandrelE", floorGo.transform, new Vector3(8.66f, 0.04f, 0f), new Vector3(0.14f, 0.34f, 9.65f), _exteriorWallMat, false);
            CreateBox("ExteriorSpandrelW", floorGo.transform, new Vector3(-8.66f, 0.04f, 0f), new Vector3(0.14f, 0.34f, 9.65f), _exteriorWallMat, false);

            // Polished central hospital hallway tile flooring
            CreateBox("MainCorridorEW", floorGo.transform, new Vector3(0f, 0.135f, 0f), new Vector3(16.6f, 0.03f, 2.25f), _corridorMat, false);
            CreateBox("MainCorridorNS", floorGo.transform, new Vector3(0f, 0.135f, -0.55f), new Vector3(2.4f, 0.03f, 7.9f), _corridorMat, false);

            // Architectural glass curtain perimeter walls + vertical aluminum mullions (realistic modern building facade!)
            float wallH = 1.65f;
            float wallY = 0.12f + wallH * 0.5f;
            // North facade glass wall
            CreateBox("CurtainGlassN", floorGo.transform, new Vector3(0f, wallY, 4.70f), new Vector3(17.0f, wallH, 0.08f), _glassWallMat, false);
            // East & West facade glass walls
            CreateBox("CurtainGlassE", floorGo.transform, new Vector3(8.56f, wallY, 0f), new Vector3(0.08f, wallH, 9.35f), _glassWallMat, false);
            CreateBox("CurtainGlassW", floorGo.transform, new Vector3(-8.56f, wallY, 0f), new Vector3(0.08f, wallH, 9.35f), _glassWallMat, false);
            // South facade glass (split on 1F to leave open Entrance Lobby doors!)
            if (floorNum == 1)
            {
                CreateBox("CurtainGlassSL", floorGo.transform, new Vector3(-5.1f, wallY, -4.70f), new Vector3(6.8f, wallH, 0.08f), _glassWallMat, false);
                CreateBox("CurtainGlassSR", floorGo.transform, new Vector3(5.1f, wallY, -4.70f), new Vector3(6.8f, wallH, 0.08f), _glassWallMat, false);
            }
            else
            {
                CreateBox("CurtainGlassS", floorGo.transform, new Vector3(0f, wallY, -4.70f), new Vector3(17.0f, wallH, 0.08f), _glassWallMat, false);
            }

            // Sleek vertical architectural aluminum mullions along North/South & East/West facades
            for (float mx = -8.56f; mx <= 8.6f; mx += 2.85f)
            {
                CreateBox("MullionN", floorGo.transform, new Vector3(mx, wallY, 4.72f), new Vector3(0.11f, wallH + 0.12f, 0.14f), _mullionMat, false);
                if (floorNum > 1 || Mathf.Abs(mx) > 1.6f)
                    CreateBox("MullionS", floorGo.transform, new Vector3(mx, wallY, -4.72f), new Vector3(0.11f, wallH + 0.12f, 0.14f), _mullionMat, false);
            }
            for (float mz = -4.6f; mz <= 4.7f; mz += 2.3f)
            {
                CreateBox("MullionE", floorGo.transform, new Vector3(8.58f, wallY, mz), new Vector3(0.14f, wallH + 0.12f, 0.11f), _mullionMat, false);
                CreateBox("MullionW", floorGo.transform, new Vector3(-8.58f, wallY, mz), new Vector3(0.14f, wallH + 0.12f, 0.11f), _mullionMat, false);
            }

            // Corridor waiting benches & nurse/triage station details
            if (floorNum == 1)
            {
                // 1F Lobby Triage Reception Counter right inside entrance!
                CreateBox("LobbyReceptionDesk", floorGo.transform, new Vector3(-1.35f, 0.56f, -1.55f), new Vector3(1.5f, 0.82f, 0.55f), _woodDeskMat, true);
                CreateBox("LobbyReceptionTop", floorGo.transform, new Vector3(-1.35f, 0.99f, -1.55f), new Vector3(1.6f, 0.06f, 0.65f), _bedWhiteMat, false);
                CreateBox("LobbyMonitor", floorGo.transform, new Vector3(-1.35f, 1.18f, -1.55f), new Vector3(0.42f, 0.28f, 0.06f), _monitorMat, false);
            }
            else
            {
                // Upper floor waiting lounge benches in atrium facing elevator
                CreateBox("WaitingBenchL", floorGo.transform, new Vector3(-2.6f, 0.36f, 0.72f), new Vector3(1.5f, 0.32f, 0.48f), _bedSheetMat, true);
                CreateBox("WaitingBenchR", floorGo.transform, new Vector3(2.6f, 0.36f, 0.72f), new Vector3(1.5f, 0.32f, 0.48f), _bedSheetMat, true);
            }

            // Architectural Staircase beside Elevator Shaft (East of elevator)
            for (int step = 0; step < 6; step++)
            {
                CreateBox($"Stair_{step}", floorGo.transform,
                    new Vector3(2.15f, 0.26f + step * 0.22f, 2.0f + step * 0.24f),
                    new Vector3(1.1f, 0.16f, 0.26f), _exteriorWallMat, false);
            }
        }

        private void BuildRoofStructure()
        {
            var roofGo = new GameObject("HospitalRoof");
            roofGo.transform.SetParent(_mapRoot, false);
            _roofRoot = roofGo.transform;
            _roofTargetY = FloorCount * BaseFloorHeight;
            _roofRoot.localPosition = new Vector3(0f, _roofTargetY, 0f);

            // Roof slab + parapet wall
            CreateBox("RoofSlab", _roofRoot, new Vector3(0f, 0f, 0f), new Vector3(17.4f, 0.28f, 9.7f), _slabMat, true);
            CreateBox("ParapetN", _roofRoot, new Vector3(0f, 0.32f, 4.75f), new Vector3(17.4f, 0.45f, 0.22f), _exteriorWallMat, false);
            CreateBox("ParapetS", _roofRoot, new Vector3(0f, 0.32f, -4.75f), new Vector3(17.4f, 0.45f, 0.22f), _exteriorWallMat, false);
            CreateBox("ParapetE", _roofRoot, new Vector3(8.60f, 0.32f, 0f), new Vector3(0.22f, 0.45f, 9.6f), _exteriorWallMat, false);
            CreateBox("ParapetW", _roofRoot, new Vector3(-8.60f, 0.32f, 0f), new Vector3(0.22f, 0.45f, 9.6f), _exteriorWallMat, false);

            // Glass atrium skylight over elevator hall
            CreateBox("AtriumSkylight", _roofRoot, new Vector3(0f, 0.42f, 2.75f), new Vector3(3.2f, 0.55f, 2.8f), _elevatorGlassMat, false);

            // Rooftop Emergency Helipad ('H' emblem)
            var heli = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            heli.name = "HelipadDisc";
            heli.transform.SetParent(_roofRoot, false);
            heli.transform.localPosition = new Vector3(-5.0f, 0.18f, -0.5f);
            heli.transform.localScale = new Vector3(4.2f, 0.08f, 4.2f);
            Destroy(heli.GetComponent<Collider>());
            heli.GetComponent<MeshRenderer>().sharedMaterial = _roofPadMat;

            CreateBox("HeliH_L", _roofRoot, new Vector3(-5.55f, 0.25f, -0.5f), new Vector3(0.24f, 0.04f, 1.8f), _bedWhiteMat, false);
            CreateBox("HeliH_R", _roofRoot, new Vector3(-4.45f, 0.25f, -0.5f), new Vector3(0.24f, 0.04f, 1.8f), _bedWhiteMat, false);
            CreateBox("HeliH_M", _roofRoot, new Vector3(-5.0f, 0.25f, -0.5f), new Vector3(1.1f, 0.04f, 0.24f), _bedWhiteMat, false);

            // HVAC / rooftop mechanical penthouse on East roof
            CreateBox("Penthouse", _roofRoot, new Vector3(5.2f, 0.65f, -0.5f), new Vector3(3.8f, 1.0f, 2.8f), _exteriorWallMat, true);
        }

        private void BuildFurnishedCutawayRoom(HospitalRoomInfo room)
        {
            int fIdx = Mathf.Clamp(room.floor - 1, 0, FloorCount - 1);
            var parentFloor = _floorRoots[fIdx];

            var roomGo = new GameObject($"Room_{room.roomId}_{room.departmentName}");
            roomGo.transform.SetParent(parentFloor, false);
            roomGo.transform.localPosition = new Vector3(room.localPosXZ.x, 0.14f, room.localPosXZ.y);

            var vis = new RoomVisuals { Root = roomGo.transform };

            float w = room.sizeXZ.x;
            float d = room.sizeXZ.y;
            float wallH = 1.38f;
            float wallT = 0.11f;
            bool doorFacesSouth = room.localPosXZ.y > 0f; // North rooms open South toward corridor; South rooms open North

            // 1. Interior Room Tile Floor
            var floorGo = CreateBox("RoomFloor", roomGo.transform, new Vector3(0f, 0.02f, 0f), new Vector3(w - 0.06f, 0.04f, d - 0.06f), _roomFloorMat, false);
            vis.FloorRenderer = floorGo.GetComponent<MeshRenderer>();

            // 2. Open-Top Cutaway Partition Walls with a real Doorway Opening facing the corridor!
            float halfW = w * 0.5f;
            float halfD = d * 0.5f;
            float doorWidth = 0.92f;
            float sideSegW = Mathf.Max(0.2f, (w - doorWidth) * 0.5f);

            // Left & Right side partition walls
            vis.WallRenderers.Add(CreateBox("WallW", roomGo.transform, new Vector3(-halfW + wallT * 0.5f, wallH * 0.5f, 0f), new Vector3(wallT, wallH, d), _interiorWallMat, true).GetComponent<MeshRenderer>());
            vis.WallRenderers.Add(CreateBox("WallE", roomGo.transform, new Vector3(halfW - wallT * 0.5f, wallH * 0.5f, 0f), new Vector3(wallT, wallH, d), _interiorWallMat, true).GetComponent<MeshRenderer>());

            // Back solid wall (away from corridor)
            float backZ = doorFacesSouth ? (halfD - wallT * 0.5f) : (-halfD + wallT * 0.5f);
            vis.WallRenderers.Add(CreateBox("WallBack", roomGo.transform, new Vector3(0f, wallH * 0.5f, backZ), new Vector3(w, wallH, wallT), _interiorWallMat, true).GetComponent<MeshRenderer>());

            // Corridor-facing wall split cleanly around doorway opening + doorway lintel header
            float frontZ = doorFacesSouth ? (-halfD + wallT * 0.5f) : (halfD - wallT * 0.5f);
            vis.WallRenderers.Add(CreateBox("WallFrontL", roomGo.transform, new Vector3(-halfW + sideSegW * 0.5f, wallH * 0.5f, frontZ), new Vector3(sideSegW, wallH, wallT), _interiorWallMat, true).GetComponent<MeshRenderer>());
            vis.WallRenderers.Add(CreateBox("WallFrontR", roomGo.transform, new Vector3(halfW - sideSegW * 0.5f, wallH * 0.5f, frontZ), new Vector3(sideSegW, wallH, wallT), _interiorWallMat, true).GetComponent<MeshRenderer>());
            CreateBox("DoorHeader", roomGo.transform, new Vector3(0f, wallH - 0.14f, frontZ), new Vector3(doorWidth, 0.24f, wallT), _mullionMat, false);

            // 3. Miniature Interior Medical Furniture (Doctor Consultation Desk + Monitor + Chairs + Clinical Exam Bed!)
            float backSign = doorFacesSouth ? 1f : -1f;
            // Doctor desk on left-back corner
            CreateBox("DoctorDesk", roomGo.transform, new Vector3(-halfW * 0.36f, 0.38f, backSign * halfD * 0.32f), new Vector3(0.95f, 0.52f, 0.52f), _woodDeskMat, true);
            CreateBox("DeskMonitor", roomGo.transform, new Vector3(-halfW * 0.36f, 0.78f, backSign * halfD * 0.36f), new Vector3(0.36f, 0.24f, 0.05f), _monitorMat, false);
            // Doctor & Patient chairs
            CreateBox("DoctorChair", roomGo.transform, new Vector3(-halfW * 0.36f, 0.28f, backSign * halfD * 0.65f), new Vector3(0.34f, 0.38f, 0.34f), _mullionMat, false);
            CreateBox("PatientChair", roomGo.transform, new Vector3(-halfW * 0.32f, 0.26f, -backSign * halfD * 0.08f), new Vector3(0.32f, 0.34f, 0.32f), _bedSheetMat, false);

            // Examination bed on right side of clinic room
            CreateBox("ExamBedBase", roomGo.transform, new Vector3(halfW * 0.42f, 0.26f, backSign * halfD * 0.12f), new Vector3(0.72f, 0.34f, 1.48f), _bedWhiteMat, true);
            CreateBox("ExamBedSheet", roomGo.transform, new Vector3(halfW * 0.42f, 0.46f, backSign * halfD * 0.04f), new Vector3(0.68f, 0.08f, 1.08f), _bedSheetMat, false);
            CreateBox("ExamBedPillow", roomGo.transform, new Vector3(halfW * 0.42f, 0.49f, backSign * halfD * 0.64f), new Vector3(0.48f, 0.12f, 0.28f), _bedWhiteMat, false);

            // 4. Translucent Glowing Highlight Volume (only active on the currently highlighted department!)
            var hl = CreateBox("HighlightVolume", roomGo.transform, new Vector3(0f, wallH * 0.48f, 0f), new Vector3(w - 0.18f, wallH * 0.92f, d - 0.18f), _highlightOverlayMat, false);
            hl.SetActive(false);
            vis.HighlightFrame = hl;

            _roomVisuals[room.roomId] = vis;
        }

        private void BuildBeaconAndRoute()
        {
            var beaconGo = new GameObject("TargetRoomBeacon");
            beaconGo.transform.SetParent(_mapRoot, false);
            _beaconRoot = beaconGo.transform;

            var pin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pin.name = "PinDiamond";
            pin.transform.SetParent(_beaconRoot, false);
            pin.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            pin.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            pin.transform.localScale = new Vector3(0.52f, 0.52f, 0.52f);
            Destroy(pin.GetComponent<Collider>());
            pin.GetComponent<MeshRenderer>().sharedMaterial = _beaconMat;
            _beaconSpinPart = pin.transform;

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "BeaconStem";
            pillar.transform.SetParent(_beaconRoot, false);
            pillar.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            pillar.transform.localScale = new Vector3(0.10f, 0.68f, 0.10f);
            Destroy(pillar.GetComponent<Collider>());
            pillar.GetComponent<MeshRenderer>().sharedMaterial = _beaconMat;

            var routeGo = new GameObject("NavigationRouteDashes");
            routeGo.transform.SetParent(_mapRoot, false);
            _routeDashContainer = routeGo.transform;
        }

        private void SetupMapCameraAndLights()
        {
            MapRenderTexture = new RenderTexture(1200, 750, 24, RenderTextureFormat.ARGB32)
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
            MapCamera.backgroundColor = TriagePalette.FromHex("#DCEAE8");
            MapCamera.fieldOfView = 34f;
            MapCamera.nearClipPlane = 0.2f;
            MapCamera.farClipPlane = 130f;
            MapCamera.depth = -10;

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;

            // Balanced architectural studio point lights
            var keyLightGo = new GameObject("MapKeyLight");
            keyLightGo.transform.SetParent(_mapRoot, false);
            keyLightGo.transform.localPosition = new Vector3(13f, 20f, -15f);
            var keyPt = keyLightGo.AddComponent<Light>();
            keyPt.type = LightType.Point;
            keyPt.range = 60f;
            keyPt.intensity = 34f;
            keyPt.color = new Color(1.0f, 0.98f, 0.94f);

            var fillLightGo = new GameObject("MapFillLight");
            fillLightGo.transform.SetParent(_mapRoot, false);
            fillLightGo.transform.localPosition = new Vector3(-15f, 15f, 13f);
            var fillPt = fillLightGo.AddComponent<Light>();
            fillPt.type = LightType.Point;
            fillPt.range = 55f;
            fillPt.intensity = 22f;
            fillPt.color = new Color(0.84f, 0.95f, 0.98f);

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
            _targetDistance = Mathf.Clamp(_targetDistance - scrollDelta * 1.4f, 9f, 36f);
        }

        private void UpdateRoomHighlights()
        {
            Color hiWall = _isEmergencyHighlight ? TargetOrangeDeepColor : TargetOrangeColor;
            Color hiFloor = _isEmergencyHighlight ? TargetOrangeColor : TargetOrangeFloorColor;

            _roomFloorHighlightMat.SetColor(BaseColorId, hiFloor);
            _roomFloorHighlightMat.SetColor(EmissionColorId, hiWall * 0.42f);
            _interiorWallHighlightMat.SetColor(BaseColorId, hiWall);
            _interiorWallHighlightMat.SetColor(EmissionColorId, hiWall * 0.34f);
            _highlightOverlayMat.SetColor(BaseColorId, new Color(hiWall.r, hiWall.g, hiWall.b, 0.24f));
            _highlightOverlayMat.SetColor(EmissionColorId, hiWall * 0.45f);
            _beaconMat.SetColor(BaseColorId, hiWall);
            _beaconMat.SetColor(EmissionColorId, hiWall * 0.45f);
            _routeMat.SetColor(BaseColorId, RouteGoldColor);
            _routeMat.SetColor(EmissionColorId, RouteGoldGlowColor * 0.42f);

            foreach (var kv in _roomVisuals)
            {
                bool isTarget = ActiveRoom != null && kv.Key == ActiveRoom.roomId;
                var rv = kv.Value;
                if (rv.FloorRenderer != null)
                    rv.FloorRenderer.sharedMaterial = isTarget ? _roomFloorHighlightMat : _roomFloorMat;
                foreach (var wr in rv.WallRenderers)
                {
                    if (wr != null)
                        wr.sharedMaterial = isTarget ? _interiorWallHighlightMat : _interiorWallMat;
                }
                if (rv.HighlightFrame != null)
                    rv.HighlightFrame.SetActive(isTarget);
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

            if (_roofRoot != null)
            {
                bool showRoof = ViewMode == HospitalMapViewMode.AllFloorsExploded;
                _roofRoot.gameObject.SetActive(showRoof);
                _roofTargetY = FloorCount * ExplodedFloorSpacing - 0.5f;
            }

            if (ActiveRoom != null && _roomVisuals.ContainsKey(ActiveRoom.roomId))
            {
                int fIdx = ActiveRoom.floor - 1;
                float targetY = _floorTargetY[fIdx];

                if (ViewMode == HospitalMapViewMode.AllFloorsExploded)
                {
                    _targetPivot = new Vector3(0f, ExplodedFloorSpacing * 1.75f, -0.4f);
                    _targetDistance = 29.5f;
                    _targetPitch = 28f;
                    _targetYaw = 32f;
                }
                else
                {
                    Vector3 roomLocal = new Vector3(ActiveRoom.localPosXZ.x, targetY + 0.8f, ActiveRoom.localPosXZ.y);
                    _targetPivot = Vector3.Lerp(new Vector3(0f, targetY + 0.5f, -0.6f), roomLocal, 0.40f);
                    _targetDistance = 19.2f;
                    _targetPitch = 42f;
                    _targetYaw = ActiveRoom.localPosXZ.x >= 0f ? -28f : 28f;
                }
            }
        }

        private void Update()
        {
            if (!_isBuilt || MapCamera == null || !MapCamera.enabled) return;

            for (int i = 0; i < FloorCount; i++)
            {
                var pos = _floorRoots[i].localPosition;
                pos.y = Mathf.Lerp(pos.y, _floorTargetY[i], Time.deltaTime * 8f);
                _floorRoots[i].localPosition = pos;
            }

            if (_roofRoot != null && _roofRoot.gameObject.activeSelf)
            {
                var rPos = _roofRoot.localPosition;
                rPos.y = Mathf.Lerp(rPos.y, _roofTargetY, Time.deltaTime * 8f);
                _roofRoot.localPosition = rPos;
            }

            _yaw = Mathf.LerpAngle(_yaw, _targetYaw, Time.deltaTime * 8f);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, Time.deltaTime * 8f);
            _distance = Mathf.Lerp(_distance, _targetDistance, Time.deltaTime * 8f);
            _pivot = Vector3.Lerp(_pivot, _targetPivot, Time.deltaTime * 8f);
            ApplyMapCameraTransform();

            if (ActiveRoom != null && _roomVisuals.TryGetValue(ActiveRoom.roomId, out var rv))
            {
                bool floorVisible = _floorRoots[ActiveRoom.floor - 1].gameObject.activeSelf;
                _beaconRoot.gameObject.SetActive(floorVisible);
                if (floorVisible)
                {
                    float bob = 0.20f * Mathf.Sin(Time.time * 4.2f);
                    _beaconRoot.position = rv.Root.position + new Vector3(0f, 1.35f + bob, 0f);
                    if (_beaconSpinPart != null)
                        _beaconSpinPart.Rotate(0f, 80f * Time.deltaTime, 0f, Space.World);

                    Color baseHi = _isEmergencyHighlight ? TargetOrangeDeepColor : TargetOrangeColor;
                    float pulse = 0.28f + 0.24f * Mathf.Sin(Time.time * (_isEmergencyHighlight ? 6.0f : 4.5f));
                    _roomFloorHighlightMat.SetColor(EmissionColorId, baseHi * pulse);
                }
                UpdateNavigationRouteLine();
            }
        }

        private void UpdateNavigationRouteLine()
        {
            if (_routeDashContainer == null || ActiveRoom == null) return;
            bool showRoute = _floorRoots[ActiveRoom.floor - 1].gameObject.activeSelf && ViewMode != HospitalMapViewMode.SingleFloorOnly;
            _routeDashContainer.gameObject.SetActive(showRoute);
            if (!showRoute) return;

            float y1F = _floorRoots[0].localPosition.y + 0.25f;
            float yTarget = _floorRoots[ActiveRoom.floor - 1].localPosition.y + 0.25f;
            Vector2 rxz = ActiveRoom.localPosXZ;
            float doorZ = rxz.y > 0f ? 1.15f : -1.15f;

            var pts = new List<Vector3>
            {
                new Vector3(HospitalDirectory.MainEntranceXZ.x, y1F, -5.8f),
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
            pts.Add(new Vector3(rxz.x, yTarget + 0.08f, rxz.y));

            const float dashLen = 0.58f;
            const float gapLen = 0.34f;
            const float pitch = dashLen + gapLen;
            const float dashWidth = 0.28f;
            const float dashHeight = 0.12f;

            float phase = (Time.time * 0.72f) % pitch;
            float cumulativeDist = 0f;
            int usedCount = 0;

            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                Vector3 delta = b - a;
                float segLen = delta.magnitude;
                if (segLen < 0.02f) continue;

                Vector3 dir = delta / segLen;
                Quaternion rot = Mathf.Abs(dir.y) > 0.95f
                    ? Quaternion.LookRotation(dir, Vector3.forward)
                    : Quaternion.LookRotation(dir, Vector3.up);

                float segStart = cumulativeDist;
                float segEnd = cumulativeDist + segLen;
                float firstDash = Mathf.Floor((segStart - phase) / pitch) * pitch + phase;

                for (float d = firstDash; d < segEnd; d += pitch)
                {
                    float s0 = Mathf.Max(segStart, d);
                    float s1 = Mathf.Min(segEnd, d + dashLen);
                    float pieceLen = s1 - s0;
                    if (pieceLen < 0.10f) continue;

                    float midT = ((s0 + s1) * 0.5f - segStart) / segLen;
                    Vector3 pos = Vector3.Lerp(a, b, midT);

                    Transform dash = GetOrCreateRouteDash(usedCount++);
                    dash.gameObject.SetActive(true);
                    dash.localPosition = pos;
                    dash.localRotation = rot;
                    dash.localScale = new Vector3(dashWidth, dashHeight, pieceLen);
                }

                cumulativeDist = segEnd;
            }

            for (int i = usedCount; i < _routeDashes.Count; i++)
            {
                if (_routeDashes[i].gameObject.activeSelf)
                    _routeDashes[i].gameObject.SetActive(false);
            }
        }

        private Transform GetOrCreateRouteDash(int index)
        {
            while (_routeDashes.Count <= index)
            {
                var go = CreateBox($"RouteDash_{_routeDashes.Count}", _routeDashContainer, Vector3.zero, Vector3.one, _routeMat, false);
                _routeDashes.Add(go.transform);
            }
            return _routeDashes[index];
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

        public bool TryGetTargetRoomViewportPos(out Vector2 vp01)
        {
            vp01 = Vector2.zero;
            if (MapCamera == null || ActiveRoom == null || !_roomVisuals.TryGetValue(ActiveRoom.roomId, out var rv))
                return false;
            if (!_floorRoots[ActiveRoom.floor - 1].gameObject.activeSelf)
                return false;
            Vector3 wp = rv.Root.position + new Vector3(0f, 3.05f, 0f);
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
            Vector3 wp = MapWorldOrigin + new Vector3(0f, _floorRoots[0].localPosition.y + 2.55f, -6.0f);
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
            Vector3 wp = MapWorldOrigin + new Vector3(0f, _floorRoots[idx].localPosition.y + 1.85f, 2.75f);
            Vector3 v = MapCamera.WorldToViewportPoint(wp);
            if (v.z <= 0f) return false;
            vp01 = new Vector2(v.x, v.y);
            return true;
        }

        public bool TryGetRoomViewportPos(string roomId, out Vector2 vp01)
        {
            vp01 = Vector2.zero;
            if (MapCamera == null || !_roomVisuals.TryGetValue(roomId, out var rv))
                return false;
            if (!rv.Root.gameObject.activeInHierarchy)
                return false;
            Vector3 wp = rv.Root.position + new Vector3(0f, 1.48f, 0f);
            Vector3 v = MapCamera.WorldToViewportPoint(wp);
            if (v.z <= 0f) return false;
            vp01 = new Vector2(v.x, v.y);
            return true;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool castShadows)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}

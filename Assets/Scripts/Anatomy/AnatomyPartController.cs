using SmartTriage.Core;
using SmartTriage.Data;
using UnityEngine;

namespace SmartTriage.Anatomy
{
    /// <summary>
    /// Controls a single clickable anatomical sub-structure: smooth layer explosion,
    /// hover/selected emission highlights, skin translucency fading, and anchor leader line.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class AnatomyPartController : MonoBehaviour
    {
        [SerializeField] private string serializedPartId;
        [SerializeField] private Color serializedBaseColor = Color.white;
        [SerializeField] private Material serializedMaterial;
        [SerializeField] private Mesh maleMesh;
        [SerializeField] private Mesh femaleMesh;
        [SerializeField] private MeshCollider maleCollider;
        [SerializeField] private MeshCollider femaleCollider;

        public AnatomicalPartInfo Info { get; private set; }

        private MeshFilter _meshFilter;
        private MeshRenderer _renderer;
        private MeshCollider _collider;
        private BodyGender _currentGender = BodyGender.Male;
        private MeshCollider ActiveCollider => _currentGender == BodyGender.Female && femaleCollider != null ? femaleCollider : (maleCollider != null ? maleCollider : _collider);
        private MaterialPropertyBlock _mpb;
        private LineRenderer _leaderLine;

        private Vector3 _baseLocalPos;
        private Color _baseColor;
        private Color _currentColor;
        private Color _currentEmission;
        private Vector3 _targetLocalPos;
        private bool _isHovered;
        private bool _isSelected;
        private bool _isRegionExpanded;
        private float _targetAlpha = 1f;
        private float _currentAlpha = 1f;
        private bool _isVisibleByFilter = true;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (Info == null && !string.IsNullOrEmpty(serializedPartId))
            {
                var found = AnatomyDatabase.GetPart(serializedPartId);
                if (found != null)
                {
                    Initialize(found, serializedMaterial, serializedBaseColor);
                }
            }
        }

        public void Initialize(AnatomicalPartInfo info, Material sharedMaterial, Color baseColor)
        {
            Info = info;
            serializedPartId = info.partId;
            serializedBaseColor = baseColor;
            serializedMaterial = sharedMaterial;

            _meshFilter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            _collider = GetComponent<MeshCollider>();
            _mpb = new MaterialPropertyBlock();

            if (sharedMaterial != null)
                _renderer.sharedMaterial = sharedMaterial;

            _baseLocalPos = transform.localPosition;
            _targetLocalPos = _baseLocalPos;
            _baseColor = baseColor;
            _currentColor = baseColor;
            _targetAlpha = baseColor.a;
            _currentAlpha = baseColor.a;
            _currentEmission = Color.black;

            if (Application.isPlaying && _leaderLine == null)
                SetupLeaderLine();
            ApplyVisuals(true);
        }

        public void SetGenderAssets(Mesh male, Mesh female, MeshCollider maleCol, MeshCollider femaleCol)
        {
            maleMesh = male;
            femaleMesh = female;
            maleCollider = maleCol;
            femaleCollider = femaleCol;
        }

        public void SetGenderMeshes(Mesh male, Mesh female)
        {
            maleMesh = male;
            femaleMesh = female;
        }

        public void ApplyGender(BodyGender gender)
        {
            _currentGender = gender;
            Mesh target = gender == BodyGender.Female && femaleMesh != null ? femaleMesh : maleMesh;
            if (target == null) return;

            if (_meshFilter == null) _meshFilter = GetComponent<MeshFilter>();
            if (_collider == null) _collider = GetComponent<MeshCollider>();

            if (_meshFilter != null && _meshFilter.sharedMesh != target)
                _meshFilter.sharedMesh = target;

            if (maleCollider != null && femaleCollider != null)
            {
                maleCollider.enabled = _isVisibleByFilter && (_currentGender == BodyGender.Male);
                femaleCollider.enabled = _isVisibleByFilter && (_currentGender == BodyGender.Female);
            }
            else if (_collider != null && _collider.sharedMesh != target)
            {
                bool wasEnabled = _collider.enabled;
                _collider.enabled = false;
                _collider.sharedMesh = target;
                _collider.enabled = wasEnabled && _isVisibleByFilter;
            }
            UpdateLeaderLine();
        }

        private void SetupLeaderLine()
        {
            var lineGo = new GameObject("LeaderLine");
            lineGo.transform.SetParent(transform.parent, false);
            _leaderLine = lineGo.AddComponent<LineRenderer>();
            _leaderLine.positionCount = 2;
            _leaderLine.startWidth = 0.0028f;
            _leaderLine.endWidth = 0.0014f;
            _leaderLine.useWorldSpace = false;
            _leaderLine.enabled = false;
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.color = new Color(TriagePalette.UiAccentTeal.r, TriagePalette.UiAccentTeal.g, TriagePalette.UiAccentTeal.b, 0.55f);
                _leaderLine.sharedMaterial = mat;
            }
        }

        public void SetState(bool regionExpanded, bool isSelected, bool isHovered, int layerFilter)
        {
            _isRegionExpanded = regionExpanded;
            _isSelected = isSelected;
            _isHovered = isHovered;

            // Layer filter: -1 = All, 0 = SurfaceSkin, 1 = Skeletal, 2 = DeepOrgan
            _isVisibleByFilter = layerFilter < 0 || (int)Info.layer == layerFilter;

            if (regionExpanded)
            {
                _targetLocalPos = _baseLocalPos + Info.explodeOffset;
                _targetAlpha = Info.layer == AnatomyLayerType.SurfaceSkin
                    ? (_isSelected || _isHovered ? 0.42f : 0.14f)
                    : 1f;
            }
            else
            {
                _targetLocalPos = _baseLocalPos;
                _targetAlpha = Info.layer == AnatomyLayerType.SurfaceSkin ? 0.30f : 1f;
            }

            if (_renderer != null)
                _renderer.enabled = _isVisibleByFilter;
            if (maleCollider != null && femaleCollider != null)
            {
                maleCollider.enabled = _isVisibleByFilter && (_currentGender == BodyGender.Male);
                femaleCollider.enabled = _isVisibleByFilter && (_currentGender == BodyGender.Female);
            }
            else if (_collider != null)
            {
                _collider.enabled = _isVisibleByFilter;
            }
        }

        private void Update()
        {
            if (Info == null) return;

            transform.localPosition = Vector3.Lerp(transform.localPosition, _targetLocalPos, Time.deltaTime * 8.5f);
            _currentAlpha = Mathf.Lerp(_currentAlpha, _targetAlpha, Time.deltaTime * 9f);

            Color targetEmission = Color.black;
            if (_isSelected)
                targetEmission = TriagePalette.SelectedEmission * (0.65f + 0.20f * Mathf.Sin(Time.time * 3.5f));
            else if (_isHovered)
                targetEmission = TriagePalette.HoverEmission * 0.55f;
            else if (_isRegionExpanded && Info.layer == AnatomyLayerType.DeepOrgan)
                targetEmission = _baseColor * 0.12f;

            _currentEmission = Color.Lerp(_currentEmission, targetEmission, Time.deltaTime * 12f);

            ApplyVisuals(false);
            UpdateLeaderLine();
        }

        private void ApplyVisuals(bool force)
        {
            if (_renderer == null || _mpb == null) return;
            _currentColor = new Color(_baseColor.r, _baseColor.g, _baseColor.b, _currentAlpha);
            _mpb.SetColor(BaseColorId, _currentColor);
            _mpb.SetColor(EmissionColorId, _currentEmission);
            _renderer.SetPropertyBlock(_mpb);
        }

        private void UpdateLeaderLine()
        {
            if (_leaderLine == null) return;
            bool showLine = _isVisibleByFilter && _isRegionExpanded && Vector3.Distance(transform.localPosition, _baseLocalPos) > 0.02f;
            _leaderLine.enabled = showLine;
            if (showLine)
            {
                var activeCol = ActiveCollider;
                Vector3 centerOffset = activeCol != null ? activeCol.bounds.center - transform.position : Vector3.zero;
                _leaderLine.SetPosition(0, _baseLocalPos + centerOffset);
                _leaderLine.SetPosition(1, transform.localPosition + centerOffset);
            }
        }

        public Vector3 GetWorldCenter()
        {
            if (_renderer != null)
                return _renderer.bounds.center;
            return transform.position;
        }
    }
}

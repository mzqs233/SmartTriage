using System;
using System.Collections.Generic;
using SmartTriage.Core;
using SmartTriage.Data;
using UnityEngine;

namespace SmartTriage.Anatomy
{
    /// <summary>
    /// Orchestrates the multi-layer 3D human anatomy model, region explosion, fine part selection,
    /// subtle breathing idle motion, and layer isolation filtering.
    /// </summary>
    public class AnatomyBodyController : MonoBehaviour
    {
        public event Action<BodyRegionId?> OnRegionChanged;
        public event Action<AnatomicalPartInfo> OnPartSelected;
        public event Action<AnatomicalPartInfo> OnPartHovered;
        public event Action<BodyGender> OnGenderChanged;

        public BodyRegionId? ExpandedRegion { get; private set; }
        public AnatomicalPartInfo SelectedPart { get; private set; }
        public AnatomicalPartInfo HoveredPart { get; private set; }
        public BodyGender CurrentGender { get; private set; } = BodyGender.Male;
        public int ActiveLayerFilter { get; private set; } = -1; // -1 = All

        private readonly List<AnatomyPartController> _parts = new List<AnatomyPartController>();
        private Transform _breathingRig;
        private Vector3 _rigBasePos;

        public IReadOnlyList<AnatomyPartController> PartControllers => _parts;

        public void RegisterParts(Transform breathingRig, List<AnatomyPartController> parts)
        {
            _breathingRig = breathingRig;
            if (_breathingRig != null)
                _rigBasePos = _breathingRig.localPosition;
            _parts.Clear();
            _parts.AddRange(parts);
            RefreshAllPartStates();
        }

        private void Awake()
        {
            // Auto-discover if pre-built in scene
            if (_parts.Count == 0)
            {
                var found = GetComponentsInChildren<AnatomyPartController>(true);
                _parts.AddRange(found);
                if (transform.Find("AnatomyRig") is Transform rig)
                {
                    _breathingRig = rig;
                    _rigBasePos = rig.localPosition;
                }
            }
        }

        private void Update()
        {
            // Subtle breathing motion in overview mode; calm when inspecting exploded organ
            if (_breathingRig != null)
            {
                float amp = ExpandedRegion.HasValue ? 0.001f : 0.0045f;
                float dy = Mathf.Sin(Time.time * 1.4f) * amp;
                _breathingRig.localPosition = _rigBasePos + new Vector3(0f, dy, 0f);
            }
        }

        public void HandlePartClicked(AnatomyPartController partCtrl)
        {
            if (partCtrl == null || partCtrl.Info == null) return;

            var clickedRegion = partCtrl.Info.regionId;

            // Step 1: If clicking a region that isn't expanded yet -> explode that region's layers!
            if (!ExpandedRegion.HasValue || ExpandedRegion.Value != clickedRegion)
            {
                ExpandedRegion = clickedRegion;
                // Prefer selecting the most relevant inner structure or the clicked layer
                var regionParts = AnatomyDatabase.GetPartsInRegion(clickedRegion);
                AnatomicalPartInfo initialPick = partCtrl.Info;
                if (partCtrl.Info.layer == AnatomyLayerType.SurfaceSkin)
                {
                    // Keep skin hovered/exploded, or auto-focus the first deep organ if user clicked overview shell
                    var firstDeep = regionParts.Find(p => p.layer == AnatomyLayerType.DeepOrgan);
                    if (firstDeep != null)
                        initialPick = firstDeep;
                }
                SelectedPart = initialPick;
                RefreshAllPartStates();
                OnRegionChanged?.Invoke(ExpandedRegion);
                OnPartSelected?.Invoke(SelectedPart);
                return;
            }

            // Step 2: Already inside expanded region -> select exact fine anatomical part!
            SelectedPart = partCtrl.Info;
            RefreshAllPartStates();
            OnPartSelected?.Invoke(SelectedPart);
        }

        public void SelectRegionExplicitly(BodyRegionId regionId)
        {
            ExpandedRegion = regionId;
            var regionParts = AnatomyDatabase.GetPartsInRegion(regionId);
            SelectedPart = regionParts.Find(p => p.layer == AnatomyLayerType.DeepOrgan)
                           ?? (regionParts.Count > 0 ? regionParts[0] : null);
            RefreshAllPartStates();
            OnRegionChanged?.Invoke(ExpandedRegion);
            if (SelectedPart != null)
                OnPartSelected?.Invoke(SelectedPart);
        }

        public void SelectPartById(string partId)
        {
            var found = _parts.Find(p => p.Info != null && p.Info.partId == partId);
            if (found == null) return;
            ExpandedRegion = found.Info.regionId;
            SelectedPart = found.Info;
            RefreshAllPartStates();
            OnRegionChanged?.Invoke(ExpandedRegion);
            OnPartSelected?.Invoke(SelectedPart);
        }

        public void SetHoveredPart(AnatomyPartController partCtrl)
        {
            AnatomicalPartInfo next = partCtrl != null ? partCtrl.Info : null;
            if (HoveredPart == next) return;
            HoveredPart = next;
            RefreshAllPartStates();
            OnPartHovered?.Invoke(HoveredPart);
        }

        public void SetLayerFilter(int layerFilter)
        {
            ActiveLayerFilter = layerFilter;
            RefreshAllPartStates();
        }

        public void SetGender(BodyGender gender)
        {
            if (CurrentGender == gender) return;
            CurrentGender = gender;
            foreach (var p in _parts)
            {
                if (p != null)
                    p.ApplyGender(gender);
            }
            RefreshAllPartStates();
            OnGenderChanged?.Invoke(CurrentGender);
        }

        public void ResetToOverview()
        {
            ExpandedRegion = null;
            SelectedPart = null;
            HoveredPart = null;
            ActiveLayerFilter = -1;
            RefreshAllPartStates();
            OnRegionChanged?.Invoke(null);
            OnPartSelected?.Invoke(null);
        }

        public AnatomyPartController GetControllerForPart(string partId)
        {
            return _parts.Find(p => p.Info != null && p.Info.partId == partId);
        }

        private void RefreshAllPartStates()
        {
            foreach (var p in _parts)
            {
                if (p == null || p.Info == null) continue;
                bool regionExpanded = ExpandedRegion.HasValue && ExpandedRegion.Value == p.Info.regionId;
                bool isSelected = SelectedPart != null && SelectedPart.partId == p.Info.partId;
                bool isHovered = HoveredPart != null && HoveredPart.partId == p.Info.partId;
                p.SetState(regionExpanded, isSelected, isHovered, ActiveLayerFilter);
            }
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SmartTriage.UI
{
    /// <summary>
    /// Touch-friendly draggable floating AI capsule button that cleanly distinguishes finger taps
    /// from intentional drags, clamps within screen safe bounds, and anchors the expanded chat panel beside it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DraggableAssistantBubble : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public event Action<bool> OnToggleExpanded;

        [SerializeField] private RectTransform chatDrawer;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform pulseRing;
        [SerializeField] private float safeMargin = 20f;
        [SerializeField] private float touchDragDeadzonePx = 18f;

        private RectTransform _selfRect;
        private Canvas _rootCanvas;
        private Vector2 _dragOffset;
        private Vector2 _pointerDownScreenPos;
        private bool _isDragging;
        private bool _isExpanded;

        public bool IsExpanded => _isExpanded;

        public void Setup(RectTransform drawer, RectTransform rootCanvasRect, RectTransform ring)
        {
            chatDrawer = drawer;
            canvasRect = rootCanvasRect;
            pulseRing = ring;
            _selfRect = GetComponent<RectTransform>();
            _rootCanvas = GetComponentInParent<Canvas>();
            if (chatDrawer != null)
                chatDrawer.gameObject.SetActive(false);
        }

        private void Awake()
        {
            _selfRect = GetComponent<RectTransform>();
            _rootCanvas = GetComponentInParent<Canvas>();
        }

        private void Update()
        {
            if (pulseRing != null && !_isExpanded)
            {
                float s = 1f + 0.06f * Mathf.Sin(Time.time * 2.4f);
                pulseRing.localScale = new Vector3(s, s, 1f);
            }
            else if (pulseRing != null)
            {
                pulseRing.localScale = Vector3.one;
            }
        }

        public void SetExpanded(bool expanded)
        {
            _isExpanded = expanded;
            if (chatDrawer != null)
            {
                chatDrawer.gameObject.SetActive(expanded);
                if (expanded)
                    PositionDrawerNextToBubble();
            }
            OnToggleExpanded?.Invoke(expanded);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _isDragging = false;
            _pointerDownScreenPos = eventData.position;

            if (canvasRect == null && _rootCanvas != null)
                canvasRect = _rootCanvas.GetComponent<RectTransform>();

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                _dragOffset = _selfRect.anchoredPosition - localPt;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Vector2.Distance(_pointerDownScreenPos, eventData.position) > touchDragDeadzonePx)
                _isDragging = true;

            if (!_isDragging || canvasRect == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                Vector2 target = localPt + _dragOffset;
                target = ClampToCanvas(target, _selfRect.rect.size);
                _selfRect.anchoredPosition = target;

                if (_isExpanded && chatDrawer != null)
                    PositionDrawerNextToBubble();
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            // Preserve _isDragging so OnPointerClick on the same pointer release is suppressed
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isDragging)
            {
                _isDragging = false;
                return;
            }
            SetExpanded(!_isExpanded);
        }

        private void PositionDrawerNextToBubble()
        {
            if (chatDrawer == null || canvasRect == null || _selfRect == null) return;

            Vector2 bubblePos = _selfRect.anchoredPosition;
            Vector2 bubbleSize = _selfRect.rect.size;
            Vector2 drawerSize = chatDrawer.rect.size;

            float gap = 14f;
            float targetX = bubblePos.x >= 0f
                ? bubblePos.x - bubbleSize.x * 0.5f - drawerSize.x * 0.5f - gap
                : bubblePos.x + bubbleSize.x * 0.5f + drawerSize.x * 0.5f + gap;

            // If drawer would overlap the right triage panel, anchor above the capsule neatly
            float targetY = bubblePos.y <= 0f
                ? bubblePos.y + drawerSize.y * 0.5f + bubbleSize.y * 0.5f + gap
                : bubblePos.y - drawerSize.y * 0.5f - bubbleSize.y * 0.5f - gap;

            // Prefer placing directly above the capsule when it sits near the bottom of the 3D viewport
            if (bubblePos.y < -canvasRect.rect.size.y * 0.22f)
            {
                targetX = bubblePos.x - drawerSize.x * 0.5f + bubbleSize.x * 0.5f;
            }

            Vector2 clamped = ClampToCanvas(new Vector2(targetX, targetY), drawerSize);
            chatDrawer.anchoredPosition = clamped;
        }

        private Vector2 ClampToCanvas(Vector2 anchoredCenterPos, Vector2 elemSize)
        {
            if (canvasRect == null) return anchoredCenterPos;
            Vector2 cSize = canvasRect.rect.size;
            float maxX = Mathf.Max(0f, cSize.x * 0.5f - elemSize.x * 0.5f - safeMargin);
            float maxY = Mathf.Max(0f, cSize.y * 0.5f - elemSize.y * 0.5f - safeMargin);
            // Keep below the 76px top bar
            float topLimit = cSize.y * 0.5f - elemSize.y * 0.5f - 88f;
            return new Vector2(
                Mathf.Clamp(anchoredCenterPos.x, -maxX, maxX),
                Mathf.Clamp(anchoredCenterPos.y, -maxY, Mathf.Min(maxY, topLimit))
            );
        }
    }
}

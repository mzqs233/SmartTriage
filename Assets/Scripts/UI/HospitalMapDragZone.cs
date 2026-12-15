using SmartTriage.Hospital;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SmartTriage.UI
{
    /// <summary>
    /// Captures pointer drag & mouse scroll on the 3D Hospital Map RawImage inside the triage modal
    /// so patients can freely orbit and zoom the 3D hospital building.
    /// </summary>
    public class HospitalMapDragZone : MonoBehaviour, IDragHandler, IScrollHandler
    {
        private Hospital3DMapController _mapController;

        public void Bind(Hospital3DMapController mapController)
        {
            _mapController = mapController;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_mapController != null)
                _mapController.OrbitByDelta(eventData.delta);
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (_mapController != null)
                _mapController.ZoomByScroll(eventData.scrollDelta.y);
        }
    }
}

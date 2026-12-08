using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // A sideways scroll inside a vertical one (the Shop's Stories row). A plain ScrollRect keeps every drag that starts
    // on it, so the page could not scroll from there; this one hands drags along the other axis to the parent.
    public class NestedScrollRect : ScrollRect
    {
        private ScrollRect _parent;
        private bool _toParent;

        protected override void Awake()
        {
            base.Awake();
            if (transform.parent != null) _parent = transform.parent.GetComponentInParent<ScrollRect>();
        }

        public override void OnInitializePotentialDrag(PointerEventData e)
        {
            if (_parent != null) _parent.OnInitializePotentialDrag(e);
            base.OnInitializePotentialDrag(e);
        }

        public override void OnBeginDrag(PointerEventData e)
        {
            bool sideways = Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y);
            _toParent = _parent != null && (horizontal ? !sideways : sideways);
            if (_toParent) _parent.OnBeginDrag(e);
            else base.OnBeginDrag(e);
        }

        public override void OnDrag(PointerEventData e)
        {
            if (_toParent) _parent.OnDrag(e);
            else base.OnDrag(e);
        }

        public override void OnEndDrag(PointerEventData e)
        {
            if (_toParent) _parent.OnEndDrag(e);
            else base.OnEndDrag(e);
            _toParent = false;
        }

        public override void OnScroll(PointerEventData e)
        {
            if (_parent != null) _parent.OnScroll(e); // the mouse wheel scrolls the page
        }
    }
}

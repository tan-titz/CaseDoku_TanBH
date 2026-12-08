using System;
using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // What one cell shows right now (everything that changes during play).
    public struct CellLook
    {
        public string Person;
        public bool Mark;       // X set by the player
        public bool AutoMark;   // X from auto-mark
        public IReadOnlyList<string> Notes;
        public bool Murderer;   // Solved screen tag
    }

    // One board cell. Layers bottom to top (Art_Style §5): floor, rug, item, X, notes, person, room tag.
    // Children are laid out with fractional anchors by the scene builder, so the cell scales with any board size.
    // On the game screen a person the player placed can be dragged off the cell to move them, or onto someone else to
    // swap (G33); every other press stays a tap. Still boards (result screens) pass no drag and only take taps.
    public class CellView : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IInitializePotentialDragHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float LiftedAlpha = 0.3f; // the person picked up: a faint copy stays until the drop

        private const int NoteSlots = 4;
        private static readonly int[] PlainOrder = { 0, 1, 2, 3 };    // slots: 0 1 / 2 3
        private static readonly int[] LabelledOrder = { 2, 3, 1, 0 };

        [SerializeField] private Image _floor;
        [SerializeField] private GameObject _hover;   // a chip dragged over this cell would land here
        [SerializeField] private Image _hoverFrame;   // ink; yellow when the drop would swap two people
        [SerializeField] private Image _rug;
        [SerializeField] private Image _item;
        [SerializeField] private Image _mark;
        [SerializeField] private Image[] _notes;
        [SerializeField] private TextMeshProUGUI _moreNotes;
        [SerializeField] private Image _person;
        [SerializeField] private GameObject _personTag;
        [SerializeField] private TextMeshProUGUI _personName;
        [SerializeField] private GameObject _murdererTag;
        [SerializeField] private GameObject _roomTag;
        [SerializeField] private TextMeshProUGUI _roomName;
        [SerializeField] private CanvasGroup _roomGroup;

        private readonly DragRelay _relay = new DragRelay();
        private Pos _pos;
        private Action<Pos> _onTap;
        private ITokenDrag _drag;
        private bool _hasRoomLabel;
        private Tween _shake;
        private string _shownPerson;
        private bool _shownX;
        private bool _rendered;
        private bool _murderer;

        public bool HasRoomLabel => _hasRoomLabel;

        // The room tag lives in the board's label layer (above walls and neighbouring cells), but this cell still
        // shows, hides and dims it.
        public RectTransform RoomTag => (RectTransform)_roomTag.transform;

        public void Setup(Pos pos, float size, Action<Pos> onTap, ITokenDrag drag = null)
        {
            _pos = pos;
            _onTap = onTap;
            _drag = drag;
            _relay.Press();
            _personName.fontSize = Mathf.Max(16f, Mathf.Round(size * 0.15f));
            // Room names read on a phone: 26 on the 7x7 board up to 34 on 5x5 (S04-T, 2026-11-05).
            _roomName.fontSize = Mathf.Clamp(Mathf.Round(size * 0.18f), 26f, 34f);
            _moreNotes.fontSize = Mathf.Round(size * 0.16f);
        }

        // The parts that never change during a case.
        public void SetStatic(Sprite floor, string objectId, string roomLabel)
        {
            Theme theme = Theme.Current;
            _floor.sprite = floor;

            bool rug = Catalog.CellTypeOf(objectId) == CellType.Floor && !string.IsNullOrEmpty(objectId);
            Show(_rug, rug ? theme.Item(objectId) : null);
            Show(_item, !rug && !string.IsNullOrEmpty(objectId) ? theme.Item(objectId) : null);

            _hasRoomLabel = roomLabel != null;
            _roomTag.SetActive(_hasRoomLabel);
            if (_hasRoomLabel) _roomName.text = roomLabel;
        }

        // Shrinks the room name until the tag fits the room's width on its top row.
        public void FitRoomLabel(float maxWidth)
        {
            float pad = 20f; // the tag's horizontal padding, both sides
            while (_roomName.fontSize > 12f && _roomName.GetPreferredValues(_roomName.text).x + pad > maxWidth)
                _roomName.fontSize -= 1f;
        }

        // animate: a live board shows what changed (a person lands or shrinks away, an X pops); the first render of a
        // cell never animates. markDelay holds back a new auto-mark X so the marks ripple out from a placed person.
        public void Render(CellLook look, bool animate = false, float markDelay = 0f)
        {
            Theme theme = Theme.Current;
            bool hasPerson = look.Person != null;
            bool live = animate && _rendered;
            Transform person = _person.transform;

            // Only a cell whose person changed touches the portrait, so a landing still in flight is not cut short
            // by the next tap elsewhere on the board.
            if (hasPerson)
            {
                if (look.Person != _shownPerson)
                {
                    person.DOKill(); // may be shrinking away (removed, then placed again)
                    person.localScale = Vector3.one;
                    _person.gameObject.SetActive(true);
                    _person.sprite = theme.Character(look.Person);
                    _personName.text = Catalog.CharacterName(look.Person, Locale.Current);
                    if (live)
                    {
                        UiFx.Land(person);
                        UiFx.PopIn(_personTag.transform, 0.1f, 0.22f);
                    }
                }
            }
            else if (_shownPerson != null || !_rendered)
            {
                if (live) UiFx.ShrinkOut(person, () => _person.gameObject.SetActive(false));
                else _person.gameObject.SetActive(false);
            }
            _personTag.SetActive(hasPerson);
            _murderer = hasPerson && look.Murderer;
            _murdererTag.SetActive(_murderer);
            // Both tags sit at the top of the cell; on the Solved board the MURDERER tag wins. Over a person the room
            // tag fades a little so the face stays readable.
            _roomTag.SetActive(_hasRoomLabel && !_murderer);
            if (_hasRoomLabel) _roomGroup.alpha = hasPerson ? 0.4f : 1f;

            bool x = !hasPerson && (look.Mark || look.AutoMark);
            _mark.gameObject.SetActive(x);
            if (x && live && !_shownX)
                UiFx.PopIn(_mark.transform, look.Mark ? 0f : markDelay, 0.22f, look.Mark || markDelay > 0f ? 0f : 0.6f);
            if (x)
            {
                Color c = look.Mark ? theme.colors.accent : theme.colors.ink;
                c.a = look.Mark ? 0.85f : 0.28f;
                _mark.color = c;
            }

            // An X hides the notes (they come back when the X is removed); a person hides both.
            // Under a room name the top-left slot is covered, so that cell fills its bottom slots first.
            int n = hasPerson || x || look.Notes == null ? 0 : look.Notes.Count;
            int[] order = _hasRoomLabel ? LabelledOrder : PlainOrder;
            for (int i = 0; i < NoteSlots; i++)
            {
                bool on = i < n;
                Image slot = _notes[order[i]];
                slot.transform.parent.gameObject.SetActive(on);
                if (on) slot.sprite = theme.Character(look.Notes[i]);
            }
            _moreNotes.gameObject.SetActive(n > NoteSlots);
            _moreNotes.text = "+" + (n - NoteSlots);

            _shownPerson = look.Person;
            _shownX = x;
            _rendered = true;
        }

        public void CelebrateIfMurderer(float delay)
        {
            if (!_murderer) return;
            UiFx.Land(_person.transform, delay);
            UiFx.PopIn(_murdererTag.transform, delay + 0.15f, 0.35f);
        }

        public void SetHover(bool on, bool swap = false)
        {
            if (_hover == null) return;
            if (_hover.activeSelf != on) _hover.SetActive(on);
            if (on && _hoverFrame != null) _hoverFrame.color = swap ? Theme.Current.colors.sel : Theme.Current.colors.ink;
        }

        // The person here is being dragged: only a faint copy is left behind until the drop.
        public void SetLifted(bool lifted) => _person.color = new Color(1f, 1f, 1f, lifted ? LiftedAlpha : 1f);

        // A tap that changed the cell: it dips like a pressed key.
        public void Press() => UiFx.Press(transform);

        // Its chip was picked again: the person here bobs, to show where they stand.
        public void Nudge()
        {
            if (_shownPerson != null) UiFx.Squash(_person.transform);
        }

        // Solved: everyone on the board hops in turn before the result opens.
        public void Hop(float delay)
        {
            if (_shownPerson == null) return;
            Transform t = _person.transform;
            t.DOComplete();
            t.DOPunchPosition(new Vector3(0f, 22f, 0f), 0.36f, 1, 0f).SetDelay(delay).LinkTo(t);
        }

        // "Can't place here": a short horizontal shake (S04-st).
        public void Shake()
        {
            _shake?.Complete();
            _shake = transform.DOPunchPosition(new Vector3(10f, 0f, 0f), 0.3f, 12).LinkTo(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_relay.SwallowClick) _onTap?.Invoke(_pos); // a drag that ends back on this cell is not a tap
        }

        public void OnPointerDown(PointerEventData e) => _relay.Press();

        // Decided on press: a cell nobody can be picked up from hands the drag to whatever is above it (nothing on the
        // game screen), so a tap whose finger slides a little still counts as a tap.
        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if (_drag == null || !_drag.CanDragCell(_pos))
                e.pointerDrag = transform.parent != null ? ExecuteEvents.GetEventHandler<IDragHandler>(transform.parent.gameObject) : null;
        }

        public void OnBeginDrag(PointerEventData e) => _relay.Begin(e, () => _drag != null && _drag.BeginCellDrag(_pos, e));

        public void OnDrag(PointerEventData e)
        {
            if (_relay.Owns(e)) _drag.DragToken(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_relay.Owns(e)) _drag.EndTokenDrag(e);
        }

        private static void Show(Image image, Sprite sprite)
        {
            image.gameObject.SetActive(sprite != null);
            image.sprite = sprite;
        }
    }
}

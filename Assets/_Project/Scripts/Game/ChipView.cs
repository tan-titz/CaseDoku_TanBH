using System;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // A character chip in the row under the tools. Selected: yellow and lifted out of the row; faded with a check
    // once placed (the check pops in). The root keeps the layout slot and takes taps; the body is the card that moves.
    // Tap selects it (as before); dragging it out onto the board places that person, or pencils them in (G33).
    public class ChipView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float Lift = 12f;
        private const float LiftScale = 1.05f;

        [SerializeField] private Button _button;
        [SerializeField] private RectTransform _body;
        [SerializeField] private Image _background;
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private Image _portrait;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private GameObject _victimTag;
        [SerializeField] private GameObject _check;

        private bool? _selected;
        private bool? _placed;
        private bool _isVictim;
        private readonly DragRelay _relay = new DragRelay();
        private ITokenDrag _drag;

        public string CharacterId { get; private set; }

        public void Setup(string characterId, bool isVictim, Action<string> onTap, ITokenDrag drag = null)
        {
            _drag = drag;
            _relay.Press();
            CharacterId = characterId;
            _portrait.sprite = Theme.Current.Character(characterId);
            _name.text = Catalog.CharacterName(characterId, Locale.Current);
            _victimTag.SetActive(isVictim);
            _isVictim = isVictim;
            _selected = null;
            _placed = null;
            _button.onClick.RemoveAllListeners();
            _button.OnClicked(() =>
            {
                if (_relay.SwallowClick) return; // the button still clicks when a drag ends on the chip it started from
                UiFx.Squash(_portrait.transform);
                onTap(CharacterId);
            });
        }

        public void OnPointerDown(PointerEventData e) => _relay.Press();

        public void OnBeginDrag(PointerEventData e) =>
            _relay.Begin(e, () => _drag != null && _drag.BeginChipDrag(CharacterId, e));

        public void OnDrag(PointerEventData e)
        {
            if (_relay.Owns(e)) _drag.DragToken(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_relay.Owns(e)) _drag.EndTokenDrag(e);
        }

        public void Render(bool selected, bool placed)
        {
            _background.sprite = Theme.Current.Card(selected);
            _content.alpha = placed ? 0.4f : 1f;
            // The victim starts on the board, so its chip needs no check (it would also cover the VICTIM tag).
            bool check = placed && !_isVictim;
            if (check && _placed == false) UiFx.PopIn(_check.transform, 0.1f, 0.3f);
            _check.SetActive(check);
            _placed = placed;

            if (_selected == selected) return;
            bool snap = _selected == null; // the first render of a case starts in place
            _selected = selected;
            float y = selected ? Lift : 0f;
            Vector3 scale = Vector3.one * (selected ? LiftScale : 1f);
            _body.DOKill();
            if (snap)
            {
                _body.anchoredPosition = new Vector2(0f, y);
                _body.localScale = scale;
                return;
            }
            Ease ease = selected ? Ease.OutBack : Ease.OutQuad;
            _body.DOAnchorPosY(y, 0.2f).SetEase(ease).LinkTo(_body);
            _body.DOScale(scale, 0.2f).SetEase(ease).LinkTo(_body);
        }
    }
}

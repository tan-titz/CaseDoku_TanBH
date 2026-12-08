using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // One numbered case folder in S03: solved has a green check, the next one is yellow with a NEXT tag,
    // locked ones are greyed with a padlock and do nothing.
    public class CaseTileView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private TextMeshProUGUI _number;
        [SerializeField] private GameObject _check;
        [SerializeField] private GameObject _lock;
        [SerializeField] private GameObject _nextTag;

        public void Setup(CaseData c, CaseState state, bool isNext, Action<CaseData> onTap)
        {
            bool locked = state == CaseState.Locked;
            _number.text = c.CaseNumber.ToString();
            _number.gameObject.SetActive(!locked);
            _lock.SetActive(locked);
            _check.SetActive(state == CaseState.Solved);
            _nextTag.SetActive(isNext);
            _background.sprite = Theme.Current.Ui(locked ? "btn_disabled" : isNext ? "card_sel" : "card");
            _button.interactable = !locked;
            _button.onClick.RemoveAllListeners();
            _button.OnClicked(() => onTap(c));
        }
    }
}

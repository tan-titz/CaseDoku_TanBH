using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CharacterInfo = CaseDoku.Core.CharacterInfo;

namespace CaseDoku.Game
{
    // One card in the suspect collection (S16): a mugshot and the suspect's name and trade, or a dark silhouette,
    // a lock and "???" until a solved case unlocks it.
    public class SuspectCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _mugshot;
        [SerializeField] private Image _portrait;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private GameObject _lock;

        public string CharacterId { get; private set; }

        public void Setup(CharacterInfo c, bool unlocked, Action<SuspectCardView> onTap)
        {
            CharacterId = c.Id;
            Theme theme = Theme.Current;
            _portrait.sprite = theme.Character(c.Id);
            Color shade = theme.colors.ink2;
            shade.a = 0.35f;
            _portrait.color = unlocked ? Color.white : shade;
            _mugshot.color = unlocked ? theme.colors.paper2 : theme.colors.line;
            _name.text = unlocked ? c.Title.Get(Locale.Current) : Strings.Get("collection.locked");
            _name.color = unlocked ? theme.colors.ink : theme.colors.muted;
            _lock.SetActive(!unlocked);
            _button.interactable = unlocked;
            _button.onClick.RemoveAllListeners();
            _button.OnClicked(() => onTap(this));
        }

        public Transform Portrait => _portrait.transform;
    }
}

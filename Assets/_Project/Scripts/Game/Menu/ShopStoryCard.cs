using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // One locked story in the Shop's Stories row: cover, name, EXCLUSIVE tag, and its unlock button (P20 / P21).
    public class ShopStoryCard : MonoBehaviour
    {
        [SerializeField] private Image _cover;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private GameObject _exclusive;
        [SerializeField] private ProductButton _buy;

        public void Bind(AppServices services, ProductDef product)
        {
            StoryData story = services.Stories.Library.Story(product.StoryId);
            _cover.sprite = Theme.Current.Cover(story.Cover);
            // The cover fills the wide strip and is cropped top and bottom, whatever its own shape.
            if (_cover.sprite != null && _cover.TryGetComponent(out AspectRatioFitter fit))
                fit.aspectRatio = _cover.sprite.rect.width / _cover.sprite.rect.height;
            _name.text = story.Name.Get(Locale.Current).ToUpperInvariant();
            _exclusive.SetActive(story.IsExclusive);
            _buy.SetProduct(product.Id);
            _buy.Init(services);
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>
    /// The "You caught a ...!" card. Pops up whenever Inventory.OnFishAdded fires.
    /// </summary>
    public class CatchPopup : MonoBehaviour
    {
        [SerializeField] private RectTransform card;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text rarityText;
        [SerializeField] private Text weightText;
        [SerializeField] private Text valueText;
        [SerializeField] private GameObject newTag;
        [SerializeField] private float showTime = 3f;

        private Coroutine routine;

        private void Start()
        {
            Inventory.Instance.OnFishAdded += Show;
            canvasGroup.alpha = 0f;
            card.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Inventory.Instance != null) Inventory.Instance.OnFishAdded -= Show;
        }

        public void Show(CaughtFish caught, bool isNew)
        {
            RarityTable rarities = GameManager.Instance.Rarities;
            Color color = rarities.GetColor(caught.fish.rarity);

            icon.sprite = caught.fish.icon;
            icon.enabled = caught.fish.icon != null;
            nameText.text = caught.fish.displayName;
            nameText.color = color;
            rarityText.text = caught.fish.rarity.ToString().ToUpper();
            rarityText.color = color;
            weightText.text = Format.Weight(caught.weight);
            valueText.text = Format.Money(caught.value);
            newTag.SetActive(isNew);

            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Animate());
        }

        private void Update()
        {
            // Don't cover menus (market, shop...) with the popup.
            if (UIManager.IsMenuOpen && card.gameObject.activeSelf)
            {
                if (routine != null) StopCoroutine(routine);
                routine = null;
                canvasGroup.alpha = 0f;
                card.gameObject.SetActive(false);
            }
        }

        private IEnumerator Animate()
        {
            card.gameObject.SetActive(true);

            // Pop in: scale overshoots then settles.
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
            {
                float s = Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(t));
                card.localScale = Vector3.one * s;
                canvasGroup.alpha = t;
                yield return null;
            }
            card.localScale = Vector3.one;
            canvasGroup.alpha = 1f;

            yield return new WaitForSecondsRealtime(showTime);

            // Fade out.
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.3f)
            {
                canvasGroup.alpha = t;
                yield return null;
            }
            canvasGroup.alpha = 0f;
            card.gameObject.SetActive(false);
            routine = null;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }
    }
}

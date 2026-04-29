using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BIMBA.UI
{
    /// <summary>
    /// Represents a single card in the BIMBA_AR dashboard grid.
    /// Bind Firebase data via SetData() or directly update public fields.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DashboardCard : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Image         cardBackground;
        [SerializeField] private Image         borderOutline;
        [SerializeField] private Image         iconBackground;
        [SerializeField] private Image         iconImage;
        [SerializeField] private TextMeshProUGUI counterText;
        [SerializeField] private TextMeshProUGUI counterLabel;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private Button         openButton;
        [SerializeField] private TextMeshProUGUI openButtonText;

        [Header("Data")]
        [SerializeField] private DashboardCardData cardData;

        [Header("Events")]
        public UnityEvent onOpenPressed = new UnityEvent();

        private void Awake()
        {
            if (openButton != null)
                openButton.onClick.AddListener(HandleOpenPressed);
        }

        private void Start()
        {
            if (cardData != null)
                ApplyData(cardData);
        }

        /// <summary>Applies a DashboardCardData ScriptableObject to this card's visuals.</summary>
        public void SetData(DashboardCardData data)
        {
            cardData = data;
            ApplyData(data);
        }

        /// <summary>Sets the live counter value from Firebase (e.g., project count).</summary>
        public void SetCount(int count)
        {
            if (counterText != null)
                counterText.text = count.ToString();
        }

        /// <summary>Sets the subtitle text dynamically (e.g., from Firestore).</summary>
        public void SetSubtitle(string text)
        {
            if (subtitleText != null)
                subtitleText.text = text;
        }

        private void ApplyData(DashboardCardData data)
        {
            if (cardBackground != null)
                cardBackground.color = data.cardBgColor;

            if (borderOutline != null)
                borderOutline.color = data.accentColor;

            if (iconBackground != null)
                iconBackground.color = new Color(
                    data.accentColor.r * 0.25f,
                    data.accentColor.g * 0.25f,
                    data.accentColor.b * 0.25f,
                    0.8f);

            if (counterText != null)
            {
                counterText.text  = data.count.ToString();
                counterText.color = data.accentColor;
            }

            if (counterLabel != null)
            {
                counterLabel.text  = data.counterLabel;
                counterLabel.color = BimbaColors.TextSecondary;
            }

            if (titleText != null)
            {
                titleText.text  = data.cardTitle;
                titleText.color = BimbaColors.TextPrimary;
            }

            if (subtitleText != null)
            {
                subtitleText.text  = data.cardSubtitle;
                subtitleText.color = BimbaColors.TextSecondary;
            }

            if (openButtonText != null)
                openButtonText.color = BimbaColors.TextPrimary;
        }

        private void HandleOpenPressed()
        {
            onOpenPressed?.Invoke();
        }

        private void OnDestroy()
        {
            if (openButton != null)
                openButton.onClick.RemoveListener(HandleOpenPressed);
        }
    }
}

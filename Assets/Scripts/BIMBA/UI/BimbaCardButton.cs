using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BIMBA.UI
{
    /// <summary>
    /// Stylized "Open →" button for BIMBA_AR dashboard cards.
    /// Provides hover highlight and press feedback without requiring additional shaders.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class BimbaCardButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private static readonly Color NormalColor  = new Color(0.85f, 0.90f, 1.00f, 1f);
        private static readonly Color HoverColor   = Color.white;

        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private Image           underline;

        private void Awake()
        {
            if (label == null)
                label = GetComponentInChildren<TextMeshProUGUI>();

            SetState(false);
        }

        public void OnPointerEnter(PointerEventData eventData) => SetState(true);
        public void OnPointerExit(PointerEventData eventData)  => SetState(false);

        private void SetState(bool hovered)
        {
            if (label    != null) label.color    = hovered ? HoverColor : NormalColor;
            if (underline != null) underline.gameObject.SetActive(hovered);
        }
    }
}

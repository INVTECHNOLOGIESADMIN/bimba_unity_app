using UnityEngine;
using UnityEngine.UI;

namespace BIMBA.UI
{
    /// <summary>
    /// Drives a pulsing neon glow on a UI Image by animating its alpha over time.
    /// Attach to any card border Image for a live breathing effect.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class NeonBorderEffect : MonoBehaviour
    {
        [Header("Glow Pulse")]
        [SerializeField] private float minAlpha  = 0.55f;
        [SerializeField] private float maxAlpha  = 1.00f;
        [SerializeField] private float pulseSpeed = 1.4f;

        private Image  borderImage;
        private Color  baseColor;

        private void Awake()
        {
            borderImage = GetComponent<Image>();
            baseColor   = borderImage.color;
        }

        private void Update()
        {
            float alpha = Mathf.Lerp(minAlpha, maxAlpha,
                (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f);

            borderImage.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the "Model Locked Successfully" confirmation popup.
/// Call Show() when the model is locked, Hide() when unlocked.
/// The popup auto-dismisses after a configurable duration.
/// </summary>
public class LockConfirmationPopup : MonoBehaviour
{
    const float k_FadeDuration    = 0.25f;
    const float k_AutoHideDelay   = 5f;

    [SerializeField]
    [Tooltip("Root CanvasGroup that drives the entire popup fade.")]
    CanvasGroup m_CanvasGroup;

    [SerializeField]
    [Tooltip("Screenshot action button.")]
    Button m_ScreenshotButton;

    [SerializeField]
    [Tooltip("Record screen action button.")]
    Button m_RecordButton;

    [SerializeField]
    [Tooltip("Close / dismiss button.")]
    Button m_CloseButton;

    Coroutine m_FadeCoroutine;
    Coroutine m_AutoHideCoroutine;

    void Awake()
    {
        // Start hidden
        if (m_CanvasGroup != null)
        {
            m_CanvasGroup.alpha          = 0f;
            m_CanvasGroup.interactable   = false;
            m_CanvasGroup.blocksRaycasts = false;
        }

        if (m_CloseButton != null)
            m_CloseButton.onClick.AddListener(Hide);

        if (m_ScreenshotButton != null)
            m_ScreenshotButton.onClick.AddListener(OnScreenshotClicked);

        if (m_RecordButton != null)
            m_RecordButton.onClick.AddListener(OnRecordClicked);
    }

    /// <summary>Fades the popup in and starts the auto-dismiss timer.</summary>
    public void Show()
    {
        StopAllRunningCoroutines();
        m_FadeCoroutine     = StartCoroutine(Fade(0f, 1f));
        m_AutoHideCoroutine = StartCoroutine(AutoHide());
    }

    /// <summary>Fades the popup out immediately.</summary>
    public void Hide()
    {
        StopAllRunningCoroutines();
        m_FadeCoroutine = StartCoroutine(Fade(1f, 0f));
    }

    /// <summary>Capture a screenshot and save it to the device gallery.</summary>
    void OnScreenshotClicked()
    {
        string fileName = $"AR_Screenshot_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        ScreenCapture.CaptureScreenshot(fileName);
        Debug.Log($"[LockConfirmationPopup] Screenshot saved: {fileName}");
    }

    /// <summary>
    /// Record screen — shows a platform message.
    /// Wire this to your native recording plugin if available.
    /// </summary>
    void OnRecordClicked()
    {
        Debug.Log("[LockConfirmationPopup] Record screen requested.");
        // Extend here: call your native Android/iOS screen recording API or plugin.
    }

    void StopAllRunningCoroutines()
    {
        if (m_FadeCoroutine     != null) StopCoroutine(m_FadeCoroutine);
        if (m_AutoHideCoroutine != null) StopCoroutine(m_AutoHideCoroutine);
    }

    IEnumerator AutoHide()
    {
        yield return new WaitForSeconds(k_AutoHideDelay);
        m_FadeCoroutine = StartCoroutine(Fade(1f, 0f));
    }

    IEnumerator Fade(float from, float to)
    {
        if (m_CanvasGroup == null) yield break;

        float elapsed = 0f;
        m_CanvasGroup.alpha          = from;
        m_CanvasGroup.interactable   = to > 0f;
        m_CanvasGroup.blocksRaycasts = to > 0f;

        while (elapsed < k_FadeDuration)
        {
            elapsed          += Time.deltaTime;
            m_CanvasGroup.alpha = Mathf.Lerp(from, to, elapsed / k_FadeDuration);
            yield return null;
        }

        m_CanvasGroup.alpha = to;
        if (to == 0f)
        {
            m_CanvasGroup.interactable   = false;
            m_CanvasGroup.blocksRaycasts = false;
        }

        m_FadeCoroutine = null;
    }
}

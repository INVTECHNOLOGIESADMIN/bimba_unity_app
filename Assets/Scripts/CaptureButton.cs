using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Attach to a UI Button GameObject.
/// Short tap  → captures a high-resolution screenshot and saves it to the device.
/// Long press → toggles screen recording on/off.
/// Call EnableCaptureButton() once the AR model is placed; it is hidden by default.
/// </summary>
[RequireComponent(typeof(Button))]
public class CaptureButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    // ── Timing ───────────────────────────────────────────────────────────────
    const float k_LongPressDuration = 1.5f;

    // ── Screenshot ────────────────────────────────────────────────────────────
    const int    k_SuperSize          = 2;           // 2× native resolution
    const string k_ScreenshotPrefix   = "AR_Screenshot_";
    const string k_ScreenshotFormat   = "yyyyMMdd_HHmmss";
    const string k_ScreenshotExt      = ".png";

    // ── Pulse animation ───────────────────────────────────────────────────────
    const float k_PulseSpeed    = 3f;
    const float k_PulseMinAlpha = 0.25f;
    const float k_PulseMaxAlpha = 1f;

    // ── Inspector fields ──────────────────────────────────────────────────────
    [SerializeField]
    [Tooltip("Small red Image shown while screen recording is active.")]
    Image m_RecordingIndicator;

    [SerializeField]
    [Tooltip("Optional Image on the button face — swaps sprite during recording.")]
    Image m_ButtonIcon;

    [SerializeField] Sprite m_IdleSprite;
    [SerializeField] Sprite m_RecordingSprite;

    // ── Runtime state ─────────────────────────────────────────────────────────
    bool      m_IsPointerDown;
    bool      m_LongPressHandled;
    bool      m_IsRecording;
    Coroutine m_LongPressCoroutine;
    Coroutine m_PulseCoroutine;

    // ─────────────────────────────────────────────────────────────────────────
    // Pointer handlers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Starts the long-press timer.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        m_IsPointerDown    = true;
        m_LongPressHandled = false;
        m_LongPressCoroutine = StartCoroutine(LongPressRoutine());
    }

    /// <summary>Cancels the long-press timer; fires a screenshot on a short tap.</summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        m_IsPointerDown = false;

        if (m_LongPressCoroutine != null)
        {
            StopCoroutine(m_LongPressCoroutine);
            m_LongPressCoroutine = null;
        }

        // Short tap — no long press was handled.
        if (!m_LongPressHandled)
            StartCoroutine(CaptureScreenshot());
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Long-press detection
    // ─────────────────────────────────────────────────────────────────────────

    IEnumerator LongPressRoutine()
    {
        yield return new WaitForSeconds(k_LongPressDuration);

        if (m_IsPointerDown)
        {
            m_LongPressHandled = true;
            ToggleRecording();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Screenshot
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Captures a high-resolution screenshot after the current frame renders.</summary>
    IEnumerator CaptureScreenshot()
    {
        // Wait for the end of the frame so the UI is included in the capture.
        yield return new WaitForEndOfFrame();

        string fileName = k_ScreenshotPrefix
                        + DateTime.Now.ToString(k_ScreenshotFormat)
                        + k_ScreenshotExt;

#if UNITY_EDITOR
        // Project root (two levels above Assets).
        string savePath = Path.Combine(Application.dataPath, "..", fileName);
#else
        string savePath = Path.Combine(Application.persistentDataPath, fileName);
#endif

        ScreenCapture.CaptureScreenshot(savePath, k_SuperSize);

        // ─────────────────────────────────────────────────────────────────────
        // To save to the device gallery, integrate a native plugin after this line.
        //
        // Android (NativeGallery plugin — free, GitHub):
        //   NativeGallery.SaveImageToGallery(savePath, "AR Screenshots", fileName);
        //
        // iOS (NativeGallery or UnityEngine.iOS.Device.RequestForRemoteNotifications):
        //   NativeGallery.SaveImageToGallery(savePath, "AR Screenshots", fileName);
        // ─────────────────────────────────────────────────────────────────────

        Debug.Log($"[CaptureButton] Screenshot saved → {savePath}");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Recording
    // ─────────────────────────────────────────────────────────────────────────

    void ToggleRecording()
    {
        if (m_IsRecording)
            StopRecording();
        else
            StartRecording();
    }

    void StartRecording()
    {
        m_IsRecording = true;

        // ─────────────────────────────────────────────────────────────────────
        // Plug your recording API in here, for example:
        //
        //   NativeCamera.RecordVideo(callback, quality: NativeCamera.Quality.High);
        //
        //   or a platform-native screen-capture plugin, etc.
        // ─────────────────────────────────────────────────────────────────────

        ApplyRecordingVisuals(true);
        Debug.Log("[CaptureButton] Recording STARTED");
    }

    void StopRecording()
    {
        m_IsRecording = false;

        // ─────────────────────────────────────────────────────────────────────
        // Stop your recording API here, for example:
        //   NativeCamera.StopRecording();
        // ─────────────────────────────────────────────────────────────────────

        ApplyRecordingVisuals(false);
        Debug.Log("[CaptureButton] Recording STOPPED");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Visuals
    // ─────────────────────────────────────────────────────────────────────────

    void ApplyRecordingVisuals(bool recording)
    {
        if (m_RecordingIndicator != null)
            m_RecordingIndicator.gameObject.SetActive(recording);

        if (m_ButtonIcon != null && m_IdleSprite != null && m_RecordingSprite != null)
            m_ButtonIcon.sprite = recording ? m_RecordingSprite : m_IdleSprite;

        if (recording)
        {
            if (m_PulseCoroutine != null) StopCoroutine(m_PulseCoroutine);
            m_PulseCoroutine = StartCoroutine(PulseIndicator());
        }
        else
        {
            if (m_PulseCoroutine != null)
            {
                StopCoroutine(m_PulseCoroutine);
                m_PulseCoroutine = null;
            }

            // Reset indicator alpha so it is fully visible on next activation.
            if (m_RecordingIndicator != null)
            {
                var c = m_RecordingIndicator.color;
                c.a = k_PulseMaxAlpha;
                m_RecordingIndicator.color = c;
            }
        }
    }

    IEnumerator PulseIndicator()
    {
        if (m_RecordingIndicator == null) yield break;

        while (true)
        {
            float t     = (Mathf.Sin(Time.time * k_PulseSpeed) + 1f) * 0.5f;
            var   color = m_RecordingIndicator.color;
            color.a = Mathf.Lerp(k_PulseMinAlpha, k_PulseMaxAlpha, t);
            m_RecordingIndicator.color = color;
            yield return null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Shows the capture button. Call this from your AR placement script
    /// once the model has been successfully instantiated on an AR plane.
    /// </summary>
    public void EnableCaptureButton() => gameObject.SetActive(true);

    /// <summary>Hides the button and stops any active recording.</summary>
    public void DisableCaptureButton()
    {
        if (m_IsRecording)
            StopRecording();

        gameObject.SetActive(false);
    }
}

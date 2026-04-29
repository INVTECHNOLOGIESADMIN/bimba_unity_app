using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using System.Collections.Generic;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Attach to the ModelContainer GameObject in the Preview Scene.
/// Provides smooth single-finger rotation (yaw + pitch) and pinch-to-zoom /
/// scroll-wheel zoom using the new Input System's EnhancedTouch API.
/// Enabled / disabled by PreviewSceneController based on model load state.
/// </summary>
public class PreviewModelManipulator : MonoBehaviour
{
    // ── Rotation ──────────────────────────────────────────────────────────────
    const float k_TouchRotSpeed  = 0.30f;
    const float k_MouseRotSpeed  = 0.50f;
    const float k_RotSmoothing   = 14f;    // Lerp rate

    // ── Zoom ──────────────────────────────────────────────────────────────────
    const float k_ZoomMin        = 0.4f;
    const float k_ZoomMax        = 2.5f;
    const float k_PinchSpeed     = 0.005f;
    const float k_ScrollSpeed    = 0.20f;
    const float k_ZoomSmoothTime = 0.10f;

    // ── Auto-spin intro ───────────────────────────────────────────────────────
    const float k_SpinSpeed      = 45f;    // degrees per second
    const float k_SpinDuration   = 2.0f;

    // ── State ─────────────────────────────────────────────────────────────────
    Quaternion m_TargetRot      = Quaternion.identity;
    float      m_TargetScale    = 1f;
    float      m_CurrentScale   = 1f;
    float      m_ScaleVelocity  = 0f;

    bool       m_AutoSpinning   = true;
    float      m_SpinTimer      = 0f;

    bool       m_IsDragging     = false;
    Vector2    m_LastPos;
    float      m_LastPinchDist  = -1f;

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        ResetState();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    void Update()
    {
        if (m_AutoSpinning)
            TickAutoSpin();
        else
        {
            TickRotation();
            TickZoom();
        }

        ApplySmooth();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Auto-spin intro
    // ─────────────────────────────────────────────────────────────────────────

    void TickAutoSpin()
    {
        transform.Rotate(Vector3.up, k_SpinSpeed * Time.deltaTime, Space.World);
        m_SpinTimer += Time.deltaTime;

        bool userInput = Touch.activeTouches.Count > 0
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        if (userInput || m_SpinTimer >= k_SpinDuration)
        {
            m_AutoSpinning  = false;
            m_TargetRot     = transform.localRotation;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Rotation
    // ─────────────────────────────────────────────────────────────────────────

    void TickRotation()
    {
        var touches = Touch.activeTouches;

        if (touches.Count == 1)
        {
            var t = touches[0];
            if (!IsOverUI(t.screenPosition))
            {
                switch (t.phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began:
                        m_LastPos      = t.screenPosition;
                        m_IsDragging   = true;
                        m_LastPinchDist = -1f;
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Moved when m_IsDragging:
                        ApplyDelta((t.screenPosition - m_LastPos) * k_TouchRotSpeed);
                        m_LastPos = t.screenPosition;
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Ended:
                    case UnityEngine.InputSystem.TouchPhase.Canceled:
                        m_IsDragging = false;
                        break;
                }
            }
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame && !IsOverUI(mouse.position.ReadValue()))
        {
            m_IsDragging    = true;
            m_LastPinchDist = -1f;
        }

        if (mouse.leftButton.isPressed && m_IsDragging)
            ApplyDelta(mouse.delta.ReadValue() * k_MouseRotSpeed);

        if (mouse.leftButton.wasReleasedThisFrame)
            m_IsDragging = false;
    }

    void ApplyDelta(Vector2 delta)
    {
        Quaternion yaw   = Quaternion.AngleAxis(-delta.x, Vector3.up);
        Quaternion pitch = Quaternion.AngleAxis( delta.y, Vector3.right);
        m_TargetRot = yaw * m_TargetRot * pitch;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Zoom
    // ─────────────────────────────────────────────────────────────────────────

    void TickZoom()
    {
        var touches = Touch.activeTouches;

        if (touches.Count >= 2)
        {
            m_IsDragging = false;
            float dist = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);

            if (m_LastPinchDist >= 0f)
            {
                m_TargetScale = Mathf.Clamp(
                    m_TargetScale + (dist - m_LastPinchDist) * k_PinchSpeed,
                    k_ZoomMin, k_ZoomMax);
            }
            m_LastPinchDist = dist;
            return;
        }

        m_LastPinchDist = -1f;

        var mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                m_TargetScale = Mathf.Clamp(
                    m_TargetScale + scroll * k_ScrollSpeed * Time.deltaTime,
                    k_ZoomMin, k_ZoomMax);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Apply smooth transforms
    // ─────────────────────────────────────────────────────────────────────────

    void ApplySmooth()
    {
        if (!m_AutoSpinning)
        {
            transform.localRotation = Quaternion.Lerp(
                transform.localRotation, m_TargetRot,
                Time.deltaTime * k_RotSmoothing);
        }

        m_CurrentScale = Mathf.SmoothDamp(
            m_CurrentScale, m_TargetScale,
            ref m_ScaleVelocity, k_ZoomSmoothTime);

        transform.localScale = Vector3.one * m_CurrentScale;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    void ResetState()
    {
        m_TargetRot     = Quaternion.identity;
        m_TargetScale   = 1f;
        m_CurrentScale  = 1f;
        m_ScaleVelocity = 0f;
        m_AutoSpinning  = true;
        m_SpinTimer     = 0f;
        m_IsDragging    = false;
        m_LastPinchDist = -1f;
        transform.localRotation = Quaternion.identity;
        transform.localScale    = Vector3.one;
    }

    static bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var data    = new PointerEventData(EventSystem.current) { position = screenPos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        return results.Count > 0;
    }
}

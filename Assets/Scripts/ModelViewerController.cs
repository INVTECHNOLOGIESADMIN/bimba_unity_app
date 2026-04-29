using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using TMPro;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Attach to ModelPreviewRoot.
/// Call Open(modelName, prefab) to show the preview and Close() to dismiss it.
/// Handles smooth rotation (Quaternion.Lerp), pinch-to-zoom / scroll-wheel zoom,
/// and an auto-spin intro that stops the instant the user touches the screen.
/// </summary>
public class ModelViewerController : MonoBehaviour
{
    // ── Rotation ──────────────────────────────────────────────────────────────
    const float k_RotationSpeedTouch = 0.25f;   // multiplier for touch delta
    const float k_RotationSpeedMouse = 0.45f;   // multiplier for mouse delta
    const float k_RotationSmoothing  = 12f;     // Lerp rate (higher = snappier)

    // ── Zoom ──────────────────────────────────────────────────────────────────
    const float k_ZoomMin          = 0.5f;
    const float k_ZoomMax          = 2.0f;
    const float k_ZoomPinchSpeed   = 0.005f;
    const float k_ZoomScrollSpeed  = 0.25f;
    const float k_ZoomSmoothTime   = 0.12f;     // SmoothDamp smooth time

    // ── Auto-spin intro ───────────────────────────────────────────────────────
    const float k_AutoSpinSpeed    = 50f;       // degrees per second
    const float k_AutoSpinDuration = 2.5f;      // auto-stops after this many seconds

    // ── Ground shadow ─────────────────────────────────────────────────────────
    const int   k_ShadowTexSize    = 128;
    const float k_ShadowPeakAlpha  = 0.45f;

    // ── Cameras ───────────────────────────────────────────────────────────────
    [Header("Cameras")]
    [SerializeField]
    [Tooltip("Dedicated preview camera — enabled when viewer opens, disabled when it closes.")]
    Camera m_PreviewCamera;

    [SerializeField]
    [Tooltip("AR Main Camera — disabled while preview is open so both cameras do not fight.")]
    Camera m_ARCamera;

    [SerializeField]
    [Tooltip("ARCameraBackground on the AR camera — disabled while preview is open to clear the feed.")]
    ARCameraBackground m_ARCameraBackground;

    // ── Model hierarchy ───────────────────────────────────────────────────────
    [Header("Model")]
    [SerializeField]
    [Tooltip("Parent transform where the prefab is instantiated. Receives rotation and scale.")]
    Transform m_ModelContainer;

    [SerializeField]
    [Tooltip("SpriteRenderer for the blob shadow beneath the model.")]
    SpriteRenderer m_GroundShadow;

    // ── UI ────────────────────────────────────────────────────────────────────
    [Header("UI")]
    [SerializeField]
    [Tooltip("Footer TMP label that displays the model name.")]
    TextMeshProUGUI m_ModelNameLabel;

    [SerializeField]
    [Tooltip("Footer button that closes the preview.")]
    Button m_CloseButton;

    [SerializeField]
    [Tooltip("Default prefab shown when Open() is called without an explicit prefab argument.")]
    GameObject m_DefaultPrefab;

    // ── Runtime state ─────────────────────────────────────────────────────────
    Quaternion m_TargetRotation  = Quaternion.identity;
    float      m_TargetScale     = 1f;
    float      m_CurrentScale    = 1f;
    float      m_ScaleVelocity   = 0f;

    bool       m_IsAutoSpinning  = true;
    float      m_AutoSpinTimer   = 0f;

    bool       m_IsDragging      = false;
    Vector2    m_LastPointerPos;
    float      m_LastPinchDist   = -1f;

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (m_CloseButton != null)
            m_CloseButton.onClick.AddListener(Close);

        BuildGroundShadow();
    }

    void OnEnable()
    {
        // EnhancedTouch is the correct multi-touch API for the new Input System.
        // Touch.activeTouches.Count is the equivalent of Input.touchCount.
        EnhancedTouchSupport.Enable();
        ResetViewerState();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    void Update()
    {
        if (m_IsAutoSpinning)
            TickAutoSpin();
        else
        {
            TickRotation();
            TickZoom();
        }

        ApplySmoothTransforms();
        SyncShadowToScale();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Auto-spin intro
    // ─────────────────────────────────────────────────────────────────────────

    void TickAutoSpin()
    {
        if (m_ModelContainer == null) return;

        m_ModelContainer.Rotate(Vector3.up, k_AutoSpinSpeed * Time.deltaTime, Space.World);
        m_AutoSpinTimer += Time.deltaTime;

        // Stop as soon as the user touches or the intro timer expires
        bool userTouched = Touch.activeTouches.Count > 0
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        if (userTouched || m_AutoSpinTimer >= k_AutoSpinDuration)
        {
            m_IsAutoSpinning = false;
            // Seed target from the live rotation so Lerp has no visible snap
            m_TargetRotation = m_ModelContainer.localRotation;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Rotation input
    // ─────────────────────────────────────────────────────────────────────────

    void TickRotation()
    {
        // ── Mobile: single-finger drag (Input.touchCount == 1 equivalent) ──
        var touches = Touch.activeTouches;
        if (touches.Count == 1)
        {
            var t = touches[0];
            if (!IsPointerOverUI(t.screenPosition))
            {
                switch (t.phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began:
                        m_LastPointerPos = t.screenPosition;
                        m_IsDragging     = true;
                        m_LastPinchDist  = -1f;
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Moved when m_IsDragging:
                        ApplyDragDelta((t.screenPosition - m_LastPointerPos) * k_RotationSpeedTouch);
                        m_LastPointerPos = t.screenPosition;
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Ended:
                    case UnityEngine.InputSystem.TouchPhase.Canceled:
                        m_IsDragging = false;
                        break;
                }
            }
            return;
        }

        // ── Editor / Desktop: mouse drag ──────────────────────────────────
        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI(mouse.position.ReadValue()))
        {
            m_IsDragging    = true;
            m_LastPinchDist = -1f;
        }

        if (mouse.leftButton.isPressed && m_IsDragging)
            ApplyDragDelta(mouse.delta.ReadValue() * k_RotationSpeedMouse);

        if (mouse.leftButton.wasReleasedThisFrame)
            m_IsDragging = false;
    }

    /// <summary>
    /// Converts a 2D screen-space drag delta into a yaw + pitch rotation on the target.
    /// Horizontal drag → yaw (world Y), vertical drag → pitch (object X).
    /// </summary>
    void ApplyDragDelta(Vector2 delta)
    {
        Quaternion yaw   = Quaternion.AngleAxis(-delta.x, Vector3.up);
        Quaternion pitch = Quaternion.AngleAxis( delta.y, Vector3.right);
        m_TargetRotation = yaw * m_TargetRotation * pitch;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Zoom input
    // ─────────────────────────────────────────────────────────────────────────

    void TickZoom()
    {
        var touches = Touch.activeTouches;

        // ── Pinch-to-zoom (Input.touchCount >= 2 equivalent) ─────────────
        if (touches.Count >= 2)
        {
            m_IsDragging = false;

            float dist = Vector2.Distance(
                touches[0].screenPosition,
                touches[1].screenPosition);

            if (m_LastPinchDist >= 0f)
            {
                float pinchDelta = dist - m_LastPinchDist;
                m_TargetScale = Mathf.Clamp(
                    m_TargetScale + pinchDelta * k_ZoomPinchSpeed,
                    k_ZoomMin, k_ZoomMax);
            }
            m_LastPinchDist = dist;
            return;
        }

        m_LastPinchDist = -1f;

        // ── Scroll wheel (Editor) ─────────────────────────────────────────
        var mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                m_TargetScale = Mathf.Clamp(
                    m_TargetScale + scroll * k_ZoomScrollSpeed * Time.deltaTime,
                    k_ZoomMin, k_ZoomMax);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Apply transforms — smooth, "expensive" feel
    // ─────────────────────────────────────────────────────────────────────────

    void ApplySmoothTransforms()
    {
        if (m_ModelContainer == null) return;

        // Rotation — exponential-decay Lerp gives a fluid, premium deceleration
        if (!m_IsAutoSpinning)
        {
            m_ModelContainer.localRotation = Quaternion.Lerp(
                m_ModelContainer.localRotation,
                m_TargetRotation,
                Time.deltaTime * k_RotationSmoothing);
        }

        // Scale — SmoothDamp adds a spring-like quality to zoom
        m_CurrentScale = Mathf.SmoothDamp(
            m_CurrentScale, m_TargetScale,
            ref m_ScaleVelocity, k_ZoomSmoothTime);

        m_ModelContainer.localScale = Vector3.one * m_CurrentScale;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Ground shadow
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Procedurally generates a radial-gradient blob shadow at runtime.</summary>
    void BuildGroundShadow()
    {
        if (m_GroundShadow == null) return;

        var tex = new Texture2D(k_ShadowTexSize, k_ShadowTexSize, TextureFormat.RGBA32, false);
        float c = k_ShadowTexSize * 0.5f;

        for (int y = 0; y < k_ShadowTexSize; y++)
        for (int x = 0; x < k_ShadowTexSize; x++)
        {
            float dx   = (x - c) / c;
            float dy   = (y - c) / c;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            float a    = Mathf.Pow(Mathf.Clamp01(1f - dist), 2f) * k_ShadowPeakAlpha;
            tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
        }
        tex.Apply();

        m_GroundShadow.sprite = Sprite.Create(
            tex,
            new Rect(0, 0, k_ShadowTexSize, k_ShadowTexSize),
            new Vector2(0.5f, 0.5f),
            (float)k_ShadowTexSize);

        // URP-compatible sprite shader with alpha blending
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                  ?? Shader.Find("Sprites/Default");
        if (shader != null)
            m_GroundShadow.material = new Material(shader);
    }

    void SyncShadowToScale()
    {
        if (m_GroundShadow == null) return;
        float t = Mathf.InverseLerp(k_ZoomMin, k_ZoomMax, m_CurrentScale);
        float s = Mathf.Lerp(0.65f, 1.25f, t);
        m_GroundShadow.transform.localScale = new Vector3(s, 1f, s * 0.28f);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Model loading
    // ─────────────────────────────────────────────────────────────────────────

    void ResetViewerState()
    {
        m_TargetRotation = Quaternion.identity;
        m_TargetScale    = 1f;
        m_CurrentScale   = 1f;
        m_ScaleVelocity  = 0f;
        m_IsAutoSpinning = true;
        m_AutoSpinTimer  = 0f;
        m_IsDragging     = false;
        m_LastPinchDist  = -1f;

        if (m_ModelContainer != null)
        {
            m_ModelContainer.localRotation = Quaternion.identity;
            m_ModelContainer.localScale    = Vector3.one;
        }
    }

    /// <summary>
    /// Instantiates <paramref name="prefab"/> into the viewer, centers it on its bounds,
    /// and grounds its base at the ModelAnchor origin.
    /// </summary>
    public void LoadModel(GameObject prefab)
    {
        if (m_ModelContainer == null) return;

        // Clear the previous model
        for (int i = m_ModelContainer.childCount - 1; i >= 0; i--)
            Destroy(m_ModelContainer.GetChild(i).gameObject);

        ResetViewerState();

        if (prefab == null) return;

        var instance = Instantiate(prefab, m_ModelContainer);
        instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        instance.transform.localScale = Vector3.one;

        GroundAndCenterModel(instance);
    }

    /// <summary>
    /// Repositions the model so its mesh bounding box is centered on the X/Z axes
    /// and its bottom face sits at the ModelContainer Y level (matching the shadow).
    /// </summary>
    static void GroundAndCenterModel(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds? combined = null;
        foreach (var r in renderers)
        {
            if (r is not MeshRenderer && r is not SkinnedMeshRenderer) continue;
            if (combined == null) combined = r.bounds;
            else { var b = combined.Value; b.Encapsulate(r.bounds); combined = b; }
        }

        if (combined == null) return;

        Vector3 pivot = model.transform.parent != null
            ? model.transform.parent.position
            : Vector3.zero;

        model.transform.position += new Vector3(
            pivot.x - combined.Value.center.x,    // center X
            pivot.y - combined.Value.min.y,        // ground the base
            pivot.z - combined.Value.center.z      // center Z
        );
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    static bool IsPointerOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var evtData = new PointerEventData(EventSystem.current) { position = screenPos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(evtData, results);
        return results.Count > 0;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Opens the 3D model preview.
    /// Disables the AR camera and enables the dedicated preview camera.
    /// </summary>
    /// <param name="modelName">Label shown in the footer (e.g. "Interior Room").</param>
    /// <param name="prefab">Prefab to instantiate for preview; pass null to use the default prefab.</param>
    public void Open(string modelName = "Model Preview", GameObject prefab = null)
    {
        if (m_ARCameraBackground != null) m_ARCameraBackground.enabled = false;
        if (m_ARCamera != null)           m_ARCamera.enabled            = false;
        if (m_PreviewCamera != null)      m_PreviewCamera.enabled       = true;
        if (m_ModelNameLabel != null)     m_ModelNameLabel.text         = modelName;

        gameObject.SetActive(true);
        LoadModel(prefab != null ? prefab : m_DefaultPrefab);
    }

    /// <summary>
    /// Closes the preview and restores the AR camera.
    /// Safe to call from the Close Preview button onClick.
    /// </summary>
    public void Close()
    {
        if (m_PreviewCamera != null)      m_PreviewCamera.enabled       = false;
        if (m_ARCamera != null)           m_ARCamera.enabled            = true;
        if (m_ARCameraBackground != null) m_ARCameraBackground.enabled  = true;
        gameObject.SetActive(false);
    }
}

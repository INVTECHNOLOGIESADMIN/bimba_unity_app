using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Reads the downloaded GLB path from ModelSessionData, loads it at runtime,
/// and lets the user tap an AR plane to place it.
///
/// Attach to the XR Origin (or any persistent GameObject) in the AR scene.
/// </summary>
[RequireComponent(typeof(GLBLoader))]
public class ARModelSpawner : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────

    [SerializeField]
    [Tooltip("ScriptableObject that carries the GLB path from the Preview scene.")]
    ModelSessionData m_SessionData;

    [SerializeField]
    [Tooltip("AR Raycast Manager on XR Origin.")]
    ARRaycastManager m_RaycastManager;

    [SerializeField]
    [Tooltip("AR Plane Manager — used to disable planes once the model is placed.")]
    ARPlaneManager m_PlaneManager;

    [SerializeField]
    [Tooltip("Scale applied to the model when first placed (1 = real-world metres).")]
    float m_InitialScale = 0.1f;

    // ── Runtime ───────────────────────────────────────────────────────────────

    GLBLoader       m_Loader;
    GameObject      m_PlacedModel;
    bool            m_ModelReady;

    static readonly List<ARRaycastHit> s_Hits = new();

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        m_Loader = GetComponent<GLBLoader>();
        m_Loader.OnLoaded += HandleModelLoaded;
        m_Loader.OnFailed += HandleLoadFailed;
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();

        if (m_SessionData != null && m_SessionData.HasModel)
            m_Loader.LoadFromPath(m_SessionData.LocalFilePath, transform);
        else
            Debug.LogWarning("[ARModelSpawner] No model path in SessionData.");
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    void Update()
    {
        if (!m_ModelReady || m_PlacedModel == null) return;
        HandlePlacementInput();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Loader callbacks
    // ─────────────────────────────────────────────────────────────────────────

    void HandleModelLoaded(GameObject model)
    {
        m_PlacedModel = model;
        m_PlacedModel.transform.localScale = Vector3.one * m_InitialScale;

        // Hide model until user taps a plane.
        m_PlacedModel.SetActive(false);
        m_ModelReady = true;

        Debug.Log("[ARModelSpawner] Model loaded — tap an AR plane to place it.");
    }

    void HandleLoadFailed(string error)
    {
        Debug.LogError($"[ARModelSpawner] GLB load failed: {error}");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Placement input
    // ─────────────────────────────────────────────────────────────────────────

    void HandlePlacementInput()
    {
        Vector2? screenPos = GetTapPosition();
        if (screenPos == null) return;
        if (IsOverUI(screenPos.Value)) return;

        if (!m_RaycastManager.Raycast(screenPos.Value, s_Hits, TrackableType.PlaneWithinPolygon))
            return;

        ARRaycastHit hit = s_Hits[0];
        Pose pose = hit.pose;

        m_PlacedModel.SetActive(true);
        m_PlacedModel.transform.SetPositionAndRotation(pose.position, pose.rotation);

        // After first placement, hide AR planes to avoid visual noise.
        DisablePlanes();
    }

    Vector2? GetTapPosition()
    {
        // Mobile: single-finger tap.
        var touches = Touch.activeTouches;
        if (touches.Count == 1 && touches[0].phase == UnityEngine.InputSystem.TouchPhase.Began)
            return touches[0].screenPosition;

        // Editor: left mouse button click.
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            return mouse.position.ReadValue();

        return null;
    }

    void DisablePlanes()
    {
        if (m_PlaneManager == null) return;
        foreach (var plane in m_PlaneManager.trackables)
            plane.gameObject.SetActive(false);
        m_PlaneManager.enabled = false;
    }

    static bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var data   = new PointerEventData(EventSystem.current) { position = screenPos };
        var uiHits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, uiHits);
        return uiHits.Count > 0;
    }
}

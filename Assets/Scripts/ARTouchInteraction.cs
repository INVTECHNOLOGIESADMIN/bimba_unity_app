using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// Handles drag, pinch-to-scale, and twist-to-rotate on the spawned object.
/// Keeps the model base anchored to the AR floor plane after every scale change.
/// Fires OnObjectDestroyed when this object is removed from the scene.
/// </summary>
public class ARTouchInteraction : MonoBehaviour
{
    const float k_MinPinchDistancePixels = 10f;

    /// <summary>Fired when this object is destroyed, e.g. via Remove All Objects.</summary>
    public event Action OnObjectDestroyed;

    float m_MinScale;
    float m_MaxScale;

    // World-space Y of the detected AR floor plane — set once at spawn time.
    float m_FloorY;

    // Cached to avoid per-frame GetComponentsInChildren allocations.
    Renderer[] m_Renderers;

    Camera m_Camera;
    Plane m_DragPlane;

    bool m_IsDragging;
    bool m_IsPinching;
    bool m_IsFrozen;
    float m_PrevPinchDist;
    float m_PrevTwistAngle;

    public bool IsFrozen => m_IsFrozen;

    /// <summary>
    /// Initializes scale limits and the floor reference.
    /// Call immediately after AddComponent — before the first Update.
    /// </summary>
    public void Initialize(float minScale, float maxScale, float floorY)
    {
        m_MinScale = minScale;
        m_MaxScale = maxScale;
        m_FloorY = floorY;

        // Cache renderers once; the model is static so this never changes.
        m_Renderers = GetComponentsInChildren<Renderer>();
    }

    /// <summary>Toggles freeze state. When frozen all gestures are ignored.</summary>
    public void ToggleFreeze()
    {
        m_IsFrozen = !m_IsFrozen;
        m_IsDragging = false;
        m_IsPinching = false;
    }

    void OnEnable() => EnhancedTouchSupport.Enable();
    void OnDisable() => EnhancedTouchSupport.Disable();

    void Start() => m_Camera = Camera.main;

    void OnDestroy() => OnObjectDestroyed?.Invoke();

    void Update()
    {
        if (m_IsFrozen) return;

        var allTouches = Touch.activeTouches;

        Touch t0 = default, t1 = default;
        int count = 0;

        for (int i = 0; i < allTouches.Count; i++)
        {
            var t = allTouches[i];
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                continue;
            if (count == 0) t0 = t;
            else if (count == 1) t1 = t;
            count++;
        }

        if (count == 0)
        {
            m_IsDragging = false;
            m_IsPinching = false;
        }
        else if (count == 1)
            HandleSingleTouch(t0);
        else
            HandleMultiTouch(t0, t1);
    }

    void HandleSingleTouch(Touch touch)
    {
        if (touch.phase == TouchPhase.Began)
        {
            m_IsPinching = false;
            m_IsDragging = !IsTouchOverUI(touch.screenPosition);

            if (m_IsDragging)
            {
                // Drag plane at current pivot height — keeps Y constant during slide.
                m_DragPlane = new Plane(Vector3.up, transform.position);
            }
        }

        if (!m_IsDragging) return;
        if (touch.phase != TouchPhase.Moved && touch.phase != TouchPhase.Stationary) return;

        Ray ray = m_Camera.ScreenPointToRay(touch.screenPosition);
        if (m_DragPlane.Raycast(ray, out float distance))
            transform.position = ray.GetPoint(distance);
    }

    void HandleMultiTouch(Touch t0, Touch t1)
    {
        bool anyBegan = t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began;

        if (anyBegan)
        {
            m_PrevPinchDist = Vector2.Distance(t0.screenPosition, t1.screenPosition);
            m_PrevTwistAngle = GetAngle(t0.screenPosition, t1.screenPosition);
            m_IsPinching = !IsTouchOverUI(t0.screenPosition) ||
                               !IsTouchOverUI(t1.screenPosition);
            m_IsDragging = false;
        }

        if (!m_IsPinching) return;

        float pinchDist = Vector2.Distance(t0.screenPosition, t1.screenPosition);
        float twistAngle = GetAngle(t0.screenPosition, t1.screenPosition);

        // --- Scale ---
        float scaleFactor = pinchDist / Mathf.Max(m_PrevPinchDist, k_MinPinchDistancePixels);
        float newScale = Mathf.Clamp(transform.localScale.x * scaleFactor, m_MinScale, m_MaxScale);
        transform.localScale = Vector3.one * newScale;

        // Re-anchor base to floor after every scale change.
        KeepBaseOnFloor();

        // --- Rotate ---
        float angleDelta = Mathf.DeltaAngle(m_PrevTwistAngle, twistAngle);
        transform.Rotate(Vector3.up, -angleDelta, Space.World);

        m_PrevPinchDist = pinchDist;
        m_PrevTwistAngle = twistAngle;
    }

    /// <summary>
    /// Translates the object vertically so its lowest rendered point
    /// sits exactly on m_FloorY regardless of the current scale.
    /// </summary>
    void KeepBaseOnFloor()
    {
        if (m_Renderers == null || m_Renderers.Length == 0) return;

        Bounds bounds = m_Renderers[0].bounds;
        for (int i = 1; i < m_Renderers.Length; i++)
            bounds.Encapsulate(m_Renderers[i].bounds);

        // delta = how far we need to shift the pivot so bounds.min.y == m_FloorY
        float delta = m_FloorY - bounds.min.y;
        transform.position += Vector3.up * delta;
    }

    bool IsTouchOverUI(Vector2 screenPos)
    {
        var pointerData = new PointerEventData(EventSystem.current) { position = screenPos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);
        return results.Count > 0;
    }

    float GetAngle(Vector2 a, Vector2 b) =>
        Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
}

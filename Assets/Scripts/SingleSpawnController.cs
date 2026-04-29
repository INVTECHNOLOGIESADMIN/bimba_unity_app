using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Templates.AR;

/// <summary>
/// Limits spawning to one instance, manages AR plane visibility, lock toggle,
/// and exposes a real-size scale button after the object is locked.
/// Syncs the Options Modal sliders when planes and hints change state.
/// </summary>
public class SingleSpawnController : MonoBehaviour
{
    const string k_LockLabel = "Lock Position";
    const string k_UnlockLabel = "Unlock Position";
    const float k_InitialScale = 0.05f;
    const float k_ScaleAnimDuration = 1.2f;

    [SerializeField]
    [Tooltip("The ObjectSpawner responsible for instantiating the object.")]
    ObjectSpawner m_ObjectSpawner;

    [SerializeField]
    [Tooltip("The spawn trigger to disable after placement.")]
    ARInteractorSpawnTrigger m_SpawnTrigger;

    [SerializeField]
    [Tooltip("AR Plane Manager � disabled until user passes the greeting screen.")]
    ARPlaneManager m_PlaneManager;

    [SerializeField]
    [Tooltip("Minimum scale allowed when pinching in.")]
    float m_MinScale = 0.01f;

    [SerializeField]
    [Tooltip("Maximum scale allowed when pinching out.")]
    float m_MaxScale = 0.2f;

    [SerializeField]
    [Tooltip("The Lock Position button inside the options menu.")]
    Button m_LockButton;

    [SerializeField]
    [Tooltip("Text component on the Lock Position button.")]
    TextMeshProUGUI m_LockButtonText;

    [SerializeField]
    [Tooltip("Button shown at bottom-right after locking. Scales object to real size.")]
    GameObject m_RealSizeButton;

    [SerializeField]
    [Tooltip("ARTemplateMenuManager � used to sync the Visualize Surfaces slider.")]
    ARTemplateMenuManager m_MenuManager;

    [SerializeField]
    [Tooltip("HintsController — used to turn hints OFF after object placement.")]
    HintsController m_HintsController;

    [SerializeField]
    [Tooltip("Opacity slider in the Options Modal — drives object transparency.")]
    Slider m_OpacitySlider;

    [SerializeField]
    [Tooltip("Popup shown when the model is locked successfully.")]
    LockConfirmationPopup m_LockConfirmationPopup;

    [SerializeField]
    [Tooltip("Floating capture button — shown automatically once the model is placed.")]
    CaptureButton m_CaptureButton;

    [SerializeField]
    [Tooltip("3D model preview viewer — opened via ShowModelPreview().")]
    ModelViewerController m_ModelViewer;

    ARTouchInteraction m_SpawnedInteraction;
    OpacityController m_OpacityController;
    Coroutine m_ScaleCoroutine;

    // World-space Y of the AR floor plane, captured from the spawn point.
    float m_FloorY;

    void OnEnable()
    {
        if (m_ObjectSpawner != null)
            m_ObjectSpawner.objectSpawned += OnObjectSpawned;

        if (m_SpawnTrigger != null)
            m_SpawnTrigger.enabled = false;

        if (m_PlaneManager != null)
            m_PlaneManager.enabled = false;

        ResetLockButton();
        HideRealSizeButton();

        if (m_OpacitySlider != null)
        {
            m_OpacitySlider.value = 1f;
            m_OpacitySlider.interactable = false;
        }
    }

    void OnDisable()
    {
        if (m_ObjectSpawner != null)
            m_ObjectSpawner.objectSpawned -= OnObjectSpawned;

        if (m_LockButton != null)
            m_LockButton.onClick.RemoveListener(OnLockButtonClicked);
    }

    /// <summary>Called by the greeting screen Continue button to begin AR tracking.</summary>
    public void StartARTracking()
    {
        if (m_PlaneManager != null)
            m_PlaneManager.enabled = true;

        // Re-enable the spawn trigger so the user can tap AR planes to place the object.
        if (m_SpawnTrigger != null)
            m_SpawnTrigger.enabled = true;
    }

    void OnObjectSpawned(GameObject spawnedObject)
    {
        m_ObjectSpawner.objectSpawned -= OnObjectSpawned;
        StartCoroutine(SetupSpawnedObject(spawnedObject));
    }

    IEnumerator SetupSpawnedObject(GameObject spawnedObject)
    {
        spawnedObject.transform.localScale = Vector3.one * k_InitialScale;

        // Wait one frame so MeshRenderer bounds update at the new scale.
        yield return null;

        // AR spawner places the pivot ON the detected plane � that Y is our permanent floor.
        m_FloorY = spawnedObject.transform.position.y;

        PositionOnSurface(spawnedObject);
        SetupARInteraction(spawnedObject);
        HideAllPlanes();

        // Turn hints OFF � instructions are no longer needed once the object is placed.
        if (m_HintsController != null)
            m_HintsController.SetHints(false);

        if (m_SpawnTrigger != null)
            m_SpawnTrigger.enabled = false;

        if (m_LockButton != null)
        {
            m_LockButton.interactable = true;
            m_LockButton.onClick.AddListener(OnLockButtonClicked);
        }

        SetupOpacityController(spawnedObject);
        UpdateButtonLabel();

        // Show the capture button now that the model is in the scene.
        if (m_CaptureButton != null)
            m_CaptureButton.EnableCaptureButton();
    }

    void SetupOpacityController(GameObject target)
    {
        m_OpacityController = target.AddComponent<OpacityController>();
        m_OpacityController.Initialize(target);

        if (m_OpacitySlider != null)
        {
            m_OpacitySlider.value = 1f;
            m_OpacitySlider.onValueChanged.AddListener(m_OpacityController.OnOpacitySliderChanged);
            m_OpacitySlider.interactable = true;
        }
    }

    /// <summary>
    /// Moves the object vertically so its visible mesh bottom sits exactly at m_FloorY.
    /// Skips non-mesh renderers (particles, trails) that report inaccurate bounds.
    /// </summary>
    void PositionOnSurface(GameObject target)
    {
        Bounds? totalBounds = null;

        foreach (var r in target.GetComponentsInChildren<Renderer>())
        {
            // Only use geometry renderers � skip particles, trails, lines, etc.
            if (r is not MeshRenderer && r is not SkinnedMeshRenderer) continue;
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;

            if (totalBounds == null)
                totalBounds = r.bounds;
            else
            {
                var b = totalBounds.Value;
                b.Encapsulate(r.bounds);
                totalBounds = b;
            }
        }

        if (totalBounds == null) return;

        // Shift the pivot so bounds.min.y lands exactly on the floor plane.
        float delta = m_FloorY - totalBounds.Value.min.y;
        target.transform.position += Vector3.up * delta;
    }

    /// <summary>
    /// Hides all detected AR planes and syncs the Visualize Surfaces slider to OFF.
    /// </summary>
    void HideAllPlanes()
    {
        if (m_PlaneManager != null)
        {
            foreach (var plane in m_PlaneManager.trackables)
                plane.gameObject.SetActive(false);
            m_PlaneManager.enabled = false;
        }

        // Keep the Options Modal slider in sync with the actual plane state.
        if (m_MenuManager != null)
            m_MenuManager.SyncPlaneVisualizationUI(false);
    }

    void SetupARInteraction(GameObject target)
    {
        if (target.TryGetComponent<XRGrabInteractable>(out var grab))
            grab.enabled = false;

        var interaction = target.AddComponent<ARTouchInteraction>();
        interaction.Initialize(m_MinScale, m_MaxScale, m_FloorY);
        interaction.OnObjectDestroyed += OnSpawnedObjectDestroyed;
        m_SpawnedInteraction = interaction;
    }

    void OnSpawnedObjectDestroyed()
    {
        m_SpawnedInteraction = null;
        m_OpacityController = null;
        ResetLockButton();
        HideRealSizeButton();

        // Hide capture button — the model is gone, nothing to capture.
        if (m_CaptureButton != null)
            m_CaptureButton.DisableCaptureButton();

        if (m_OpacitySlider != null)
        {
            m_OpacitySlider.onValueChanged.RemoveAllListeners();
            m_OpacitySlider.value = 1f;
            m_OpacitySlider.interactable = false;
        }

        // Re-enable planes for the next placement and sync the slider to ON.
        if (m_PlaneManager != null)
            m_PlaneManager.enabled = true;

        if (m_MenuManager != null)
            m_MenuManager.SyncPlaneVisualizationUI(true);

        if (m_ObjectSpawner != null)
            m_ObjectSpawner.objectSpawned += OnObjectSpawned;
    }

    void OnLockButtonClicked()
    {
        if (m_SpawnedInteraction == null) return;
        m_SpawnedInteraction.ToggleFreeze();
        UpdateButtonLabel();

        if (m_SpawnedInteraction.IsFrozen)
        {
            ShowRealSizeButton();
            if (m_LockConfirmationPopup != null)
                m_LockConfirmationPopup.Show();
        }
        else
        {
            HideRealSizeButton();
            if (m_LockConfirmationPopup != null)
                m_LockConfirmationPopup.Hide();
        }
    }

    /// <summary>
    /// Called by the Real Size button. Animates the object to 1:1 real-world scale
    /// while keeping the base anchored to the floor on every animation frame.
    /// </summary>
    public void OnRealSizeClicked()
    {
        if (m_SpawnedInteraction == null) return;

        if (m_ScaleCoroutine != null)
            StopCoroutine(m_ScaleCoroutine);

        m_ScaleCoroutine = StartCoroutine(AnimateToRealSize(m_SpawnedInteraction.gameObject));
    }

    IEnumerator AnimateToRealSize(GameObject target)
    {
        Vector3 startScale = target.transform.localScale;
        Vector3 targetScale = Vector3.one; // 1 Unity unit = 1 metre

        float elapsed = 0f;
        while (elapsed < k_ScaleAnimDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / k_ScaleAnimDuration);
            target.transform.localScale = Vector3.Lerp(startScale, targetScale, t);

            // Ground the base every frame � no floating or sinking during scale-up.
            PositionOnSurface(target);

            yield return null;
        }

        target.transform.localScale = targetScale;
        PositionOnSurface(target);
        m_ScaleCoroutine = null;
    }

    void ShowRealSizeButton()
    {
        if (m_RealSizeButton != null)
            m_RealSizeButton.SetActive(true);
    }

    void HideRealSizeButton()
    {
        if (m_RealSizeButton != null)
            m_RealSizeButton.SetActive(false);
    }

    void UpdateButtonLabel()
    {
        if (m_LockButtonText == null || m_SpawnedInteraction == null) return;
        m_LockButtonText.text = m_SpawnedInteraction.IsFrozen
            ? k_UnlockLabel
            : k_LockLabel;
    }

    void ResetLockButton()
    {
        if (m_LockButton == null) return;
        m_LockButton.interactable = false;
        m_LockButton.onClick.RemoveListener(OnLockButtonClicked);
        if (m_LockButtonText != null)
            m_LockButtonText.text = k_LockLabel;
    }

    /// <summary>
    /// Opens the 3D model preview viewer.
    /// Wire this to any UI button you want to trigger the preview from.
    /// </summary>
    public void ShowModelPreview()
    {
        if (m_ModelViewer != null)
            m_ModelViewer.Open("Room with Furniture");
    }
}

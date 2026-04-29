using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Orchestrates the Preview Scene: triggers the download, loads the GLB into the
/// model container, manages UI state, and transitions to the AR scene.
///
/// Attach to a persistent GameObject in the Preview Scene.
/// All serialized references are wired in the Inspector.
/// </summary>
public class PreviewSceneController : MonoBehaviour
{
    // ── Constants ─────────────────────────────────────────────────────────────

    const string k_StatusReady       = "Ready to download";
    const string k_StatusDownloading = "Downloading {0:P0}";
    const string k_StatusLoading     = "Loading model…";
    const string k_StatusDone        = "Ready";

    // ── Inspector ─────────────────────────────────────────────────────────────

    [Header("Dependencies")]
    [SerializeField]
    [Tooltip("FirebaseModelDownloader component — can live on this GameObject.")]
    FirebaseModelDownloader m_Downloader;

    [SerializeField]
    [Tooltip("GLBLoader component — can live on this GameObject.")]
    GLBLoader m_Loader;

    [SerializeField]
    [Tooltip("ScriptableObject that carries the model path to the AR scene.")]
    ModelSessionData m_SessionData;

    [Header("Model Container")]
    [SerializeField]
    [Tooltip("Transform that receives the instantiated GLB model.")]
    Transform m_ModelContainer;

    [SerializeField]
    [Tooltip("PreviewModelManipulator on the container — enabled after the model loads.")]
    PreviewModelManipulator m_Manipulator;

    [Header("UI")]
    [SerializeField]
    [Tooltip("Root panel shown before download starts.")]
    GameObject m_DownloadPanel;

    [SerializeField]
    [Tooltip("Download / re-download button.")]
    Button m_DownloadButton;

    [SerializeField]
    [Tooltip("TMP label that shows download progress or status.")]
    TextMeshProUGUI m_StatusLabel;

    [SerializeField]
    [Tooltip("Slider used as the download progress bar (optional — can be null).")]
    Slider m_ProgressBar;

    [SerializeField]
    [Tooltip("'View in AR' button — hidden until download + load finishes.")]
    Button m_ViewInARButton;

    [Header("Scene")]
    [SerializeField]
    [Tooltip("Name of the AR scene to load when 'View in AR' is pressed.")]
    string m_ARSceneName = "SampleScene";

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    void Awake()
    {
        m_Downloader.OnProgress  += HandleProgress;
        m_Downloader.OnCompleted += HandleDownloadComplete;
        m_Downloader.OnFailed    += HandleFailed;

        m_Loader.OnLoaded += HandleModelLoaded;
        m_Loader.OnFailed += HandleFailed;

        if (m_DownloadButton != null)
            m_DownloadButton.onClick.AddListener(OnDownloadClicked);

        if (m_ViewInARButton != null)
        {
            m_ViewInARButton.onClick.AddListener(OnViewInARClicked);
            m_ViewInARButton.gameObject.SetActive(false);
        }

        if (m_Manipulator != null)
            m_Manipulator.enabled = false;

        SetStatus(k_StatusReady);
        SetProgress(0f, visible: false);
    }

    void OnDestroy()
    {
        if (m_Downloader != null)
        {
            m_Downloader.OnProgress  -= HandleProgress;
            m_Downloader.OnCompleted -= HandleDownloadComplete;
            m_Downloader.OnFailed    -= HandleFailed;
        }

        if (m_Loader != null)
        {
            m_Loader.OnLoaded -= HandleModelLoaded;
            m_Loader.OnFailed -= HandleFailed;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Button handlers
    // ─────────────────────────────────────────────────────────────────────────

    void OnDownloadClicked()
    {
        if (m_Downloader.IsDownloading) return;

        if (m_DownloadButton != null) m_DownloadButton.interactable = false;
        if (m_ViewInARButton != null) m_ViewInARButton.gameObject.SetActive(false);
        if (m_Manipulator   != null) m_Manipulator.enabled = false;

        SetProgress(0f, visible: true);
        m_Downloader.StartDownload();
    }

    void OnViewInARClicked()
    {
        SceneManager.LoadScene(m_ARSceneName);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Downloader callbacks
    // ─────────────────────────────────────────────────────────────────────────

    void HandleProgress(float progress)
    {
        SetStatus(string.Format(k_StatusDownloading, progress));
        SetProgress(progress, visible: true);
    }

    void HandleDownloadComplete(string filePath)
    {
        SetProgress(1f, visible: false);
        SetStatus(k_StatusLoading);
        m_Loader.LoadFromPath(filePath, m_ModelContainer);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Loader callbacks
    // ─────────────────────────────────────────────────────────────────────────

    void HandleModelLoaded(GameObject model)
    {
        GroundAndCenter(model);

        if (m_Manipulator != null) m_Manipulator.enabled = true;
        if (m_ViewInARButton != null) m_ViewInARButton.gameObject.SetActive(true);
        if (m_DownloadButton != null) m_DownloadButton.interactable = true;

        SetStatus(k_StatusDone);
    }

    void HandleFailed(string error)
    {
        if (m_DownloadButton != null) m_DownloadButton.interactable = true;
        SetProgress(0f, visible: false);
        SetStatus($"Error: {error}");
        Debug.LogError($"[PreviewSceneController] {error}");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    void SetStatus(string message)
    {
        if (m_StatusLabel != null) m_StatusLabel.text = message;
    }

    void SetProgress(float value, bool visible)
    {
        if (m_ProgressBar == null) return;
        m_ProgressBar.gameObject.SetActive(visible);
        m_ProgressBar.value = value;
    }

    /// <summary>
    /// Centers the loaded model on X/Z and grounds its base to the container's Y.
    /// Mirrors ModelViewerController.GroundAndCenterModel for consistency.
    /// </summary>
    static void GroundAndCenter(GameObject model)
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
            pivot.x - combined.Value.center.x,
            pivot.y - combined.Value.min.y,
            pivot.z - combined.Value.center.z);
    }
}

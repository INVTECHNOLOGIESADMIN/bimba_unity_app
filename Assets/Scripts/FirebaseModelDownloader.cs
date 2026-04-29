using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

#if FIREBASE_STORAGE
using Firebase.Storage;
#endif

/// <summary>
/// Downloads a GLB model from Firebase Storage to Application.persistentDataPath.
/// Exposes progress (0–1) and completion / error callbacks for the UI layer.
/// Caches the file locally — a re-download only happens when ForceRedownload is true.
///
/// Requires: Firebase Unity SDK (FirebaseStorage, FirebaseCore).
/// Install via the Firebase Unity SDK .unitypackage and add FIREBASE_STORAGE to
/// Project Settings → Player → Scripting Define Symbols to activate the implementation.
/// </summary>
public class FirebaseModelDownloader : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────

    [Header("Firebase")]
    [SerializeField]
    [Tooltip("Firebase Storage URL. Supports gs://bucket/path or https://firebasestorage... URLs.")]
    string m_StorageUrl;

    [SerializeField]
    [Tooltip("Local file name to save as (e.g. 'model.glb'). Stored under persistentDataPath.")]
    string m_LocalFileName = "downloaded_model.glb";

    [SerializeField]
    [Tooltip("When true, always re-download even if the local file already exists.")]
    bool m_ForceRedownload;

    [Header("Session")]
    [SerializeField]
    [Tooltip("ScriptableObject that carries the file path to the preview / AR scene.")]
    ModelSessionData m_SessionData;

    [SerializeField]
    [Tooltip("Human-readable model name stored in ModelSessionData.")]
    string m_ModelDisplayName = "3D Model";

    // ── Events ────────────────────────────────────────────────────────────────

    /// <summary>Fired on the main thread during download. Value is 0–1.</summary>
    public event Action<float> OnProgress;

    /// <summary>Fired on the main thread when the download finishes successfully.</summary>
    public event Action<string> OnCompleted;

    /// <summary>Fired on the main thread when the download fails.</summary>
    public event Action<string> OnFailed;

    // ── Runtime state ─────────────────────────────────────────────────────────

    CancellationTokenSource m_CTS;
    bool m_IsDownloading;

    public bool IsDownloading => m_IsDownloading;

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Sets the Firebase Storage URL at runtime (e.g. from a catalogue selection).
    /// Call before StartDownload().
    /// </summary>
    public void SetStorageUrl(string url, string displayName = "")
    {
        m_StorageUrl       = url;
        m_ModelDisplayName = string.IsNullOrEmpty(displayName) ? m_ModelDisplayName : displayName;
    }

    /// <summary>
    /// Begins the download. No-ops if already downloading.
    /// If the file is already cached and ForceRedownload is false, completes immediately.
    /// </summary>
    public void StartDownload()
    {
        if (m_IsDownloading)
        {
            Debug.LogWarning("[FirebaseModelDownloader] Download already in progress.");
            return;
        }

        if (string.IsNullOrEmpty(m_StorageUrl))
        {
            NotifyFailed("Storage URL is not set.");
            return;
        }

        string destinationPath = Path.Combine(Application.persistentDataPath, m_LocalFileName);

        if (!m_ForceRedownload && File.Exists(destinationPath))
        {
            CommitSession(destinationPath);
            OnProgress?.Invoke(1f);
            OnCompleted?.Invoke(destinationPath);
            return;
        }

#if FIREBASE_STORAGE
        m_CTS = new CancellationTokenSource();
        m_IsDownloading = true;
        _ = DownloadAsync(destinationPath, m_CTS.Token);
#else
        NotifyFailed("Firebase Storage is not available. " +
                     "Install the Firebase Unity SDK and add FIREBASE_STORAGE to Scripting Define Symbols.");
#endif
    }

    /// <summary>Cancels an in-progress download.</summary>
    public void CancelDownload()
    {
        m_CTS?.Cancel();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Internal
    // ─────────────────────────────────────────────────────────────────────────

#if FIREBASE_STORAGE
    async Task DownloadAsync(string destinationPath, CancellationToken token)
    {
        try
        {
            StorageReference storageRef = FirebaseStorage.DefaultInstance
                .GetReferenceFromUrl(m_StorageUrl);

            // Use a temp file so a partial download never pollutes the cache.
            string tempPath = destinationPath + ".tmp";

            var progressHandler = new StorageProgress<DownloadState>(state =>
            {
                if (state.TotalByteCount > 0)
                {
                    float progress = (float)state.BytesTransferred / state.TotalByteCount;
                    // Firebase callbacks fire on a background thread — marshal to main.
                    UnityMainThreadDispatcher.Enqueue(() => OnProgress?.Invoke(progress));
                }
            });

            // file:// prefix required by the Firebase Unity SDK for local paths.
            await storageRef.GetFileAsync("file://" + tempPath, progressHandler, token);

            // Atomic replace: delete old file then move temp into place.
            if (File.Exists(destinationPath))
                File.Delete(destinationPath);
            File.Move(tempPath, destinationPath);

            CommitSession(destinationPath);
            UnityMainThreadDispatcher.Enqueue(() =>
            {
                m_IsDownloading = false;
                OnProgress?.Invoke(1f);
                OnCompleted?.Invoke(destinationPath);
            });
        }
        catch (OperationCanceledException)
        {
            UnityMainThreadDispatcher.Enqueue(() =>
            {
                m_IsDownloading = false;
                OnFailed?.Invoke("Download cancelled.");
            });
        }
        catch (Exception ex)
        {
            UnityMainThreadDispatcher.Enqueue(() =>
            {
                m_IsDownloading = false;
                NotifyFailed($"Download error: {ex.Message}");
            });
        }
    }
#endif

    void CommitSession(string filePath)
    {
        if (m_SessionData == null) return;
        m_SessionData.LocalFilePath = filePath;
        m_SessionData.ModelName     = m_ModelDisplayName;
    }

    void NotifyFailed(string message)
    {
        Debug.LogError($"[FirebaseModelDownloader] {message}");
        m_IsDownloading = false;
        OnFailed?.Invoke(message);
    }

    void OnDestroy()
    {
        m_CTS?.Cancel();
        m_CTS?.Dispose();
    }
}

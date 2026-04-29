using System;
using UnityEngine;

#if GLTFAST
using System.Threading.Tasks;
using GLTFast;
#endif

/// <summary>
/// Thin async wrapper around GLTFast's GltfImport.
/// Loads a GLB file from a local file path and instantiates it under a given parent.
///
/// Requires: 'com.unity.cloud.gltfast' (Package Manager → Add by name).
/// Add GLTFAST to Project Settings → Player → Scripting Define Symbols to activate.
/// </summary>
public class GLBLoader : MonoBehaviour
{
    // ── Events ────────────────────────────────────────────────────────────────

    /// <summary>Fired when the model is instantiated successfully.</summary>
    public event Action<GameObject> OnLoaded;

    /// <summary>Fired when the load fails.</summary>
    public event Action<string> OnFailed;

    // ── Runtime ───────────────────────────────────────────────────────────────

#if GLTFAST
    GltfImport m_CurrentImport;
#endif

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Loads the GLB file at <paramref name="filePath"/> and instantiates it as a
    /// child of <paramref name="parent"/>. Destroys any previously loaded model first.
    /// </summary>
    /// <param name="filePath">Absolute local path, e.g. Application.persistentDataPath + "/model.glb".</param>
    /// <param name="parent">Transform to instantiate the model under.</param>
    public
#if GLTFAST
    async
#endif
    void LoadFromPath(string filePath, Transform parent)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            EmitError("File path is empty.");
            return;
        }

        ClearChildren(parent);

#if GLTFAST
        DisposeCurrentImport();
        try
        {
            m_CurrentImport = new GltfImport();
            bool success = await m_CurrentImport.Load("file://" + filePath);

            if (!success)
            {
                EmitError($"GLTFast failed to parse: {filePath}");
                return;
            }

            var instantiator = new GameObjectInstantiator(m_CurrentImport, parent);
            success = await m_CurrentImport.InstantiateMainSceneAsync(instantiator);

            if (!success || parent.childCount == 0)
            {
                EmitError($"GLTFast failed to instantiate: {filePath}");
                return;
            }

            OnLoaded?.Invoke(parent.GetChild(parent.childCount - 1).gameObject);
        }
        catch (Exception ex)
        {
            EmitError($"GLBLoader exception: {ex.Message}");
        }
#else
        EmitError("GLTFast is not available. Install 'com.unity.cloud.gltfast' and add GLTFAST to Scripting Define Symbols.");
#endif
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    void EmitError(string message)
    {
        Debug.LogError($"[GLBLoader] {message}");
        OnFailed?.Invoke(message);
    }

    static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    void DisposeCurrentImport()
    {
#if GLTFAST
        m_CurrentImport?.Dispose();
        m_CurrentImport = null;
#endif
    }

    void OnDestroy() => DisposeCurrentImport();
}

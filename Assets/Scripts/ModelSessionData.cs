using UnityEngine;

/// <summary>
/// ScriptableObject singleton that carries the downloaded GLB file path and model
/// name across scene loads. Create one instance in Assets/Scripts/Resources/ and
/// assign it wherever needed via the Inspector.
/// </summary>
[CreateAssetMenu(fileName = "ModelSessionData", menuName = "AR/Model Session Data")]
public class ModelSessionData : ScriptableObject
{
    [Tooltip("Absolute path to the GLB file inside Application.persistentDataPath.")]
    public string LocalFilePath;

    [Tooltip("Display name of the model shown in UI labels.")]
    public string ModelName;

    /// <summary>Returns true when a valid local file path has been set.</summary>
    public bool HasModel => !string.IsNullOrEmpty(LocalFilePath);

    /// <summary>Clears the stored session so stale data is never replayed.</summary>
    public void Clear()
    {
        LocalFilePath = string.Empty;
        ModelName     = string.Empty;
    }
}

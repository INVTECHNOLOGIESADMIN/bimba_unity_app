using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Templates.AR;

/// <summary>
/// Controls the Show Interaction Hints toggle in the Options Menu.
/// Toggling ON re-starts coaching; toggling OFF stops it immediately.
/// Call SetHints(false) from SingleSpawnController after object placement.
/// </summary>
public class HintsController : MonoBehaviour
{
    [SerializeField]
    [Tooltip("The GoalManager that manages coaching hints.")]
    GoalManager m_GoalManager;

    [SerializeField]
    [Tooltip("The DebugSlider on the Hints Button row (visual indicator only).")]
    Slider m_HintsSlider;

    bool m_HintsEnabled = true;

    void Start()
    {
        if (m_HintsSlider != null)
            m_HintsSlider.value = 1f;
    }

    /// <summary>
    /// Starts coaching only if hints are currently enabled.
    /// Wire this to the Continue button onClick.
    /// </summary>
    public void StartCoachingIfEnabled()
    {
        if (m_HintsEnabled && m_GoalManager != null)
            m_GoalManager.StartCoaching();
    }

    /// <summary>
    /// Toggles hints ON or OFF. Wire this to the Hints Button onClick.
    /// When turning ON, coaching restarts so instructions appear on the AR plane.
    /// </summary>
    public void ToggleHints()
    {
        m_HintsEnabled = !m_HintsEnabled;
        ApplyHintsState();

        // Restart coaching when hints are turned back ON so instructions appear immediately.
        if (m_HintsEnabled && m_GoalManager != null)
            m_GoalManager.StartCoaching();
    }

    /// <summary>
    /// Forces hints to a specific state without toggling.
    /// Call this from SingleSpawnController when the object is placed.
    /// </summary>
    public void SetHints(bool enabled)
    {
        if (m_HintsEnabled == enabled) return;
        m_HintsEnabled = enabled;
        ApplyHintsState();
    }

    void ApplyHintsState()
    {
        if (m_HintsSlider != null)
            m_HintsSlider.value = m_HintsEnabled ? 1f : 0f;

        if (m_GoalManager == null) return;

        if (m_HintsEnabled)
            m_GoalManager.enabled = true;
        else
        {
            m_GoalManager.StopAllCoroutines();
            m_GoalManager.enabled = false;
        }
    }
}

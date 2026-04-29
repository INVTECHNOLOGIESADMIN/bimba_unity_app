using UnityEngine;

namespace BIMBA.UI
{
    /// <summary>
    /// Root state machine for the BIMBA_AR UI.
    /// Self-wires LoginPanelController and DashboardPanelController at runtime.
    /// </summary>
    public class BimbaDashboardManager : MonoBehaviour
    {
        public enum UIState { Login, Dashboard }

        [Header("AR Template UI (optional)")]
        [Tooltip("The AR template UI root — disabled until after login.")]
        [SerializeField] private GameObject arTemplateUI;

        [Header("Settings")]
        [SerializeField] private UIState startState = UIState.Login;

        // Self-resolved at runtime
        private LoginPanelController     _loginPanel;
        private DashboardPanelController _dashboardPanel;

        private void Awake()
        {
            _loginPanel     = GetComponentInChildren<LoginPanelController>(includeInactive: true);
            _dashboardPanel = GetComponentInChildren<DashboardPanelController>(includeInactive: true);

            Debug.Log($"[DashboardManager] loginPanel={_loginPanel != null}  dashPanel={_dashboardPanel != null}");
        }

        private void Start()
        {
            if (arTemplateUI != null)
                arTemplateUI.SetActive(false);

            SwitchTo(startState);
        }

        /// <summary>Transitions to the given UI state.</summary>
        public void SwitchTo(UIState state)
        {
            Debug.Log($"[DashboardManager] SwitchTo {state}");
            switch (state)
            {
                case UIState.Login:
                    _loginPanel?.Show();
                    _dashboardPanel?.Hide();
                    if (arTemplateUI != null) arTemplateUI.SetActive(false);
                    break;

                case UIState.Dashboard:
                    _loginPanel?.Hide();
                    _dashboardPanel?.Show();
                    if (arTemplateUI != null) arTemplateUI.SetActive(true);
                    break;
            }
        }

        /// <summary>Called by LoginPanelController after successful authentication.</summary>
        public void OnAuthSuccess(string displayName, string role)
        {
            Debug.Log($"[DashboardManager] OnAuthSuccess — name={displayName} role={role}");
            _dashboardPanel?.SetUserInfo(displayName, role);
            SwitchTo(UIState.Dashboard);
        }

        /// <summary>Single-arg overload for Inspector persistent calls.</summary>
        public void OnAuthSuccess(string displayName) => OnAuthSuccess(displayName, "SUPER ADMIN");

        /// <summary>Signs out and returns to login screen.</summary>
        public void SignOut()
        {
            _loginPanel?.ClearFields();
            SwitchTo(UIState.Login);
        }
    }
}

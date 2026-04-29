using UnityEngine;
using UnityEngine.UIElements;

namespace BIMBA.UI
{
    /// <summary>
    /// Drives the SuperAdminDashboard UXML panel.
    /// Attach this to a GameObject that has a UIDocument component
    /// set to SuperAdminDashboard.uxml.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SuperAdminDashboardController : MonoBehaviour
    {
        // ── Card count state ─────────────────────────────────────────────────────
        [Header("Live Counts")]
        [SerializeField] private int projectCount       = 13;
        [SerializeField] private int assetCount         = 2;
        [SerializeField] private int clientCount        = 6;
        [SerializeField] private int accessRequestCount = 2;

        [Header("User Info")]
        [SerializeField] private string adminDisplayName = "Admin";
        [SerializeField] private string adminRole        = "SUPER ADMIN";

        // ── Cached element references ────────────────────────────────────────────
        private Label  _welcomeAdminLabel;  // The cyan "Admin" label in the heading row
        private Label  _adminNameLabel;
        private Label  _adminRoleLabel;

        private Label  _projectsCountLabel;
        private Label  _assetsCountLabel;
        private Label  _clientsCountLabel;
        private Label  _accessCountLabel;

        private Button _btnProjects;
        private Button _btnAssets;
        private Button _btnClients;
        private Button _btnAccess;
        private Button _btnAccount;

        // ── Events exposed for integration ──────────────────────────────────────
        public event System.Action OnProjectsOpened;
        public event System.Action OnAssetsOpened;
        public event System.Action OnClientsOpened;
        public event System.Action OnAccessRequestsOpened;
        public event System.Action OnAccountOpened;

        private void OnEnable()
        {
            var doc  = GetComponent<UIDocument>();
            var root = doc.rootVisualElement;

            CacheElements(root);
            BindEvents();
            Refresh();
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        // ── Element wiring ───────────────────────────────────────────────────────
        private void CacheElements(VisualElement root)
        {
            _welcomeAdminLabel   = root.Q<Label>("WelcomeAdminLabel");
            _adminNameLabel      = root.Q<Label>("AdminNameLabel");
            _adminRoleLabel      = root.Q<Label>("AdminRoleLabel");

            _projectsCountLabel  = root.Q<Label>("ProjectsCount");
            _assetsCountLabel    = root.Q<Label>("AssetsCount");
            _clientsCountLabel   = root.Q<Label>("ClientsCount");
            _accessCountLabel    = root.Q<Label>("AccessCount");

            _btnProjects         = root.Q<Button>("Btn_Projects");
            _btnAssets           = root.Q<Button>("Btn_Assets");
            _btnClients          = root.Q<Button>("Btn_Clients");
            _btnAccess           = root.Q<Button>("Btn_Access");
            _btnAccount          = root.Q<Button>("Btn_Account");
        }

        private void BindEvents()
        {
            _btnProjects?.RegisterCallback<ClickEvent>(_ => OnProjectsOpened?.Invoke());
            _btnAssets?.RegisterCallback<ClickEvent>(_ => OnAssetsOpened?.Invoke());
            _btnClients?.RegisterCallback<ClickEvent>(_ => OnClientsOpened?.Invoke());
            _btnAccess?.RegisterCallback<ClickEvent>(_ => OnAccessRequestsOpened?.Invoke());
            _btnAccount?.RegisterCallback<ClickEvent>(_ => OnAccountOpened?.Invoke());
        }

        private void UnbindEvents()
        {
            _btnProjects?.UnregisterCallback<ClickEvent>(_ => OnProjectsOpened?.Invoke());
            _btnAssets?.UnregisterCallback<ClickEvent>(_ => OnAssetsOpened?.Invoke());
            _btnClients?.UnregisterCallback<ClickEvent>(_ => OnClientsOpened?.Invoke());
            _btnAccess?.UnregisterCallback<ClickEvent>(_ => OnAccessRequestsOpened?.Invoke());
            _btnAccount?.UnregisterCallback<ClickEvent>(_ => OnAccountOpened?.Invoke());
        }

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>Updates user name and role in header and welcome section.</summary>
        public void SetUserInfo(string displayName, string role)
        {
            adminDisplayName = displayName;
            adminRole        = role.ToUpper();
            Refresh();
        }

        /// <summary>Updates the live count on the Client Projects card.</summary>
        public void SetProjectCount(int count)
        {
            projectCount = count;
            if (_projectsCountLabel != null) _projectsCountLabel.text = count.ToString();
        }

        /// <summary>Updates the live count on the 3D Library card.</summary>
        public void SetAssetCount(int count)
        {
            assetCount = count;
            if (_assetsCountLabel != null) _assetsCountLabel.text = count.ToString();
        }

        /// <summary>Updates the live count on the Clients card.</summary>
        public void SetClientCount(int count)
        {
            clientCount = count;
            if (_clientsCountLabel != null) _clientsCountLabel.text = count.ToString();
        }

        /// <summary>Updates the live count on the Access Requests card.</summary>
        public void SetAccessRequestCount(int count)
        {
            accessRequestCount = count;
            if (_accessCountLabel != null) _accessCountLabel.text = count.ToString();
        }

        // ── Internal refresh ─────────────────────────────────────────────────────
        private void Refresh()
        {
            // Cyan accent label just shows the display name
            if (_welcomeAdminLabel != null) _welcomeAdminLabel.text = adminDisplayName;

            if (_adminNameLabel != null) _adminNameLabel.text = adminDisplayName;
            if (_adminRoleLabel != null) _adminRoleLabel.text = adminRole;

            if (_projectsCountLabel != null) _projectsCountLabel.text = projectCount.ToString();
            if (_assetsCountLabel   != null) _assetsCountLabel.text   = assetCount.ToString();
            if (_clientsCountLabel  != null) _clientsCountLabel.text  = clientCount.ToString();
            if (_accessCountLabel   != null) _accessCountLabel.text   = accessRequestCount.ToString();
        }
    }
}

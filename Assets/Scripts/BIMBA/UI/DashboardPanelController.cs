using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BIMBA.UI
{
    /// <summary>
    /// Controls the BIMBA_AR dashboard panel: top nav bar + card grid.
    /// Self-wires nav labels and cards at runtime via transform.Find.
    /// </summary>
    public class DashboardPanelController : MonoBehaviour
    {
        // Nav — resolved at runtime
        private TextMeshProUGUI _welcomeLabel;
        private TextMeshProUGUI _userRoleLabel;
        private Image           _userAvatarImage;

        // Cards — resolved at runtime
        private DashboardCard _projectsCard;
        private DashboardCard _assetsCard;
        private DashboardCard _clientsCard;
        private DashboardCard _accessRequestsCard;
        private DashboardCard _accountCard;

        private void Awake()
        {
            ResolveNav();
            ResolveCards();
        }

        private void ResolveNav()
        {
            Transform nav = transform.Find("TopNav");
            if (nav == null) { Debug.LogWarning("[Dashboard] TopNav not found"); return; }

            _welcomeLabel    = nav.Find("WelcomeLabel")?.GetComponent<TextMeshProUGUI>();
            _userRoleLabel   = nav.Find("UserInfo")?.GetComponent<TextMeshProUGUI>();
            _userAvatarImage = nav.Find("UserAvatar")?.GetComponent<Image>();

            Debug.Log($"[Dashboard] Nav — welcome={_welcomeLabel != null}  role={_userRoleLabel != null}");
        }

        private void ResolveCards()
        {
            Transform grid = transform.Find("CardGrid");
            if (grid == null) { Debug.LogWarning("[Dashboard] CardGrid not found"); return; }

            _projectsCard       = grid.Find("Card_Projects")?.GetComponent<DashboardCard>();
            _assetsCard         = grid.Find("Card_Assets")?.GetComponent<DashboardCard>();
            _clientsCard        = grid.Find("Card_Clients")?.GetComponent<DashboardCard>();
            _accessRequestsCard = grid.Find("Card_AccessRequests")?.GetComponent<DashboardCard>();
            _accountCard        = grid.Find("Card_Account")?.GetComponent<DashboardCard>();

            Debug.Log($"[Dashboard] Cards — projects={_projectsCard != null}  assets={_assetsCard != null}" +
                      $"  clients={_clientsCard != null}  access={_accessRequestsCard != null}  account={_accountCard != null}");
        }

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Updates the welcome message and role badge after login.</summary>
        public void SetUserInfo(string displayName, string role)
        {
            if (_welcomeLabel != null)
                _welcomeLabel.text = $"Welcome back, <color=#17B8D1>{displayName}</color>  —  Dashboard";

            if (_userRoleLabel != null)
                _userRoleLabel.text = role.ToUpper();
        }

        /// <summary>Sets the user avatar sprite.</summary>
        public void SetAvatar(Sprite avatar)
        {
            if (_userAvatarImage != null)
                _userAvatarImage.sprite = avatar;
        }

        /// <summary>Updates live counts on dashboard cards.</summary>
        public void SetProjectCount(int count)       => _projectsCard?.SetCount(count);
        public void SetAssetCount(int count)         => _assetsCard?.SetCount(count);
        public void SetClientCount(int count)        => _clientsCard?.SetCount(count);
        public void SetAccessRequestCount(int count) => _accessRequestsCard?.SetCount(count);
    }
}

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BIMBA.UI
{
    /// <summary>
    /// Controls the BIMBA_AR login panel.
    /// Self-wires all references at runtime via transform.Find — no Inspector wiring needed.
    /// Credentials: bimba@gmail.com / 12345678
    /// </summary>
    public class LoginPanelController : MonoBehaviour
    {
        private const string ValidUsername = "bimba@gmail.com";
        private const string ValidPassword = "12345678";

        // Resolved at runtime — no Inspector fields needed
        private TMP_InputField        _usernameField;
        private TMP_InputField        _passwordField;
        private Button                _signInButton;
        private Button                _googleButton;
        private TextMeshProUGUI       _errorLabel;
        private TextMeshProUGUI       _successLabel;
        private BimbaDashboardManager _dashboardManager;

        private void Awake()
        {
            ResolveReferences();
            FixInputFields();

            _signInButton?.onClick.AddListener(HandleSignIn);
            _googleButton?.onClick.AddListener(HandleGoogle);

            HideError();
            HideSuccess();
        }

        // ── Reference resolution ──────────────────────────────────────────

        private void ResolveReferences()
        {
            Transform rc = transform.Find("RightCard");
            if (rc == null) { Debug.LogError("[LoginPanel] RightCard child not found"); return; }

            _usernameField    = rc.Find("EmailField")?.GetComponent<TMP_InputField>();
            _passwordField    = rc.Find("PasswordField")?.GetComponent<TMP_InputField>();
            _signInButton     = rc.Find("SignInButton")?.GetComponent<Button>();
            _googleButton     = rc.Find("GoogleButton")?.GetComponent<Button>();
            _errorLabel       = rc.Find("ErrorLabel")?.GetComponent<TextMeshProUGUI>();
            _successLabel     = rc.Find("SuccessLabel")?.GetComponent<TextMeshProUGUI>();
            _dashboardManager = GetComponentInParent<BimbaDashboardManager>();

            Debug.Log($"[LoginPanel] email={_usernameField != null}  pass={_passwordField != null}" +
                      $"  btn={_signInButton != null}  mgr={_dashboardManager != null}");
        }

        /// <summary>Forces both input fields to show the mobile keyboard.</summary>
        private void FixInputFields()
        {
            FixField(_usernameField);
            FixField(_passwordField);
        }

        private void FixField(TMP_InputField field)
        {
            if (field == null) return;
            field.shouldHideMobileInput  = false;
            field.shouldHideSoftKeyboard = false;
            field.interactable           = true;
            field.readOnly               = false;

            // textViewport must point to a RectTransform for text to render
            if (field.textViewport == null)
                field.textViewport = field.GetComponent<RectTransform>();
        }

        // ── Public panel API ──────────────────────────────────────────────

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Clears both input fields.</summary>
        public void ClearFields()
        {
            if (_usernameField != null) _usernameField.text = string.Empty;
            if (_passwordField  != null) _passwordField.text  = string.Empty;
        }

        public void ShowError(string message)
        {
            if (_errorLabel == null) return;
            _errorLabel.text = message;
            _errorLabel.gameObject.SetActive(true);
        }

        public void HideError()
        {
            if (_errorLabel != null)
                _errorLabel.gameObject.SetActive(false);
        }

        public void ShowSuccess(string message)
        {
            if (_successLabel == null) return;
            _successLabel.text = message;
            _successLabel.gameObject.SetActive(true);
        }

        public void HideSuccess()
        {
            if (_successLabel != null)
                _successLabel.gameObject.SetActive(false);
        }

        // ── Button handlers ───────────────────────────────────────────────

        /// <summary>Validates credentials and triggers login flow.</summary>
        public void HandleSignIn()
        {
            HideError();
            HideSuccess();

            string username = _usernameField != null ? _usernameField.text.Trim() : string.Empty;
            string password = _passwordField  != null ? _passwordField.text.Trim()  : string.Empty;

            Debug.Log($"[LoginPanel] HandleSignIn — email='{username}'  passLen={password.Length}");

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Please enter your email and password.");
                return;
            }

            if (username == ValidUsername && password == ValidPassword)
            {
                Debug.Log("[LoginPanel] Credentials valid — transitioning to dashboard");
                ShowSuccess("Signing in...");
                StartCoroutine(TransitionToDashboard());
            }
            else
            {
                Debug.LogWarning($"[LoginPanel] Wrong credentials: '{username}'");
                ShowError("Incorrect email or password.");
            }
        }

        private void HandleGoogle() => Debug.Log("[LoginPanel] Google sign-in tapped");

        private IEnumerator TransitionToDashboard()
        {
            yield return new WaitForSeconds(0.8f);
            HideSuccess();
            ClearFields();

            if (_dashboardManager != null)
                _dashboardManager.OnAuthSuccess("Admin", "SUPER ADMIN");
            else
                Debug.LogError("[LoginPanel] BimbaDashboardManager not found — cannot navigate!");
        }

        private void OnDestroy()
        {
            _signInButton?.onClick.RemoveAllListeners();
            _googleButton?.onClick.RemoveAllListeners();
        }
    }
}

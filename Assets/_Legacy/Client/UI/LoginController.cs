using System;
using System.Text;
using System.Threading.Tasks;
using Google;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Legacy.Client.Core;
using Legacy.Client.Auth;
using Legacy.Client.Debugging;
using Legacy.Client.Config;
using Legacy.Shared.Auth;
using TMPro;
using Legacy.Shared.Core;

namespace Legacy.Client.UI
{
    public class LoginController : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Button _btnGoogleLogin;
        [SerializeField] private GameObject _loginLoadingSpinner;
        [SerializeField] private TMP_Text _statusText;

        [Header("Config")]
        [SerializeField] private NetworkSettings networkSettings;

        private GoogleSignInConfiguration _configuration;
        private ClientAuthService _auth;
        private AppStateService _appState;
        private ClientDebugConsole _debug;

        private void Awake()
        {
            var locator = ServiceLocator.Instance;
            _auth = locator.Resolve<ClientAuthService>();
            _appState = locator.Resolve<AppStateService>();
            _debug = locator.Resolve<ClientDebugConsole>();

            if (networkSettings == null)
                networkSettings = Resources.Load<NetworkSettings>("NetworkSettings");

            _configuration = new GoogleSignInConfiguration
            {
                WebClientId = networkSettings.GoogleWebClientId,
                RequestIdToken = true,
                UseGameSignIn = false
            };

#if UNITY_EDITOR || UNITY_STANDALONE
            _configuration.ClientSecret = networkSettings.GoogleClientSecret;
#endif
        }

        private void Start()
        {
            _appState.SetAppState(AppState.LoginScreen);
            _btnGoogleLogin.onClick.AddListener(OnLoginClicked);

            _statusText.text = networkSettings.IsProduction ? "Entorno: PROD" : "Entorno: DEV";

            TrySilentSignIn();
        }

        private void TrySilentSignIn()
        {
            _debug.LogSystem("Intentando Login Silencioso...");
            SetLoading(true);
            GoogleSignIn.Configuration = _configuration;
            GoogleSignIn.DefaultInstance.SignInSilently()
                .ContinueWith(OnGoogleAuthFinished, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void OnLoginClicked()
        {
            SetLoading(true);
            GoogleSignIn.Configuration = _configuration;
            GoogleSignIn.DefaultInstance.SignIn()
                .ContinueWith(OnGoogleAuthFinished, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private async void OnGoogleAuthFinished(Task<GoogleSignInUser> task)
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                SetLoading(false);
                _statusText.text = task.IsCanceled ? "Login cancelado." : "Error en Google Sign-In.";
                _debug.LogError("Google Auth Falló o fue cancelado.");
                return;
            }

            _statusText.text = "Autenticando con el servidor...";
            await AuthenticateWithBackendAsync(task.Result.IdToken);
        }

        private async Task AuthenticateWithBackendAsync(string googleIdToken)
        {
            string jsonPayload = $"{{\"token\":\"{googleIdToken}\"}}";

            using var request = new UnityWebRequest(networkSettings.AuthEndpoint, "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonPayload));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.result != UnityWebRequest.Result.Success)
            {
                _debug.LogError($"Error de red: {request.error}");
                _statusText.text = "Error de conexión al servidor central.";
                SetLoading(false);
                return;
            }

            var unityResp = JsonUtility.FromJson<AuthResponseUnity>(request.downloadHandler.text);
            if (unityResp == null || !unityResp.ok)
            {
                _statusText.text = $"Error: {unityResp?.error ?? "Respuesta inválida"}";
                SetLoading(false);
                return;
            }
            _auth.SetAuthData(new AuthSessionData
            {
                AccessToken = unityResp.accessToken,
                Message = unityResp.message,
                UserId = unityResp.player.id,
                DisplayName = unityResp.player.name,
                PictureUrl = unityResp.player.picture,
                Role = ParseRole(unityResp.player.role),
                Level = unityResp.player.level,
                CurrentXp = unityResp.player.currentXp,
                RequiredXp = unityResp.player.requiredXp
            });

            PlayerPrefs.SetString("legacy_jwt", unityResp.accessToken);
            PlayerPrefs.SetString("player_name", unityResp.player.name);
            PlayerPrefs.SetString("player_id", unityResp.player.id);
            PlayerPrefs.Save();

            _debug.LogSystem($"Login OK: {_auth.DisplayName}");
            SceneManager.LoadScene("SC_MainMenu", LoadSceneMode.Single);
        }


        private void SetLoading(bool isLoading)
        {
            _btnGoogleLogin.interactable = !isLoading;
            if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(isLoading);
        }

        private AccountRole ParseRole(string roleString) => roleString switch
        {
            "DEV" => AccountRole.Dev,
            "VIP" => AccountRole.Vip,
            _ => AccountRole.Normal
        };

        [Serializable]
        private class AuthResponseUnity
        {
            public bool ok;
            public string accessToken;
            public string message;
            public bool isFirstTime;
            public PlayerData player;
            public string error;
        }

        [Serializable]
        private class PlayerData
        {
            public string id;
            public string name;
            public string picture;
            public int level;
            public int currentXp;
            public int requiredXp;
            public string role;
        }
    }
}
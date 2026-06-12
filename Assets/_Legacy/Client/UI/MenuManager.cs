/*using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Google;                               // Plugin de Thaina
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Legacy.Client.Core;
using Legacy.Client.Auth;
using Legacy.Client.Debugging;
using Legacy.Client.Config;
//using Legacy.Client.Network;
using Legacy.Shared.Auth;
using Legacy.Shared.Core;
//using Legacy.Shared.Netcode;

namespace Legacy.Client.UI
{
    public enum ActiveMenuPanel { None, ServerList, Options }

    public class MenuManager : MonoBehaviour
    {
        [Header("Contenedores Principales")]
        [SerializeField] private GameObject _panelLoginContainer;
        [SerializeField] private GameObject _panelMainMenuContainer;

        [Header("Login con Google")]
        [SerializeField] private Button _btnGoogleLogin;
        [SerializeField] private Button _btnSignOut;
        [SerializeField] private GameObject _loginLoadingSpinner;
        [SerializeField] private TMP_Text _loginErrorText;

        [Header("Paneles Deslizables")]
        [SerializeField] private RectTransform _panelServerList;
        [SerializeField] private RectTransform _panelOptions;
        [SerializeField] private float _slideTime = 0.35f;
        [SerializeField] private float _panelHiddenX = 750f;
        private readonly Vector2 _panelVisible = Vector2.zero;

        [Header("Lista de Servidores")]
        [SerializeField] private GameObject _serverItemPrefab;
        [SerializeField] private Transform _serverListContent;
        [SerializeField] private GameObject _loadingSpinner;
        [SerializeField] private TMP_Text _errorText;
        [SerializeField] private MasterServerClient _networkClient;

        [Header("Botones del Menú Principal")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _optionsButton;

        [Header("Configuración de Versión")]
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _versionText;
        [SerializeField] private TMP_Text _badgeNameText;

        [Header("Opciones")]
        [SerializeField] private Slider _sliderMusic;
        [SerializeField] private TMP_Dropdown _dropdownQuality;
        [SerializeField] private TMP_Dropdown _dropdownLanguage;

        [Header("Config")]
        [SerializeField] private NetworkSettings networkSettings;   // Asset de NetworkSettings

        // Estado interno
        private ActiveMenuPanel _currentPanel = ActiveMenuPanel.None;
        private Coroutine _slideServerListCoroutine;
        private Coroutine _slideOptionsCoroutine;
        private Coroutine _spawnServersCoroutine;

        private GoogleSignInConfiguration _configuration;

        // Servicios
        private ServiceLocator _locator;
        private AppStateService _appState;
        private ClientAuthService _auth;
        private ClientDebugConsole _debug;

        #region Unity Lifecycle

        private void Awake()
        {
            _locator = ServiceLocator.Instance;
            _appState = _locator.Resolve<AppStateService>();
            _auth = _locator.Resolve<ClientAuthService>();
            _debug = _locator.Resolve<ClientDebugConsole>();

            // Config de red
            if (networkSettings == null)
            {
                networkSettings = Resources.Load<NetworkSettings>("NetworkSettings");
                if (networkSettings != null)
                    _debug.LogSystem("MenuManager: NetworkSettings cargado desde Resources.");
                else
                    _debug.LogError("MenuManager: falta NetworkSettings.");
            }

            // Configurar Google Sign-In
            if (networkSettings != null)
            {
                _configuration = new GoogleSignInConfiguration
                {
                    WebClientId = networkSettings.googleWebClientId,
                    RequestIdToken = true,
                    UseGameSignIn = false
                };

#if UNITY_EDITOR || UNITY_STANDALONE
                _configuration.ClientSecret = networkSettings.googleClientSecret;
#endif
            }
        }

        private void Start()
        {
            _appState.SetAppState(AppState.LoginScreen);

            // Botones
            _btnGoogleLogin.onClick.AddListener(OnSignInPressed);
            if (_btnSignOut != null) _btnSignOut.onClick.AddListener(OnSignOutPressed);

            _playButton.onClick.AddListener(OnPlayPressed);
            _optionsButton.onClick.AddListener(OnOptionsPressed);

            // Red: MasterServerClient
            if (_networkClient != null)
            {
                _networkClient.OnServersLoaded += HandleServersLoaded;
                _networkClient.OnLoadError += HandleLoadError;
                _networkClient.OnPingUpdated += HandlePingUpdated;
            }

            // Estado inicial UI
            _panelServerList.anchoredPosition = new Vector2(_panelHiddenX, 0f);
            _panelOptions.anchoredPosition = new Vector2(_panelHiddenX, 0f);
            LoadOptions();

            _panelLoginContainer.SetActive(true);
            _panelMainMenuContainer.SetActive(false);
            if (_loginErrorText != null) _loginErrorText.gameObject.SetActive(false);

            TrySilentSignIn();
        }

        private void OnDestroy()
        {
            if (_networkClient != null)
            {
                _networkClient.OnServersLoaded -= HandleServersLoaded;
                _networkClient.OnLoadError -= HandleLoadError;
                _networkClient.OnPingUpdated -= HandlePingUpdated;
            }
        }

        #endregion

        #region Autenticación Google + Backend

        private void TrySilentSignIn()
        {
            _debug.LogSystem("Intentando Login Silencioso con Google...");
            _appState.SetAppState(AppState.LoginScreen);   // Visualmente seguimos en login, pero mostramos spinner

            if (networkSettings == null)
            {
                ShowLoginError("NetworkSettings no configurado.");
                return;
            }

            GoogleSignIn.Configuration = _configuration;
            GoogleSignIn.DefaultInstance.SignInSilently()
                .ContinueWith(OnAuthenticationFinished, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void OnSignInPressed()
        {
            _debug.LogSystem("Abriendo ventana de Google...");
            _appState.SetAppState(AppState.LoginScreen);   // seguimos en login, solo cambiamos UI

            if (networkSettings == null)
            {
                ShowLoginError("NetworkSettings no configurado.");
                return;
            }

            _btnGoogleLogin.interactable = false;
            if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(true);

            GoogleSignIn.Configuration = _configuration;
            GoogleSignIn.DefaultInstance.SignIn()
                .ContinueWith(OnAuthenticationFinished, TaskScheduler.FromCurrentSynchronizationContext());
        }

        public void OnSignOutPressed()
        {
            _debug.LogSystem("Cerrando sesión de Google...");
            GoogleSignIn.DefaultInstance.SignOut();
            _auth.Clear();
            PlayerPrefs.DeleteKey("legacy_jwt");
            PlayerPrefs.Save();

            _panelLoginContainer.SetActive(true);
            _panelMainMenuContainer.SetActive(false);
            CloseAllPanels();

            _btnGoogleLogin.interactable = true;
            if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(false);

            _appState.SetAppState(AppState.LoginScreen);
        }

        private void OnAuthenticationFinished(Task<GoogleSignInUser> task)
        {
            if (_loginErrorText != null) _loginErrorText.gameObject.SetActive(false);

            if (task.IsFaulted)
            {
                _btnGoogleLogin.interactable = true;
                if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(false);

                using var enumerator = task.Exception.InnerExceptions.GetEnumerator();
                if (enumerator.MoveNext())
                {
                    var error = (GoogleSignIn.SignInException)enumerator.Current;
                    ShowLoginError($"Error: {error.Status}");
                    _debug.LogError($"Google Error: {error.Status} - {error.Message}");
                }
                else
                {
                    ShowLoginError("Error de conexión desconocido.");
                }

                _appState.SetAppState(AppState.LoginScreen);
            }
            else if (task.IsCanceled)
            {
                _btnGoogleLogin.interactable = true;
                if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(false);
                ShowLoginError("Inicio de sesión cancelado.");
                _debug.LogSystem("El usuario canceló el login.");
                _appState.SetAppState(AppState.LoginScreen);
            }
            else
            {
                // Éxito Google -> enviar token al backend
                var user = task.Result;
                _debug.LogSystem($"Google OK: {user.DisplayName}. Enviando token a backend...");

                StartCoroutine(SendTokenToBackend(user.IdToken));
            }
        }

        private void ShowLoginError(string msg)
        {
            if (_loginErrorText != null)
            {
                _loginErrorText.text = msg;
                _loginErrorText.gameObject.SetActive(true);
            }
        }

        private IEnumerator SendTokenToBackend(string googleIdToken)
        {
            if (networkSettings == null)
            {
                ShowLoginError("NetworkSettings no configurado.");
                yield break;
            }

            string authUrl = networkSettings.AuthEndpoint;
            var requestBody = new AuthRequestBody { token = googleIdToken };
            string jsonPayload = JsonUtility.ToJson(requestBody);

            using (var request = new UnityWebRequest(authUrl, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = networkSettings.masterServerTimeoutSeconds;

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    _debug.LogError("Error del servidor: " + request.error);
                    _btnGoogleLogin.interactable = true;
                    if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(false);

                    ShowLoginError("Servidor central no responde.");
                    _appState.SetAppState(AppState.LoginScreen);
                    yield break;
                }

                string jsonResponse = request.downloadHandler.text;
                _debug.LogDebug($"Respuesta backend auth: {jsonResponse}");

                var backendResp = JsonUtility.FromJson<AuthResponseUnity>(jsonResponse);
                if (!backendResp.ok)
                {
                    ShowLoginError(backendResp.error ?? "Autenticación fallida.");
                    _btnGoogleLogin.interactable = true;
                    if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(false);
                    _appState.SetAppState(AppState.LoginScreen);
                    yield break;
                }

                // Mapear a AuthResponse (Shared) y ClientAuthService
                var shared = new AuthResponse
                {
                    Ok = backendResp.ok,
                    AccessToken = backendResp.accessToken,
                    Message = backendResp.message,
                    UserId = backendResp.player.id,
                    DisplayName = backendResp.player.name,
                    Role = ParseRole(backendResp.player.role)
                };

                _auth.SetAuthData(shared);

                PlayerPrefs.SetString("legacy_jwt", backendResp.accessToken);
                PlayerPrefs.SetString("player_name", backendResp.player.name);
                PlayerPrefs.Save();

                ActualizarPerfilUI();
                _btnGoogleLogin.interactable = true;
                if (_loginLoadingSpinner != null) _loginLoadingSpinner.SetActive(false);

                // Mostrar MainMenu
                _panelLoginContainer.SetActive(false);
                _panelMainMenuContainer.SetActive(true);
                CloseAllPanels();
                _appState.SetAppState(AppState.MainMenu);
            }
        }

        [Serializable]
        private class AuthRequestBody
        {
            public string token;
        }

        [Serializable]
        private class AuthResponseUnity
        {
            public bool ok;
            public string accessToken;
            public string message;
            public bool isFirstTime;
            public PlayerDataUnity player;
            public string error;
        }

        [Serializable]
        private class PlayerDataUnity
        {
            public string id;
            public string name;
            public string picture;
            public int level;
            public int currentXp;
            public int requiredXp;
            public string role;
        }

        private AccountRole ParseRole(string roleString)
        {
            return roleString switch
            {
                "DEV" => AccountRole.Dev,
                "VIP" => AccountRole.Vip,
                _ => AccountRole.Normal
            };
        }

        private void ActualizarPerfilUI()
        {
            string playerName = _auth.DisplayName ?? PlayerPrefs.GetString("player_name", "Desconocido");
            _badgeNameText.text = playerName;

            if (_statusText != null)
            {
                _statusText.text = networkSettings != null && networkSettings.IsProduction
                    ? "Conectado [PROD]"
                    : "Conectado [DEV]";
            }
        }

        #endregion

        #region Menú Principal y Paneles

        private void OnPlayPressed()
        {
            if (_currentPanel == ActiveMenuPanel.ServerList)
            {
                SlideOut(_panelServerList, ref _slideServerListCoroutine);
                _currentPanel = ActiveMenuPanel.None;
            }
            else
            {
                if (_currentPanel == ActiveMenuPanel.Options)
                    SlideOut(_panelOptions, ref _slideOptionsCoroutine);

                SlideIn(_panelServerList, ref _slideServerListCoroutine);
                _currentPanel = ActiveMenuPanel.ServerList;
                FetchServers();
            }
        }

        private void OnOptionsPressed()
        {
            if (_currentPanel == ActiveMenuPanel.Options)
            {
                SlideOut(_panelOptions, ref _slideOptionsCoroutine);
                _currentPanel = ActiveMenuPanel.None;
                SaveOptions();
            }
            else
            {
                if (_currentPanel == ActiveMenuPanel.ServerList)
                    SlideOut(_panelServerList, ref _slideServerListCoroutine);

                SlideIn(_panelOptions, ref _slideOptionsCoroutine);
                _currentPanel = ActiveMenuPanel.Options;
            }
        }

        public void CloseAllPanels()
        {
            if (_currentPanel == ActiveMenuPanel.ServerList)
                SlideOut(_panelServerList, ref _slideServerListCoroutine);
            if (_currentPanel == ActiveMenuPanel.Options)
            {
                SlideOut(_panelOptions, ref _slideOptionsCoroutine);
                SaveOptions();
            }
            _currentPanel = ActiveMenuPanel.None;
        }

        #endregion

        #region Lista de Servidores

        private void FetchServers()
        {
            ClearServerList();
            SetLoading(true);
            if (_errorText != null) _errorText.gameObject.SetActive(false);
            _networkClient.FetchServers();
        }

        private void HandleServersLoaded(ServerData[] servers)
        {
            if (servers == null || servers.Length == 0)
            {
                SetLoading(false);
                ShowError("No hay servidores disponibles.\nIntenta de nuevo.");
                return;
            }

            if (_spawnServersCoroutine != null)
                StopCoroutine(_spawnServersCoroutine);

            _spawnServersCoroutine = StartCoroutine(SpawnServersAsync(servers));
        }

        private void HandleLoadError(string errorMessage)
        {
            SetLoading(false);
            ShowError(errorMessage);
        }

        private void HandlePingUpdated(ServerData server)
        {
            foreach (Transform child in _serverListContent)
            {
                var item = child.GetComponent<ServerItemUI>();
                if (item != null && item.ServerId == server.Id)
                {
                    item.UpdatePing(server.PingMs);
                    break;
                }
            }
        }

        private IEnumerator SpawnServersAsync(ServerData[] servers)
        {
            foreach (var server in servers)
            {
                var go = Instantiate(_serverItemPrefab, _serverListContent);
                var item = go.GetComponent<ServerItemUI>();
                item.Setup(server, () => ConnectToSelectedServer(server));
                yield return null;
            }

            SetLoading(false);
        }

        private void ConnectToSelectedServer(ServerData data)
        {
            _debug.LogSystem($"Conectando UDP a {data.Ip}:{data.Port}");
            _appState.SetAppState(AppState.InGame);   // o ConnectionState.Connecting, según tu flujo
            // Aquí va tu lógica de Riptide:
            // NetworkManager.Singleton.Connect(data.Ip, (ushort)data.Port);
        }

        private void ClearServerList()
        {
            if (_spawnServersCoroutine != null)
                StopCoroutine(_spawnServersCoroutine);

            foreach (Transform child in _serverListContent)
                Destroy(child.gameObject);
        }

        private void SetLoading(bool active)
        {
            if (_loadingSpinner != null)
                _loadingSpinner.SetActive(active);
        }

        private void ShowError(string message)
        {
            if (_errorText != null)
            {
                _errorText.text = message;
                _errorText.gameObject.SetActive(true);
            }
        }

        #endregion

        #region Opciones & Animaciones

        private void LoadOptions()
        {
            if (_sliderMusic != null)
                _sliderMusic.value = PlayerPrefs.GetFloat("opt_music", 0.8f);
            if (_dropdownQuality != null)
                _dropdownQuality.value = PlayerPrefs.GetInt("opt_quality", 2);
            if (_dropdownLanguage != null)
                _dropdownLanguage.value = PlayerPrefs.GetInt("opt_language", 0);

            if (_dropdownQuality != null)
                QualitySettings.SetQualityLevel(_dropdownQuality.value, true);

            if (_versionText != null)
                _versionText.text = "v" + Application.version + " alpha";
        }

        private void SaveOptions()
        {
            if (_sliderMusic != null)
                PlayerPrefs.SetFloat("opt_music", _sliderMusic.value);
            if (_dropdownQuality != null)
                PlayerPrefs.SetInt("opt_quality", _dropdownQuality.value);
            if (_dropdownLanguage != null)
                PlayerPrefs.SetInt("opt_language", _dropdownLanguage.value);

            PlayerPrefs.Save();
        }

        private void SlideIn(RectTransform panel, ref Coroutine coroutineRef)
        {
            if (coroutineRef != null)
                StopCoroutine(coroutineRef);

            coroutineRef = StartCoroutine(AnimatePanel(panel, panel.anchoredPosition, _panelVisible));
        }

        private void SlideOut(RectTransform panel, ref Coroutine coroutineRef)
        {
            if (coroutineRef != null)
                StopCoroutine(coroutineRef);

            coroutineRef = StartCoroutine(AnimatePanel(panel, panel.anchoredPosition, new Vector2(_panelHiddenX, 0f)));
        }

        private IEnumerator AnimatePanel(RectTransform panel, Vector2 from, Vector2 to)
        {
            float elapsed = 0f;
            while (elapsed < _slideTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _slideTime);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                panel.anchoredPosition = Vector2.Lerp(from, to, ease);
                yield return null;
            }

            panel.anchoredPosition = to;
        }

        #endregion
    }
}*/
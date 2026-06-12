using UnityEngine;

namespace Legacy.Client.Config
{
    [CreateAssetMenu(fileName = "NetworkSettings", menuName = "Legacy/Config/Network Settings")]
    public class NetworkSettings : ScriptableObject
    {
        [Header("Environment")]
        [SerializeField] private bool production;
        [SerializeField] private bool forceProductionInEditor;

        [Header("Google Auth")]
        [SerializeField] private string googleWebClientId;
        [SerializeField] private string googleClientSecret;

        [Header("Base URLs")]
        [SerializeField] private string developmentMasterServerBaseUrl = "http://127.0.0.1:8080";
        [SerializeField] private string productionMasterServerBaseUrl = "https://your-production-domain.com";

        [Header("Endpoints")]
        [SerializeField] private string authPath = "/auth/google";
        [SerializeField] private string joinTicketPath = "/auth/join-ticket";
        [SerializeField] private string serverListPath = "/servers";

        [Header("Timeouts")]
        [SerializeField] private int masterServerTimeoutSeconds = 15;

        public bool IsProduction
        {
            get
            {
#if UNITY_EDITOR
                return forceProductionInEditor || production;
#else
                return production;
#endif
            }
        }

        public bool ForceProductionInEditor => forceProductionInEditor;
        public string GoogleWebClientId => googleWebClientId?.Trim();
        public string GoogleClientSecret => googleClientSecret?.Trim();
        public int MasterServerTimeoutSeconds => Mathf.Max(5, masterServerTimeoutSeconds);

        public string MasterServerBaseUrl
        {
            get
            {
                string raw = IsProduction
                    ? productionMasterServerBaseUrl
                    : developmentMasterServerBaseUrl;

                return NormalizeBaseUrl(raw);
            }
        }

        public string MasterServerUrl => MasterServerBaseUrl;
        public string AuthEndpoint => CombineUrl(MasterServerBaseUrl, authPath);
        public string JoinTicketEndpoint => CombineUrl(MasterServerBaseUrl, joinTicketPath);
        public string ServerListEndpoint => CombineUrl(MasterServerBaseUrl, serverListPath);
        public string ServersEndpoint => ServerListEndpoint;

#if UNITY_EDITOR
        public void SetForceProductionInEditor(bool value)
        {
            forceProductionInEditor = value;
        }
#endif

        private void OnValidate()
        {
            developmentMasterServerBaseUrl = NormalizeBaseUrl(developmentMasterServerBaseUrl);
            productionMasterServerBaseUrl = NormalizeBaseUrl(productionMasterServerBaseUrl);

            authPath = NormalizePath(authPath, "/auth/google");
            joinTicketPath = NormalizePath(joinTicketPath, "/auth/join-ticket");
            serverListPath = NormalizePath(serverListPath, "/servers");

            masterServerTimeoutSeconds = Mathf.Max(5, masterServerTimeoutSeconds);
            googleWebClientId = googleWebClientId?.Trim();
            googleClientSecret = googleClientSecret?.Trim();
        }

        private static string NormalizeBaseUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return string.Empty;

            return url.Trim().TrimEnd('/');
        }

        private static string NormalizePath(string path, string fallback)
        {
            if (string.IsNullOrWhiteSpace(path))
                return fallback;

            string value = path.Trim();

            if (!value.StartsWith("/"))
                value = "/" + value;

            return value;
        }

        private static string CombineUrl(string baseUrl, string path)
        {
            baseUrl = NormalizeBaseUrl(baseUrl);
            path = NormalizePath(path, "/");

            if (string.IsNullOrWhiteSpace(baseUrl))
                return path;

            return $"{baseUrl}{path}";
        }
    }
}
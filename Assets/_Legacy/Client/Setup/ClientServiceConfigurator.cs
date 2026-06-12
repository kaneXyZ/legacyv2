using UnityEngine;
using Legacy.Client.Core;
using Legacy.Client.Auth;
using Legacy.Client.Debugging;
using Legacy.Client.Network;
using Legacy.Client.Config;

namespace Legacy.Client.Setup
{
    public class ClientServiceConfigurator : MonoBehaviour
    {
        [SerializeField] private GameObject serviceLocatorPrefab;
        [SerializeField] private NetworkSettings networkSettings;

        private void Awake()
        {
            if (ServiceLocator.Instance == null)
            {
                if (serviceLocatorPrefab != null)
                {
                    Instantiate(serviceLocatorPrefab);
                    Debug.Log("[ClientServiceConfigurator] Instanciado ServiceLocator desde prefab.");
                }
                else
                {
                    Debug.LogError("[ClientServiceConfigurator] No hay ServiceLocator en escena ni prefab asignado.");
                    return;
                }
            }

            if (networkSettings == null)
                networkSettings = Resources.Load<NetworkSettings>("NetworkSettings");

            var locator = ServiceLocator.Instance;

            var appState = new AppStateService();
            var auth = new ClientAuthService();
            var debug = new ClientDebugConsole();
            var matchmaking = new ClientMatchmakingService(auth, networkSettings);

            locator.Register(appState);
            locator.Register(auth);
            locator.Register(debug);
            locator.Register(matchmaking);

            debug.LogSystem("Servicios principales registrados.");
        }
    }
}
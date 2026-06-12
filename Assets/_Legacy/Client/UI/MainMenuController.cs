using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MasterServerClient masterServerClient;
    [SerializeField] private GameJoinFlow gameJoinFlow;
    [SerializeField] private PlayerProfilePanel playerProfilePanel;
    [SerializeField] private ServerBrowserPanel serverBrowserPanel;

    [Header("Selected Server UI")]
    [SerializeField] private TMP_Text selectedServerNameText;
    [SerializeField] private TMP_Text selectedMapText;
    [SerializeField] private TMP_Text selectedRegionText;
    [SerializeField] private TMP_Text selectedPlayersText;
    [SerializeField] private TMP_Text selectedVersionText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button joinButton;

    private ServerInfo selectedServer;

    private void Awake()
    {
        masterServerClient.OnServersReceived += OnServersReceived;
        masterServerClient.OnError += OnMasterError;

        refreshButton.onClick.AddListener(RefreshServers);
        joinButton.onClick.AddListener(JoinSelectedServer);
        joinButton.interactable = false;
    }

    private void Start()
    {
        playerProfilePanel.Refresh();
        RefreshServers();
        ClearSelectedServer();
    }

    private void OnDestroy()
    {
        masterServerClient.OnServersReceived -= OnServersReceived;
        masterServerClient.OnError -= OnMasterError;
    }

    public void RefreshServers()
    {
        messageText.text = "Obteniendo lista de servidores...";
        masterServerClient.RefreshServers();
    }

    private void OnServersReceived(ServerInfo[] servers)
    {
        messageText.text = $"Servidores recibidos: {(servers != null ? servers.Length : 0)}";
        serverBrowserPanel.Render(servers, SelectServer);
    }

    private void OnMasterError(string error)
    {
        messageText.text = error;
    }

    private void SelectServer(ServerInfo server)
    {
        selectedServer = server;
        selectedServerNameText.text = server.nombre;
        selectedMapText.text = $"Mapa: {server.mapa}";
        selectedRegionText.text = $"Región: {server.region}";
        selectedPlayersText.text = $"Jugadores: {server.jugadores_actuales}/{server.jugadores_max}";
        selectedVersionText.text = $"Versión: {server.version}";
        joinButton.interactable = true;
    }

    private void ClearSelectedServer()
    {
        selectedServer = null;
        selectedServerNameText.text = "Sin selección";
        selectedMapText.text = "Mapa: -";
        selectedRegionText.text = "Región: -";
        selectedPlayersText.text = "Jugadores: -";
        selectedVersionText.text = "Versión: -";
        joinButton.interactable = false;
    }

    private void JoinSelectedServer()
    {
        if (selectedServer == null)
        {
            messageText.text = "Selecciona un servidor primero.";
            return;
        }

        messageText.text = $"Conectando a {selectedServer.nombre}...";
        gameJoinFlow.Join(selectedServer);
    }
}
using UnityEngine;

public class GameJoinFlow : MonoBehaviour
{
    [SerializeField] private DedicatedGameClient dedicatedGameClient;

    public void Join(ServerInfo server)
    {
        if (server == null)
        {
            Debug.LogError("Join failed: server null");
            return;
        }

        dedicatedGameClient.Connect(server.ip, server.puerto);
    }
}
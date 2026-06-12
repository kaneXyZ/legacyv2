using UnityEngine;

public class DedicatedGameClient : MonoBehaviour
{
    public void Connect(string ip, int port)
    {
        Debug.Log($"Connecting to dedicated server: {ip}:{port}");

        // Ejemplo:
        // NetworkManager.Singleton.Connect(ip, (ushort)port);

        // Si usas Riptide:
        // Client.Instance.Connect($"{ip}:{port}");
    }
}
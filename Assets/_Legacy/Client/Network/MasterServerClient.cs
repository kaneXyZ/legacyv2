using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class MasterServerClient : MonoBehaviour
{
    [SerializeField] private string masterServerUrl = "https://masterserverlegacy-896525629469.southamerica-west1.run.app";
    [SerializeField] private int timeoutSeconds = 15;

    public Action<ServerInfo[]> OnServersReceived;
    public Action<string> OnError;

    public void RefreshServers()
    {
        StartCoroutine(GetServersCoroutine());
    }

    private IEnumerator Start()
    {
        yield return GetServersCoroutine();
    }

    private IEnumerator GetServersCoroutine()
    {
        string url = $"{masterServerUrl+"/servers"}";
        Debug.Log($"[MasterServerClient] Solicitando servidores al master server: {url}");

        using var request = UnityWebRequest.Get(url);
        request.timeout = timeoutSeconds;
        request.downloadHandler = new DownloadHandlerBuffer();

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            OnError?.Invoke($"Master server error: {request.responseCode} - {request.error}");
            yield break;
        }

        var json = request.downloadHandler.text;
        var response = JsonUtility.FromJson<ServerListResponse>(json);

        if (response == null)
        {
            OnError?.Invoke("Respuesta inválida del master server");
            yield break;
        }

        if (!response.ok)
        {
            OnError?.Invoke(response.error ?? "Master server respondió con error");
            yield break;
        }

        OnServersReceived?.Invoke(response.servers ?? Array.Empty<ServerInfo>());
    }

    public string BuildConnectionAddress(ServerInfo server)
    {
        return $"{server.ip}:{server.puerto}";
    }
}
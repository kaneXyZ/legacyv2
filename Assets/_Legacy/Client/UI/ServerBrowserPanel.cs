using System;
using UnityEngine;
using TMPro;

public class ServerBrowserPanel : MonoBehaviour
{
    [SerializeField] private Transform contentRoot;
    [SerializeField] private ServerListItemUI serverItemPrefab;
    [SerializeField] private TMP_Text statusText;

    public void Render(ServerInfo[] servers, Action<ServerInfo> onSelected)
    {
        Clear();

        if (servers == null || servers.Length == 0)
        {
            statusText.text = "No hay servidores disponibles.";
            return;
        }

        statusText.text = $"Servidores encontrados: {servers.Length}";

        foreach (var server in servers)
        {
            var item = Instantiate(serverItemPrefab, contentRoot);
            item.Bind(server, onSelected);
        }
    }

    public void Clear()
    {
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(contentRoot.GetChild(i).gameObject);
        }
    }
}
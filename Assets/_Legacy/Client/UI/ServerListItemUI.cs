using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

public class ServerListItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text serverNameText;
    [SerializeField] private TMP_Text mapText;
    [SerializeField] private TMP_Text regionText;
    [SerializeField] private TMP_Text playersText;
    [SerializeField] private TMP_Text versionText;
    [SerializeField] private Button selectButton;

    private ServerInfo current;

    public void Bind(ServerInfo info, Action<ServerInfo> onSelected)
    {
        current = info;
        serverNameText.text = info.nombre;
        mapText.text = $"Mapa: {info.mapa}";
        regionText.text = $"Región: {info.region}";
        playersText.text = $"{info.jugadores_actuales}/{info.jugadores_max}";
        versionText.text = info.version;

        selectButton.onClick.RemoveAllListeners();
        selectButton.onClick.AddListener(() => onSelected?.Invoke(current));
    }
}
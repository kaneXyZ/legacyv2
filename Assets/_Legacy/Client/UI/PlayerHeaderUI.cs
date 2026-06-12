using TMPro;
using UnityEngine;
using Legacy.Client.Core;

public class PlayerHeaderUI : MonoBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text roleText;
    [SerializeField] private TMP_Text levelText;

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        var session = PlayerSession.Instance;

        if (session == null || !session.IsLoggedIn || session.Profile == null)
        {
            playerNameText.text = "Invitado";
            roleText.text = "-";
            levelText.text = "Lv. 0";
            return;
        }

        var p = session.Profile;
        playerNameText.text = string.IsNullOrWhiteSpace(p.name) ? "Jugador" : p.name;
        roleText.text = string.IsNullOrWhiteSpace(p.role) ? "-" : p.role;
        levelText.text = $"Lv. {p.level}";
    }
}
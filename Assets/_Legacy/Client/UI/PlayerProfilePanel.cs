using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using Legacy.Client.Core;
using Legacy.Client.Auth;
using Legacy.Shared.Auth;

public class PlayerProfilePanel : MonoBehaviour
{
    [SerializeField] private Image avatarImage;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text roleText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text xpText;
    [SerializeField] private Slider xpBar;
    [SerializeField] private Sprite defaultAvatar;

    private Coroutine avatarRoutine;
    private ClientAuthService auth;

    private void Awake()
    {
        if (ServiceLocator.Instance == null)
        {
            Debug.LogError("[PlayerProfilePanel] ServiceLocator.Instance es null");
            return;
        }

        auth = ServiceLocator.Instance.Resolve<ClientAuthService>();

        if (auth == null)
            Debug.LogError("[PlayerProfilePanel] No se pudo resolver ClientAuthService");
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (!ValidateBindings())
            return;

        if (auth == null)
        {
            Debug.LogWarning("[PlayerProfilePanel] auth null -> GuestState");
            ApplyGuestState();
            return;
        }

        if (string.IsNullOrWhiteSpace(auth.DisplayName))
        {
            Debug.LogWarning("[PlayerProfilePanel] auth sin DisplayName -> GuestState");
            ApplyGuestState();
            return;
        }

        playerNameText.text = auth.DisplayName;
        roleText.text = RoleToText(auth.Role);
        levelText.text = $"Nivel {auth.Level}";
        xpText.text = $"{auth.CurrentXp} / {auth.RequiredXp} XP";
        xpBar.value = auth.RequiredXp > 0
            ? Mathf.Clamp01((float)auth.CurrentXp / auth.RequiredXp)
            : 0f;

        if (avatarRoutine != null)
            StopCoroutine(avatarRoutine);

        if (!string.IsNullOrWhiteSpace(auth.PictureUrl))
            avatarRoutine = StartCoroutine(LoadAvatar(auth.PictureUrl));
        else
            avatarImage.sprite = defaultAvatar;

        Debug.Log($"[PlayerProfilePanel] Perfil cargado: {auth.DisplayName}");
    }

    private void ApplyGuestState()
    {
        if (!ValidateBindings())
            return;

        Debug.LogWarning("[PlayerProfilePanel] Aplicando GuestState");

        playerNameText.text = "Invitado";
        roleText.text = "-";
        levelText.text = "Nivel: -";
        xpText.text = "XP: -";

        if (xpBar != null)
            xpBar.value = 0f;

        if (avatarImage != null)
            avatarImage.sprite = defaultAvatar;
    }

    private bool ValidateBindings()
    {
        bool ok = true;

        if (playerNameText == null) { Debug.LogError("[PlayerProfilePanel] playerNameText no asignado"); ok = false; }
        if (roleText == null) { Debug.LogError("[PlayerProfilePanel] roleText no asignado"); ok = false; }
        if (levelText == null) { Debug.LogError("[PlayerProfilePanel] levelText no asignado"); ok = false; }
        if (xpText == null) { Debug.LogError("[PlayerProfilePanel] xpText no asignado"); ok = false; }
        if (xpBar == null) { Debug.LogError("[PlayerProfilePanel] xpBar no asignado"); ok = false; }
        if (avatarImage == null) { Debug.LogError("[PlayerProfilePanel] avatarImage no asignado"); ok = false; }

        return ok;
    }

    private string RoleToText(AccountRole role)
    {
        return role switch
        {
            AccountRole.Dev => "DEV",
            AccountRole.Vip => "VIP",
            _ => "NORMAL"
        };
    }

    private IEnumerator LoadAvatar(string url)
    {
        yield return AsyncImageLoader.LoadIntoImage(url, avatarImage, defaultAvatar);
        avatarRoutine = null;
    }
}
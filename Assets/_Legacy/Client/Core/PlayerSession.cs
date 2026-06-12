using UnityEngine;

[System.Serializable]
public class PlayerProfile
{
    public string id;
    public string name;
    public string picture;
    public int level;
    public int currentXp;
    public int requiredXp;
    public string role;
}

public class PlayerSession : MonoBehaviour
{
    public static PlayerSession Instance { get; private set; }

    public string AccessToken { get; private set; }
    public PlayerProfile Profile { get; private set; }

    public bool IsLoggedIn => !string.IsNullOrWhiteSpace(AccessToken) && Profile != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetSession(string accessToken, PlayerProfile profile)
    {
        AccessToken = accessToken;
        Profile = profile;
    }

    public void ClearSession()
    {
        AccessToken = null;
        Profile = null;
    }
}
using Legacy.Shared.Auth;

namespace Legacy.Client.Auth
{
    public class ClientAuthService
    {
        public bool IsLoggedIn => !string.IsNullOrWhiteSpace(AccessToken);

        public string AccessToken { get; private set; }
        public string UserId { get; private set; }
        public string DisplayName { get; private set; }
        public string PictureUrl { get; private set; }
        public AccountRole Role { get; private set; }
        public string LastMessage { get; private set; }

        public int Level { get; private set; }
        public int CurrentXp { get; private set; }
        public int RequiredXp { get; private set; }

        public void SetAuthData(AuthSessionData data)
        {
            AccessToken = data.AccessToken;
            UserId = data.UserId;
            DisplayName = data.DisplayName;
            PictureUrl = data.PictureUrl;
            Role = data.Role;
            LastMessage = data.Message;
            Level = data.Level;
            CurrentXp = data.CurrentXp;
            RequiredXp = data.RequiredXp;
        }

        public AuthSessionData GetSnapshot()
        {
            return new AuthSessionData
            {
                AccessToken = AccessToken,
                UserId = UserId,
                DisplayName = DisplayName,
                PictureUrl = PictureUrl,
                Role = Role,
                Message = LastMessage,
                Level = Level,
                CurrentXp = CurrentXp,
                RequiredXp = RequiredXp
            };
        }

        public void Clear()
        {
            AccessToken = null;
            UserId = null;
            DisplayName = null;
            PictureUrl = null;
            LastMessage = null;
            Role = AccountRole.Normal;
            Level = 0;
            CurrentXp = 0;
            RequiredXp = 0;
        }
    }

    public class AuthSessionData
    {
        public string AccessToken;
        public string UserId;
        public string DisplayName;
        public string PictureUrl;
        public AccountRole Role;
        public string Message;
        public int Level;
        public int CurrentXp;
        public int RequiredXp;
    }
}
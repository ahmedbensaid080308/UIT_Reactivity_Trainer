// Questa classe statica conterrà le informazioni sull'utente loggato
// e sarà accessibile da qualsiasi punto del gioco.
public static class GameSession
{
    public static UserProfile CurrentUserProfile { get; private set; }
    public static bool IsTrialMode { get; set; }

    public static void StartSession(UserProfile profile)
    {
        CurrentUserProfile = profile;
    }

    public static void EndSession()
    {
        CurrentUserProfile = null;
    }
}
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System;

[Serializable]
class UserDbWrapper { public List<UserProfile> users = new(); }

public static class UserDatabase
{
    static string FilePath => Path.Combine(Application.dataPath, "users.json");
    static UserDbWrapper cache;

    static void EnsureLoaded()
    {
        if (cache != null) return;
        if (!File.Exists(FilePath))
        {
            cache = new UserDbWrapper();
            Save();
            return;
        }
        try
        {
            var json = File.ReadAllText(FilePath);
            cache = JsonUtility.FromJson<UserDbWrapper>(json) ?? new UserDbWrapper();
            if (cache.users == null) cache.users = new List<UserProfile>();
        }
        catch
        {
            cache = new UserDbWrapper();
        }
    }

    static void Save()
    {
        var json = JsonUtility.ToJson(cache, prettyPrint: true);
        File.WriteAllText(FilePath, json);
    }

    public static bool Exists(string username)
    {
        EnsureLoaded();
        username = username.Trim().ToLowerInvariant();
        return cache.users.Exists(u => u.username.ToLowerInvariant() == username);
    }

    public static bool Add(string username)
    {
        EnsureLoaded();
        username = username.Trim();
        if (string.IsNullOrEmpty(username) || Exists(username)) return false;

        int randomDifficulty = UnityEngine.Random.Range(0, 4);

        cache.users.Add(new UserProfile {
            username = username,
            createdAtIso = DateTime.UtcNow.ToString("o"),
            userDifficulty = (Difficulty)randomDifficulty
        });
        

        Save();
        return true;
    }

    
    public static UserProfile Get(string username)
    {
        EnsureLoaded();
        username = username.Trim().ToLowerInvariant();
        return cache.users.Find(u => u.username.ToLowerInvariant() == username);
    }

    public static void UpdateDifficulty(string username, Difficulty newDifficulty)
    {
        EnsureLoaded();
        var user = Get(username);
        if (user != null)
        {
            user.userDifficulty = newDifficulty;
            Save();
            Debug.Log($"Difficoltà di {username} aggiornata a {newDifficulty}");
        }
    }
}

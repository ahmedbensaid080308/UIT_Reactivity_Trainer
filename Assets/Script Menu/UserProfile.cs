using System;

// Aggiungiamo un enum per gestire i livelli di difficoltà in modo pulito.
public enum Difficulty
{
    Facile,
    Media,
    Difficile,
    Monarch 
}

[Serializable]
public class UserProfile
{
    public string username;
    public string createdAtIso;
    
    // Aggiungiamo il campo per la difficoltà
    public Difficulty userDifficulty; 
}
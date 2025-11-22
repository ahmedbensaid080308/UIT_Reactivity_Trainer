using UnityEngine;

public class GameInitializer : MonoBehaviour
{
    public GameObject gameManagerObject;
    public GameObject trialManagerObject;

    void Awake()
    {
        // Controlla il "flag" che abbiamo impostato nel menu principale
        if (GameSession.IsTrialMode)
        {
            // Se è la modalità di prova, attiva il TrialManager e disattiva il GameManager
            trialManagerObject.SetActive(true);
            gameManagerObject.SetActive(false);

            // Resetta il flag, così se il giocatore torna al menu e rientra,
            // partirà la modalità normale.
            GameSession.IsTrialMode = false; 
        }
        else
        {
            // Se è la modalità normale, attiva il GameManager e disattiva il TrialManager
            trialManagerObject.SetActive(false);
            gameManagerObject.SetActive(true);
        }
    }
}
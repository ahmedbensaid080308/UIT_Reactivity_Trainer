using UnityEngine;
using System.Collections;

public class Target : MonoBehaviour
{
    private GameController gameController;
    private TrialController trialController;
    private bool wasHit = false;

    // Viene chiamato dal controller che lo crea
    public void Initialize(GameController gc, TrialController tc)
    {
        gameController = gc;
        trialController = tc;
    }

    void Start()
    {
        // Si autodistrugge dopo 4 secondi se non viene colpito
        Destroy(gameObject, 4f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            wasHit = true; 

            // Controlla quale "generale" è in servizio e lo avvisa
            if (trialController != null)
            {
                trialController.OnTargetHit();
            }
            else if (gameController != null)
            {
                gameController.OnTargetTriggerEnter(other);
            }
        }
    }

    void OnDestroy()
    {
        if (!wasHit) // Se è stato mancato (distrutto dal timer)
        {
            // Avvisa il "generale" in servizio
            if (trialController != null)
            {
                trialController.OnTargetMissed();
            }
            else if (gameController != null)
            {
                gameController.BersaglioMancato();
            }
        }
    }
}
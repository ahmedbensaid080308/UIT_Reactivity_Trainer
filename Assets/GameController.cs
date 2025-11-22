using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using UnityEngine.SceneManagement;

public class GameController : MonoBehaviour
{
    [Header("Riferimenti Oggetti di Scena")]
    public GameObject targetPrefab;

    [Header("Riferimenti Logica")]
    public HandTracker3D handTracker;

    [Header("Area di Spawn dei Bersagli (Viewport)")]
    public Vector2 spawnPaddingViewport = new Vector2(0.1f, 0.1f);

    [Header("Logica di Gioco - Vita Bersagli (per Difficoltà)")]
    public float tempoVitaFacile = 4.0f;
    public float tempoVitaMedia = 2.5f;
    public float tempoVitaDifficile = 1.5f;
    public float tempoVitaMonarch = 1.0f;

    [Header("Logica di Gioco - Attesa Spawn (per Difficoltà)")]
    public Vector2 attesaSpawnFacile = new Vector2(1.5f, 3.0f);
    public Vector2 attesaSpawnMedia = new Vector2(1.0f, 2.0f);
    public Vector2 attesaSpawnDifficile = new Vector2(0.5f, 1.2f);
    public Vector2 attesaSpawnMonarch = new Vector2(0.3f, 0.8f);

    [Header("Feedback d'Impatto")]
    public GameObject hitEffectPrefab;
    public AudioClip hitSoundClip;

    [Header("Riferimenti UI Generali")]
    public Slider timerBar;
    public TextMeshProUGUI scoreText;
    public GameObject positionHintPanel;
    public TextMeshProUGUI positionHintText;
    public TextMeshProUGUI instructionText;
    public Slider distanceSlider;
    public RectTransform minMarkerRect;
    public RectTransform maxMarkerRect;
    public GameObject scoreBackground;
    public Image infoTextTrialBackground;

    [Header("Riferimenti UI Round")]
    public GameObject roundTimerAndCountdownBackground;
    public TextMeshProUGUI roundTimerText;
    public TextMeshProUGUI roundCounterText;
    public GameObject pausePanel;
    public TextMeshProUGUI pauseCountdownText;

    [Header("Riferimenti UI Fine Partita")]
    public GameObject endOfGamePanel;
    public TextMeshProUGUI endOfGameScoreText;
    public TextMeshProUGUI endOfGamePromptText;
    public GameObject nextDifficultyButton;
    public GameObject backToMenuButton;

    [Header("Stile UI Timer")]
    public Gradient timerGradient;
    public Image timerFillImage;

    [Header("Impostazioni Profondità Bersagli")]
    public float profonditaNocche = 0.8f;

    [Header("Impostazioni Round")]
    public int totalRounds = 3;
    public float roundDuration = 120f;
    public float pauseDuration = 30f;
    public string mainMenuSceneName = "MainMenu"; 

    private GameObject currentTarget;
    private int score = 0;
    private AudioSource audioSource;
    private Difficulty currentDifficulty;
    private float currentTempoVita;
    private float tempoRimanenteAttuale;
    private Coroutine spawnCoroutine;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) { audioSource = gameObject.AddComponent<AudioSource>(); }

        if (GameSession.CurrentUserProfile != null) { currentDifficulty = GameSession.CurrentUserProfile.userDifficulty; }
        else { currentDifficulty = Difficulty.Media; Debug.LogWarning("Nessun utente loggato. Avvio partita con difficoltà Media di default."); }

        switch (currentDifficulty)
        {
            case Difficulty.Facile: currentTempoVita = tempoVitaFacile; break;
            case Difficulty.Media: currentTempoVita = tempoVitaMedia; break;
            case Difficulty.Difficile: currentTempoVita = tempoVitaDifficile; break;
            case Difficulty.Monarch: currentTempoVita = tempoVitaMonarch; break;
        }

        AggiornaPunteggioUI();
        if (scoreBackground != null) scoreBackground.SetActive(true);
        if (positionHintPanel != null) positionHintPanel.SetActive(false);
        if (distanceSlider != null) distanceSlider.gameObject.SetActive(false);
        if (infoTextTrialBackground != null) infoTextTrialBackground.gameObject.SetActive(false);
        if (roundTimerAndCountdownBackground != null) roundTimerAndCountdownBackground.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);

        if (endOfGamePanel != null) endOfGamePanel.SetActive(false);

        StartCoroutine(GameFlowCoroutine());
    }

    IEnumerator GameFlowCoroutine()
    {
        scoreText.text = "Punteggio: 0";
        yield return new WaitForSeconds(3f);

        for (int currentRound = 1; currentRound <= totalRounds; currentRound++)
        {
            yield return StartCoroutine(RoundCoroutine(currentRound));
            if (currentRound < totalRounds)
            {
                yield return StartCoroutine(PauseCoroutine());
            }
        }

        if (roundTimerAndCountdownBackground != null) roundTimerAndCountdownBackground.SetActive(false);
        if (scoreText != null) scoreText.gameObject.SetActive(false);
        if (scoreBackground != null) scoreBackground.SetActive(false);
        if (timerBar != null) timerBar.gameObject.SetActive(false);
        
        if (handTracker != null) handTracker.canMoveHands = false;
        
        ShowEndGameScreen();
    }

    IEnumerator RoundCoroutine(int roundNumber)
    {
        if (handTracker != null) handTracker.canMoveHands = true;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (roundTimerAndCountdownBackground != null) roundTimerAndCountdownBackground.SetActive(true);
        if (roundCounterText != null) roundCounterText.text = $"Round {roundNumber}/{totalRounds}";

        spawnCoroutine = StartCoroutine(SpawnTargetLoop());

        float remainingTime = roundDuration;
        while (remainingTime > 0)
        {
            remainingTime -= Time.deltaTime;
            float displayTime = Mathf.Max(0, remainingTime);

            if (roundTimerText != null)
            {
                int minutes = Mathf.FloorToInt(displayTime / 60);
                int seconds = Mathf.FloorToInt(displayTime % 60);
                roundTimerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            }
            yield return null;
        }

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }
        if (currentTarget != null)
        {
            Destroy(currentTarget);
            currentTarget = null;
        }
    }

    IEnumerator PauseCoroutine()
    {
        if (handTracker != null) handTracker.canMoveHands = false;

        if (roundTimerAndCountdownBackground != null) roundTimerAndCountdownBackground.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);

        float remainingPause = pauseDuration;
        while (remainingPause > 0)
        {
            remainingPause -= Time.deltaTime;
            if (pauseCountdownText != null)
            {
                pauseCountdownText.text = $"Il prossimo round inizia tra: {Mathf.CeilToInt(remainingPause)}s";
            }
            yield return null;
        }
    }

    IEnumerator SpawnTargetLoop()
    {
        while (true)
        {
            if (currentTarget == null)
            {
                yield return StartCoroutine(CheckPlayerPositionCoroutine());
                float tempoAttesa = 1.0f;
                switch (currentDifficulty)
                {
                    case Difficulty.Facile: tempoAttesa = Random.Range(attesaSpawnFacile.x, attesaSpawnFacile.y); break;
                    case Difficulty.Media: tempoAttesa = Random.Range(attesaSpawnMedia.x, attesaSpawnMedia.y); break;
                    case Difficulty.Difficile: tempoAttesa = Random.Range(attesaSpawnDifficile.x, attesaSpawnDifficile.y); break;
                    case Difficulty.Monarch: tempoAttesa = Random.Range(attesaSpawnMonarch.x, attesaSpawnMonarch.y); break;
                }
                yield return new WaitForSeconds(tempoAttesa);
                SpawnNuovoTarget();
            }
            yield return null;
        }
    }

    IEnumerator CheckPlayerPositionCoroutine()
    {
        while (handTracker == null || !handTracker.AreShouldersVisible || handTracker.CurrentPositionState != UserPositionState.Correct)
        {
            if (handTracker != null) handTracker.canMoveHands = false;
            if (handTracker == null) { yield return null; continue; }
            if (positionHintPanel != null) positionHintPanel.SetActive(true);
            if (!handTracker.AreShouldersVisible) { if (positionHintText != null) positionHintText.text = "INQUADRA BENE LE SPALLE"; if (instructionText != null) instructionText.text = "Assicurati che la webcam inquadri il tuo busto"; if (distanceSlider != null) distanceSlider.gameObject.SetActive(false); } else { if (positionHintText != null) { switch (handTracker.CurrentPositionState) { case UserPositionState.TooFar: positionHintText.text = "AVVICINATI"; break; case UserPositionState.TooClose: positionHintText.text = "ALLONTANATI"; break; default: positionHintText.text = "METTITI IN POSIZIONE"; break; } } if (instructionText != null) instructionText.text = "Posizionati in modo che la barra sia tra i due indicatori"; if (distanceSlider != null) { distanceSlider.gameObject.SetActive(true); distanceSlider.value = handTracker.DistanzaNormalizzata; if (minMarkerRect != null && maxMarkerRect != null) { float sliderWidth = distanceSlider.GetComponent<RectTransform>().rect.width; minMarkerRect.anchoredPosition = new Vector2(sliderWidth * handTracker.NormalizedCorrectMin, 15); maxMarkerRect.anchoredPosition = new Vector2(sliderWidth * handTracker.NormalizedCorrectMax, 15); } } }
            yield return null;
        }
        if (handTracker != null) handTracker.canMoveHands = true;
        if (positionHintPanel != null) positionHintPanel.SetActive(false);
        if (distanceSlider != null) distanceSlider.gameObject.SetActive(false);
    }

    void SpawnNuovoTarget()
    {
        if (handTracker == null) return;
        float profonditaSpawn = handTracker.MassimaProfonditaRaggiungibile - profonditaNocche;
        profonditaSpawn = Mathf.Max(profonditaSpawn, handTracker.profonditaMinimaCorpo - 4f);
        float randomViewportX = Random.Range(spawnPaddingViewport.x, 1 - spawnPaddingViewport.x);
        float randomViewportY = Random.Range(spawnPaddingViewport.y, 1 - spawnPaddingViewport.y);
        Vector3 viewportPosition = new Vector3(randomViewportX, randomViewportY, profonditaSpawn);
        Vector3 spawnPosition = Camera.main.ViewportToWorldPoint(viewportPosition);
        currentTarget = Instantiate(targetPrefab, spawnPosition, Quaternion.identity);
        Target targetScript = currentTarget.GetComponent<Target>();
        if (targetScript != null)
        {
            targetScript.Initialize(this, null);
        }
        StartCoroutine(TargetLifetimeCoroutine());
    }

    IEnumerator TargetLifetimeCoroutine()
    {
        if (timerBar != null) { timerBar.gameObject.SetActive(true); timerBar.value = 1; }
        tempoRimanenteAttuale = currentTempoVita;
        while (tempoRimanenteAttuale > 0)
        {
            if (currentTarget == null) yield break;
            if (timerBar != null)
            {
                float normalizedTime = tempoRimanenteAttuale / currentTempoVita;
                timerBar.value = normalizedTime;
                if (timerFillImage != null) { timerFillImage.color = timerGradient.Evaluate(normalizedTime); }
            }
            tempoRimanenteAttuale -= Time.deltaTime;
            yield return null;
        }
        BersaglioMancato();
    }

    public void BersaglioColpito()
    {
        if (currentTarget == null) return;
        float normalizedTime = tempoRimanenteAttuale / currentTempoVita;
        if (normalizedTime >= 0.75f) { score += 3; }
        else if (normalizedTime >= 0.40f) { score += 2; }
        else { score += 1; }
        if (hitEffectPrefab != null) { Instantiate(hitEffectPrefab, currentTarget.transform.position, Quaternion.identity); }
        if (hitSoundClip != null && audioSource != null) { audioSource.PlayOneShot(hitSoundClip); }
        Destroy(currentTarget);
        currentTarget = null;
        AggiornaPunteggioUI();
    }

    public void BersaglioMancato()
    {
        if (score > 0) { score--; }
        AggiornaPunteggioUI();
        if (currentTarget != null)
        {
            Destroy(currentTarget);
            currentTarget = null;
        }
    }

    void AggiornaPunteggioUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "Punteggio: " + score;
        }
    }

    public void OnTargetTriggerEnter(Collider other)
    {
        if (currentTarget == null) return;
        if (other.CompareTag("Player"))
        {
            BersaglioColpito();
        }
    }

    private void ShowEndGameScreen()
    {
        if (endOfGamePanel == null)
        {
            Debug.LogError("Pannello di fine partita non assegnato!");
            SceneManager.LoadScene(mainMenuSceneName); 
            return;
        }
        
        endOfGamePanel.SetActive(true);

        
        if (score >= 50 && currentDifficulty < Difficulty.Monarch)
        {
            // Punteggio ALTO e può salire
            if (endOfGameScoreText != null) 
                endOfGameScoreText.text = $"Punteggio Finale: {score}";
            
            if (endOfGamePromptText != null) 
                endOfGamePromptText.text = "Complimenti hai raggiunto un punteggio alto! Vuoi passare alla difficoltà successiva?";
            
            if (nextDifficultyButton != null) 
                nextDifficultyButton.SetActive(true);
            
            if (backToMenuButton != null)
            {
                backToMenuButton.SetActive(true);
                var buttonText = backToMenuButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null) buttonText.text = "No, torna al menu";
            }
        }
        else
        {
            
            if (endOfGameScoreText != null) 
                endOfGameScoreText.text = $"Punteggio Finale: {score}";
            
            // Mostra un testo diverso se il punteggio è alto ma la difficoltà è già massima
            if (score >= 50 && currentDifficulty == Difficulty.Monarch)
            {
                if (endOfGamePromptText != null) 
                    endOfGamePromptText.text = "Complimenti! Hai raggiunto la difficoltà massima!";
            }
            else
            {
                if (endOfGamePromptText != null) 
                    endOfGamePromptText.text = "Partita terminata.";
            }

            if (nextDifficultyButton != null) 
                nextDifficultyButton.SetActive(false); // Nascondi il pulsante "Sì"
            
            if (backToMenuButton != null)
            {
                backToMenuButton.SetActive(true);
                var buttonText = backToMenuButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null) buttonText.text = "Torna al menu";
            }
        }
    }

    public void HandleNextDifficulty()
    {
        Difficulty newDifficulty = currentDifficulty;
        if (currentDifficulty < Difficulty.Monarch)
        {
            newDifficulty = currentDifficulty + 1;
        }
        
        if (GameSession.CurrentUserProfile != null)
        {
            UserDatabase.UpdateDifficulty(GameSession.CurrentUserProfile.username, newDifficulty);
            GameSession.CurrentUserProfile.userDifficulty = newDifficulty;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void HandleBackToMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
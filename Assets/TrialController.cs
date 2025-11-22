using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using System;
using UnityEngine.SceneManagement;

public class TrialController : MonoBehaviour
{
    [Header("Riferimenti di Scena")]
    public GameObject targetPrefab;
    public HandTracker3D handTracker;

    [Header("Feedback d'Impatto")]
    public GameObject hitEffectPrefab;
    public AudioClip hitSoundClip;

    [Header("Riferimenti UI")]
    public TextMeshProUGUI infoText;
    public GameObject positionHintPanel;
    public TextMeshProUGUI positionHintText;
    public TextMeshProUGUI instructionText;
    public Slider distanceSlider;
    public RectTransform minMarkerRect;
    public RectTransform maxMarkerRect;
    public Slider timerBar;
    public GameObject scoreBackground;
    
    [Header("Stile UI Timer")]
    public Gradient timerGradient;
    public Image timerFillImage;

    [Header("Impostazioni Profondità Bersagli")]
    public float profonditaNocche = 0.8f;

    [Header("Logica di Gioco - Vita Bersagli (per Difficoltà)")]
    public float tempoVitaFacile = 4.0f;
    public float tempoVitaMedia = 3.0f;
    public float tempoVitaDifficile = 2.0f;
    public float tempoVitaMonarch = 1.5f;

    [Header("Riferimenti UI Esterni")]
    [Tooltip("Riferimento al pannello di fine partita della modalità Gioco, per assicurarsi che sia spento.")]
    public GameObject endOfGamePanelGameMode;
    
    [Tooltip("Riferimento al pannello del timer/round della modalità Gioco, per assicurarsi che sia spento.")]
    public GameObject gameModeRoundTimerPanel;

    [Header("Logica di Gioco - Attesa Spawn (per Difficoltà)")]
    public Vector2 attesaSpawnFacile = new Vector2(2.0f, 3.5f);
    public Vector2 attesaSpawnMedia = new Vector2(1.5f, 2.5f);
    public Vector2 attesaSpawnDifficile = new Vector2(1.0f, 1.8f);
    public Vector2 attesaSpawnMonarch = new Vector2(0.8f, 1.5f);

    [Header("Parametri Trial")]
    public int targetsPerLevel = 10;
    public int requiredHits = 5;

    [Header("Impostazioni di Uscita")]
    public string mainMenuSceneName = "MainMenu";

    private GameObject currentTarget;
    private int targetsHit;
    private AudioSource audioSource;
    private float currentTempoVita; 
    private Vector2 currentAttesaSpawn; 

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) { audioSource = gameObject.AddComponent<AudioSource>(); }

        // Spegni la UI della modalità GIOCO
        if (endOfGamePanelGameMode != null) endOfGamePanelGameMode.SetActive(false);
        
        if (gameModeRoundTimerPanel != null) gameModeRoundTimerPanel.SetActive(false);

        // Accendi la UI della modalità TRIAL
        if (infoText != null) infoText.gameObject.SetActive(true);
        if (positionHintPanel != null) positionHintPanel.SetActive(false);
        if (distanceSlider != null) distanceSlider.gameObject.SetActive(false);
        if (timerBar != null) timerBar.gameObject.SetActive(false);
        if (scoreBackground != null) scoreBackground.SetActive(false);
        
        StartCoroutine(TrialSequence());
    }

    IEnumerator TrialSequence()
    {
        var difficulties = (Difficulty[])Enum.GetValues(typeof(Difficulty));
        Difficulty finalDifficulty = difficulties[0];

        foreach (Difficulty currentLevel in difficulties)
        {
            switch (currentLevel)
            {
                case Difficulty.Facile:
                    currentTempoVita = tempoVitaFacile;
                    currentAttesaSpawn = attesaSpawnFacile;
                    break;
                case Difficulty.Media:
                    currentTempoVita = tempoVitaMedia;
                    currentAttesaSpawn = attesaSpawnMedia;
                    break;
                case Difficulty.Difficile:
                    currentTempoVita = tempoVitaDifficile;
                    currentAttesaSpawn = attesaSpawnDifficile;
                    break;
                case Difficulty.Monarch:
                    currentTempoVita = tempoVitaMonarch;
                    currentAttesaSpawn = attesaSpawnMonarch;
                    break;
            }

            infoText.text = $"Inizio Livello: {currentLevel}\nColpisci {requiredHits} bersagli su {targetsPerLevel}";
            yield return new WaitForSeconds(3.5f);

            targetsHit = 0;
            for (int i = 0; i < targetsPerLevel; i++)
            {
                if (timerBar != null) timerBar.gameObject.SetActive(false);

                while (handTracker == null || !handTracker.AreShouldersVisible || handTracker.CurrentPositionState != UserPositionState.Correct)
                {
                    if (handTracker != null) handTracker.canMoveHands = false;
                    UpdatePositionHints();
                    yield return null;
                }
                
                if (positionHintPanel != null) positionHintPanel.SetActive(false);
                if (distanceSlider != null) distanceSlider.gameObject.SetActive(false);
                if (handTracker != null) handTracker.canMoveHands = true;

                infoText.text = $"Livello: {currentLevel}\nBersaglio {i + 1} / {targetsPerLevel}\nColpiti: {targetsHit}";
                
                yield return new WaitForSeconds(UnityEngine.Random.Range(currentAttesaSpawn.x, currentAttesaSpawn.y));
                SpawnNuovoTarget();
                yield return StartCoroutine(TargetLifetimeCoroutine());
            }

            if (targetsHit >= requiredHits)
            {
                finalDifficulty = currentLevel;
                infoText.text = $"Livello {currentLevel} Superato!";
                yield return new WaitForSeconds(3f);
            }
            else
            {
                infoText.text = $"Livello {currentLevel} Fallito.\nLa tua difficoltà è impostata a: {finalDifficulty}";
                yield return new WaitForSeconds(5f);
                break;
            }
        }
        
        if (targetsHit >= requiredHits) {
             infoText.text = $"Trial Completato!\nLa tua difficoltà finale è: {finalDifficulty}";
             yield return new WaitForSeconds(5f);
        }
        
        UserDatabase.UpdateDifficulty(GameSession.CurrentUserProfile.username, finalDifficulty);
        GameSession.EndSession();
        SceneManager.LoadScene(mainMenuSceneName);
    }
    
    void UpdatePositionHints()
    {
        if (handTracker == null) return;
        if (positionHintPanel != null) positionHintPanel.SetActive(true);

        if (!handTracker.AreShouldersVisible)
        {
            if (positionHintText != null) positionHintText.text = "INQUADRA BENE LE SPALLE";
            if (instructionText != null) instructionText.text = "Assicurati che la webcam inquadri il tuo busto";
            if (distanceSlider != null) distanceSlider.gameObject.SetActive(false);
        }
        else
        {
            if (positionHintText != null)
            {
                switch (handTracker.CurrentPositionState)
                {
                    case UserPositionState.TooFar: positionHintText.text = "AVVICINATI"; break;
                    case UserPositionState.TooClose: positionHintText.text = "ALLONTANATI"; break;
                    default: positionHintText.text = "METTITI IN POSIZIONE"; break;
                }
            }
            
            if (instructionText != null) instructionText.text = "Posizionati in modo che la barra sia tra i due indicatori";
            
            if (distanceSlider != null)
            {
                distanceSlider.gameObject.SetActive(true);
                distanceSlider.value = handTracker.DistanzaNormalizzata;
                if (minMarkerRect != null && maxMarkerRect != null)
                {
                    float sliderWidth = distanceSlider.GetComponent<RectTransform>().rect.width;
                    minMarkerRect.anchoredPosition = new Vector2(sliderWidth * handTracker.NormalizedCorrectMin, minMarkerRect.anchoredPosition.y);
                    maxMarkerRect.anchoredPosition = new Vector2(sliderWidth * handTracker.NormalizedCorrectMax, maxMarkerRect.anchoredPosition.y);
                }
            }
        }
    }
    
    void SpawnNuovoTarget() 
    {
        if (handTracker == null) return;
        float profonditaSpawn = handTracker.MassimaProfonditaRaggiungibile - profonditaNocche;
        Vector3 viewportPosition = new Vector3(UnityEngine.Random.Range(0.2f, 0.8f), UnityEngine.Random.Range(0.2f, 0.8f), profonditaSpawn);
        Vector3 spawnPosition = Camera.main.ViewportToWorldPoint(viewportPosition);
        currentTarget = Instantiate(targetPrefab, spawnPosition, Quaternion.identity);

        Target targetScript = currentTarget.GetComponent<Target>();
        if (targetScript != null)
        {
            targetScript.Initialize(null, this);
        }
    }
    
    IEnumerator TargetLifetimeCoroutine()
    {
        if (timerBar != null) { timerBar.gameObject.SetActive(true); timerBar.value = 1; }
        
        float tempoRimanente = currentTempoVita; 
        while (tempoRimanente > 0)
        {
            if (currentTarget == null) yield break; 
            
            if (timerBar != null)
            {
                float normalizedTime = tempoRimanente / currentTempoVita;
                timerBar.value = normalizedTime;

                if (timerFillImage != null)
                {
                    timerFillImage.color = timerGradient.Evaluate(normalizedTime);
                }
            }
            
            tempoRimanente -= Time.deltaTime;
            yield return null;
        }
        OnTargetMissed();
    }

    public void OnTargetHit()
    {
        targetsHit++;
        
        if (currentTarget != null)
        {
            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, currentTarget.transform.position, Quaternion.identity);
            }
            if (hitSoundClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(hitSoundClip);
            }
            Destroy(currentTarget);
        }
    }

    public void OnTargetMissed()
    {
        if (currentTarget != null) 
        {
            Destroy(currentTarget);
        }
    }
}
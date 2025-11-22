using UnityEngine;
using System.Globalization;
using System.Collections.Generic;

public enum UserPositionState { Correct, TooClose, TooFar }

public class HandTracker3D : MonoBehaviour
{
    [Header("Tracker degli Oggetti (Genitori)")]
    public Transform manoDestraTracker;
    public Transform manoSinistraTracker;

    [HideInInspector]
    public bool canMoveHands = true;

    [Header("Impostazioni di Smoothing")]
    [Range(0.01f, 0.5f)]
    public float smoothTime = 0.05f;

    [Header("Calibrazione Profondità Corpo")]
    public float larghezzaSpalleMin = 0.15f;
    public float larghezzaSpalleMax = 0.35f;
    public float profonditaMassimaCorpo = 12f;
    public float profonditaMinimaCorpo = 8f;

    [Header("Calibrazione Profondità Pugni (Area Mano Intera)")]
    public float areaManoMin = 0.005f;
    public float areaManoMax = 0.02f;
    public float offsetProfonditaPugno = -3.0f;

    [Header("Controllo Posizione Utente")]
    [Tooltip("Larghezza spalle MINIMA per entrare nella zona corretta.")]
    public float larghezzaSpalleCorrettaMin = 0.20f;
    [Tooltip("Larghezza spalle MASSIMA per entrare nella zona corretta.")]
    public float larghezzaSpalleCorrettaMax = 0.30f;
    [Space]
    [Tooltip("Buffer di tolleranza. L'utente deve superare questa soglia per uscire dalla zona corretta.")]
    public float tolleranzaPosizione = 0.03f;
    [Space]
    [Tooltip("La larghezza spalle più piccola che lo slider può rappresentare (valore 0).")]
    public float larghezzaSpalleSliderMin = 0.1f;
    [Tooltip("La larghezza spalle più grande che lo slider può rappresentare (valore 1).")]
    public float larghezzaSpalleSliderMax = 0.5f;

    public float MassimaProfonditaRaggiungibile { get; private set; }
    public UserPositionState CurrentPositionState { get; private set; }
    public float DistanzaNormalizzata { get; private set; }
    public float NormalizedCorrectMin { get; private set; }
    public float NormalizedCorrectMax { get; private set; }
    public bool AreShouldersVisible { get; private set; }

    private Camera mainCamera;
    private Vector3 targetPosSinistra, targetPosDestra;
    private Vector3 velocitySinistra = Vector3.zero, velocityDestra = Vector3.zero;
    private bool hasInitialData = false;

    void Start()
    {
        mainCamera = Camera.main;
        MassimaProfonditaRaggiungibile = profonditaMinimaCorpo + offsetProfonditaPugno;
    }

    void Update()
    {
        if (!canMoveHands) return;

        if (!hasInitialData) return;
        manoSinistraTracker.position = Vector3.SmoothDamp(manoSinistraTracker.position, targetPosSinistra, ref velocitySinistra, smoothTime);
        manoDestraTracker.position = Vector3.SmoothDamp(manoDestraTracker.position, targetPosDestra, ref velocityDestra, smoothTime);
    }

    public void AggiornaPosizioneMani(string data)
    {
        string[] parts = data.Split('|');
        Dictionary<int, Vector3> poseLandmarks = null, handLeftLandmarks = null, handRightLandmarks = null;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (parts[i] == "POSE") { poseLandmarks = ParseLandmarks(parts, ref i, 33); }
            else if (parts[i] == "HAND_LEFT") { handLeftLandmarks = ParseLandmarks(parts, ref i, 21); }
            else if (parts[i] == "HAND_RIGHT") { handRightLandmarks = ParseLandmarks(parts, ref i, 21); }
        }

        if (poseLandmarks == null || !poseLandmarks.ContainsKey(11) || !poseLandmarks.ContainsKey(12))
        {
            AreShouldersVisible = false;
            return;
        }

        Vector3 spallaSx = poseLandmarks[11];
        Vector3 spallaDx = poseLandmarks[12];

        bool sxVisible = spallaSx.x > 0.01f && spallaSx.x < 0.99f && spallaSx.y > 0.01f && spallaSx.y < 0.99f;
        bool dxVisible = spallaDx.x > 0.01f && spallaDx.x < 0.99f && spallaDx.y > 0.01f && spallaDx.y < 0.99f;
        AreShouldersVisible = sxVisible && dxVisible;

        float larghezzaSpalle = Vector2.Distance(spallaSx, spallaDx);

        if (CurrentPositionState == UserPositionState.Correct)
        {
            if (larghezzaSpalle < larghezzaSpalleCorrettaMin - tolleranzaPosizione) { CurrentPositionState = UserPositionState.TooFar; }
            else if (larghezzaSpalle > larghezzaSpalleCorrettaMax + tolleranzaPosizione) { CurrentPositionState = UserPositionState.TooClose; }
        }
        else
        {
            if (larghezzaSpalle >= larghezzaSpalleCorrettaMin && larghezzaSpalle <= larghezzaSpalleCorrettaMax) { CurrentPositionState = UserPositionState.Correct; }
            else if (larghezzaSpalle < larghezzaSpalleCorrettaMin) { CurrentPositionState = UserPositionState.TooFar; }
            else { CurrentPositionState = UserPositionState.TooClose; }
        }

        DistanzaNormalizzata = Mathf.InverseLerp(larghezzaSpalleSliderMin, larghezzaSpalleSliderMax, larghezzaSpalle);
        NormalizedCorrectMin = Mathf.InverseLerp(larghezzaSpalleSliderMin, larghezzaSpalleSliderMax, larghezzaSpalleCorrettaMin);
        NormalizedCorrectMax = Mathf.InverseLerp(larghezzaSpalleSliderMin, larghezzaSpalleSliderMax, larghezzaSpalleCorrettaMax);

        float t_corpo = Mathf.InverseLerp(larghezzaSpalleMin, larghezzaSpalleMax, larghezzaSpalle);
        float profonditaStabileCorpo = Mathf.Lerp(profonditaMassimaCorpo, profonditaMinimaCorpo, t_corpo);
        MassimaProfonditaRaggiungibile = profonditaStabileCorpo + offsetProfonditaPugno;
        if (handLeftLandmarks != null) { float areaMano = CalcolaAreaBoundingBoxManoCompleta(handLeftLandmarks); float t_mano = Mathf.Clamp01(Mathf.InverseLerp(areaManoMin, areaManoMax, areaMano)); float offsetMano = Mathf.Lerp(0, offsetProfonditaPugno, t_mano); targetPosSinistra = ConvertiInPosizioneMondo(handLeftLandmarks[0], profonditaStabileCorpo + offsetMano); }
        if (handRightLandmarks != null) { float areaMano = CalcolaAreaBoundingBoxManoCompleta(handRightLandmarks); float t_mano = Mathf.Clamp01(Mathf.InverseLerp(areaManoMin, areaManoMax, areaMano)); float offsetMano = Mathf.Lerp(0, offsetProfonditaPugno, t_mano); targetPosDestra = ConvertiInPosizioneMondo(handRightLandmarks[0], profonditaStabileCorpo + offsetMano); }
        if (!hasInitialData && handLeftLandmarks != null && handRightLandmarks != null) { manoSinistraTracker.position = targetPosSinistra; manoDestraTracker.position = targetPosDestra; hasInitialData = true; }
    }
    
    private float CalcolaAreaBoundingBoxManoCompleta(Dictionary<int, Vector3> landmarks) { if (landmarks.Count <= 1) return 0; float minX = float.MaxValue, minY = float.MaxValue; float maxX = float.MinValue, maxY = float.MinValue; foreach (Vector3 p in landmarks.Values) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); } if (minX > maxX) return 0; return (maxX - minX) * (maxY - minY); }
    private Dictionary<int, Vector3> ParseLandmarks(string[] parts, ref int currentIndex, int landmarkCount) { var landmarks = new Dictionary<int, Vector3>(); int landmarksRead = 0; for (int i = 0; i < landmarkCount && (currentIndex + 1 + i) < parts.Length; i++) { if (parts[currentIndex + 1 + i].Contains("POSE") || parts[currentIndex + 1 + i].Contains("HAND")) { break; } landmarks[i] = EstraiCoordinate(parts[currentIndex + 1 + i]); landmarksRead++; } currentIndex += landmarksRead; return landmarks; }
    private Vector3 EstraiCoordinate(string pointData) { string[] coords = pointData.Split(';'); if (coords.Length < 2) return Vector3.zero; float.TryParse(coords[0], NumberStyles.Any, CultureInfo.InvariantCulture, out float x); float.TryParse(coords[1], NumberStyles.Any, CultureInfo.InvariantCulture, out float y); return new Vector3(x, y, 0); }
    private Vector3 ConvertiInPosizioneMondo(Vector3 viewportCoord, float profondita) { profondita = Mathf.Max(0.1f, profondita); Vector3 pointInViewport = new Vector3(viewportCoord.x, 1 - viewportCoord.y, profondita); return mainCamera.ViewportToWorldPoint(pointInViewport); }
}
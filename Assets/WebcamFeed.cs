using UnityEngine;
using UnityEngine.UI;

public class WebcamFeed : MonoBehaviour
{
    [Header("UI target")]
    public RawImage target;

    [Header("Requested settings")]
    public int requestWidth = 1920;
    public int requestHeight = 1080;
    public int requestFPS = 60;

    [Header("Options")]
    public bool mirrorHorizontal = true;
    public int deviceIndex = 0; // fallback se non trova una virtual cam

    private WebCamTexture cam;
    private AspectRatioFitter fitter;

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
    }

    void Start()
    {
        if (!target)
        {
            Debug.LogError("RawImage target non assegnata.");
            return;
        }

        var devices = WebCamTexture.devices;
        if (devices.Length == 0)
        {
            Debug.LogError("Nessuna webcam trovata.");
            return;
        }

        // Logga tutte le webcam rilevate
        for (int i = 0; i < devices.Length; i++)
            Debug.Log($"[WebcamFeed] [{i}] {devices[i].name}");

        // Cerca prima una VirtualCam (OBS, UnityCapture, SplitCam, ManyCam)
        string[] preferred = { "OBS", "Unity", "SplitCam", "ManyCam" };
        string camName = null;
        foreach (var pref in preferred)
        {
            foreach (var d in devices)
            {
                if (d.name.IndexOf(pref, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    camName = d.name;
                    Debug.Log($"[WebcamFeed] Seleziono virtual cam: {camName}");
                    break;
                }
            }
            if (camName != null) break;
        }

        // Se non trova una VirtualCam, usa l’indice specificato
        if (string.IsNullOrEmpty(camName))
        {
            deviceIndex = Mathf.Clamp(deviceIndex, 0, devices.Length - 1);
            camName = devices[deviceIndex].name;
            Debug.LogWarning($"[WebcamFeed] Virtual cam non trovata. Uso fallback: {camName}");
        }

        // Crea e avvia la webcam
        cam = new WebCamTexture(camName, requestWidth, requestHeight, requestFPS);
        target.texture = cam;
        target.texture.filterMode = FilterMode.Bilinear;

        fitter = target.GetComponent<AspectRatioFitter>();
        if (!fitter) fitter = target.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        cam.Play();
        StartCoroutine(ReportWhenReady());
    }

    System.Collections.IEnumerator ReportWhenReady()
    {
        int safety = 60;
        while (safety-- > 0 && (cam.width <= 16 || cam.height <= 16))
            yield return null;

        Debug.Log($"[WebcamFeed] Effettivo: {cam.width}x{cam.height} @ ~{requestFPS} fps | device: {cam.deviceName}");
    }

    void Update()
    {
        if (cam == null || !cam.isPlaying) return;

        if (cam.width > 16 && cam.height > 16)
        {
            fitter.aspectRatio = (float)cam.width / cam.height;
            target.rectTransform.localEulerAngles = new Vector3(0f, 0f, -cam.videoRotationAngle);

            bool vMirror = cam.videoVerticallyMirrored;
            float uX = mirrorHorizontal ? 1f : 0f;
            float uW = mirrorHorizontal ? -1f : 1f;
            float vY = vMirror ? 1f : 0f;
            float vH = vMirror ? -1f : 1f;
            target.uvRect = new Rect(uX, vY, uW, vH);
        }
    }

    void OnDestroy()
    {
        if (cam != null && cam.isPlaying) cam.Stop();
    }
}

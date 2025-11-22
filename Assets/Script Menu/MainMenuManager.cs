using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    [Header("Scene")]
    public string gameSceneName = "Game";

    [Header("Panels")]
    public GameObject panelMain;
    public GameObject panelLogin;
    public GameObject panelRegister;
    public GameObject panelTrialConfirm;
    public GameObject panelGuide;
    public GameObject panelLoginConfirm;

    [Header("Login UI")]
    public TMP_InputField loginInputUsername;
    public TMP_Text loginTxtError;
    public Button loginBtnConfirm;
    public Button loginBtnBack;

    [Header("Register UI")]
    public TMP_InputField regInputUsername;
    public TMP_Text regTxtError;
    public Button regBtnCreate;
    public Button regBtnBack;

    [Header("Main Buttons")]
    public Button btnStart;
    public Button btnRegister;
    public Button btnExit;
    public Button btnGuide;

    [Header("Trial Confirm UI")]
    public Button btnTrialConfirm;
    public Button btnTrialCancel;
    
    [Header("Guide UI")]
    public Button btnGuideBack;

    [Header("Login Confirm UI")]
    public TextMeshProUGUI loginConfirmGreetingText;
    public Button btnLoginConfirm;
    public Button btnLoginBack;
    private string usernameToRegister;

    void Awake()
    {
        ShowMain();
    }

    void Start()
    {
        // Main
        btnStart.onClick.AddListener(ShowLogin);
        btnRegister.onClick.AddListener(ShowRegister);
        btnExit.onClick.AddListener(ExitGame);
        btnGuide.onClick.AddListener(ShowGuide);

        // Login
        loginBtnConfirm.onClick.AddListener(TryLogin);
        loginBtnBack.onClick.AddListener(ShowMain);

        // Register
        regBtnCreate.onClick.AddListener(TryRegister);
        regBtnBack.onClick.AddListener(ShowMain);

        // Trial Confirm Panel
        btnTrialCancel.onClick.AddListener(CancelTrial);
        btnTrialConfirm.onClick.AddListener(ConfirmTrial);

        // Guide Panel
        btnGuideBack.onClick.AddListener(ShowMain);

        // Login Confirm Panel --- AGGIUNTO ---
        btnLoginConfirm.onClick.AddListener(StartGame);
        btnLoginBack.onClick.AddListener(ShowMain);

        ClearMessages();
    }

    void ClearMessages()
    {
        if (loginTxtError) loginTxtError.text = "";
        if (regTxtError) regTxtError.text = "";
    }

    public void ShowMain()
    {
        panelMain.SetActive(true);
        panelLogin.SetActive(false);
        panelRegister.SetActive(false);
        panelTrialConfirm.SetActive(false);
        panelGuide.SetActive(false);
        panelLoginConfirm.SetActive(false);
        ClearMessages();
        loginInputUsername.text = "";
        regInputUsername.text = "";
    }

    public void ShowLogin()
    {
        panelMain.SetActive(false);
        panelLogin.SetActive(true);
        panelRegister.SetActive(false);
        panelTrialConfirm.SetActive(false);
        panelGuide.SetActive(false);
        panelLoginConfirm.SetActive(false);
        ClearMessages();
        loginInputUsername.ActivateInputField();
    }

    public void ShowRegister()
    {
        panelMain.SetActive(false);
        panelLogin.SetActive(false);
        panelRegister.SetActive(true);
        panelTrialConfirm.SetActive(false);
        panelGuide.SetActive(false);
        panelLoginConfirm.SetActive(false);
        ClearMessages();
        regInputUsername.ActivateInputField();
    }
    
    public void ShowTrialConfirm()
    {
        panelMain.SetActive(false);
        panelLogin.SetActive(false);
        panelRegister.SetActive(false);
        panelTrialConfirm.SetActive(true);
        panelGuide.SetActive(false);
        panelLoginConfirm.SetActive(false);
    }
    
    public void ShowGuide()
    {
        panelMain.SetActive(false);
        panelLogin.SetActive(false);
        panelRegister.SetActive(false);
        panelTrialConfirm.SetActive(false);
        panelGuide.SetActive(true);
        panelLoginConfirm.SetActive(false);
    }

    public void ShowLoginConfirm()
    {
        panelMain.SetActive(false);
        panelLogin.SetActive(false);
        panelRegister.SetActive(false);
        panelTrialConfirm.SetActive(false);
        panelGuide.SetActive(false);
        panelLoginConfirm.SetActive(true);
    }

    public void TryLogin()
    {
        ClearMessages();
        var user = loginInputUsername.text.Trim();
        
        if (string.IsNullOrEmpty(user))
        {
            loginTxtError.text = "Inserisci un username.";
            return;
        }
        if (!UserDatabase.Exists(user))
        {
            loginTxtError.text = "Utente non trovato. Registrati prima.";
            return;
        }

        var userProfile = UserDatabase.Get(user);
        GameSession.StartSession(userProfile);
        
        // Imposta il testo di saluto
        if(loginConfirmGreetingText != null)
        {
            loginConfirmGreetingText.text = $"Ciao {userProfile.username}!";
        }

        // Mostra il pannello di conferma
        ShowLoginConfirm();
    }

    public void StartGame()
    {
        // Imposta la modalità di gioco normale
        GameSession.IsTrialMode = false;
        
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"Scena \"{gameSceneName}\" non in Build Settings.");
            if(loginTxtError) loginTxtError.text = "Errore scena di gioco.";
            return;
        }
        SceneManager.LoadScene(gameSceneName);
    }

    public void TryRegister()
    {
        ClearMessages();
        var user = regInputUsername.text.Trim(); 
        
        if (string.IsNullOrEmpty(user))
        {
            regTxtError.text = "Inserisci un username.";
            return;
        }
        if (UserDatabase.Exists(user))
        {
            regTxtError.text = "Username già registrato.";
            return;
        }
        usernameToRegister = user;
        ShowTrialConfirm(); 
    }

    public void ExitGame()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }

    public void CancelTrial()
    {
        usernameToRegister = "";
        ShowMain();
    }

    public void ConfirmTrial()
    {
        UserDatabase.Add(usernameToRegister);
        var userProfile = UserDatabase.Get(usernameToRegister);
        GameSession.StartSession(userProfile);
        GameSession.IsTrialMode = true;
        SceneManager.LoadScene(gameSceneName);
    }
}
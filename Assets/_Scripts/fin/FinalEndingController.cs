using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class FinalEndingController : MonoBehaviour
{
    [Header("Clave del Objeto Opcional")]
    [Tooltip("Debe coincidir con el Secondary Carried Flag ID de la puerta final")]
    public string optionalItemFlagID = "Final_Con_Objeto_Opcional";

    [Header("Videos de cada Final")]
    public VideoClip goodEndingVideo; // Video CON el corazón
    public VideoClip badEndingVideo;  // Video SIN el corazón

    [Header("Pantalla Negra Final (UI)")]
    [Tooltip("Panel negro con el texto y el botón que aparecerá al terminar el video")]
    public GameObject endScreenPanel;

    [Tooltip("Asigna tu texto aquí (usa TextMeshPro o Text normal según el que hayas creado)")]
    public TMP_Text endingTMPText;
    public Text endingLegacyText;

    [TextArea(2, 3)]
    public string goodEndingMessage = "Escapaste: Final Bueno";
    [TextArea(2, 3)]
    public string badEndingMessage = "Escapaste: Final Malo";

    [Header("Navegación")]
    public string mainMenuSceneName = "MainMenu";
    public bool allowSkipVideo = true;

    private VideoPlayer videoPlayer;
    private bool videoFinished = false;
    private bool hasGoodEnding = false;

    private void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();

        // 1. Ocultar el panel negro al iniciar para que se vea el video
        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(false);
        }

        // 2. Comprobar si el jugador llevó el objeto opcional (Corazón)
        hasGoodEnding = GameManager.Instance != null &&
                        GameManager.Instance.IsEntityRegistered(optionalItemFlagID);

        // 3. Preparar el texto correspondiente
        string finalMessage = hasGoodEnding ? goodEndingMessage : badEndingMessage;
        if (endingTMPText != null) endingTMPText.text = finalMessage;
        if (endingLegacyText != null) endingLegacyText.text = finalMessage;

        // 4. Asignar y reproducir el video correspondiente
        if (videoPlayer != null)
        {
            videoPlayer.clip = hasGoodEnding ? goodEndingVideo : badEndingVideo;
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.Play();
        }
        else
        {
            ShowEndScreen();
        }
    }

    private void Update()
    {
        if (!videoFinished && allowSkipVideo)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))
            {
                ShowEndScreen();
            }
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        ShowEndScreen();
    }

    public void ShowEndScreen()
    {
        if (videoFinished) return;
        videoFinished = true;

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.Stop();
        }

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(true);
        }
    }

    /// <summary>
    /// Conecta este método al evento OnClick() de tu botón "Volver al Menú"
    /// </summary>
    public void ReturnToMainMenu()
    {
        if (GameManager.Instance != null)
        {
            Destroy(GameManager.Instance.gameObject);
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }
}
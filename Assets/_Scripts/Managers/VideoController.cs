using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VideoController : MonoBehaviour
{
    private VideoPlayer videoPlayer;

    [Header("Configuración de Escena")]
    public string gameplaySceneName = "Level_01_Sotano";

    void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.Play(); // Forzamos la reproducción al iniciar
        }
    }

    void Update()
    {
        // Permitir saltar el video con Escape, Espacio o Clic
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            LoadGameplayScene();
        }
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        LoadGameplayScene();
    }

    void LoadGameplayScene()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
        SceneManager.LoadScene(gameplaySceneName);
    }
}
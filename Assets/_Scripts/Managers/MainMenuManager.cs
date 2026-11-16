using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("Configuraciones")]
    public AudioSource menuAudio; // Arrastra tu Audio_Menu aquí en el Inspector
    public GameObject panelInstrucciones; // Arrastra tu Panel de instrucciones aquí

    private bool isMuted = false;

    public void IniciarEscape()
    {
        SceneManager.LoadScene("CutsceneScene"); 
    }

    public void SalirJuego()
    {
        Debug.Log("Saliendo de la instalación...");
        Application.Quit();
    }

    // Nueva función para apagar/prender música
    public void AlternarMusica()
    {
        isMuted = !isMuted;
        if (menuAudio != null)
        {
            menuAudio.mute = isMuted;
        }
    }

    // Nueva función para mostrar/ocultar el panel de instrucciones
    public void MostrarInstrucciones(bool mostrar)
    {
        if (panelInstrucciones != null)
        {
            panelInstrucciones.SetActive(mostrar);
        }
    }
}
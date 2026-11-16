using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // <-- NUEVO: Necesario para detectar cambios de escena
using System.Collections;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("Elementos de UI (Text Legacy)")]
    public GameObject promptObject;
    public Text promptText;

    public GameObject dialoguePanel;
    public Text dialogueText;

    [Header("Panel de Imagen de Objeto")]
    public GameObject imageDisplayPanel;
    public Text itemDescriptionText;
    public Image itemIconImage;

    private bool isMessageActive = false;
    private bool isShowingImage = false;
    private bool imageJustOpened = false;
    private bool imageCloseFrame = false;
    private bool restorePromptAfterImage = false;
    private Coroutine autoCloseCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        AutoAssignReferences();
    }

    // ==========================================
    // NUEVO: ACTUALIZAR REFERENCIAS AL CAMBIAR ESCENA
    // ==========================================
    private void OnEnable()
    {
        // Nos suscribimos al evento de Unity que avisa cuando un nuevo mapa termina de cargar
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        // Nos desuscribimos por seguridad al destruir el objeto
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Limpiamos las referencias "Missing" de la escena anterior
        promptObject = null;
        dialoguePanel = null;
        imageDisplayPanel = null;

        // Volvemos a buscar el nuevo Canvas del nuevo nivel
        AutoAssignReferences();

        // Ocultamos la interfaz para empezar limpios
        if (promptObject != null) promptObject.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (imageDisplayPanel != null) imageDisplayPanel.SetActive(false);
    }
    // ==========================================

    private void Start()
    {
        AutoAssignReferences();

        if (promptObject != null) promptObject.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (imageDisplayPanel != null) imageDisplayPanel.SetActive(false);
    }

    // El buscador a prueba de fallos que armamos antes
    private void AutoAssignReferences()
    {
        Canvas[] todosLosCanvas = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Canvas c in todosLosCanvas)
        {
            Transform[] hijos = c.GetComponentsInChildren<Transform>(true);

            foreach (Transform hijo in hijos)
            {
                if (promptObject == null && hijo.name == "InteractionPrompt") promptObject = hijo.gameObject;
                if (dialoguePanel == null && hijo.name == "DialoguePanel") dialoguePanel = hijo.gameObject;
                if (imageDisplayPanel == null && hijo.name == "ImageDisplayPanel") imageDisplayPanel = hijo.gameObject;

                if (itemIconImage == null && hijo.name == "ItemIcon") itemIconImage = hijo.GetComponent<Image>();
                if (itemDescriptionText == null && hijo.name == "ItemDescriptionText") itemDescriptionText = hijo.GetComponent<Text>();
            }
        }

        if (promptObject != null && promptText == null) promptText = promptObject.GetComponentInChildren<Text>(true);
        if (dialoguePanel != null && dialogueText == null) dialogueText = dialoguePanel.GetComponentInChildren<Text>(true);
    }

    private void Update()
    {
        if (imageJustOpened)
        {
            imageJustOpened = false;
            return;
        }

        if (isShowingImage &&
            (Input.GetKeyDown(KeyCode.E) ||
             Input.GetKeyDown(KeyCode.Space) ||
             Input.GetKeyDown(KeyCode.Escape)))
        {
            CloseImagePanel();
        }
    }

    private void LateUpdate()
    {
        imageCloseFrame = false;
    }

    public void ShowPrompt(string actionName)
    {
        if (isMessageActive || isShowingImage) return;

        AutoAssignReferences();

        if (promptText == null || promptObject == null)
        {
            Debug.LogWarning($"[DialogueManager] Advertencia: Falta referencia de Prompt. (promptObject: {promptObject != null}, promptText: {promptText != null})", this);
            return;
        }

        promptText.text = "E (" + actionName + ")";
        promptObject.SetActive(true);
    }

    public void HidePrompt()
    {
        if (promptObject != null) promptObject.SetActive(false);
    }

    public void ShowMessage(string message)
    {
        AutoAssignReferences();

        if (dialogueText == null || dialoguePanel == null)
        {
            Debug.LogWarning($"[DialogueManager] Advertencia: Falta referencia de Diálogo. (dialoguePanel: {dialoguePanel != null}, dialogueText: {dialogueText != null})", this);
            return;
        }

        isMessageActive = true;
        HidePrompt();
        dialogueText.text = message;
        dialoguePanel.SetActive(true);

        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
        }

        autoCloseCoroutine = StartCoroutine(HideMessageAfterDelay(3f));
    }

    private IEnumerator HideMessageAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        HideMessage();
    }

    public void HideMessage()
    {
        if (autoCloseCoroutine != null)
        {
            StopCoroutine(autoCloseCoroutine);
            autoCloseCoroutine = null;
        }

        isMessageActive = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    public void ShowItemImage(Sprite spriteToDisplay, string descriptionText = "")
    {
        AutoAssignReferences();

        if (imageDisplayPanel == null || itemIconImage == null)
        {
            Debug.LogWarning("[DialogueManager] Advertencia: Falta asignar ImageDisplayPanel o ItemIcon.", this);
            return;
        }

        if (spriteToDisplay == null)
        {
            Debug.LogWarning("[DialogueManager] Advertencia: No se asignó una imagen para mostrar.", this);
            return;
        }

        if (!isShowingImage)
        {
            restorePromptAfterImage = promptObject != null && promptObject.activeSelf;
        }

        HideMessage();
        HidePrompt();

        itemIconImage.sprite = spriteToDisplay;

        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = descriptionText;
            itemDescriptionText.gameObject.SetActive(!string.IsNullOrEmpty(descriptionText));
        }

        imageDisplayPanel.SetActive(true);
        isShowingImage = true;
        imageJustOpened = true;
        Time.timeScale = 0f;
    }

    public void CloseImagePanel()
    {
        if (!isShowingImage) return;

        if (imageDisplayPanel != null) imageDisplayPanel.SetActive(false);
        isShowingImage = false;
        imageCloseFrame = true;

        if (promptObject != null)
        {
            promptObject.SetActive(restorePromptAfterImage && !isMessageActive);
        }

        restorePromptAfterImage = false;
        Time.timeScale = 1f;
    }

    public bool IsMessageActive()
    {
        return isMessageActive;
    }

    public bool IsImageBlockingPlayer()
    {
        return isShowingImage || imageCloseFrame;
    }
}   
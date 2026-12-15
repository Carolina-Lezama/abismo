using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Interactable : MonoBehaviour
{
    public enum InteractionType
    {
        Mensaje,
        CambiarEscena,
        MostrarImagen,
        RecogerObjeto,
        MostrarYRecoger,
        CambiarEscenaConObjeto
    }

    [Header("Configuración Principal")]
    public InteractionType type;
    public string promptAction = "Inspeccionar"; // Lo que dirá la letra E 

    [Header("Si es un Mensaje")]
    [TextArea(3, 5)]
    public string messageText = "Este es un mensaje de prueba.";

    [Header("Si es Cambio de Escena")]
    public string nextSceneName = "Level_02_Labs";
    public string targetSpawnPointID = "Entrada_Labs"; // ID del punto donde aparecerá el personaje en la nueva escena

    [Header("Si es Mostrar Imagen (Objeto Encontrado)")]
    public Sprite itemImage;
    [TextArea(2, 4)]
    public string itemDescription = "";

    [Header("Si es Recoger Objeto / Mostrar y Recoger")]
    public ItemSO itemToGive;
    public int itemAmount = 1;
    public bool destroyOnPickUp = true;

    [Header("Si es Cambio de Escena con Objeto Requerido")]
    [Tooltip("Objeto obligatorio en el inventario para cruzar (ej. Tarjeta Roja)")]
    public ItemSO requiredItem;
    [Tooltip("Segundo objeto opcional (ej. documento/llave extra para la escena final). Déjalo en None en otras puertas.")]
    public ItemSO secondaryRequiredItem;
    [Tooltip("ID opcional para registrar en GameManager si el jugador llevaba el segundo objeto al cruzar")]
    public string secondaryCarriedFlagID = "Final_Con_Objeto_Opcional";
    [Tooltip("Si está marcado, eliminará los objetos del inventario al abrir")]
    public bool consumeRequiredItem = false;
    [Tooltip("Mensaje que se mostrará debajo de la imagen del objeto si el jugador NO tiene el objeto obligatorio")]
    [TextArea(2, 3)]
    public string missingItemText = "Acceso denegado. Necesitas una tarjeta de seguridad.";

    private string collectionID;

    private void Awake()
    {
        collectionID = BuildCollectionID();
    }

    // Función que ejecuta la acción según el tipo seleccionado
    public void ExecuteAction()
    {
        // 1. Reproducir sonido opcional de forma independiente del objeto interactuable
        ObjectInteractSound soundComp = GetComponent<ObjectInteractSound>();
        if (soundComp != null && soundComp.soundClip != null)
        {
            PlaySoundDetached(soundComp.soundClip);
        }

        // 2. Ejecutar la acción según el tipo configurado
        if (type == InteractionType.Mensaje)
        {
            DialogueManager.Instance.ShowMessage(messageText);
        }
        else if (type == InteractionType.CambiarEscena)
        {
            GetComponent<TutorialGuideLight>()?.DismissLight();
            GameManager.Instance.LoadNextScene(nextSceneName, targetSpawnPointID);
        }
        else if (type == InteractionType.MostrarImagen)
        {
            DialogueManager.Instance.ShowItemImage(itemImage, itemDescription);
        }
        else if (type == InteractionType.RecogerObjeto)
        {
            ProcesarRecoleccion(mostrarPanelInspeccion: false);
        }
        else if (type == InteractionType.MostrarYRecoger)
        {
            ProcesarRecoleccion(mostrarPanelInspeccion: true);
        }
        else if (type == InteractionType.CambiarEscenaConObjeto)
        {
            ProcesarCambioEscenaConObjeto();
        }
    }

    private void ProcesarCambioEscenaConObjeto()
    {
        if (requiredItem == null || InventoryManager.Instance == null)
        {
            Debug.LogWarning("[Interactable] Falta asignar Required Item o no existe InventoryManager.", this);
            return;
        }

        // El objeto principal es obligatorio; el secundario es opcional si está asignado
        bool tieneObligatorio = InventoryManager.Instance.HasItem(requiredItem);
        bool tieneSecundario = secondaryRequiredItem != null && InventoryManager.Instance.HasItem(secondaryRequiredItem);

        if (tieneObligatorio)
        {
            if (tieneSecundario && !string.IsNullOrEmpty(secondaryCarriedFlagID) && GameManager.Instance != null)
            {
                GameManager.Instance.RegisterEntity(secondaryCarriedFlagID);
            }

            if (consumeRequiredItem)
            {
                InventoryManager.Instance.RemoveItem(requiredItem, 1);

                if (tieneSecundario)
                {
                    InventoryManager.Instance.RemoveItem(secondaryRequiredItem, 1);
                }
            }

            GetComponent<TutorialGuideLight>()?.DismissLight();
            GameManager.Instance.LoadNextScene(nextSceneName, targetSpawnPointID);
        }
        else
        {
            if (DialogueManager.Instance != null)
            {
                Sprite pistaSprite = itemImage != null ? itemImage : requiredItem.icon;
                string textoAviso = !string.IsNullOrEmpty(missingItemText)
                    ? missingItemText
                    : $"Requiere: {requiredItem.itemName}";

                if (pistaSprite != null)
                {
                    DialogueManager.Instance.ShowItemImage(pistaSprite, textoAviso);
                }
                else
                {
                    DialogueManager.Instance.ShowMessage(textoAviso);
                }
            }
        }
    }

    private void PlaySoundDetached(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        GameObject audioObj = new GameObject("TempInteractAudio");
        AudioSource source = audioObj.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 0f;
        source.Play();

        DontDestroyOnLoad(audioObj);
        Destroy(audioObj, clip.length + 0.1f);
    }

    private void ProcesarRecoleccion(bool mostrarPanelInspeccion)
    {
        if (itemToGive != null && InventoryManager.Instance != null)
        {
            bool añadido = InventoryManager.Instance.AddItem(itemToGive, itemAmount);

            if (añadido)
            {
                GetComponent<TutorialGuideLight>()?.DismissLight();

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.RegisterCollectedItem(collectionID);
                }

                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.HidePrompt();

                    if (mostrarPanelInspeccion)
                    {
                        Sprite spriteAVisualizar = itemImage != null ? itemImage : itemToGive.icon;
                        string descAVisualizar = !string.IsNullOrEmpty(itemDescription) ? itemDescription : itemToGive.description;

                        DialogueManager.Instance.ShowItemImage(spriteAVisualizar, descAVisualizar);
                    }
                    else
                    {
                        DialogueManager.Instance.ShowMessage("Obtuviste: " + itemToGive.itemName);
                    }
                }

                if (destroyOnPickUp)
                {
                    Destroy(gameObject);
                }
            }
            else
            {
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.ShowMessage("Inventario lleno.");
                }
            }
        }
        else
        {
            Debug.LogWarning("[Interactable] Falta asignar el ItemSO o no existe InventoryManager en la escena.", this);
        }
    }

    private string BuildCollectionID()
    {
        string sceneID = gameObject.scene.path;
        if (string.IsNullOrEmpty(sceneID))
        {
            sceneID = gameObject.scene.name;
        }

        List<string> hierarchyPath = new List<string>();
        for (Transform current = transform; current != null; current = current.parent)
        {
            Vector3 position = current.localPosition;
            hierarchyPath.Add(string.Format(
                CultureInfo.InvariantCulture,
                "{0}@{1:R},{2:R},{3:R}",
                current.name,
                position.x,
                position.y,
                position.z));
        }
        hierarchyPath.Reverse();

        return $"{sceneID}:{string.Join("/", hierarchyPath)}";
    }

    private void Start()
    {
        if ((type == InteractionType.RecogerObjeto || type == InteractionType.MostrarYRecoger) &&
            GameManager.Instance != null && GameManager.Instance.IsItemCollected(collectionID))
        {
            Destroy(gameObject);
        }
    }
}
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Interactable : MonoBehaviour
{
    // Añadimos MostrarYRecoger al menú desplegable
    public enum InteractionType { Mensaje, CambiarEscena, MostrarImagen, RecogerObjeto, MostrarYRecoger }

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

    private string collectionID;

    private void Awake()
    {
        collectionID = BuildCollectionID();
    }

    // Función que ejecuta la acción según el tipo seleccionado
    public void ExecuteAction()
    {
        // 1. Reproducir sonido opcional si lo tiene
        ObjectInteractSound soundComp = GetComponent<ObjectInteractSound>();
        if (soundComp != null)
        {
            soundComp.TriggerInteractSound();
        }

        // 2. Ejecutar la acción según el tipo configurado
        if (type == InteractionType.Mensaje)
        {
            DialogueManager.Instance.ShowMessage(messageText);
        }
        else if (type == InteractionType.CambiarEscena)
        {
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
    }

    private void ProcesarRecoleccion(bool mostrarPanelInspeccion)
    {
        if (itemToGive != null && InventoryManager.Instance != null)
        {
            bool añadido = InventoryManager.Instance.AddItem(itemToGive, itemAmount);

            if (añadido)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.RegisterCollectedItem(collectionID);
                }

                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.HidePrompt();

                    if (mostrarPanelInspeccion)
                    {
                        // Toma la imagen/descripción del Inspector si existen; de lo contrario, usa las del ItemSO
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
        // FASE 2: Si este objeto (por su ID) ya fue recogido, se destruye al cargar la escena
        if ((type == InteractionType.RecogerObjeto || type == InteractionType.MostrarYRecoger) &&
            GameManager.Instance != null && GameManager.Instance.IsItemCollected(collectionID))
        {
            Destroy(gameObject);
        }
    }
}
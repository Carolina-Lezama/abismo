using UnityEngine;
using System;

public class FlashlightController : MonoBehaviour
{
    public static FlashlightController Instance;

    [Header("Referencias de Objetos")]
    [Tooltip("El GameObject que contiene la Light2D (Flashlight_Light)")]
    public GameObject flashlightLightObject;

    [Header("Identificadores de Inventario")]
    public string flashlightItemID = "flashlight";
    public string batteryItemID = "battery";

    [Header("Configuración de Batería")]
    public float maxBattery = 100f;
    public float currentBattery = 100f;

    [Tooltip("Porcentaje de batería consumido por segundo al estar encendida")]
    public float batteryDrainRate = 4f;

    [Header("Estado Lógico")]
    public bool isOn = false;

    // Eventos para notificar a la interfaz gráfica (HUD)
    public event Action<float> OnBatteryChanged;         // Envía el porcentaje actual (0.0 a 1.0)
    public event Action<bool> OnFlashlightStateChanged; // Envía true si se enciende, false si se apaga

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
    }

    private void Start()
    {
        // Cargar datos persistentes desde GameManager si existen
        if (GameManager.Instance != null)
        {
            float loadedBattery;
            bool loadedState;
            GameManager.Instance.LoadFlashlightStats(out loadedBattery, out loadedState);

            currentBattery = loadedBattery;
            SetLightState(loadedState);
        }
        else
        {
            if (currentBattery > maxBattery) currentBattery = maxBattery;
            SetLightState(false);
        }

        OnBatteryChanged?.Invoke(currentBattery / maxBattery);
    }

    private void Update()
    {
        // 1. Bloquear controles si hay una interfaz visual activa
        if (IsUIBlocking()) return;

        // 2. Comprobar si el personaje posee la linterna en su inventario
        bool hasFlashlight = InventoryManager.Instance != null && InventoryManager.Instance.HasItem(flashlightItemID);

        if (!hasFlashlight)
        {
            if (isOn) SetLightState(false);
            return;
        }

        // 3. Tecla F: Encender / Apagar
        if (Input.GetKeyDown(KeyCode.F))
        {
            ToggleFlashlight();
        }

        // 4. Tecla R: Recargar Batería
        if (Input.GetKeyDown(KeyCode.R))
        {
            ReloadBattery();
        }

        // 5. Consumo progresivo de carga mientras permanezca encendida
        if (isOn)
        {
            currentBattery -= batteryDrainRate * Time.deltaTime;
            currentBattery = Mathf.Max(currentBattery, 0f);

            OnBatteryChanged?.Invoke(currentBattery / maxBattery);

            // Auto-apagado automático al agotarse la carga
            if (currentBattery <= 0f)
            {
                SetLightState(false);
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.ShowMessage("La batería de la linterna se ha agotado.");
                }
            }
        }
    }

    public void ToggleFlashlight()
    {
        if (isOn)
        {
            SetLightState(false);
        }
        else
        {
            if (currentBattery > 0f)
            {
                SetLightState(true);
            }
            else
            {
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.ShowMessage("Batería agotada. Presiona [R] para reemplazar la batería.");
                }
            }
        }

        // Sincronizar estado con GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveFlashlightStats(currentBattery, isOn);
        }
    }

    public void ReloadBattery()
    {
        if (InventoryManager.Instance == null) return;

        if (currentBattery >= maxBattery)
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.ShowMessage("La batería ya está al 100%.");
            }
            return;
        }

        if (InventoryManager.Instance.HasItem(batteryItemID))
        {
            ItemSO batterySO = GetBatterySOFromManager();
            if (batterySO != null)
            {
                InventoryManager.Instance.RemoveItem(batterySO, 1);
            }

            currentBattery = maxBattery;
            OnBatteryChanged?.Invoke(1f);

            // Sincronizar recarga con GameManager
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveFlashlightStats(currentBattery, isOn);
            }

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.ShowMessage("Batería reemplazada al 100%.");
            }
        }
        else
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.ShowMessage("No tienes baterías en el inventario.");
            }
        }
    }

    private ItemSO GetBatterySOFromManager()
    {
        foreach (var slot in InventoryManager.Instance.slots)
        {
            if (!slot.IsEmpty && slot.item.id == batteryItemID)
            {
                return slot.item;
            }
        }
        return null;
    }

    private void SetLightState(bool state)
    {
        isOn = state;

        if (flashlightLightObject != null)
        {
            flashlightLightObject.SetActive(isOn);
        }

        OnFlashlightStateChanged?.Invoke(isOn);

        // Guardar estado en GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveFlashlightStats(currentBattery, isOn);
        }
    }

    private bool IsUIBlocking()
    {
        bool dialogueBlocking = DialogueManager.Instance != null && DialogueManager.Instance.IsImageBlockingPlayer();
        bool inventoryBlocking = InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen();
        return dialogueBlocking || inventoryBlocking;
    }
}
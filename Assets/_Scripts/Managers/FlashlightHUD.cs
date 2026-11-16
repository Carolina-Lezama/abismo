using UnityEngine;
using UnityEngine.UI;

public class FlashlightHUD : MonoBehaviour
{
    [Header("Contenedor Principal")]
    [Tooltip("El objeto raíz del widget que se ocultará si el jugador no tiene linterna")]
    public GameObject hudGroup;

    [Header("Elementos Visuales")]
    public Image flashlightIcon;
    public Image batteryFillImage;
    public Text keyHintText;
    public Text batteryText;

    [Header("Identificador de Inventario")]
    public string flashlightItemID = "flashlight";

    [Header("Colores de Estado")]
    [Tooltip("Color del icono cuando la linterna está encendida")]
    public Color activeColor = new Color(1f, 0.9f, 0.2f, 1f); // Amarillo brillante

    [Tooltip("Color del icono cuando la linterna está apagada")]
    public Color inactiveColor = new Color(0.4f, 0.4f, 0.4f, 0.6f); // Gris tenue

    private void Start()
    {
        if (hudGroup == null) hudGroup = gameObject;

        // Suscribirse a eventos de batería y encendido
        if (FlashlightController.Instance != null)
        {
            FlashlightController.Instance.OnBatteryChanged += UpdateBatteryUI;
            FlashlightController.Instance.OnFlashlightStateChanged += UpdateStateUI;
        }

        // Suscribirse a cambios del inventario para mostrar/ocultar el widget
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += RefreshVisibility;
        }

        RefreshVisibility();
    }

    private void OnDestroy()
    {
        if (FlashlightController.Instance != null)
        {
            FlashlightController.Instance.OnBatteryChanged -= UpdateBatteryUI;
            FlashlightController.Instance.OnFlashlightStateChanged -= UpdateStateUI;
        }

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshVisibility;
        }
    }

    /// <summary>
    /// Oculta o muestra el widget completo si el jugador posee el ítem linterna en su mochila.
    /// </summary>
    public void RefreshVisibility()
    {
        bool hasFlashlight = InventoryManager.Instance != null && InventoryManager.Instance.HasItem(flashlightItemID);

        if (hudGroup != null)
        {
            hudGroup.SetActive(hasFlashlight);
        }

        if (hasFlashlight && FlashlightController.Instance != null)
        {
            UpdateStateUI(FlashlightController.Instance.isOn);
            UpdateBatteryUI(FlashlightController.Instance.currentBattery / FlashlightController.Instance.maxBattery);
        }
    }

    /// <summary>
    /// Actualiza la barra rellenable (Fill Amount) y el porcentaje de texto.
    /// </summary>
    private void UpdateBatteryUI(float normalizedBattery)
    {
        if (batteryFillImage != null)
        {
            batteryFillImage.fillAmount = normalizedBattery;
        }

        if (batteryText != null)
        {
            batteryText.text = Mathf.CeilToInt(normalizedBattery * 100f) + "%";
        }
    }

    /// <summary>
    /// Alterna el tono visual entre brillante (Encendido) y tenso/apagado (Apagado).
    /// </summary>
    private void UpdateStateUI(bool isOn)
    {
        Color targetColor = isOn ? activeColor : inactiveColor;

        if (flashlightIcon != null)
        {
            flashlightIcon.color = targetColor;
        }

        if (keyHintText != null)
        {
            keyHintText.color = targetColor;
        }
    }
}
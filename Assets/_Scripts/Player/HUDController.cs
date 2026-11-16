using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    [Header("Referencias de UI (Rellenos)")]
    public Image healthFillImage;
    public Image energyFillImage;

    [Header("Referencia del Jugador")]
    public Player playerScript;

    private bool isSubscribed = false;

    private void Start()
    {
        AutoAssignUI();
        TryBindPlayer();
    }

    private void OnEnable()
    {
        AutoAssignUI();
        TryBindPlayer();
    }

    private void OnDisable()
    {
        UnbindPlayer();
    }

    private void Update()
    {
        // Solo intentamos vincular si perdimos la referencia o si aún no nos hemos suscrito
        if (playerScript == null || !isSubscribed)
        {
            TryBindPlayer();
        }
    }

    // Búsqueda automática de respaldo para evitar barras vacías en ejecutable (.exe)
    private void AutoAssignUI()
    {
        if (healthFillImage == null)
        {
            GameObject fillHealthObj = GameObject.Find("Fill_Health");
            if (fillHealthObj != null) healthFillImage = fillHealthObj.GetComponent<Image>();
        }

        if (energyFillImage == null)
        {
            GameObject fillEnergyObj = GameObject.Find("Fill_Energy");
            if (fillEnergyObj != null) energyFillImage = fillEnergyObj.GetComponent<Image>();
        }
    }

    private void TryBindPlayer()
    {
        AutoAssignUI();

        // 1. Buscar jugador (Compatible con Unity 6)
        if (playerScript == null)
        {
            playerScript = FindAnyObjectByType<Player>();
        }

        // 2. Suscripción limpia a eventos
        if (playerScript != null && !isSubscribed)
        {
            // Limpieza previa por seguridad antes de suscribir
            playerScript.OnHealthChanged -= UpdateHealthBar;
            playerScript.OnEnergyChanged -= UpdateEnergyBar;

            playerScript.OnHealthChanged += UpdateHealthBar;
            playerScript.OnEnergyChanged += UpdateEnergyBar;

            isSubscribed = true;

            // Sincronizar inmediatamente los valores de vida/estamina actuales
            SyncUI();
        }
    }

    private void UnbindPlayer()
    {
        if (playerScript != null && isSubscribed)
        {
            playerScript.OnHealthChanged -= UpdateHealthBar;
            playerScript.OnEnergyChanged -= UpdateEnergyBar;
            isSubscribed = false;
        }
    }

    public void SyncUI()
    {
        if (playerScript == null) return;

        if (playerScript.maxHealth > 0)
        {
            UpdateHealthBar((float)playerScript.currentHealth / playerScript.maxHealth);
        }

        if (playerScript.maxEnergy > 0)
        {
            UpdateEnergyBar(playerScript.currentEnergy / playerScript.maxEnergy);
        }
    }

    private void UpdateHealthBar(float normalizedHealth)
    {
        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = Mathf.Clamp01(normalizedHealth);
        }
    }

    private void UpdateEnergyBar(float normalizedEnergy)
    {
        if (energyFillImage != null)
        {
            energyFillImage.fillAmount = Mathf.Clamp01(normalizedEnergy);
        }
    }
}
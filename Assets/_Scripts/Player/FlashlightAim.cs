using UnityEngine;

public class FlashlightAim : MonoBehaviour
{
    private const float HorizontalFacingDeadZone = 0.05f;

    [Header("Referencias")]
    [Tooltip("Pivote que rotará la luz hacia el ratón")]
    public Transform flashlightPivot;

    [Tooltip("El objeto que contiene el componente Light2D")]
    public GameObject flashlightLightObject;

    private Camera mainCamera;
    private Player player;

    private void Start()
    {
        mainCamera = Camera.main;
        player = GetComponent<Player>();

        if (flashlightPivot == null)
        {
            Transform foundPivot = transform.Find("FlashlightPivot");
            if (foundPivot != null) flashlightPivot = foundPivot;
        }
    }

    private void Update()
    {
        // 1. Si no hay cámara o la UI tiene bloqueado al jugador, no rotar
        if (mainCamera == null || flashlightPivot == null) return;

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsImageBlockingPlayer()) return;
        if (InventoryUI.Instance != null && InventoryUI.Instance.IsInventoryOpen()) return;

        // Solo orientar si el objeto de la luz está activo en el escenario
        if (flashlightLightObject != null && !flashlightLightObject.activeInHierarchy) return;

        RotateTowardsMouse();
    }

    private void RotateTowardsMouse()
    {
        // Obtener la posición del ratón en coordenadas del mundo
        Vector3 mouseScreenPosition = Input.mousePosition;
        Vector3 mouseWorldPosition = mainCamera.ScreenToWorldPoint(mouseScreenPosition);
        mouseWorldPosition.z = 0f;

        // Dirección desde el pivote hacia el ratón
        Vector3 aimDirection = (mouseWorldPosition - flashlightPivot.position).normalized;

        // Calcular el ángulo en grados
        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;

        // Aplicar la rotación al pivote
        flashlightPivot.rotation = Quaternion.Euler(0f, 0f, angle);

        // Compensar el volteo horizontal del Player (transform.localScale.x) 
        // para asegurar que el pivote mantenga una escala global no invertida
        float currentScaleX = transform.localScale.x;
        if (currentScaleX != 0)
        {
            flashlightPivot.localScale = new Vector3(Mathf.Sign(currentScaleX), 1f, 1f);
        }

        // Girar la mirada del personaje hacia el lado donde apunta el ratón
        float horizontalOffset = mouseWorldPosition.x - transform.position.x;
        if (Mathf.Abs(horizontalOffset) > HorizontalFacingDeadZone && player != null)
        {
            int mouseFacing = horizontalOffset > 0 ? 1 : -1;
            transform.localScale = new Vector3(mouseFacing, 1f, 1f);
        }
    }
}
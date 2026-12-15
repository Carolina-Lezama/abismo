using UnityEngine;

// Esta línea crea un menú en Unity al hacer clic derecho para generar nuevos ítems fácilmente
[CreateAssetMenu(fileName = "New Item", menuName = "Inventory/Item")]
public class ItemSO : ScriptableObject
{
    [Header("Identificación")]
    [Tooltip("ID único en código, ej: keycard_red, medkit_small")]
    public string id;

    [Tooltip("El nombre que leerá el jugador en el panel de detalles")]
    public string itemName;

    [Header("Visuales")]
    public Sprite icon;

    [TextArea(3, 5)] // Hace que la caja de texto en el Inspector sea más grande
    public string description;

    [Header("Reglas de Inventario")]
    public bool isStackable = false;

    [Tooltip("Solo aplica si isStackable es True")]
    public int maxStack = 1;

    [Tooltip("Si es falso, el botón de USAR se ocultará (Ej: Linterna, Llaves)")]
    public bool isConsumable = true;

    [Header("Efecto de uso")]
    [Tooltip("Cantidad de salud que restaura al jugador")]
    [Min(0)]
    public int healthRestoreAmount;
}
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlotUI : MonoBehaviour, IPointerClickHandler
{
    [Header("Referencias de UI")]
    public Image itemIcon;
    public Text itemAmountText;

    private ItemSO currentItem;
    private int currentAmount;
    private InventoryUI inventoryUI;

    private void Awake()
    {
        // Auto-asignación de hijos si no están vinculados en el Inspector
        if (itemIcon == null)
        {
            Transform iconTransform = transform.Find("ItemIcon");
            if (iconTransform != null) itemIcon = iconTransform.GetComponent<Image>();
        }

        if (itemAmountText == null)
        {
            Transform textTransform = transform.Find("ItemAmountText");
            if (textTransform != null) itemAmountText = textTransform.GetComponent<Text>();
        }
    }

    public void Setup(InventoryUI uiManager)
    {
        inventoryUI = uiManager;
    }

    public void SetSlot(ItemSO item, int amount)
    {
        currentItem = item;
        currentAmount = amount;

        if (item != null && amount > 0)
        {
            if (itemIcon != null)
            {
                itemIcon.sprite = item.icon;
                itemIcon.gameObject.SetActive(item.icon != null);
            }

            if (itemAmountText != null)
            {
                if (item.isStackable && amount > 1)
                {
                    itemAmountText.text = "x" + amount;
                    itemAmountText.gameObject.SetActive(true);
                }
                else
                {
                    itemAmountText.gameObject.SetActive(false);
                }
            }
        }
        else
        {
            ClearSlot();
        }
    }

    public void ClearSlot()
    {
        currentItem = null;
        currentAmount = 0;

        if (itemIcon != null) itemIcon.gameObject.SetActive(false);
        if (itemAmountText != null) itemAmountText.gameObject.SetActive(false);
    }

    // Al hacer clic sobre esta casilla
    public void OnPointerClick(PointerEventData eventData)
    {
        if (currentItem != null && inventoryUI != null)
        {
            inventoryUI.SelectSlot(currentItem);
        }
        else if (inventoryUI != null)
        {
            inventoryUI.ClearDetails();
        }
    }
}
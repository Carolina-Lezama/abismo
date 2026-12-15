using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance;

    [Header("Contenedores Principales")]
    public GameObject inventoryPanel;
    public Transform slotsGridContainer;

    [Header("Panel de Detalles")]
    public GameObject detailsPanel;
    public Text detailItemName;
    public Image detailItemIcon;
    public Text detailItemDesc;
    public Button detailUseButton;

    private List<InventorySlotUI> slotUIList = new List<InventorySlotUI>();
    private ItemSO selectedItem;
    private bool isOpen = false;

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

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
        }
    }

    private void Start()
    {
        AutoAssignReferences();

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += RefreshUI;
        }

        CloseInventory();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        inventoryPanel = null;
        slotsGridContainer = null;
        detailsPanel = null;
        detailItemName = null;
        detailItemIcon = null;
        detailItemDesc = null;
        detailUseButton = null;
        slotUIList.Clear();

        AutoAssignReferences();

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
            InventoryManager.Instance.OnInventoryChanged += RefreshUI;
        }

        CloseInventory();
    }

    private void AutoAssignReferences()
    {
        Canvas[] todosLosCanvas = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Canvas c in todosLosCanvas)
        {
            Transform[] hijos = c.GetComponentsInChildren<Transform>(true);

            foreach (Transform hijo in hijos)
            {
                if (inventoryPanel == null && hijo.name == "InventoryPanel") inventoryPanel = hijo.gameObject;
                if (slotsGridContainer == null && hijo.name == "SlotsGrid") slotsGridContainer = hijo;
                if (detailsPanel == null && hijo.name == "DetailsPanel") detailsPanel = hijo.gameObject;

                if (detailItemName == null && hijo.name == "Detail_ItemName") detailItemName = hijo.GetComponent<Text>();
                if (detailItemIcon == null && hijo.name == "Detail_ItemIcon") detailItemIcon = hijo.GetComponent<Image>();
                if (detailItemDesc == null && hijo.name == "Detail_ItemDesc") detailItemDesc = hijo.GetComponent<Text>();
                if (detailUseButton == null && hijo.name == "Detail_UseButton") detailUseButton = hijo.GetComponent<Button>();
            }
        }

        if (slotsGridContainer != null)
        {
            slotUIList.Clear();
            InventorySlotUI[] slots = slotsGridContainer.GetComponentsInChildren<InventorySlotUI>(true);
            foreach (var slot in slots)
            {
                slot.Setup(this);
                slotUIList.Add(slot);
            }
        }

        if (detailUseButton != null)
        {
            detailUseButton.onClick.RemoveAllListeners();
            detailUseButton.onClick.AddListener(UseSelectedItem);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I))
        {
            ToggleInventory();
        }
    }

    public void ToggleInventory()
    {
        if (isOpen)
        {
            CloseInventory();
        }
        else
        {
            OpenInventory();
        }
    }

    public void OpenInventory()
    {
        AutoAssignReferences();

        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(true);
            isOpen = true;
            Time.timeScale = 0f;
            RefreshUI();
            ClearDetails();
        }
    }

    public void CloseInventory()
    {
        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(false);
        }

        isOpen = false;
        Time.timeScale = 1f;
        ClearDetails();
    }

    public void RefreshUI()
    {
        if (InventoryManager.Instance == null || slotUIList.Count == 0) return;

        var logicalSlots = InventoryManager.Instance.slots;

        for (int i = 0; i < slotUIList.Count; i++)
        {
            if (i < logicalSlots.Count)
            {
                var slotData = logicalSlots[i];
                if (!slotData.IsEmpty)
                {
                    slotUIList[i].SetSlot(slotData.item, slotData.amount);
                }
                else
                {
                    slotUIList[i].ClearSlot();
                }
            }
            else
            {
                slotUIList[i].ClearSlot();
            }
        }
    }

    public void SelectSlot(ItemSO item)
    {
        selectedItem = item;

        if (selectedItem == null)
        {
            ClearDetails();
            return;
        }

        if (detailItemName != null) detailItemName.text = selectedItem.itemName;
        if (detailItemDesc != null) detailItemDesc.text = selectedItem.description;

        if (detailItemIcon != null)
        {
            detailItemIcon.sprite = selectedItem.icon;
            detailItemIcon.gameObject.SetActive(selectedItem.icon != null);
        }

        if (detailUseButton != null)
        {
            detailUseButton.gameObject.SetActive(selectedItem.isConsumable);
        }
    }

    public void ClearDetails()
    {
        selectedItem = null;

        if (detailItemName != null) detailItemName.text = "Selecciona un objeto";
        if (detailItemDesc != null) detailItemDesc.text = "";
        if (detailItemIcon != null) detailItemIcon.gameObject.SetActive(false);
        if (detailUseButton != null) detailUseButton.gameObject.SetActive(false);
    }

    private void UseSelectedItem()
    {
        if (selectedItem == null) return;
        if (!selectedItem.isConsumable) return;

        if (selectedItem.healthRestoreAmount <= 0)
        {
            Debug.LogWarning($"[InventoryUI] El ítem no tiene un efecto de uso configurado: {selectedItem.itemName}");
            return;
        }

        if (InventoryManager.Instance == null || !InventoryManager.Instance.HasItem(selectedItem))
        {
            ClearDetails();
            return;
        }

        Player player = FindAnyObjectByType<Player>();
        if (player == null)
        {
            Debug.LogWarning("[InventoryUI] No se encontró al jugador para aplicar el efecto del ítem.");
            return;
        }

        if (!player.Heal(selectedItem.healthRestoreAmount)) return;

        if (!InventoryManager.Instance.RemoveItem(selectedItem, 1))
        {
            Debug.LogError($"[InventoryUI] No se pudo consumir el ítem después de usarlo: {selectedItem.itemName}");
            return;
        }

        if (!InventoryManager.Instance.HasItem(selectedItem))
        {
            ClearDetails();
        }
    }

    public bool IsInventoryOpen()
    {
        return isOpen;
    }
}
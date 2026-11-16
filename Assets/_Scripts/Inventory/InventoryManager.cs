using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class InventorySlot
{
    public ItemSO item;
    public int amount;

    public InventorySlot()
    {
        item = null;
        amount = 0;
    }

    public InventorySlot(ItemSO newItem, int newAmount)
    {
        item = newItem;
        amount = newAmount;
    }

    public bool IsEmpty => item == null || amount <= 0;

    public void Clear()
    {
        item = null;
        amount = 0;
    }
}

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    [Header("Configuración del Inventario")]
    [Tooltip("Número total de casillas disponibles (debe coincidir con la cantidad en la UI)")]
    public int capacity = 12;

    [Header("Estado Lógico")]
    public List<InventorySlot> slots = new List<InventorySlot>();

    // Evento que notifica a la interfaz visual (InventoryUI) para refrescarse
    public event Action OnInventoryChanged;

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

        InitializeSlots();
    }

    private void InitializeSlots()
    {
        if (slots.Count < capacity)
        {
            int needed = capacity - slots.Count;
            for (int i = 0; i < needed; i++)
            {
                slots.Add(new InventorySlot());
            }
        }
    }

    /// <summary>
    /// Añade un objeto al inventario. Maneja apilamiento y casillas vacías.
    /// </summary>
    public bool AddItem(ItemSO itemToAdd, int amountToAdd = 1)
    {
        if (itemToAdd == null || amountToAdd <= 0) return false;

        if (itemToAdd.isStackable && itemToAdd.maxStack <= 0)
        {
            Debug.LogWarning($"[InventoryManager] El máximo de apilamiento no es válido para: {itemToAdd.itemName}");
            return false;
        }

        if (!CanFitItem(itemToAdd, amountToAdd))
        {
            Debug.LogWarning($"[InventoryManager] Inventario lleno. No cabe: {itemToAdd.itemName}");
            OnInventoryChanged?.Invoke();
            return false;
        }

        int remaining = amountToAdd;

        // 1. Si el ítem es apilable, buscamos si ya existe en alguna casilla con espacio disponible
        if (itemToAdd.isStackable)
        {
            foreach (InventorySlot slot in slots)
            {
                if (!slot.IsEmpty && slot.item.id == itemToAdd.id && slot.amount < itemToAdd.maxStack)
                {
                    int spaceInSlot = itemToAdd.maxStack - slot.amount;
                    int amountToSet = Mathf.Min(spaceInSlot, remaining);

                    slot.amount += amountToSet;
                    remaining -= amountToSet;

                    if (remaining <= 0) break;
                }
            }
        }

        // 2. Si todavía queda cantidad por guardar, buscamos la primera casilla vacía
        while (remaining > 0)
        {
            InventorySlot emptySlot = GetFirstEmptySlot();
            if (emptySlot == null)
            {
                Debug.LogWarning($"[InventoryManager] Inventario lleno. No cabe: {itemToAdd.itemName}");
                OnInventoryChanged?.Invoke();
                return false; // Inventario lleno
            }

            int amountForThisSlot = itemToAdd.isStackable ? Mathf.Min(remaining, itemToAdd.maxStack) : 1;
            emptySlot.item = itemToAdd;
            emptySlot.amount = amountForThisSlot;

            remaining -= amountForThisSlot;
        }

        // Notificamos a la interfaz visual para que se actualice
        OnInventoryChanged?.Invoke();
        return true;
    }

    private bool CanFitItem(ItemSO item, int amount)
    {
        long availableSpace = 0;

        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty)
            {
                availableSpace += item.isStackable ? item.maxStack : 1;
            }
            else if (item.isStackable && slot.item.id == item.id)
            {
                availableSpace += Mathf.Max(0, item.maxStack - slot.amount);
            }

            if (availableSpace >= amount) return true;
        }

        return false;
    }

    /// <summary>
    /// Remueve una cantidad específica de un ítem del inventario.
    /// </summary>
    public bool RemoveItem(ItemSO itemToRemove, int amountToRemove = 1)
    {
        if (itemToRemove == null || amountToRemove <= 0) return false;
        if (!HasItem(itemToRemove, amountToRemove)) return false;

        int remainingToRemove = amountToRemove;

        for (int i = slots.Count - 1; i >= 0; i--)
        {
            InventorySlot slot = slots[i];
            if (!slot.IsEmpty && slot.item.id == itemToRemove.id)
            {
                if (slot.amount > remainingToRemove)
                {
                    slot.amount -= remainingToRemove;
                    remainingToRemove = 0;
                    break;
                }
                else
                {
                    remainingToRemove -= slot.amount;
                    slot.Clear();
                }
            }
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Consulta si el jugador tiene un ítem por referencia de ScriptableObject.
    /// </summary>
    public bool HasItem(ItemSO itemToCheck, int requiredAmount = 1)
    {
        if (itemToCheck == null) return false;
        return HasItem(itemToCheck.id, requiredAmount);
    }

    /// <summary>
    /// Consulta si el jugador tiene un ítem por su ID de string (ej. "keycard_b3").
    /// </summary>
    public bool HasItem(string itemID, int requiredAmount = 1)
    {
        int totalCount = 0;
        foreach (InventorySlot slot in slots)
        {
            if (!slot.IsEmpty && slot.item.id == itemID)
            {
                totalCount += slot.amount;
                if (totalCount >= requiredAmount) return true;
            }
        }
        return totalCount >= requiredAmount;
    }

    private InventorySlot GetFirstEmptySlot()
    {
        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty) return slot;
        }
        return null;
    }
}
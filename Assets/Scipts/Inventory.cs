using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Inventory : MonoBehaviour
{
    [SerializeField] private int maxSlots = 6;
    [SerializeField] private float dropDistance = 1.2f;

    [Header("UI (optional)")]
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageDuration = 2f;

    private readonly List<ItemPickup> items = new List<ItemPickup>();
    private float messageTimer;

    public int SelectedIndex { get; private set; }
    public ItemPickup SelectedItem => SelectedIndex < items.Count ? items[SelectedIndex] : null;
    public IReadOnlyList<ItemPickup> Items => items;
    public event Action Changed;

    private void Start()
    {
        if (messageText != null) messageText.text = "";
        RefreshUI();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            // Number keys select slots.
            for (int i = 0; i < Mathf.Min(maxSlots, 9); i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) Select(i);

            if (kb.qKey.wasPressedThisFrame) DropSelected();
        }

        // Scroll wheel cycles slots.
        if (Mouse.current != null && items.Count > 0)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (scroll > 0f) Select((SelectedIndex - 1 + items.Count) % items.Count);
            else if (scroll < 0f) Select((SelectedIndex + 1) % items.Count);
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && messageText != null) messageText.text = "";
        }
    }

    // ---- Public API -----------------------------------------------------------

    public bool TryAdd(ItemPickup item)
    {
        if (items.Count >= maxSlots)
        {
            ShowMessage("Inventory full!");
            return false;
        }

        items.Add(item);
        item.gameObject.SetActive(false);
        ShowMessage($"Picked up {item.ItemName}");
        RefreshUI();
        return true;
    }


    public bool Has(string itemName) => items.Exists(i => i.ItemName == itemName);

    public bool Remove(string itemName)
    {
        int index = items.FindIndex(i => i.ItemName == itemName);
        if (index < 0) return false;

        ItemPickup item = items[index];
        items.RemoveAt(index);
        Destroy(item.gameObject);
        ClampSelection();
        RefreshUI();
        return true;
    }

    public void Select(int index)
    {
        if (index < 0 || index >= maxSlots) return;
        SelectedIndex = index;
        RefreshUI();
    }

    public void DropSelected()
    {
        ItemPickup item = SelectedItem;
        if (item == null) return;

        items.RemoveAt(SelectedIndex);
        ClampSelection();

        // Place it in front of the player, but not inside a wall...
        Vector3 origin = transform.position + Vector3.up;
        Vector3 dir = transform.forward;
        float dist = dropDistance;
        if (Physics.Raycast(origin, dir, out RaycastHit wallHit, dropDistance + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            dist = Mathf.Max(0f, wallHit.distance - 0.3f);
        Vector3 pos = origin + dir * dist;

        // ...and on the floor.
        if (Physics.Raycast(pos, Vector3.down, out RaycastHit groundHit, 5f, ~0, QueryTriggerInteraction.Ignore))
            pos = groundHit.point + Vector3.up * item.DropHeight;

        item.transform.position = pos;
        item.gameObject.SetActive(true);
        item.OnDropped();

        ShowMessage($"Dropped {item.ItemName}");
        RefreshUI();
    }

    public void ShowMessage(string message)
    {
        if (messageText == null) { Debug.Log(message); return; }
        messageText.text = message;
        messageTimer = messageDuration;
    }

    // ---- Internals --------------------------------------------------------------

    private void ClampSelection()
    {
        SelectedIndex = Mathf.Clamp(SelectedIndex, 0, Mathf.Max(0, items.Count - 1));
    }

    private void RefreshUI()
    {
        Changed?.Invoke();
        if (inventoryText == null) return;

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < maxSlots; i++)
        {
            string name = i < items.Count ? items[i].ItemName : "-";
            sb.AppendLine(i == SelectedIndex ? $"> {i + 1}: {name}" : $"  {i + 1}: {name}");
        }
        inventoryText.text = sb.ToString();
    }
}

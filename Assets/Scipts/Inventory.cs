using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class Inventory : MonoBehaviour
{
    public const int SlotCount = 4;

    [SerializeField] private float dropDistance = 1.2f;

    [Header("UI (optional)")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageDuration = 2f;

    private readonly ItemPickup[] slots = new ItemPickup[SlotCount];
    private float messageTimer;

    public int SelectedIndex { get; private set; }
    public ItemPickup SelectedItem => slots[SelectedIndex];
    public event Action Changed;

    public ItemPickup GetSlot(int index) => index >= 0 && index < SlotCount ? slots[index] : null;

    private void Start()
    {
        if (messageText != null) messageText.text = "";
        Changed?.Invoke();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            for (int i = 0; i < SlotCount; i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) Select(i);

            if (kb.qKey.wasPressedThisFrame) DropSelected();
        }

        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (scroll < 0f) Select((SelectedIndex + 1) % SlotCount);
            else if (scroll > 0f) Select((SelectedIndex - 1 + SlotCount) % SlotCount);
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && messageText != null) messageText.text = "";
        }
    }

    public bool TryAdd(ItemPickup item)
    {
        int index = slots[SelectedIndex] == null ? SelectedIndex : Array.IndexOf(slots, null);
        if (index < 0)
        {
            ShowMessage("Inventory full!");
            return false;
        }

        slots[index] = item;
        item.gameObject.SetActive(false);
        ShowMessage($"Picked up {item.ItemName}");
        Changed?.Invoke();
        return true;
    }

    public bool Has(string itemName) => FindIndex(itemName) >= 0;

    public bool Remove(string itemName)
    {
        int index = FindIndex(itemName);
        if (index < 0) return false;

        Destroy(slots[index].gameObject);
        slots[index] = null;
        Changed?.Invoke();
        return true;
    }

    public void Select(int index)
    {
        if (index < 0 || index >= SlotCount || index == SelectedIndex) return;
        SelectedIndex = index;
        Changed?.Invoke();
    }

    public void DropSelected()
    {
        ItemPickup item = SelectedItem;
        if (item == null) return;

        slots[SelectedIndex] = null;

        Vector3 origin = transform.position + Vector3.up;
        Vector3 dir = transform.forward;
        float dist = dropDistance;
        if (Physics.Raycast(origin, dir, out RaycastHit wallHit, dropDistance + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            dist = Mathf.Max(0f, wallHit.distance - 0.3f);
        Vector3 pos = origin + dir * dist;

        if (Physics.Raycast(pos, Vector3.down, out RaycastHit groundHit, 5f, ~0, QueryTriggerInteraction.Ignore))
            pos = groundHit.point + Vector3.up * item.DropHeight;

        item.transform.position = pos;
        item.gameObject.SetActive(true);

        ShowMessage($"Dropped {item.ItemName}");
        Changed?.Invoke();
    }

    public void ShowMessage(string message)
    {
        if (messageText == null) { Debug.Log(message); return; }
        messageText.text = message;
        messageTimer = messageDuration;
    }

    private int FindIndex(string itemName)
    {
        for (int i = 0; i < SlotCount; i++)
            if (slots[i] != null && slots[i].ItemName == itemName) return i;
        return -1;
    }
}

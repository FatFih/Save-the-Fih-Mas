using UnityEngine;
using UnityEngine.Events;

public class Door : MonoBehaviour, IInteractable
{
    [SerializeField] private Animator animator;
    [SerializeField] private string openStateName = "";

    [SerializeField] private string requiredItem = "Red Key";
    [SerializeField] private bool consumeItem = false;
    [SerializeField] private string openPrompt = "Press E to open the door";
    [SerializeField] private string lockedPrompt = "Locked";
    [SerializeField] private string lockedMessage = "It's locked. I need a key.";

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openSound;

    public UnityEvent onOpened;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.enabled = false;
    }

    public string GetPrompt(Inventory inventory)
    {
        if (IsOpen) return "";
        return HasKey(inventory) ? openPrompt : lockedPrompt;
    }

    public void Interact(Inventory inventory)
    {
        if (IsOpen) return;

        if (!HasKey(inventory))
        {
            if (inventory != null) inventory.ShowMessage(lockedMessage);
            return;
        }

        if (consumeItem) inventory.Remove(requiredItem);
        Open();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

        if (animator != null)
        {
            animator.enabled = true;
            if (!string.IsNullOrEmpty(openStateName)) animator.Play(openStateName, 0, 0f);
        }

        if (audioSource != null && openSound != null) audioSource.PlayOneShot(openSound);
        onOpened?.Invoke();
    }

    private bool HasKey(Inventory inventory) =>
        string.IsNullOrEmpty(requiredItem) || (inventory != null && inventory.Has(requiredItem));
}

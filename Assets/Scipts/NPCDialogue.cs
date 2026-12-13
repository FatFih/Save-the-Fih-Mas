using UnityEngine;
using UnityEngine.Events;

public class NPCDialogue : MonoBehaviour, IInteractable
{
    [SerializeField] private string characterName = "Stranger";
    [SerializeField, TextArea(3, 10)] private string[] lines = { "Hello there." };
    [SerializeField] private string promptFormat = "Press E to talk to {0}";
    [SerializeField] private bool onlyOnce = false;
    [SerializeField] private float charactersPerSecond = -1f;
    [SerializeField] private AudioClip voiceBlip;
    [SerializeField] private UnityEvent onDialogueStarted;
    [SerializeField] private UnityEvent onDialogueFinished;

    [Header("Wants An Item (optional)")]
    [SerializeField] private string requiredItem = "";
    [SerializeField] private bool takeItem = true;
    [SerializeField, TextArea(3, 10)] private string[] linesWithoutItem = { "Come back when you have what I need." };
    [SerializeField, TextArea(3, 10)] private string[] linesWhenGiven = { "Thank you! Here, take this." };
    [SerializeField] private UnityEvent onItemGiven;

    public bool HasTalked { get; private set; }
    public bool ItemGiven { get; private set; }

    private bool WantsItem => !string.IsNullOrEmpty(requiredItem) && !ItemGiven;

    public string GetPrompt(Inventory inventory)
    {
        if (onlyOnce && HasTalked) return "";
        return string.Format(promptFormat, characterName);
    }

    public void Interact(Inventory inventory)
    {
        if (onlyOnce && HasTalked) return;

        if (DialogueUI.Instance == null)
        {
            Debug.LogWarning("NPCDialogue: no DialogueUI in the scene. Add the DialogueUI script to your Canvas.", this);
            return;
        }

        if (WantsItem)
        {
            if (inventory != null && inventory.Has(requiredItem))
            {
                if (takeItem) inventory.Remove(requiredItem);
                ItemGiven = true;
                Play(linesWhenGiven, GaveItem);
            }
            else
            {
                Play(linesWithoutItem, null);
            }
            return;
        }

        Play(lines, Finished);
    }

    private void Play(string[] dialogue, System.Action finished)
    {
        if (dialogue == null || dialogue.Length == 0)
        {
            finished?.Invoke();
            return;
        }

        onDialogueStarted?.Invoke();
        DialogueUI.Instance.Show(characterName, dialogue, charactersPerSecond, voiceBlip, finished);
    }

    private void Finished()
    {
        bool first = !HasTalked;
        HasTalked = true;
        if (first) onDialogueFinished?.Invoke();
    }

    private void GaveItem()
    {
        HasTalked = true;
        onItemGiven?.Invoke();
    }
}

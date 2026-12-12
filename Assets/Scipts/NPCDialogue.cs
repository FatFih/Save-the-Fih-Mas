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

    public bool HasTalked { get; private set; }

    public string GetPrompt(Inventory inventory)
    {
        if (onlyOnce && HasTalked) return "";
        return string.Format(promptFormat, characterName);
    }

    public void Interact(Inventory inventory)
    {
        if (onlyOnce && HasTalked) return;
        if (lines == null || lines.Length == 0) return;

        if (DialogueUI.Instance == null)
        {
            Debug.LogWarning("NPCDialogue: no DialogueUI in the scene. Add the DialogueUI script to your Canvas.", this);
            return;
        }

        onDialogueStarted?.Invoke();
        DialogueUI.Instance.Show(characterName, lines, charactersPerSecond, voiceBlip, Finished);
    }

    private void Finished()
    {
        HasTalked = true;
        onDialogueFinished?.Invoke();
    }
}

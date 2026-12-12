using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class ItemInteractor : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Inventory inventory;
    [SerializeField] private float reach = 2.5f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private bool debugMode = false;

    public IInteractable Target { get; private set; }
    public string Prompt { get; private set; } = "";

    private float nextDebugTime;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (inventory == null) inventory = GetComponent<Inventory>();

        if (debugMode)
        {
            Debug.Log($"[ItemInteractor] Camera: {(playerCamera != null ? playerCamera.name : "NONE")}, Inventory: {(inventory != null ? "found" : "NONE")}, Prompt Text: {(promptText != null ? promptText.name : "NONE")}", this);
        }
    }

    private void Update()
    {
        Target = PauseMenu.IsPaused || DialogueUI.IsOpen ? null : FindTarget();

        if (Target != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Target.Interact(inventory);
            Target = FindTarget();
        }

        string prompt = Target != null ? Target.GetPrompt(inventory) : "";
        Prompt = prompt ?? "";
        if (promptText != null)
        {
            promptText.text = prompt;
            promptText.enabled = !string.IsNullOrEmpty(prompt);
        }
    }

    private IInteractable FindTarget()
    {
        if (playerCamera == null) return null;

        Transform cam = playerCamera.transform;
        bool didHit = Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, reach, hitMask, QueryTriggerInteraction.Collide);

        if (debugMode)
        {
            Debug.DrawRay(cam.position, cam.forward * reach, didHit ? Color.green : Color.red);
            if (Time.unscaledTime >= nextDebugTime)
            {
                nextDebugTime = Time.unscaledTime + 0.5f;
                string paused = PauseMenu.IsPaused ? " (GAME IS PAUSED)" : "";
                Debug.Log(didHit
                    ? $"[ItemInteractor] Looking at '{hit.collider.name}' at {hit.distance:F2}m, interactable: {(hit.collider.GetComponentInParent<IInteractable>() != null ? "YES" : "no")}{paused}"
                    : $"[ItemInteractor] Ray hits nothing within {reach}m{paused}", hit.collider);
            }
        }

        if (!didHit) return null;

        IInteractable target = hit.collider.GetComponentInParent<IInteractable>();
        if (target is Behaviour b && !b.isActiveAndEnabled) return null;
        return target;
    }

    private void OnDisable()
    {
        Target = null;
        Prompt = "";
        if (promptText != null) promptText.enabled = false;
    }
}

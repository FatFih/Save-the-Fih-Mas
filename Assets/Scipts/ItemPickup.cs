using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ItemPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private string itemName = "Red Key";
    [SerializeField] private Sprite icon;
    [SerializeField] private float dropHeight = 0.5f;

    [Header("Look")]
    [SerializeField] private bool bob = true;
    [SerializeField] private float bobHeight = 0.1f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private bool billboard = false;

    public string ItemName => itemName;
    public Sprite Icon => icon;
    public float DropHeight => dropHeight;

    private Vector3 basePosition;

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnEnable() => basePosition = transform.position;

    public string GetPrompt(Inventory inventory) => $"Press E to pick up {itemName}";

    public void Interact(Inventory inventory)
    {
        if (inventory != null) inventory.TryAdd(this);
    }

    private void Update()
    {
        if (bob)
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);

        if (billboard && Camera.main != null)
        {
            Vector3 toCam = Camera.main.transform.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(-toCam);
        }
    }
}
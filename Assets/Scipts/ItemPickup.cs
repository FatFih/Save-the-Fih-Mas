using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ItemPickup : MonoBehaviour
{
    [SerializeField] private string itemName = "Red Key";
    [Tooltip("How high above the floor the item sits when dropped.")]
    [SerializeField] private float dropHeight = 0.5f;

    [Header("Look (optional)")]
    [SerializeField] private bool bob = true;
    [SerializeField] private float bobHeight = 0.1f;
    [SerializeField] private float bobSpeed = 3f;
    [Tooltip("Always face the camera. Use this for 2D sprite items, like Doom.")]
    [SerializeField] private bool billboard = false;

    public string ItemName => itemName;
    public float DropHeight => dropHeight;

    private Vector3 basePosition;
    private float canPickUpAfter;

    // Called when you add the component in the editor: make the collider a trigger.
    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnEnable() => basePosition = transform.position;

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

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < canPickUpAfter) return;

        Inventory inventory = other.GetComponentInParent<Inventory>();
        if (inventory != null) inventory.TryAdd(this);
    }

    /// <summary>Called by the Inventory right after the item is dropped.</summary>
    public void OnDropped() => canPickUpAfter = Time.time + 1f;
}

public interface IInteractable
{
    string GetPrompt(Inventory inventory);
    void Interact(Inventory inventory);
}

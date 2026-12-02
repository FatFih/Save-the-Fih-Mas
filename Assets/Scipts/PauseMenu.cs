using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private DoomPlayerController player;
    [SerializeField] private Behaviour[] disableWhilePaused;

    public static bool IsPaused { get; private set; }

    private Inventory inventory;

    private void Awake()
    {
        if (player == null) player = FindAnyObjectByType<DoomPlayerController>();
        if (player != null) inventory = player.GetComponent<Inventory>();

        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);

        SetPaused(false);
    }

    private void Update()
    {
        bool escPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool startPressed = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;

        if (escPressed || startPressed)
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    public void Pause() => SetPaused(true);

    public void Resume() => SetPaused(false);

    public void Restart()
    {
        SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
        SetPaused(false);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(paused);

        if (player != null)
        {
            player.canMove = !paused;
            player.SetCursorLocked(!paused);
        }
        else
        {
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        if (inventory != null) inventory.enabled = !paused;

        if (disableWhilePaused != null)
            foreach (Behaviour b in disableWhilePaused)
                if (b != null) b.enabled = !paused;
    }

    private void OnDestroy()
    {
        if (IsPaused)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
        }
    }
}

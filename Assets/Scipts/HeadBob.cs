using UnityEngine;
using UnityEngine.UI;

public class HeadBob : MonoBehaviour
{
    [Header("Master Control")]
    [Tooltip("0 = off, 1 = normal, 2 = extra wobbly.")]
    [Range(0f, 2f)] public float intensity = 1f;
    [Tooltip("Optional UI slider in your settings/pause menu.")]
    [SerializeField] private Slider settingsSlider;
    [Tooltip("Remember the intensity between play sessions.")]
    [SerializeField] private bool saveSetting = true;

    [Header("Bob")]
    [Tooltip("Up/down bounce in metres.")]
    [Range(0f, 0.3f)] public float bobHeight = 0.08f;
    [Tooltip("Left/right sway in metres.")]
    [Range(0f, 0.3f)] public float swayWidth = 0.05f;
    [Tooltip("Metres walked per footstep. Lower = faster bobbing.")]
    public float stepLength = 1.6f;

    [Header("Wobble")]
    [Tooltip("Side-to-side camera roll in degrees.")]
    [Range(0f, 10f)] public float rollAmount = 1.5f;
    [Tooltip("Small nod down on each step, in degrees.")]
    [Range(0f, 10f)] public float nodAmount = 0.8f;
    [Tooltip("Lean into strafes, in degrees.")]
    [Range(0f, 10f)] public float strafeTilt = 2f;

    [Header("Smoothing")]
    [Tooltip("How fast the bob fades in/out when starting/stopping.")]
    public float blendSpeed = 8f;

    private const string PrefsKey = "HeadBobIntensity";

    private CharacterController body;
    private DoomPlayerController player;
    private Vector3 startLocalPos;
    private float phase;
    private float blend;
    private float currentTilt;

    private void Awake()
    {
        body = GetComponentInParent<CharacterController>();
        player = GetComponentInParent<DoomPlayerController>();
        startLocalPos = transform.localPosition;

        if (saveSetting && PlayerPrefs.HasKey(PrefsKey))
            intensity = PlayerPrefs.GetFloat(PrefsKey);

        if (settingsSlider != null)
        {
            settingsSlider.minValue = 0f;
            settingsSlider.maxValue = 2f;
            settingsSlider.SetValueWithoutNotify(intensity);
            settingsSlider.onValueChanged.AddListener(SetIntensity);
        }
    }

    public void SetIntensity(float value)
    {
        intensity = Mathf.Clamp(value, 0f, 2f);
        if (saveSetting)
        {
            PlayerPrefs.SetFloat(PrefsKey, intensity);
            PlayerPrefs.Save();
        }
    }

    private void LateUpdate()
    {
        if (body == null) return;
        float dt = Time.deltaTime;

        Vector3 velocity = body.velocity;
        velocity.y = 0f;
        float speed = velocity.magnitude;
        float maxSpeed = player != null ? player.moveSpeed * player.runMultiplier : 10f;

        // Fade the effect in when moving on the ground, out when stopped/airborne.
        float targetBlend = body.isGrounded ? Mathf.Clamp01(speed / Mathf.Max(0.01f, player != null ? player.moveSpeed : 7f)) : 0f;
        blend = Mathf.Lerp(blend, targetBlend, dt * blendSpeed);

        // Each half cycle (PI) = one footstep.
        phase = Mathf.Repeat(phase + speed / Mathf.Max(0.1f, stepLength) * Mathf.PI * dt, Mathf.PI * 2f);

        float amount = blend * intensity;
        float step = Mathf.Abs(Mathf.Sin(phase)); // 0 at foot strike, 1 mid-stride
        float side = Mathf.Sin(phase);            // -1..1, left/right

        // Position: bounce + sway.
        Vector3 offset = new Vector3(side * swayWidth, (step - 1f) * bobHeight, 0f) * amount;
        transform.localPosition = startLocalPos + offset;

        // Strafe lean (uses sideways speed relative to where the player faces).
        float sideways = body.transform.InverseTransformDirection(velocity).x;
        float targetTilt = -sideways / Mathf.Max(0.01f, maxSpeed) * strafeTilt * intensity;
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, dt * blendSpeed);

        // Rotation: player's look pitch + nod + roll wobble + strafe lean.
        float pitch = player != null ? player.Pitch : 0f;
        float nod = (1f - step) * nodAmount * amount;
        float roll = side * rollAmount * amount + currentTilt;
        transform.localRotation = Quaternion.Euler(pitch + nod, 0f, roll);
    }

    private void OnDestroy()
    {
        if (settingsSlider != null) settingsSlider.onValueChanged.RemoveListener(SetIntensity);
    }
}

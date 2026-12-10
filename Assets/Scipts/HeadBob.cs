using UnityEngine;
using UnityEngine.UI;

public class HeadBob : MonoBehaviour
{
    [Header("Master Control")]
    [Range(0f, 2f)] public float intensity = 1f;
    [SerializeField] private Slider settingsSlider;
    [SerializeField] private bool saveSetting = true;

    [Header("Walking")]
    public float stepLength = 1.4f;
    [Range(0f, 0.2f)] public float bobHeight = 0.045f;
    [Range(0f, 0.2f)] public float swayWidth = 0.025f;
    [Range(0f, 0.1f)] public float footstepImpact = 0.015f;
    [Range(0f, 5f)] public float rollAmount = 0.8f;
    [Range(0f, 5f)] public float footstepNod = 0.6f;
    [Range(1f, 3f)] public float runMultiplier = 1.5f;

    [Header("Idle Breathing")]
    [Range(0f, 0.05f)] public float breathingAmount = 0.006f;
    [Range(0.1f, 5f)] public float breathingSpeed = 1.3f;

    [Header("Handheld Noise")]
    [Range(0f, 2f)] public float noiseAmount = 0.25f;
    [Range(0.05f, 3f)] public float noiseSpeed = 0.4f;

    [Header("Leaning")]
    [Range(0f, 10f)] public float strafeTilt = 1.5f;
    [Range(0f, 10f)] public float turnTilt = 1.2f;

    [Header("Landing")]
    [Range(0f, 0.1f)] public float landingDip = 0.02f;
    [Range(10f, 300f)] public float landingStiffness = 120f;
    [Range(1f, 30f)] public float landingDamping = 12f;

    [Header("Smoothing")]
    public float blendSpeed = 6f;
    public float tiltSmoothing = 6f;

    private const string PrefsKey = "HeadBobIntensity";

    private CharacterController body;
    private DoomPlayerController player;
    private Vector3 startLocalPos;

    private float phase;
    private float breathPhase;
    private float blend;
    private float strafeLean;
    private float turnLean;
    private float lastYaw;
    private bool wasGrounded = true;
    private float airVerticalSpeed;
    private float landingOffset;
    private float landingVelocity;
    private float noiseSeed;

    private void Awake()
    {
        body = GetComponentInParent<CharacterController>();
        player = GetComponentInParent<DoomPlayerController>();
        startLocalPos = transform.localPosition;
        noiseSeed = Random.Range(0f, 1000f);
        if (body != null) lastYaw = body.transform.eulerAngles.y;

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
        if (dt <= 0f) return;

        Vector3 velocity = body.velocity;
        Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
        float speed = flat.magnitude;
        bool grounded = body.isGrounded;

        float walkSpeed = player != null ? Mathf.Max(0.01f, player.moveSpeed) : 4f;
        float runSpeed = player != null ? walkSpeed * player.runMultiplier : walkSpeed * 1.6f;
        float runFactor = Mathf.Clamp01((speed - walkSpeed) / Mathf.Max(0.01f, runSpeed - walkSpeed));

        float targetBlend = grounded ? Mathf.Clamp01(speed / walkSpeed) : 0f;
        blend = Mathf.Lerp(blend, targetBlend, 1f - Mathf.Exp(-blendSpeed * dt));

        phase = Mathf.Repeat(phase + speed / Mathf.Max(0.1f, stepLength) * Mathf.PI * dt, Mathf.PI * 2f);
        float amount = blend * intensity * Mathf.Lerp(1f, runMultiplier, runFactor);

        float vertical = -Mathf.Cos(phase * 2f);
        float impact = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(phase * 2f)), 8f);
        float lateral = Mathf.Sin(phase);

        float bobY = (vertical * bobHeight * 0.5f - impact * footstepImpact) * amount;
        float bobX = lateral * swayWidth * amount;
        float stepRoll = lateral * rollAmount * amount;
        float stepNod = impact * footstepNod * amount;

        breathPhase = Mathf.Repeat(breathPhase + breathingSpeed * dt, Mathf.PI * 2f);
        float idle = (1f - blend) * intensity;
        float breathY = Mathf.Sin(breathPhase) * breathingAmount * idle;
        float breathPitch = Mathf.Sin(breathPhase - 0.6f) * breathingAmount * 40f * idle;

        float t = Time.time * noiseSpeed;
        float noiseScale = noiseAmount * intensity * (1f + blend * 0.5f);
        float noisePitch = (Mathf.PerlinNoise(noiseSeed, t) - 0.5f) * 2f * noiseScale;
        float noiseYaw = (Mathf.PerlinNoise(noiseSeed + 31.7f, t) - 0.5f) * 2f * noiseScale;
        float noiseRoll = (Mathf.PerlinNoise(noiseSeed + 63.1f, t) - 0.5f) * 2f * noiseScale * 0.5f;

        float lean = 1f - Mathf.Exp(-tiltSmoothing * dt);
        float sideways = body.transform.InverseTransformDirection(flat).x;
        strafeLean = Mathf.Lerp(strafeLean, -sideways / Mathf.Max(0.01f, runSpeed) * strafeTilt * intensity, lean);

        float yaw = body.transform.eulerAngles.y;
        float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
        lastYaw = yaw;
        turnLean = Mathf.Lerp(turnLean, -Mathf.Clamp(yawRate / 180f, -1f, 1f) * turnTilt * intensity, lean);

        if (!grounded) airVerticalSpeed = velocity.y;
        if (grounded && !wasGrounded && airVerticalSpeed < -3f)
            landingVelocity -= Mathf.Min(-airVerticalSpeed * landingDip * 10f, 3f) * intensity;
        wasGrounded = grounded;

        landingVelocity += (-landingOffset * landingStiffness - landingVelocity * landingDamping) * dt;
        landingOffset += landingVelocity * dt;

        transform.localPosition = startLocalPos + new Vector3(bobX, bobY + breathY + landingOffset, 0f);

        float pitch = player != null ? player.Pitch : 0f;
        transform.localRotation = Quaternion.Euler(
            pitch + stepNod + breathPitch + noisePitch,
            noiseYaw,
            stepRoll + strafeLean + turnLean + noiseRoll);
    }

    private void OnDestroy()
    {
        if (settingsSlider != null) settingsSlider.onValueChanged.RemoveListener(SetIntensity);
    }
}

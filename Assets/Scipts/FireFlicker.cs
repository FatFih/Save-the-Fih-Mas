using UnityEngine;

public class FireFlicker : MonoBehaviour
{
    [Header("Light")]
    [SerializeField] private Light fireLight;
    [SerializeField] private float baseIntensity = 3f;
    [SerializeField, Range(0f, 1f)] private float flickerAmount = 0.35f;
    [SerializeField] private float flickerSpeed = 6f;
    [SerializeField] private float lightJitter = 0.03f;

    [Header("Glow (Emission)")]
    [SerializeField] private Renderer fireRenderer;
    [SerializeField] private int materialIndex = 0;
    [SerializeField] private Color emissionColor = new Color(1f, 0.55f, 0.2f);
    [SerializeField] private float emissionIntensity = 3f;

    [Header("Flame Wobble")]
    [SerializeField] private Transform flameMesh;
    [SerializeField, Range(0f, 0.5f)] private float flameWobble = 0.08f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Material fireMaterial;
    private Vector3 lightBasePos;
    private Vector3 flameBaseScale;
    private float seed;

    private void Awake()
    {
        if (fireLight == null) fireLight = GetComponentInChildren<Light>();
        if (fireLight != null) lightBasePos = fireLight.transform.localPosition;

        if (fireRenderer != null)
        {
            Material[] mats = fireRenderer.materials;
            if (materialIndex >= 0 && materialIndex < mats.Length)
            {
                fireMaterial = mats[materialIndex];
                fireMaterial.EnableKeyword("_EMISSION");
                fireMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }

        if (flameMesh != null) flameBaseScale = flameMesh.localScale;
        seed = Random.Range(0f, 1000f);
    }

    private void Update()
    {
        float t = Time.time * flickerSpeed;
        float slow = Mathf.PerlinNoise(seed, t);
        float fast = Mathf.PerlinNoise(seed + 10f, t * 2.3f);
        float noise = slow * 0.7f + fast * 0.3f;
        float flicker = 1f + (noise - 0.5f) * 2f * flickerAmount;

        if (fireLight != null)
        {
            fireLight.intensity = baseIntensity * flicker;
            Vector3 jitter = new Vector3(
                Mathf.PerlinNoise(seed + 20f, t) - 0.5f,
                Mathf.PerlinNoise(seed + 30f, t) - 0.5f,
                Mathf.PerlinNoise(seed + 40f, t) - 0.5f) * (lightJitter * 2f);
            fireLight.transform.localPosition = lightBasePos + jitter;
        }

        if (fireMaterial != null)
            fireMaterial.SetColor(EmissionColorId, emissionColor * (emissionIntensity * flicker));

        if (flameMesh != null)
        {
            flameMesh.localScale = Vector3.Scale(flameBaseScale, new Vector3(
                1f + (fast - 0.5f) * flameWobble,
                1f + (slow - 0.5f) * flameWobble * 2f,
                1f + (fast - 0.5f) * flameWobble));
        }
    }

    private void OnDestroy()
    {
        if (fireMaterial != null) Destroy(fireMaterial);
    }
}

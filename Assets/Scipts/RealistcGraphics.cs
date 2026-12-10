using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class RealisticGraphics : MonoBehaviour
{
    [Header("Master")]
    [SerializeField] private bool realisticOn = true;
    [SerializeField] private Toggle settingsToggle;
    [SerializeField] private bool saveSetting = true;
    [SerializeField] private Camera targetCamera;

    [Header("Tonemapping & Colour")]
    [SerializeField] private TonemappingMode tonemapping = TonemappingMode.ACES;
    [SerializeField, Range(-2f, 2f)] private float exposure = 0.3f;
    [SerializeField, Range(-50f, 50f)] private float contrast = 15f;
    [SerializeField, Range(-50f, 50f)] private float saturation = -10f;
    [SerializeField, Range(-50f, 50f)] private float temperature = 5f;

    [Header("Bloom")]
    [SerializeField, Range(0f, 3f)] private float bloomIntensity = 0.6f;
    [SerializeField, Range(0f, 2f)] private float bloomThreshold = 0.9f;
    [SerializeField, Range(0f, 1f)] private float bloomScatter = 0.7f;

    [Header("Lens")]
    [SerializeField, Range(0f, 1f)] private float vignette = 0.3f;
    [SerializeField, Range(0f, 1f)] private float filmGrain = 0.15f;
    [SerializeField, Range(0f, 1f)] private float chromaticAberration = 0.05f;

    [Header("Depth of Field (Auto Focus)")]
    [SerializeField] private bool useDepthOfField = true;
    [SerializeField, Range(10f, 100f)] private float focalLength = 35f;
    [SerializeField, Range(1f, 32f)] private float aperture = 8f;
    [SerializeField, Range(0.5f, 20f)] private float focusSpeed = 4f;
    [SerializeField] private float minFocusDistance = 0.3f;
    [SerializeField] private float maxFocusDistance = 20f;
    [SerializeField] private LayerMask focusMask = ~0;

    [Header("Fog")]
    [SerializeField] private bool useFog = true;
    [SerializeField] private Color fogColor = new Color(0.12f, 0.12f, 0.13f);
    [SerializeField, Range(0f, 0.2f)] private float fogDensity = 0.03f;

    [Header("Anti-Aliasing")]
    [SerializeField] private AntialiasingMode antiAliasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

    private const string PrefsKey = "RealisticGraphics";

    private Volume volume;
    private VolumeProfile profile;
    private Tonemapping tonemap;
    private ColorAdjustments colorAdjustments;
    private WhiteBalance whiteBalance;
    private Bloom bloom;
    private Vignette vignetteFx;
    private FilmGrain grain;
    private ChromaticAberration chroma;
    private DepthOfField dof;
    private float currentFocus = 5f;

    private bool savedFog;
    private Color savedFogColor;
    private float savedFogDensity;
    private FogMode savedFogMode;
    private AntialiasingMode savedAA;
    private UniversalAdditionalCameraData cameraData;

    public bool IsOn => realisticOn;

    private void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera != null)
        {
            cameraData = targetCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            savedAA = cameraData.antialiasing;
        }

        savedFog = RenderSettings.fog;
        savedFogColor = RenderSettings.fogColor;
        savedFogDensity = RenderSettings.fogDensity;
        savedFogMode = RenderSettings.fogMode;

        BuildVolume();

        if (saveSetting && PlayerPrefs.HasKey(PrefsKey))
            realisticOn = PlayerPrefs.GetInt(PrefsKey) == 1;

        if (settingsToggle != null)
        {
            settingsToggle.SetIsOnWithoutNotify(realisticOn);
            settingsToggle.onValueChanged.AddListener(SetRealistic);
        }

        Apply();
    }

    private void OnValidate()
    {
        if (Application.isPlaying && profile != null) Apply();
    }

    private void Update()
    {
        if (!realisticOn || !useDepthOfField || dof == null || targetCamera == null) return;

        Transform cam = targetCamera.transform;
        float target = maxFocusDistance;
        if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, maxFocusDistance, focusMask, QueryTriggerInteraction.Ignore))
            target = Mathf.Max(minFocusDistance, hit.distance);

        float t = 1f - Mathf.Exp(-focusSpeed * Time.unscaledDeltaTime);
        currentFocus = Mathf.Lerp(currentFocus, target, t);
        dof.focusDistance.Override(currentFocus);
    }

    public void SetRealistic(bool on)
    {
        realisticOn = on;
        if (saveSetting)
        {
            PlayerPrefs.SetInt(PrefsKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }
        Apply();
    }

    public void ToggleRealistic() => SetRealistic(!realisticOn);

    private void BuildVolume()
    {
        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;

        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "Realistic Graphics (Runtime)";
        volume.sharedProfile = profile;

        tonemap = profile.Add<Tonemapping>(true);
        colorAdjustments = profile.Add<ColorAdjustments>(true);
        whiteBalance = profile.Add<WhiteBalance>(true);
        bloom = profile.Add<Bloom>(true);
        vignetteFx = profile.Add<Vignette>(true);
        grain = profile.Add<FilmGrain>(true);
        chroma = profile.Add<ChromaticAberration>(true);
        dof = profile.Add<DepthOfField>(true);
    }

    private void Apply()
    {
        volume.enabled = realisticOn;

        tonemap.mode.Override(tonemapping);

        colorAdjustments.postExposure.Override(exposure);
        colorAdjustments.contrast.Override(contrast);
        colorAdjustments.saturation.Override(saturation);

        whiteBalance.temperature.Override(temperature);

        bloom.intensity.Override(bloomIntensity);
        bloom.threshold.Override(bloomThreshold);
        bloom.scatter.Override(bloomScatter);
        bloom.highQualityFiltering.Override(true);

        vignetteFx.intensity.Override(vignette);
        vignetteFx.smoothness.Override(0.45f);

        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(filmGrain);
        grain.active = filmGrain > 0f;

        chroma.intensity.Override(chromaticAberration);
        chroma.active = chromaticAberration > 0f;

        dof.mode.Override(DepthOfFieldMode.Bokeh);
        dof.focalLength.Override(focalLength);
        dof.aperture.Override(aperture);
        dof.focusDistance.Override(currentFocus);
        dof.active = useDepthOfField;

        if (realisticOn && useFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }
        else
        {
            RenderSettings.fog = savedFog;
            RenderSettings.fogMode = savedFogMode;
            RenderSettings.fogColor = savedFogColor;
            RenderSettings.fogDensity = savedFogDensity;
        }

        if (cameraData != null)
            cameraData.antialiasing = realisticOn ? antiAliasing : savedAA;
    }

    private void OnDestroy()
    {
        if (settingsToggle != null) settingsToggle.onValueChanged.RemoveListener(SetRealistic);

        RenderSettings.fog = savedFog;
        RenderSettings.fogMode = savedFogMode;
        RenderSettings.fogColor = savedFogColor;
        RenderSettings.fogDensity = savedFogDensity;

        if (profile != null) Destroy(profile);
    }
}
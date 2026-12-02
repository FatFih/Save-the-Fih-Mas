using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class PixelateToggle : MonoBehaviour
{
    public UniversalRendererData rendererData;

    private FullScreenPassRendererFeature feature;
    private bool startState;

    private void Awake()
    {
        if (rendererData != null)
            feature = rendererData.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault();

        if (feature == null)
            Debug.LogWarning("PixelateToggle: no Full Screen Pass Renderer Feature found on the renderer.", this);
        else
            startState = feature.isActive;
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;

        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
            Toggle();
    }

    public void Toggle()
    {
        if (feature == null) return;
        feature.SetActive(!feature.isActive);
    }

    public void SetPixelated(bool on)
    {
        if (feature != null) feature.SetActive(on);
    }

    private void OnDestroy()
    {
        if (feature != null) feature.SetActive(startState);
    }
}

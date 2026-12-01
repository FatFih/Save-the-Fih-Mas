using System.Linq;
using UnityEngine;
using UnityEngine.AdaptivePerformance.Provider;
using UnityEngine.Rendering.Universal;

public class PixelateToggle : MonoBehaviour
{
    public UniversalRendererData rendererData;
    
    public void Toggle()
    {
        var feature = rendererData.rendererFeatures.OfType<FullScreenPassRendererFeature>().First();
        feature.SetActive(!feature.isActive);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            Toggle();
            Debug.Log("Toggeled Pixelation");
        }
    }
}

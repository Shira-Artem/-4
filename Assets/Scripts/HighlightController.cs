using UnityEngine;

/// Альтернативная подсветка через Emission — можно навесить вместо Note.cs на любой объект.
public class HighlightController : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color    emissionColor = new Color(1f, 0.8f, 0f);

    private Color  originalEmission;
    private bool   hasEmission;

    void Start()
    {
        if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null && targetRenderer.material.HasProperty("_EmissionColor"))
        {
            originalEmission = targetRenderer.material.GetColor("_EmissionColor");
            hasEmission = true;
        }
    }

    void OnTriggerEnter(Collider other) { if (other.CompareTag("Player")) Set(true);  }
    void OnTriggerExit (Collider other) { if (other.CompareTag("Player")) Set(false); }

    void Set(bool on)
    {
        if (!hasEmission || targetRenderer == null) return;
        Color c = on ? emissionColor : originalEmission;
        targetRenderer.material.SetColor("_EmissionColor", c);
        if (on) DynamicGI.SetEmissive(targetRenderer, c);
    }
}

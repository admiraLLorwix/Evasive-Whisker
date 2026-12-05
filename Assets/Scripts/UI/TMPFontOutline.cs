
using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class TMPFontOutline : MonoBehaviour
{
    [Header("Outline Settings")]
    [SerializeField] private Color outlineColor = Color.black;

    [Range(0f, 1f)]
    [SerializeField] private float outlineThickness = 0.2f;

    private TMP_Text textComponent;
    private Material runtimeMaterial;

    private void Awake()
    {
        textComponent = GetComponent<TMP_Text>();

        runtimeMaterial = new Material(textComponent.fontMaterial);
        textComponent.fontMaterial = runtimeMaterial;

        UpdateOutline();
    }

    private void OnValidate()
    {
        if (Application.isPlaying && textComponent != null)
        {
            UpdateOutline();
        }
    }

    private void UpdateOutline()
    {
        if (runtimeMaterial == null) return;

        runtimeMaterial.SetColor(
            ShaderUtilities.ID_OutlineColor,
            outlineColor
        );

        runtimeMaterial.SetFloat(
            ShaderUtilities.ID_OutlineWidth,
            outlineThickness
        );
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }
}

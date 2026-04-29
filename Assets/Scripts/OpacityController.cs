using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the opacity of all renderers on a spawned AR object.
/// At full opacity (1) the materials are restored to Opaque mode.
/// Below full opacity the materials are switched to URP Transparent mode.
/// Attach via SingleSpawnController after each spawn.
/// </summary>
public class OpacityController : MonoBehaviour
{
    // URP Lit shader property IDs cached for performance.
    static readonly int k_SurfaceProp    = Shader.PropertyToID("_Surface");
    static readonly int k_SrcBlendProp   = Shader.PropertyToID("_SrcBlend");
    static readonly int k_DstBlendProp   = Shader.PropertyToID("_DstBlend");
    static readonly int k_ZWriteProp     = Shader.PropertyToID("_ZWrite");
    static readonly int k_BaseColorProp  = Shader.PropertyToID("_BaseColor");

    const float k_OpaqueThreshold = 0.999f;

    // Per-material state captured at initialization so we can restore it cleanly.
    struct MaterialState
    {
        public Material material;
        public float    originalSurface;
        public float    originalSrcBlend;
        public float    originalDstBlend;
        public float    originalZWrite;
        public Color    originalBaseColor;
    }

    readonly List<MaterialState> m_MaterialStates = new();

    bool m_Initialized;

    /// <summary>
    /// Call immediately after AddComponent. Scans all MeshRenderers and
    /// SkinnedMeshRenderers and creates instanced material copies so the
    /// source assets are never permanently modified.
    /// </summary>
    public void Initialize(GameObject target)
    {
        m_MaterialStates.Clear();

        foreach (var renderer in target.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                continue;

            // GetMaterials returns instanced copies (same as .material[]).
            var mats = new List<Material>();
            renderer.GetMaterials(mats);

            for (int i = 0; i < mats.Count; i++)
            {
                var mat = mats[i];
                if (mat == null) continue;

                m_MaterialStates.Add(new MaterialState
                {
                    material          = mat,
                    originalSurface   = mat.GetFloat(k_SurfaceProp),
                    originalSrcBlend  = mat.GetFloat(k_SrcBlendProp),
                    originalDstBlend  = mat.GetFloat(k_DstBlendProp),
                    originalZWrite    = mat.GetFloat(k_ZWriteProp),
                    originalBaseColor = mat.GetColor(k_BaseColorProp),
                });
            }
        }

        m_Initialized = true;
    }

    /// <summary>
    /// Drives opacity from a UI Slider. Wire Slider.onValueChanged to this.
    /// Value range: 0 (fully transparent) to 1 (fully opaque).
    /// </summary>
    public void OnOpacitySliderChanged(float value)
    {
        if (!m_Initialized) return;
        ApplyOpacity(value);
    }

    /// <summary>Restores all materials to their original opaque state on destroy.</summary>
    void OnDestroy() => RestoreAllMaterials();

    void ApplyOpacity(float opacity)
    {
        bool isOpaque = opacity >= k_OpaqueThreshold;

        foreach (var state in m_MaterialStates)
        {
            var mat = state.material;
            if (mat == null) continue;

            if (isOpaque)
            {
                // Restore original render state.
                SetMaterialOpaque(mat, state);
            }
            else
            {
                // Switch to URP Transparent / Fade blend.
                SetMaterialTransparent(mat);

                // Set alpha on the base color, preserve original RGB.
                Color color = state.originalBaseColor;
                color.a = opacity;
                mat.SetColor(k_BaseColorProp, color);
            }
        }
    }

    static void SetMaterialTransparent(Material mat)
    {
        mat.SetFloat(k_SurfaceProp,  1f); // Surface = Transparent
        mat.SetFloat(k_SrcBlendProp, (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat(k_DstBlendProp, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat(k_ZWriteProp,   0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHATEST_ON");
    }

    static void SetMaterialOpaque(Material mat, MaterialState state)
    {
        mat.SetFloat(k_SurfaceProp,  state.originalSurface);
        mat.SetFloat(k_SrcBlendProp, state.originalSrcBlend);
        mat.SetFloat(k_DstBlendProp, state.originalDstBlend);
        mat.SetFloat(k_ZWriteProp,   state.originalZWrite);

        Color color = state.originalBaseColor;
        mat.SetColor(k_BaseColorProp, color);

        mat.SetOverrideTag("RenderType", "Opaque");
        mat.renderQueue = -1; // Default queue
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
    }

    void RestoreAllMaterials()
    {
        if (!m_Initialized) return;
        foreach (var state in m_MaterialStates)
        {
            if (state.material != null)
                SetMaterialOpaque(state.material, state);
        }
    }
}

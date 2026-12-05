using UnityEngine;

// Full-screen grain + vignette for the Built-in Render Pipeline.
[RequireComponent(typeof(Camera))]
public class GrainEffect : MonoBehaviour
{
    public float amount = 0.045f;
    public float staticAmount = 0f;
    public float vignette = 0.55f;
    public Color tint = Color.white;
    Material mat;

    void Awake()
    {
        var sh = Resources.Load<Shader>("Shaders/HP_Grain");
        if (sh != null) mat = new Material(sh);
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null) { Graphics.Blit(src, dst); return; }
        mat.SetFloat("_Amount", amount);
        mat.SetFloat("_Static", staticAmount);
        mat.SetFloat("_Vig", vignette);
        mat.SetColor("_Tint", tint);
        Graphics.Blit(src, dst, mat);
    }
}

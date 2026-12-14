using UnityEngine;
using UnityEngine.Rendering;
public class CityEnvironmentPolish : MonoBehaviour
{
    private void Start()
    {
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.74f, 0.87f, 0.96f); RenderSettings.fogDensity = 0.0018f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.94f);
        RenderSettings.ambientEquatorColor = new Color(0.86f, 0.84f, 0.78f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.34f, 0.36f);
        Shader skySh = Shader.Find("Skybox/Procedural");
        if (skySh != null)
        {
            Material sky = new Material(skySh);
            if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.045f);
            if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 0.92f);
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.34f, 0.62f, 0.94f));
            if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.36f, 0.52f, 0.64f));
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.15f);
            RenderSettings.skybox = sky;
        }
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            l.color = new Color(1.0f, 0.94f, 0.84f); l.intensity = 1.25f; l.shadows = LightShadows.Soft;
            l.transform.rotation = Quaternion.Euler(40f, -35f, 0f); break;
        }
        Camera mc = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (mc != null) { mc.farClipPlane = 950f; mc.nearClipPlane = 0.2f; }
        FixBeachSandColliders();
    }
    private void FixBeachSandColliders()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "OrganicSandAtoll" || t.name.StartsWith("CoastCove_"))
            {
                Vector3 p = t.localPosition; p.y = t.name == "OrganicSandAtoll" ? -0.22f : -0.24f; t.localPosition = p;
                Vector3 s = t.localScale; s.y = 0.24f; t.localScale = s;
                foreach (var c in t.GetComponents<Collider>()) { if (!(c is MeshCollider)) Destroy(c); }
                MeshCollider mc = t.GetComponent<MeshCollider>();
                if (mc == null) mc = t.gameObject.AddComponent<MeshCollider>();
                mc.convex = true; mc.enabled = true;
            }
        }
        Physics.SyncTransforms();
    }
}

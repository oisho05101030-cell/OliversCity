using UnityEngine;
using System.Collections.Generic;
public class RealisticOceanWaterUpgrade : MonoBehaviour
{
    public static float BaseWaterY = -0.16f;
    private Material fallbackMat;
    private Material rippleMat;
    private Renderer fountainRenderer;
    private readonly List<Transform> yachts = new List<Transform>();
    private readonly List<GameObject> ripplePool = new List<GameObject>();
    private readonly List<float> rippleTimers = new List<float>();
    private int rippleIdx;
    private float nextRippleTime;
    private Transform playerTf;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (FindAnyObjectByType<RealisticOceanWaterUpgrade>() != null) return;
        GameObject go = new GameObject("RealisticOceanWaterSystem");
        go.AddComponent<RealisticOceanWaterUpgrade>();
    }
    public static float GetShoreBoxDist(Vector3 worldPos)
    {
        float qx = Mathf.Max(Mathf.Abs(worldPos.x) - 142f, 0f);
        float qz = Mathf.Max(Mathf.Abs(worldPos.z) - 142f, 0f);
        return Mathf.Sqrt(qx * qx + qz * qz) - 36f;
    }
    public static float GetWaterSurfaceY(Vector3 worldPos)
    {
        float distFromShore = GetShoreBoxDist(worldPos) - 43f;
        float shoreMask = Mathf.Clamp01((distFromShore + 2f) / 20f);
        float t = Time.time * 1.45f;
        float swell1 = Mathf.Sin(worldPos.x * 0.18f + worldPos.z * 0.14f + t * 1.85f);
        float swell2 = Mathf.Cos(-worldPos.x * 0.13f + worldPos.z * 0.22f + t * 1.45f);
        float shoreRoller = Mathf.Sin(distFromShore * 0.36f - t * 2.6f + Mathf.Sin((worldPos.x + worldPos.z) * 0.08f) * 1.4f);
        return BaseWaterY + (swell1 * 0.42f + swell2 * 0.32f + shoreRoller * 0.38f) * 0.25f * shoreMask;
    }
    private void Start()
    {
        BuildSurroundedSandyBeach();
        BuildHighDetailOcean();
        BuildRipplePool();
        CacheSceneRefs();
        FixOliverVisibility();
    }
    private void FixOliverVisibility()
    {
        GameObject ol = GameObject.Find("Oliver");
        if (ol == null) return;
        playerTf = ol.transform;
        foreach (var smr in ol.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
            smr.localBounds = new Bounds(new Vector3(0f, 1.0f, 0f), new Vector3(6f, 6f, 6f));
        }
    }
    private void BuildSurroundedSandyBeach()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "OrganicSandAtoll" || t.name.StartsWith("CoastCove_"))
            {
                foreach (var c in t.GetComponents<Collider>()) Destroy(c);
                MeshRenderer mrOld = t.GetComponent<MeshRenderer>();
                if (mrOld != null) mrOld.enabled = false;
            }
        }
        if (GameObject.Find("IslandBeachAndSlope") != null) return;
        GameObject beach = new GameObject("IslandBeachAndSlope");
        beach.transform.position = Vector3.zero;
        MeshFilter mf = beach.AddComponent<MeshFilter>();
        MeshRenderer mr = beach.AddComponent<MeshRenderer>();
        MeshCollider mc = beach.AddComponent<MeshCollider>();
        float[] dProfile = new float[] { -4f, 0f, 10f, 20f, 30f, 38f, 41f, 44f, 48f, 54f, 62f, 70f, 78f };
        int angleSteps = 160;
        int rings = dProfile.Length;
        Vector3[] verts = new Vector3[rings * (angleSteps + 1)];
        Vector2[] uvs = new Vector2[verts.Length];
        int[] tris = new int[(rings - 1) * angleSteps * 6];
        int vi = 0;
        for (int ri = 0; ri < rings; ri++)
        {
            float d = dProfile[ri];
            float y = 0.048f;
            if (d > 38f)
            {
                float u = Mathf.Clamp01((d - 38f) / 40f);
                float smoothU = u * u * (3f - 2f * u);
                y = Mathf.Lerp(0.048f, -2.20f, smoothU);
            }
            float rRound = Mathf.Max(4f, 36f + d);
            for (int ai = 0; ai <= angleSteps; ai++)
            {
                float v = (float)ai / angleSteps;
                float ang = v * Mathf.PI * 2f;
                float ca = Mathf.Cos(ang); float sa = Mathf.Sin(ang);
                float sx = Mathf.Sign(ca) * 142f + ca * rRound;
                float sz = Mathf.Sign(sa) * 142f + sa * rRound;
                verts[vi] = new Vector3(sx, y, sz);
                uvs[vi] = new Vector2(sx * 0.08f, sz * 0.08f);
                vi++;
            }
        }
        int ti = 0;
        for (int ri = 0; ri < rings - 1; ri++)
        {
            for (int ai = 0; ai < angleSteps; ai++)
            {
                int a = ri * (angleSteps + 1) + ai;
                int b = a + 1;
                int c = a + (angleSteps + 1);
                int d = c + 1;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
            }
        }
        Mesh m = new Mesh { name = "SurroundedBeachMesh" };
        m.vertices = verts; m.uv = uvs; m.triangles = tris;
        m.RecalculateNormals(); m.RecalculateBounds();
        mf.sharedMesh = m; mc.convex = false; mc.sharedMesh = m;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
        Material sandMat = new Material(sh);
        sandMat.color = new Color(0.93f, 0.85f, 0.65f, 1f);
        if (sandMat.HasProperty("_Smoothness")) sandMat.SetFloat("_Smoothness", 0.12f);
        mr.sharedMaterial = sandMat;
        Physics.SyncTransforms();
    }
    private void BuildHighDetailOcean()
    {
        Transform parent = null;
        foreach (string oldName in new[] { "DeepOceanSurface", "ShallowLagoonRing" })
        {
            GameObject oldObj = GameObject.Find(oldName);
            if (oldObj != null)
            {
                if (parent == null && oldObj.transform.parent != null) parent = oldObj.transform.parent;
                MeshRenderer mr = oldObj.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
        }
        if (GameObject.Find("RealisticOceanMesh") != null) return;
        GameObject ocean = new GameObject("RealisticOceanMesh");
        if (parent != null) ocean.transform.SetParent(parent, false);
        ocean.transform.position = new Vector3(0f, BaseWaterY, 0f);
        MeshFilter mf = ocean.AddComponent<MeshFilter>();
        MeshRenderer rend = ocean.AddComponent<MeshRenderer>();
        mf.sharedMesh = CreateSubdividedGridMesh(780f, 190);
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        Shader sh = Shader.Find("OliversCity/RealisticOceanURP");
        if (sh != null && sh.isSupported) rend.sharedMaterial = new Material(sh);
        else
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit"); if (lit == null) lit = Shader.Find("Standard");
            fallbackMat = new Material(lit);
            fallbackMat.color = new Color(0.05f, 0.56f, 0.80f, 0.82f);
            if (fallbackMat.HasProperty("_Smoothness")) fallbackMat.SetFloat("_Smoothness", 0.94f);
            if (fallbackMat.HasProperty("_Surface")) fallbackMat.SetFloat("_Surface", 1f);
            fallbackMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fallbackMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            fallbackMat.SetInt("_ZWrite", 0); fallbackMat.renderQueue = 3000;
            rend.sharedMaterial = fallbackMat;
        }
        foreach (var col in ocean.GetComponentsInChildren<Collider>(true)) Destroy(col);
    }
    private void BuildRipplePool()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Transparent");
        rippleMat = new Material(sh);
        rippleMat.color = new Color(0.95f, 0.99f, 1f, 0.38f);
        if (rippleMat.HasProperty("_Surface")) rippleMat.SetFloat("_Surface", 1f);
        rippleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        rippleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        rippleMat.SetInt("_ZWrite", 0); rippleMat.renderQueue = 3005;
        Mesh ringMesh = CreateRingMesh(0.75f, 1.0f, 32);
        for (int i = 0; i < 8; i++)
        {
            GameObject rp = new GameObject("WaterRipple_" + i);
            rp.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            MeshRenderer mr = rp.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rippleMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rp.SetActive(false);
            ripplePool.Add(rp); rippleTimers.Add(0f);
        }
    }
    private Mesh CreateRingMesh(float innerR, float outerR, int segs)
    {
        Mesh m = new Mesh { name = "WaterRing" };
        Vector3[] v = new Vector3[(segs + 1) * 2]; int[] t = new int[segs * 6];
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            float c = Mathf.Cos(a); float s = Mathf.Sin(a);
            v[i * 2] = new Vector3(c * innerR, 0f, s * innerR);
            v[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);
        }
        int ti = 0;
        for (int i = 0; i < segs; i++)
        {
            int a = i * 2; int b = a + 1; int c = a + 2; int d = a + 3;
            t[ti++] = a; t[ti++] = c; t[ti++] = b; t[ti++] = b; t[ti++] = c; t[ti++] = d;
        }
        m.vertices = v; m.triangles = t; m.RecalculateNormals(); return m;
    }
    private void CacheSceneRefs()
    {
        GameObject ol = GameObject.Find("Oliver"); if (ol != null) playerTf = ol.transform;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "OceanYacht") yachts.Add(t);
            else if (t.name == "FountainWater") fountainRenderer = t.GetComponent<Renderer>();
        }
    }
    private void Update()
    {
        float t = Time.time;
        for (int i = 0; i < yachts.Count; i++)
        {
            if (yachts[i] == null) continue;
            Vector3 p = yachts[i].position;
            if (GetShoreBoxDist(p) < 52f) { p.x *= 1.15f; p.z *= 1.15f; }
            p.y = GetWaterSurfaceY(p) - 0.18f;
            yachts[i].position = p;
            Vector3 e = yachts[i].eulerAngles;
            yachts[i].rotation = Quaternion.Euler(Mathf.Sin(t * 1.4f + i) * 2.2f, e.y, Mathf.Cos(t * 1.7f + i) * 3.1f);
        }
        if (playerTf != null && t >= nextRippleTime)
        {
            float wy = GetWaterSurfaceY(playerTf.position);
            if (GetShoreBoxDist(playerTf.position) > 41f && playerTf.position.y < wy + 0.08f && playerTf.position.y > wy - 1.35f)
            {
                GameObject rp = ripplePool[rippleIdx];
                rp.transform.position = new Vector3(playerTf.position.x, wy + 0.02f, playerTf.position.z);
                rp.transform.localScale = new Vector3(0.45f, 1f, 0.45f);
                rp.SetActive(true);
                rippleTimers[rippleIdx] = 0.85f;
                rippleIdx = (rippleIdx + 1) % ripplePool.Count;
                nextRippleTime = t + 0.26f;
            }
        }
        for (int i = 0; i < ripplePool.Count; i++)
        {
            if (!ripplePool[i].activeSelf) continue;
            rippleTimers[i] -= Time.deltaTime;
            if (rippleTimers[i] <= 0f) { ripplePool[i].SetActive(false); continue; }
            float s = ripplePool[i].transform.localScale.x + Time.deltaTime * 2.2f;
            ripplePool[i].transform.localScale = new Vector3(s, 1f, s);
        }
        if (fallbackMat != null) fallbackMat.mainTextureOffset = new Vector2(t * 0.025f, t * 0.018f);
        if (fountainRenderer != null && fountainRenderer.material != null) fountainRenderer.material.mainTextureOffset = new Vector2(t * 0.12f, -t * 0.15f);
    }
    private Mesh CreateSubdividedGridMesh(float size, int segments)
    {
        Mesh m = new Mesh { name = "OceanGrid190" };
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        int vertsPerLine = segments + 1;
        Vector3[] verts = new Vector3[vertsPerLine * vertsPerLine];
        Vector2[] uvs = new Vector2[verts.Length];
        int[] tris = new int[segments * segments * 6];
        float half = size * 0.5f; float step = size / segments; int vi = 0;
        for (int z = 0; z < vertsPerLine; z++) for (int x = 0; x < vertsPerLine; x++) { verts[vi] = new Vector3(-half + x * step, 0f, -half + z * step); uvs[vi] = new Vector2((float)x / segments, (float)z / segments); vi++; }
        int ti = 0;
        for (int z = 0; z < segments; z++) for (int x = 0; x < segments; x++) { int a = z * vertsPerLine + x; int b = a + 1; int c = a + vertsPerLine; int d = c + 1; tris[ti++] = a; tris[ti++] = c; tris[ti++] = b; tris[ti++] = b; tris[ti++] = c; tris[ti++] = d; }
        m.vertices = verts; m.uv = uvs; m.triangles = tris; m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
}

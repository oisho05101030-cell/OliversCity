using UnityEngine;
using System.Collections.Generic;
[ExecuteAlways]
public class OliverHumanCharacter : MonoBehaviour
{
    [Header("Heroic Look")]
    [SerializeField] private Color skinColor = new Color(0.92f, 0.72f, 0.57f);
    [SerializeField] private Color hairColor = new Color(0.09f, 0.07f, 0.06f);
    [SerializeField] private Color jacketColor = new Color(0.06f, 0.58f, 0.66f);
    [SerializeField] private Color innerShirtColor = new Color(0.97f, 0.97f, 0.98f);
    [SerializeField] private Color pantsColor = new Color(0.12f, 0.16f, 0.25f);
    [SerializeField] private Color shoeColor = new Color(0.96f, 0.96f, 0.98f);
    [SerializeField] private bool wearSunglasses = false;
    private Transform rigRoot, torsoPivot, headPivot, leftShoulder, rightShoulder, leftElbow, rightElbow, leftHip, rightHip, leftKnee, rightKnee;
    private CharacterController controller;
    private Vector3 lastPosition;
    private float walkCycle, swimCycle, baseTorsoY = 0.94f;
    private bool needsRebuild, isSwimming;
    public void SetSwimmingState(bool swimming) { isSwimming = swimming; }
    private void OnEnable() { if (Application.isPlaying) EnsureRigBuilt(); else needsRebuild = true; }
    private void OnValidate() { if (!Application.isPlaying) needsRebuild = true; }
    private void Start() { controller = GetComponent<CharacterController>(); lastPosition = transform.position; EnsureRigBuilt(); }
    [ContextMenu("Rebuild Oliver Look")]
    public void RebuildLook() { Transform old = transform.Find("OliverVisualRig"); if (old != null) { if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); } rigRoot = null; EnsureRigBuilt(); }
    private void EnsureRigBuilt()
    {
        MeshRenderer mr = GetComponent<MeshRenderer>(); if (mr != null) { if (Application.isPlaying) Destroy(mr); else DestroyImmediate(mr); }
        MeshFilter mf = GetComponent<MeshFilter>(); if (mf != null) { if (Application.isPlaying) Destroy(mf); else DestroyImmediate(mf); }
        Transform existing = transform.Find("OliverVisualRig");
        if (existing != null) { MeshFilter[] fs = existing.GetComponentsInChildren<MeshFilter>(true); bool ok = fs.Length > 0; for (int i = 0; i < fs.Length; i++) if (fs[i].sharedMesh == null) ok = false; if (ok) { rigRoot = existing; CachePivots(); return; } if (Application.isPlaying) Destroy(existing.gameObject); else DestroyImmediate(existing.gameObject); }
        float footY = controller != null ? controller.center.y - controller.height * 0.5f : -1f;
        GameObject rootObj = new GameObject("OliverVisualRig"); rigRoot = rootObj.transform; rigRoot.SetParent(transform, false); rigRoot.localPosition = new Vector3(0f, footY, 0f);
        Material skin = CreateMat(skinColor, 0.32f, 0f); Material hair = CreateMat(hairColor, 0.22f, 0f); Material jacket = CreateMat(jacketColor, 0.25f, 0f);
        Material inner = CreateMat(innerShirtColor, 0.18f, 0f); Material pants = CreateMat(pantsColor, 0.18f, 0f); Material shoe = CreateMat(shoeColor, 0.38f, 0f);
        Material sole = CreateMat(new Color(0.11f, 0.12f, 0.14f), 0.2f, 0f); Material belt = CreateMat(new Color(0.10f, 0.08f, 0.07f), 0.4f, 0f);
        Material silver = CreateMat(new Color(0.82f, 0.85f, 0.90f), 0.9f, 0.8f); Material lip = CreateMat(new Color(0.76f, 0.46f, 0.44f), 0.3f, 0f);
        CreatePart("Pelvis", rigRoot, BuildTube(new Vector3[] { new Vector3(0, 0.85f, 0), new Vector3(0, 0.91f, 0.005f), new Vector3(0, 0.96f, 0.005f) }, new Vector2[] { new Vector2(0.155f, 0.102f), new Vector2(0.168f, 0.112f), new Vector2(0.160f, 0.106f) }, 22), pants);
        CreatePart("Belt", rigRoot, BuildTube(new Vector3[] { new Vector3(0, 0.945f, 0.005f), new Vector3(0, 0.975f, 0.005f) }, new Vector2[] { new Vector2(0.164f, 0.109f), new Vector2(0.163f, 0.108f) }, 22), belt);
        CreateSphere("BeltBuckle", rigRoot, new Vector3(0f, 0.96f, 0.112f), new Vector3(0.024f, 0.018f, 0.010f), silver);
        torsoPivot = CreatePivot("TorsoPivot", rigRoot, new Vector3(0f, baseTorsoY, 0f));
        CreatePart("HeroTorso", torsoPivot, BuildTube(new Vector3[] { new Vector3(0, -0.01f, 0.004f), new Vector3(0, 0.10f, 0.008f), new Vector3(0, 0.24f, 0.018f), new Vector3(0, 0.37f, 0.024f), new Vector3(0, 0.46f, 0.006f), new Vector3(0, 0.50f, 0f) }, new Vector2[] { new Vector2(0.160f, 0.106f), new Vector2(0.154f, 0.102f), new Vector2(0.195f, 0.128f), new Vector2(0.238f, 0.142f), new Vector2(0.205f, 0.112f), new Vector2(0.075f, 0.075f) }, 26), jacket);
        CreatePart("ChestTee", torsoPivot, BuildTube(new Vector3[] { new Vector3(0, 0.22f, 0.112f), new Vector3(0, 0.36f, 0.132f), new Vector3(0, 0.46f, 0.095f) }, new Vector2[] { new Vector2(0.036f, 0.020f), new Vector2(0.064f, 0.024f), new Vector2(0.056f, 0.022f) }, 16), inner);
        CreatePart("Collar", torsoPivot, BuildTube(new Vector3[] { new Vector3(0, 0.47f, 0.002f), new Vector3(0, 0.51f, -0.006f) }, new Vector2[] { new Vector2(0.092f, 0.088f), new Vector2(0.080f, 0.080f) }, 20), jacket);
        headPivot = CreatePivot("HeadPivot", torsoPivot, new Vector3(0f, 0.50f, 0f));
        CreatePart("Neck", headPivot, BuildTube(new Vector3[] { new Vector3(0, -0.01f, 0), new Vector3(0, 0.05f, 0.004f), new Vector3(0, 0.10f, 0.006f) }, new Vector2[] { new Vector2(0.068f, 0.068f), new Vector2(0.060f, 0.062f), new Vector2(0.058f, 0.062f) }, 20), skin);
        CreatePart("HeroHead", headPivot, BuildTube(new Vector3[] { new Vector3(0, 0.078f, 0.028f), new Vector3(0, 0.098f, 0.020f), new Vector3(0, 0.128f, 0.012f), new Vector3(0, 0.165f, 0.005f), new Vector3(0, 0.200f, 0f), new Vector3(0, 0.235f, -0.005f), new Vector3(0, 0.265f, -0.008f), new Vector3(0, 0.285f, -0.008f) }, new Vector2[] { new Vector2(0.030f, 0.036f), new Vector2(0.064f, 0.074f), new Vector2(0.082f, 0.094f), new Vector2(0.090f, 0.104f), new Vector2(0.094f, 0.110f), new Vector2(0.092f, 0.108f), new Vector2(0.074f, 0.088f), new Vector2(0.030f, 0.036f) }, 26), skin);
        CreatePart("Nose", headPivot, BuildTube(new Vector3[] { new Vector3(0, 0.152f, 0.104f), new Vector3(0, 0.166f, 0.118f), new Vector3(0, 0.194f, 0.106f) }, new Vector2[] { new Vector2(0.012f, 0.011f), new Vector2(0.014f, 0.015f), new Vector2(0.008f, 0.009f) }, 14), skin);
        CreateSphere("Lips", headPivot, new Vector3(0f, 0.126f, 0.098f), new Vector3(0.022f, 0.006f, 0.010f), lip);
        CreateSphere("EarL", headPivot, new Vector3(-0.094f, 0.178f, -0.006f), new Vector3(0.014f, 0.028f, 0.020f), skin);
        CreateSphere("EarR", headPivot, new Vector3(0.094f, 0.178f, -0.006f), new Vector3(0.014f, 0.028f, 0.020f), skin);
        Material eyeW = CreateMat(Color.white, 0.6f, 0f); Material iris = CreateMat(new Color(0.10f, 0.20f, 0.32f), 0.7f, 0f);
        CreateSphere("EyeWL", headPivot, new Vector3(-0.036f, 0.192f, 0.098f), new Vector3(0.018f, 0.010f, 0.010f), eyeW); CreateSphere("EyeWR", headPivot, new Vector3(0.036f, 0.192f, 0.098f), new Vector3(0.018f, 0.010f, 0.010f), eyeW);
        CreateSphere("IrisL", headPivot, new Vector3(-0.036f, 0.192f, 0.104f), new Vector3(0.009f, 0.009f, 0.007f), iris); CreateSphere("IrisR", headPivot, new Vector3(0.036f, 0.192f, 0.104f), new Vector3(0.009f, 0.009f, 0.007f), iris);
        CreateSphere("BrowL", headPivot, new Vector3(-0.037f, 0.206f, 0.102f), new Vector3(0.023f, 0.0045f, 0.008f), hair); CreateSphere("BrowR", headPivot, new Vector3(0.037f, 0.206f, 0.102f), new Vector3(0.023f, 0.0045f, 0.008f), hair);
        CreatePart("HeroHair", headPivot, BuildTube(new Vector3[] { new Vector3(0, 0.155f, -0.034f), new Vector3(0, 0.205f, -0.018f), new Vector3(0, 0.242f, -0.004f), new Vector3(0, 0.275f, 0.002f), new Vector3(0, 0.298f, 0.008f) }, new Vector2[] { new Vector2(0.092f, 0.086f), new Vector2(0.100f, 0.108f), new Vector2(0.102f, 0.118f), new Vector2(0.088f, 0.104f), new Vector2(0.042f, 0.052f) }, 24), hair);
        CreateSphere("HairFrontWave", headPivot, new Vector3(0.012f, 0.276f, 0.052f), new Vector3(0.078f, 0.032f, 0.064f), hair);
        if (wearSunglasses) { Material gl = CreateMat(new Color(0.03f, 0.04f, 0.06f), 0.9f, 0.2f); CreateSphere("ShadeL", headPivot, new Vector3(-0.038f, 0.192f, 0.110f), new Vector3(0.032f, 0.017f, 0.009f), gl); CreateSphere("ShadeR", headPivot, new Vector3(0.038f, 0.192f, 0.110f), new Vector3(0.032f, 0.017f, 0.009f), gl); }
        leftShoulder = CreatePivot("LeftShoulder", torsoPivot, new Vector3(-0.248f, 0.425f, 0.005f)); leftElbow = BuildArm(leftShoulder, "LeftElbow", jacket, skin, silver, true);
        rightShoulder = CreatePivot("RightShoulder", torsoPivot, new Vector3(0.248f, 0.425f, 0.005f)); rightElbow = BuildArm(rightShoulder, "RightElbow", jacket, skin, silver, false);
        leftHip = CreatePivot("LeftHip", rigRoot, new Vector3(-0.102f, 0.88f, 0f)); leftKnee = BuildLeg(leftHip, "LeftKnee", pants, shoe, sole);
        rightHip = CreatePivot("RightHip", rigRoot, new Vector3(0.102f, 0.88f, 0f)); rightKnee = BuildLeg(rightHip, "RightKnee", pants, shoe, sole);
    }
    private void CachePivots() { if (rigRoot == null) return; torsoPivot = rigRoot.Find("TorsoPivot"); if (torsoPivot != null) { headPivot = torsoPivot.Find("HeadPivot"); leftShoulder = torsoPivot.Find("LeftShoulder"); rightShoulder = torsoPivot.Find("RightShoulder"); if (leftShoulder != null) leftElbow = leftShoulder.Find("LeftElbow"); if (rightShoulder != null) rightElbow = rightShoulder.Find("RightElbow"); } leftHip = rigRoot.Find("LeftHip"); rightHip = rigRoot.Find("RightHip"); if (leftHip != null) leftKnee = leftHip.Find("LeftKnee"); if (rightHip != null) rightKnee = rightHip.Find("RightKnee"); }
    private Transform BuildArm(Transform sh, string eName, Material slv, Material skn, Material watchMat, bool hasWatch)
    {
        CreateSphere("ShCap", sh, Vector3.zero, new Vector3(0.068f, 0.068f, 0.068f), slv);
        CreatePart("Sleeve", sh, BuildTube(new Vector3[] { new Vector3(0, 0.01f, 0), new Vector3(0, -0.08f, 0), new Vector3(0, -0.155f, 0) }, new Vector2[] { new Vector2(0.066f, 0.066f), new Vector2(0.064f, 0.064f), new Vector2(0.060f, 0.060f) }, 18), slv);
        CreatePart("Bicep", sh, BuildTube(new Vector3[] { new Vector3(0, -0.14f, 0), new Vector3(0, -0.21f, 0.005f), new Vector3(0, -0.28f, 0) }, new Vector2[] { new Vector2(0.054f, 0.054f), new Vector2(0.052f, 0.055f), new Vector2(0.044f, 0.044f) }, 18), skn);
        Transform el = CreatePivot(eName, sh, new Vector3(0f, -0.28f, 0f));
        CreateSphere("ElCap", el, Vector3.zero, new Vector3(0.044f, 0.044f, 0.044f), skn);
        CreatePart("Forearm", el, BuildTube(new Vector3[] { new Vector3(0, 0, 0), new Vector3(0, -0.11f, 0.005f), new Vector3(0, -0.24f, 0.008f) }, new Vector2[] { new Vector2(0.045f, 0.045f), new Vector2(0.041f, 0.042f), new Vector2(0.031f, 0.034f) }, 18), skn);
        if (hasWatch) CreatePart("HeroWatch", el, BuildTube(new Vector3[] { new Vector3(0, -0.21f, 0.008f), new Vector3(0, -0.23f, 0.008f) }, new Vector2[] { new Vector2(0.035f, 0.038f), new Vector2(0.035f, 0.038f) }, 16), watchMat);
        CreateSphere("Hand", el, new Vector3(0f, -0.285f, 0.010f), new Vector3(0.027f, 0.046f, 0.038f), skn);
        return el;
    }
    private Transform BuildLeg(Transform hip, string kName, Material pnt, Material sho, Material sol)
    {
        CreateSphere("HipCap", hip, Vector3.zero, new Vector3(0.082f, 0.078f, 0.082f), pnt);
        CreatePart("Thigh", hip, BuildTube(new Vector3[] { new Vector3(0, 0.01f, 0), new Vector3(0, -0.21f, 0.005f), new Vector3(0, -0.42f, 0) }, new Vector2[] { new Vector2(0.082f, 0.084f), new Vector2(0.072f, 0.076f), new Vector2(0.058f, 0.060f) }, 20), pnt);
        Transform kn = CreatePivot(kName, hip, new Vector3(0f, -0.42f, 0f));
        CreateSphere("KneeCap", kn, Vector3.zero, new Vector3(0.058f, 0.058f, 0.060f), pnt);
        CreatePart("Shin", kn, BuildTube(new Vector3[] { new Vector3(0, 0, 0), new Vector3(0, -0.18f, -0.005f), new Vector3(0, -0.39f, 0.004f) }, new Vector2[] { new Vector2(0.057f, 0.059f), new Vector2(0.054f, 0.058f), new Vector2(0.046f, 0.048f) }, 20), pnt);
        CreatePart("Sole", kn, BuildTube(new Vector3[] { new Vector3(0, -0.47f, 0.042f), new Vector3(0, -0.445f, 0.042f) }, new Vector2[] { new Vector2(0.064f, 0.130f), new Vector2(0.066f, 0.132f) }, 20), sol);
        CreatePart("Shoe", kn, BuildTube(new Vector3[] { new Vector3(0, -0.446f, 0.042f), new Vector3(0, -0.415f, 0.032f), new Vector3(0, -0.382f, -0.002f) }, new Vector2[] { new Vector2(0.063f, 0.126f), new Vector2(0.055f, 0.102f), new Vector2(0.046f, 0.052f) }, 20), sho);
        return kn;
    }
    private Mesh BuildTube(Vector3[] c, Vector2[] r, int seg)
    {
        int rc = c.Length, st = seg + 1; Vector3[] v = new Vector3[rc * st + 2]; Vector2[] uv = new Vector2[v.Length];
        for (int i = 0; i < rc; i++) for (int j = 0; j <= seg; j++) { float u = (float)j / seg, th = u * Mathf.PI * 2f; int idx = i * st + j; v[idx] = c[i] + new Vector3(Mathf.Cos(th) * r[i].x, 0f, Mathf.Sin(th) * r[i].y); uv[idx] = new Vector2(u, (float)i / (rc - 1)); }
        List<int> t = new List<int>();
        for (int i = 0; i < rc - 1; i++) for (int j = 0; j < seg; j++) { int a = i * st + j, b = a + 1, d = (i + 1) * st + j, e = d + 1; t.Add(a); t.Add(d); t.Add(b); t.Add(b); t.Add(d); t.Add(e); }
        int bi = rc * st, ti = bi + 1; v[bi] = c[0]; v[ti] = c[rc - 1];
        for (int j = 0; j < seg; j++) { t.Add(bi); t.Add(j); t.Add(j + 1); t.Add(ti); t.Add((rc - 1) * st + j + 1); t.Add((rc - 1) * st + j); }
        Mesh m = new Mesh { vertices = v, uv = uv, triangles = t.ToArray() }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    private Transform CreatePivot(string n, Transform p, Vector3 lp) { GameObject g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = lp; return g.transform; }
    private void CreatePart(string n, Transform p, Mesh m, Material mat) { GameObject g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; }
    private void CreateSphere(string n, Transform p, Vector3 lp, Vector3 rad, Material mat) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = n; Collider c = g.GetComponent<Collider>(); if (c != null) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); } g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = rad * 2f; g.GetComponent<MeshRenderer>().sharedMaterial = mat; }
    private Material CreateMat(Color col, float sm, float met) { Shader s = Shader.Find("Universal Render Pipeline/Lit"); if (s == null) s = Shader.Find("Standard"); Material m = new Material(s); m.color = col; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met); return m; }
    private void Update()
    {
        if (!Application.isPlaying) { if (needsRebuild || rigRoot == null) { needsRebuild = false; RebuildLook(); } return; }
        if (leftHip == null || rightHip == null) return;
        Vector3 hv = controller != null && controller.enabled ? new Vector3(controller.velocity.x, 0f, controller.velocity.z) : (transform.position - lastPosition) / Mathf.Max(Time.deltaTime, 0.001f);
        lastPosition = transform.position; float spd = hv.magnitude;
        if (isSwimming)
        {
            rigRoot.localRotation = Quaternion.Slerp(rigRoot.localRotation, Quaternion.Euler(74f, 0f, 0f), 8f * Time.deltaTime);
            rigRoot.localPosition = new Vector3(0f, -0.15f, -0.35f);
            swimCycle += Time.deltaTime * (4.5f + spd * 1.4f);
            float s = Mathf.Sin(swimCycle);
            leftShoulder.localRotation = Quaternion.Euler(-95f + s * 68f, 0f, -14f); rightShoulder.localRotation = Quaternion.Euler(-95f - s * 68f, 0f, 14f);
            leftElbow.localRotation = Quaternion.Euler(-22f, 0f, 0f); rightElbow.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            leftHip.localRotation = Quaternion.Euler(s * 26f, 0f, 0f); rightHip.localRotation = Quaternion.Euler(-s * 26f, 0f, 0f);
            leftKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, -s) * 25f, 0f, 0f); rightKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, s) * 25f, 0f, 0f);
            headPivot.localRotation = Quaternion.Euler(-58f, 0f, 0f);
            return;
        }
        rigRoot.localRotation = Quaternion.Slerp(rigRoot.localRotation, Quaternion.identity, 10f * Time.deltaTime);
        rigRoot.localPosition = Vector3.Lerp(rigRoot.localPosition, new Vector3(0f, -1f, 0f), 10f * Time.deltaTime);
        if (spd > 0.15f)
        {
            walkCycle += Time.deltaTime * Mathf.Clamp(spd * 2.1f, 5f, 15f); float sin = Mathf.Sin(walkCycle);
            leftHip.localRotation = Quaternion.Euler(sin * 36f, 0f, 0f); rightHip.localRotation = Quaternion.Euler(-sin * 36f, 0f, 0f);
            leftKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, -sin) * 44f, 0f, 0f); rightKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, sin) * 44f, 0f, 0f);
            leftShoulder.localRotation = Quaternion.Euler(-sin * 30f, 0f, -5f); rightShoulder.localRotation = Quaternion.Euler(sin * 30f, 0f, 5f);
            leftElbow.localRotation = Quaternion.Euler(-14f - Mathf.Max(0f, sin) * 24f, 0f, 0f); rightElbow.localRotation = Quaternion.Euler(-14f - Mathf.Max(0f, -sin) * 24f, 0f, 0f);
            torsoPivot.localPosition = new Vector3(0f, baseTorsoY + Mathf.Abs(Mathf.Cos(walkCycle)) * 0.025f, 0f);
            torsoPivot.localRotation = Quaternion.Euler(4f, sin * 6f, 0f); headPivot.localRotation = Quaternion.Euler(-3f, -sin * 4f, 0f);
        }
        else
        {
            float t = 1f - Mathf.Exp(-10f * Time.deltaTime);
            leftHip.localRotation = Quaternion.Slerp(leftHip.localRotation, Quaternion.identity, t); rightHip.localRotation = Quaternion.Slerp(rightHip.localRotation, Quaternion.identity, t);
            leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, Quaternion.identity, t); rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, Quaternion.identity, t);
            leftShoulder.localRotation = Quaternion.Slerp(leftShoulder.localRotation, Quaternion.Euler(0f, 0f, -5f), t); rightShoulder.localRotation = Quaternion.Slerp(rightShoulder.localRotation, Quaternion.Euler(0f, 0f, 5f), t);
            leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-10f, 0f, 0f), t); rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-10f, 0f, 0f), t);
            torsoPivot.localPosition = new Vector3(0f, baseTorsoY + Mathf.Sin(Time.time * 2.2f) * 0.007f, 0f);
            torsoPivot.localRotation = Quaternion.Slerp(torsoPivot.localRotation, Quaternion.identity, t); headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.identity, t);
        }
    }
}

using UnityEngine;
using System.Collections.Generic;
[ExecuteAlways]
public class OliverHumanCharacter : MonoBehaviour
{
    [Header("Outfit & Look")]
    [SerializeField] private Color skinColor = new Color(0.91f, 0.71f, 0.56f);
    [SerializeField] private Color hairColor = new Color(0.11f, 0.08f, 0.07f);
    [SerializeField] private Color shirtColor = new Color(0.07f, 0.60f, 0.65f);
    [SerializeField] private Color undershirtColor = new Color(0.96f, 0.97f, 0.98f);
    [SerializeField] private Color pantsColor = new Color(0.13f, 0.18f, 0.29f);
    [SerializeField] private Color shoeColor = new Color(0.95f, 0.96f, 0.98f);
    [SerializeField] private bool wearSunglasses = true;
    [Header("Animation")]
    [SerializeField] private float legSwingAngle = 36f;
    [SerializeField] private float armSwingAngle = 30f;
    private Transform rigRoot;
    private Transform torsoPivot;
    private Transform headPivot;
    private Transform leftShoulder;
    private Transform rightShoulder;
    private Transform leftElbow;
    private Transform rightElbow;
    private Transform leftHip;
    private Transform rightHip;
    private Transform leftKnee;
    private Transform rightKnee;
    private CharacterController controller;
    private Vector3 lastPosition;
    private float walkCycle;
    private float baseTorsoY = 0.95f;
    private bool needsRebuild;
    private void OnEnable() { if (Application.isPlaying) EnsureRigBuilt(); else needsRebuild = true; }
    private void OnValidate() { if (!Application.isPlaying) needsRebuild = true; }
    private void Start() { controller = GetComponent<CharacterController>(); lastPosition = transform.position; EnsureRigBuilt(); }
    [ContextMenu("Rebuild Oliver Look")]
    public void RebuildLook()
    {
        Transform existing = transform.Find("OliverVisualRig");
        if (existing != null) { if (Application.isPlaying) Destroy(existing.gameObject); else DestroyImmediate(existing.gameObject); }
        rigRoot = null;
        EnsureRigBuilt();
    }
    private void EnsureRigBuilt()
    {
        MeshRenderer rootRenderer = GetComponent<MeshRenderer>();
        if (rootRenderer != null) { if (Application.isPlaying) Destroy(rootRenderer); else DestroyImmediate(rootRenderer); }
        MeshFilter rootFilter = GetComponent<MeshFilter>();
        if (rootFilter != null) { if (Application.isPlaying) Destroy(rootFilter); else DestroyImmediate(rootFilter); }
        Transform existing = transform.Find("OliverVisualRig");
        if (existing != null)
        {
            bool hasMissingMesh = false;
            MeshFilter[] filters = existing.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++) { if (filters[i].sharedMesh == null) { hasMissingMesh = true; break; } }
            if (!hasMissingMesh && filters.Length > 0) { rigRoot = existing; CachePivots(); return; }
            if (Application.isPlaying) Destroy(existing.gameObject); else DestroyImmediate(existing.gameObject);
        }
        float footY = -1f;
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller != null) footY = controller.center.y - (controller.height * 0.5f);
        GameObject rootObj = new GameObject("OliverVisualRig");
        rigRoot = rootObj.transform;
        rigRoot.SetParent(transform, false);
        rigRoot.localPosition = new Vector3(0f, footY, 0f);
        rigRoot.localRotation = Quaternion.identity;
        Material skinMat = CreateMat("OliverSkin", skinColor, 0.28f);
        Material hairMat = CreateMat("OliverHair", hairColor, 0.18f);
        Material shirtMat = CreateMat("OliverShirt", shirtColor, 0.22f);
        Material underMat = CreateMat("OliverUnder", undershirtColor, 0.15f);
        Material pantsMat = CreateMat("OliverPants", pantsColor, 0.16f);
        Material shoeMat = CreateMat("OliverShoes", shoeColor, 0.35f);
        Material soleMat = CreateMat("OliverSole", new Color(0.12f, 0.13f, 0.15f), 0.2f);
        Material beltMat = CreateMat("OliverBelt", new Color(0.10f, 0.08f, 0.07f), 0.35f);
        Material glassMat = CreateMat("OliverGlasses", new Color(0.04f, 0.05f, 0.07f), 0.88f);
        Material eyeWhiteMat = CreateMat("OliverEyeWhite", Color.white, 0.5f);
        Material irisMat = CreateMat("OliverIris", new Color(0.12f, 0.22f, 0.32f), 0.6f);
        Mesh pelvisMesh = BuildLoftedTube("PelvisMesh", new Vector3[] { new Vector3(0f, 0.86f, 0f), new Vector3(0f, 0.91f, 0.004f), new Vector3(0f, 0.96f, 0.005f) }, new Vector2[] { new Vector2(0.155f, 0.098f), new Vector2(0.168f, 0.106f), new Vector2(0.158f, 0.100f) }, 20, true, true);
        CreateMeshPart("Pelvis", rigRoot, pelvisMesh, Vector3.zero, pantsMat);
        Mesh beltMesh = BuildLoftedTube("BeltMesh", new Vector3[] { new Vector3(0f, 0.945f, 0.005f), new Vector3(0f, 0.972f, 0.005f) }, new Vector2[] { new Vector2(0.161f, 0.103f), new Vector2(0.160f, 0.102f) }, 20, false, false);
        CreateMeshPart("Belt", rigRoot, beltMesh, Vector3.zero, beltMat);
        torsoPivot = CreatePivot("TorsoPivot", rigRoot, new Vector3(0f, baseTorsoY, 0f));
        Mesh torsoMesh = BuildLoftedTube("TorsoMesh", new Vector3[] { new Vector3(0f, -0.01f, 0.004f), new Vector3(0f, 0.08f, 0.006f), new Vector3(0f, 0.21f, 0.014f), new Vector3(0f, 0.34f, 0.020f), new Vector3(0f, 0.43f, 0.006f), new Vector3(0f, 0.48f, 0f) }, new Vector2[] { new Vector2(0.158f, 0.100f), new Vector2(0.150f, 0.095f), new Vector2(0.178f, 0.114f), new Vector2(0.212f, 0.126f), new Vector2(0.188f, 0.102f), new Vector2(0.072f, 0.072f) }, 24, true, true);
        CreateMeshPart("Torso", torsoPivot, torsoMesh, Vector3.zero, shirtMat);
        Mesh chestInsertMesh = BuildLoftedTube("ChestInsertMesh", new Vector3[] { new Vector3(0f, 0.24f, 0.098f), new Vector3(0f, 0.35f, 0.115f), new Vector3(0f, 0.44f, 0.088f) }, new Vector2[] { new Vector2(0.032f, 0.018f), new Vector2(0.056f, 0.022f), new Vector2(0.052f, 0.020f) }, 14, true, true);
        CreateMeshPart("UndershirtV", torsoPivot, chestInsertMesh, Vector3.zero, underMat);
        Mesh collarMesh = BuildLoftedTube("CollarMesh", new Vector3[] { new Vector3(0f, 0.455f, 0.002f), new Vector3(0f, 0.492f, -0.004f) }, new Vector2[] { new Vector2(0.086f, 0.084f), new Vector2(0.076f, 0.076f) }, 18, false, false);
        CreateMeshPart("Collar", torsoPivot, collarMesh, Vector3.zero, shirtMat);
        headPivot = CreatePivot("HeadPivot", torsoPivot, new Vector3(0f, 0.48f, 0f));
        Mesh neckMesh = BuildLoftedTube("NeckMesh", new Vector3[] { new Vector3(0f, -0.01f, 0f), new Vector3(0f, 0.05f, 0.003f), new Vector3(0f, 0.11f, 0.006f) }, new Vector2[] { new Vector2(0.066f, 0.066f), new Vector2(0.058f, 0.060f), new Vector2(0.056f, 0.060f) }, 18, true, true);
        CreateMeshPart("Neck", headPivot, neckMesh, Vector3.zero, skinMat);
        Mesh headMesh = BuildLoftedTube("HeadMesh", new Vector3[] { new Vector3(0f, 0.085f, 0.026f), new Vector3(0f, 0.105f, 0.018f), new Vector3(0f, 0.135f, 0.010f), new Vector3(0f, 0.170f, 0.005f), new Vector3(0f, 0.205f, 0f), new Vector3(0f, 0.245f, -0.004f), new Vector3(0f, 0.282f, -0.008f), new Vector3(0f, 0.308f, -0.010f), new Vector3(0f, 0.322f, -0.010f) }, new Vector2[] { new Vector2(0.032f, 0.038f), new Vector2(0.062f, 0.072f), new Vector2(0.083f, 0.094f), new Vector2(0.095f, 0.104f), new Vector2(0.101f, 0.112f), new Vector2(0.103f, 0.116f), new Vector2(0.093f, 0.107f), new Vector2(0.066f, 0.076f), new Vector2(0.025f, 0.028f) }, 24, true, true);
        CreateMeshPart("Head", headPivot, headMesh, Vector3.zero, skinMat);
        Mesh noseMesh = BuildLoftedTube("NoseMesh", new Vector3[] { new Vector3(0f, 0.165f, 0.104f), new Vector3(0f, 0.178f, 0.118f), new Vector3(0f, 0.208f, 0.106f) }, new Vector2[] { new Vector2(0.013f, 0.012f), new Vector2(0.015f, 0.016f), new Vector2(0.009f, 0.010f) }, 12, true, true);
        CreateMeshPart("Nose", headPivot, noseMesh, Vector3.zero, skinMat);
        CreateEllipsoid("EarLeft", headPivot, new Vector3(-0.102f, 0.192f, -0.005f), new Vector3(0.016f, 0.032f, 0.022f), skinMat);
        CreateEllipsoid("EarRight", headPivot, new Vector3(0.102f, 0.192f, -0.005f), new Vector3(0.016f, 0.032f, 0.022f), skinMat);
        CreateEllipsoid("EyeWhiteL", headPivot, new Vector3(-0.038f, 0.206f, 0.098f), new Vector3(0.020f, 0.012f, 0.012f), eyeWhiteMat);
        CreateEllipsoid("EyeWhiteR", headPivot, new Vector3(0.038f, 0.206f, 0.098f), new Vector3(0.020f, 0.012f, 0.012f), eyeWhiteMat);
        CreateEllipsoid("IrisL", headPivot, new Vector3(-0.038f, 0.206f, 0.105f), new Vector3(0.010f, 0.010f, 0.008f), irisMat);
        CreateEllipsoid("IrisR", headPivot, new Vector3(0.038f, 0.206f, 0.105f), new Vector3(0.010f, 0.010f, 0.008f), irisMat);
        CreateEllipsoid("BrowL", headPivot, new Vector3(-0.039f, 0.222f, 0.103f), new Vector3(0.024f, 0.005f, 0.008f), hairMat);
        CreateEllipsoid("BrowR", headPivot, new Vector3(0.039f, 0.222f, 0.103f), new Vector3(0.024f, 0.005f, 0.008f), hairMat);
        Mesh hairCapMesh = BuildLoftedTube("HairCapMesh", new Vector3[] { new Vector3(0f, 0.165f, -0.036f), new Vector3(0f, 0.215f, -0.022f), new Vector3(0f, 0.255f, -0.008f), new Vector3(0f, 0.292f, -0.004f), new Vector3(0f, 0.322f, 0.002f), new Vector3(0f, 0.336f, 0.006f) }, new Vector2[] { new Vector2(0.096f, 0.088f), new Vector2(0.106f, 0.104f), new Vector2(0.110f, 0.120f), new Vector2(0.102f, 0.116f), new Vector2(0.076f, 0.090f), new Vector2(0.032f, 0.042f) }, 22, true, true);
        CreateMeshPart("HairCap", headPivot, hairCapMesh, Vector3.zero, hairMat);
        CreateEllipsoid("HairQuiff", headPivot, new Vector3(0f, 0.308f, 0.048f), new Vector3(0.084f, 0.034f, 0.068f), hairMat);
        if (wearSunglasses)
        {
            CreateEllipsoid("ShadeLeft", headPivot, new Vector3(-0.042f, 0.205f, 0.112f), new Vector3(0.034f, 0.019f, 0.010f), glassMat);
            CreateEllipsoid("ShadeRight", headPivot, new Vector3(0.042f, 0.205f, 0.112f), new Vector3(0.034f, 0.019f, 0.010f), glassMat);
            CreateEllipsoid("ShadeBridge", headPivot, new Vector3(0f, 0.211f, 0.115f), new Vector3(0.082f, 0.005f, 0.008f), glassMat);
        }
        leftShoulder = CreatePivot("LeftShoulder", torsoPivot, new Vector3(-0.222f, 0.405f, 0.005f));
        leftElbow = BuildArticulatedArm(leftShoulder, "LeftElbow", shirtMat, skinMat);
        rightShoulder = CreatePivot("RightShoulder", torsoPivot, new Vector3(0.222f, 0.405f, 0.005f));
        rightElbow = BuildArticulatedArm(rightShoulder, "RightElbow", shirtMat, skinMat);
        leftHip = CreatePivot("LeftHip", rigRoot, new Vector3(-0.098f, 0.89f, 0f));
        leftKnee = BuildArticulatedLeg(leftHip, "LeftKnee", pantsMat, shoeMat, soleMat);
        rightHip = CreatePivot("RightHip", rigRoot, new Vector3(0.098f, 0.89f, 0f));
        rightKnee = BuildArticulatedLeg(rightHip, "RightKnee", pantsMat, shoeMat, soleMat);
    }
    private void CachePivots()
    {
        if (rigRoot == null) return;
        torsoPivot = rigRoot.Find("TorsoPivot");
        if (torsoPivot != null)
        {
            headPivot = torsoPivot.Find("HeadPivot");
            leftShoulder = torsoPivot.Find("LeftShoulder");
            rightShoulder = torsoPivot.Find("RightShoulder");
            if (leftShoulder != null) leftElbow = leftShoulder.Find("LeftElbow");
            if (rightShoulder != null) rightElbow = rightShoulder.Find("RightElbow");
        }
        leftHip = rigRoot.Find("LeftHip");
        rightHip = rigRoot.Find("RightHip");
        if (leftHip != null) leftKnee = leftHip.Find("LeftKnee");
        if (rightHip != null) rightKnee = rightHip.Find("RightKnee");
    }
    private Transform BuildArticulatedArm(Transform shoulder, string elbowName, Material sleeveMat, Material skinMat)
    {
        CreateEllipsoid("ShoulderCap", shoulder, Vector3.zero, new Vector3(0.062f, 0.062f, 0.062f), sleeveMat);
        Mesh sleeveMesh = BuildLoftedTube("SleeveMesh", new Vector3[] { new Vector3(0f, 0.01f, 0f), new Vector3(0f, -0.07f, 0f), new Vector3(0f, -0.145f, 0f) }, new Vector2[] { new Vector2(0.060f, 0.060f), new Vector2(0.058f, 0.058f), new Vector2(0.055f, 0.055f) }, 16, true, true);
        CreateMeshPart("Sleeve", shoulder, sleeveMesh, Vector3.zero, sleeveMat);
        Mesh upperArmMesh = BuildLoftedTube("UpperArmMesh", new Vector3[] { new Vector3(0f, -0.13f, 0f), new Vector3(0f, -0.20f, 0.003f), new Vector3(0f, -0.27f, 0f) }, new Vector2[] { new Vector2(0.048f, 0.048f), new Vector2(0.046f, 0.048f), new Vector2(0.040f, 0.040f) }, 16, true, true);
        CreateMeshPart("UpperArm", shoulder, upperArmMesh, Vector3.zero, skinMat);
        Transform elbow = CreatePivot(elbowName, shoulder, new Vector3(0f, -0.27f, 0f));
        CreateEllipsoid("ElbowCap", elbow, Vector3.zero, new Vector3(0.041f, 0.041f, 0.041f), skinMat);
        Mesh forearmMesh = BuildLoftedTube("ForearmMesh", new Vector3[] { new Vector3(0f, 0f, 0f), new Vector3(0f, -0.10f, 0.005f), new Vector3(0f, -0.23f, 0.008f) }, new Vector2[] { new Vector2(0.041f, 0.041f), new Vector2(0.038f, 0.039f), new Vector2(0.029f, 0.032f) }, 16, true, true);
        CreateMeshPart("Forearm", elbow, forearmMesh, Vector3.zero, skinMat);
        CreateEllipsoid("HandPalm", elbow, new Vector3(0f, -0.275f, 0.010f), new Vector3(0.026f, 0.045f, 0.036f), skinMat);
        CreateEllipsoid("Thumb", elbow, new Vector3(0f, -0.265f, 0.042f), new Vector3(0.013f, 0.022f, 0.014f), skinMat);
        return elbow;
    }
    private Transform BuildArticulatedLeg(Transform hip, string kneeName, Material pantsMat, Material shoeMat, Material soleMat)
    {
        CreateEllipsoid("HipCap", hip, Vector3.zero, new Vector3(0.078f, 0.075f, 0.078f), pantsMat);
        Mesh thighMesh = BuildLoftedTube("ThighMesh", new Vector3[] { new Vector3(0f, 0.01f, 0f), new Vector3(0f, -0.20f, 0.005f), new Vector3(0f, -0.41f, 0f) }, new Vector2[] { new Vector2(0.078f, 0.080f), new Vector2(0.068f, 0.072f), new Vector2(0.056f, 0.058f) }, 18, true, true);
        CreateMeshPart("Thigh", hip, thighMesh, Vector3.zero, pantsMat);
        Transform knee = CreatePivot(kneeName, hip, new Vector3(0f, -0.41f, 0f));
        CreateEllipsoid("KneeCap", knee, Vector3.zero, new Vector3(0.056f, 0.056f, 0.058f), pantsMat);
        Mesh shinMesh = BuildLoftedTube("ShinMesh", new Vector3[] { new Vector3(0f, 0f, 0f), new Vector3(0f, -0.16f, -0.006f), new Vector3(0f, -0.35f, 0f), new Vector3(0f, -0.395f, 0.004f) }, new Vector2[] { new Vector2(0.055f, 0.057f), new Vector2(0.054f, 0.060f), new Vector2(0.045f, 0.048f), new Vector2(0.047f, 0.050f) }, 18, true, true);
        CreateMeshPart("Shin", knee, shinMesh, Vector3.zero, pantsMat);
        Mesh soleMesh = BuildLoftedTube("SoleMesh", new Vector3[] { new Vector3(0f, -0.48f, 0.042f), new Vector3(0f, -0.456f, 0.042f) }, new Vector2[] { new Vector2(0.062f, 0.128f), new Vector2(0.064f, 0.130f) }, 20, true, true);
        CreateMeshPart("Sole", knee, soleMesh, Vector3.zero, soleMat);
        Mesh shoeMesh = BuildLoftedTube("ShoeMesh", new Vector3[] { new Vector3(0f, -0.457f, 0.042f), new Vector3(0f, -0.432f, 0.040f), new Vector3(0f, -0.408f, 0.016f), new Vector3(0f, -0.388f, -0.004f) }, new Vector2[] { new Vector2(0.061f, 0.125f), new Vector2(0.057f, 0.114f), new Vector2(0.049f, 0.080f), new Vector2(0.045f, 0.052f) }, 20, true, true);
        CreateMeshPart("ShoeUpper", knee, shoeMesh, Vector3.zero, shoeMat);
        return knee;
    }
    private Mesh BuildLoftedTube(string meshName, Vector3[] centers, Vector2[] radii, int radialSegments, bool capBottom, bool capTop)
    {
        int ringCount = centers.Length;
        int stride = radialSegments + 1;
        int extraVerts = (capBottom ? 1 : 0) + (capTop ? 1 : 0);
        Vector3[] verts = new Vector3[ringCount * stride + extraVerts];
        Vector2[] uvs = new Vector2[verts.Length];
        for (int r = 0; r < ringCount; r++)
        {
            float v = ringCount > 1 ? (float)r / (ringCount - 1) : 0f;
            for (int i = 0; i <= radialSegments; i++)
            {
                float u = (float)i / radialSegments;
                float theta = u * Mathf.PI * 2f;
                int idx = r * stride + i;
                verts[idx] = centers[r] + new Vector3(Mathf.Cos(theta) * radii[r].x, 0f, Mathf.Sin(theta) * radii[r].y);
                uvs[idx] = new Vector2(u, v);
            }
        }
        List<int> tris = new List<int>();
        for (int r = 0; r < ringCount - 1; r++)
        {
            for (int i = 0; i < radialSegments; i++)
            {
                int a = r * stride + i;
                int b = a + 1;
                int c = (r + 1) * stride + i;
                int d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }
        int nextVert = ringCount * stride;
        if (capBottom)
        {
            int botIdx = nextVert++;
            verts[botIdx] = centers[0];
            uvs[botIdx] = new Vector2(0.5f, 0f);
            for (int i = 0; i < radialSegments; i++) { tris.Add(botIdx); tris.Add(i); tris.Add(i + 1); }
        }
        if (capTop)
        {
            int topIdx = nextVert++;
            int topStart = (ringCount - 1) * stride;
            verts[topIdx] = centers[ringCount - 1];
            uvs[topIdx] = new Vector2(0.5f, 1f);
            for (int i = 0; i < radialSegments; i++) { tris.Add(topIdx); tris.Add(topStart + i + 1); tris.Add(topStart + i); }
        }
        Mesh mesh = new Mesh { name = meshName };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        Vector3[] norms = mesh.normals;
        for (int r = 0; r < ringCount; r++)
        {
            int f = r * stride;
            int l = f + radialSegments;
            Vector3 avg = (norms[f] + norms[l]).normalized;
            norms[f] = avg;
            norms[l] = avg;
        }
        mesh.normals = norms;
        mesh.RecalculateBounds();
        return mesh;
    }
    private Transform CreatePivot(string objName, Transform parent, Vector3 localPos) { GameObject go = new GameObject(objName); go.transform.SetParent(parent, false); go.transform.localPosition = localPos; return go.transform; }
    private void CreateMeshPart(string partName, Transform parent, Mesh mesh, Vector3 localPos, Material mat)
    {
        GameObject part = new GameObject(partName);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        MeshFilter mf = part.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = part.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
    }
    private void CreateEllipsoid(string partName, Transform parent, Vector3 localPos, Vector3 radii, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        part.name = partName;
        Collider col = part.GetComponent<Collider>();
        if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = radii * 2f;
        MeshRenderer mr = part.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;
    }
    private Material CreateMat(string matName, Color col, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.name = matName;
        mat.color = col;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }
    private void Update()
    {
        if (!Application.isPlaying) { if (needsRebuild || rigRoot == null) { needsRebuild = false; RebuildLook(); } return; }
        if (leftHip == null || rightHip == null) return;
        Vector3 horizVel = Vector3.zero;
        if (controller != null && controller.enabled) horizVel = new Vector3(controller.velocity.x, 0f, controller.velocity.z);
        else { Vector3 delta = transform.position - lastPosition; if (Time.deltaTime > 0.0001f) horizVel = new Vector3(delta.x, 0f, delta.z) / Time.deltaTime; }
        lastPosition = transform.position;
        float speed = horizVel.magnitude;
        if (speed > 0.15f)
        {
            walkCycle += Time.deltaTime * Mathf.Clamp(speed * 2.1f, 5f, 15f);
            float sin = Mathf.Sin(walkCycle);
            float legAngle = sin * legSwingAngle;
            float armAngle = -sin * armSwingAngle;
            leftHip.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
            rightHip.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, -sin) * 44f, 0f, 0f);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, sin) * 44f, 0f, 0f);
            if (leftShoulder != null) leftShoulder.localRotation = Quaternion.Euler(armAngle, 0f, -5f);
            if (rightShoulder != null) rightShoulder.localRotation = Quaternion.Euler(-armAngle, 0f, 5f);
            if (leftElbow != null) leftElbow.localRotation = Quaternion.Euler(-14f - Mathf.Max(0f, sin) * 24f, 0f, 0f);
            if (rightElbow != null) rightElbow.localRotation = Quaternion.Euler(-14f - Mathf.Max(0f, -sin) * 24f, 0f, 0f);
            if (torsoPivot != null)
            {
                torsoPivot.localPosition = new Vector3(0f, baseTorsoY + Mathf.Abs(Mathf.Cos(walkCycle)) * 0.025f, 0f);
                torsoPivot.localRotation = Quaternion.Euler(4f, sin * 6f, 0f);
            }
            if (headPivot != null) headPivot.localRotation = Quaternion.Euler(-3f, -sin * 4f, 0f);
        }
        else
        {
            float t = 1f - Mathf.Exp(-10f * Time.deltaTime);
            leftHip.localRotation = Quaternion.Slerp(leftHip.localRotation, Quaternion.identity, t);
            rightHip.localRotation = Quaternion.Slerp(rightHip.localRotation, Quaternion.identity, t);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, Quaternion.identity, t);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, Quaternion.identity, t);
            if (leftShoulder != null) leftShoulder.localRotation = Quaternion.Slerp(leftShoulder.localRotation, Quaternion.Euler(0f, 0f, -5f), t);
            if (rightShoulder != null) rightShoulder.localRotation = Quaternion.Slerp(rightShoulder.localRotation, Quaternion.Euler(0f, 0f, 5f), t);
            if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-10f, 0f, 0f), t);
            if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-10f, 0f, 0f), t);
            if (torsoPivot != null)
            {
                torsoPivot.localPosition = new Vector3(0f, baseTorsoY + Mathf.Sin(Time.time * 2.2f) * 0.007f, 0f);
                torsoPivot.localRotation = Quaternion.Slerp(torsoPivot.localRotation, Quaternion.identity, t);
            }
            if (headPivot != null) headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.identity, t);
        }
    }
}

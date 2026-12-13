using UnityEngine;
[ExecuteAlways]
public class OliverHumanCharacter : MonoBehaviour
{
    [Header("Outfit & Look")]
    [SerializeField] private Color skinColor = new Color(0.91f, 0.71f, 0.55f);
    [SerializeField] private Color hairColor = new Color(0.11f, 0.08f, 0.07f);
    [SerializeField] private Color shirtColor = new Color(0.08f, 0.62f, 0.66f);
    [SerializeField] private Color undershirtColor = new Color(0.95f, 0.96f, 0.98f);
    [SerializeField] private Color pantsColor = new Color(0.12f, 0.17f, 0.28f);
    [SerializeField] private Color shoeColor = new Color(0.94f, 0.95f, 0.97f);
    [SerializeField] private bool wearSunglasses = true;
    [Header("Animation")]
    [SerializeField] private float legSwingAngle = 38f;
    [SerializeField] private float armSwingAngle = 32f;
    private Transform rigRoot;
    private Transform torsoPivot;
    private Transform leftShoulder;
    private Transform rightShoulder;
    private Transform leftHip;
    private Transform rightHip;
    private CharacterController controller;
    private Vector3 lastPosition;
    private float walkCycle;
    private float baseTorsoY = 0.94f;
    private bool needsRebuild;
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
        if (existing != null) { rigRoot = existing; CachePivots(); return; }
        float footY = -1f;
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller != null) footY = controller.center.y - (controller.height * 0.5f);
        GameObject rootObj = new GameObject("OliverVisualRig");
        rigRoot = rootObj.transform;
        rigRoot.SetParent(transform, false);
        rigRoot.localPosition = new Vector3(0f, footY, 0f);
        rigRoot.localRotation = Quaternion.identity;
        Material skinMat = CreateMat("OliverSkin", skinColor, 0.25f);
        Material hairMat = CreateMat("OliverHair", hairColor, 0.15f);
        Material shirtMat = CreateMat("OliverShirt", shirtColor, 0.2f);
        Material underMat = CreateMat("OliverUnder", undershirtColor, 0.15f);
        Material pantsMat = CreateMat("OliverPants", pantsColor, 0.15f);
        Material shoeMat = CreateMat("OliverShoes", shoeColor, 0.35f);
        Material soleMat = CreateMat("OliverSole", new Color(0.12f, 0.13f, 0.15f), 0.2f);
        Material glassMat = CreateMat("OliverGlasses", new Color(0.05f, 0.06f, 0.08f), 0.85f);
        Material eyeMat = CreateMat("OliverEyes", new Color(0.08f, 0.08f, 0.1f), 0.5f);
        CreatePart("Pelvis", rigRoot, PrimitiveType.Cube, new Vector3(0f, 0.90f, 0f), new Vector3(0.35f, 0.15f, 0.21f), pantsMat);
        torsoPivot = CreatePivot("TorsoPivot", rigRoot, new Vector3(0f, baseTorsoY, 0f));
        CreatePart("Chest", torsoPivot, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(0.42f, 0.48f, 0.23f), shirtMat);
        CreatePart("Undershirt", torsoPivot, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0.11f), new Vector3(0.12f, 0.46f, 0.025f), underMat);
        CreatePart("CollarLeft", torsoPivot, PrimitiveType.Cube, new Vector3(-0.09f, 0.48f, 0.09f), new Vector3(0.10f, 0.06f, 0.08f), shirtMat);
        CreatePart("CollarRight", torsoPivot, PrimitiveType.Cube, new Vector3(0.09f, 0.48f, 0.09f), new Vector3(0.10f, 0.06f, 0.08f), shirtMat);
        Transform headPivot = CreatePivot("HeadPivot", torsoPivot, new Vector3(0f, 0.51f, 0f));
        CreatePart("Neck", headPivot, PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.12f, 0.06f, 0.12f), skinMat);
        CreatePart("Head", headPivot, PrimitiveType.Sphere, new Vector3(0f, 0.20f, 0.01f), new Vector3(0.25f, 0.29f, 0.26f), skinMat);
        CreatePart("Nose", headPivot, PrimitiveType.Cube, new Vector3(0f, 0.19f, 0.14f), new Vector3(0.035f, 0.055f, 0.04f), skinMat);
        CreatePart("HairTop", headPivot, PrimitiveType.Sphere, new Vector3(0f, 0.28f, -0.01f), new Vector3(0.265f, 0.18f, 0.28f), hairMat);
        CreatePart("HairQuiff", headPivot, PrimitiveType.Cube, new Vector3(0f, 0.33f, 0.07f), new Vector3(0.20f, 0.08f, 0.14f), hairMat);
        CreatePart("HairBack", headPivot, PrimitiveType.Cube, new Vector3(0f, 0.21f, -0.10f), new Vector3(0.24f, 0.18f, 0.09f), hairMat);
        CreatePart("EyeLeft", headPivot, PrimitiveType.Sphere, new Vector3(-0.055f, 0.21f, 0.125f), new Vector3(0.03f, 0.03f, 0.02f), eyeMat);
        CreatePart("EyeRight", headPivot, PrimitiveType.Sphere, new Vector3(0.055f, 0.21f, 0.125f), new Vector3(0.03f, 0.03f, 0.02f), eyeMat);
        if (wearSunglasses)
        {
            CreatePart("ShadesBridge", headPivot, PrimitiveType.Cube, new Vector3(0f, 0.215f, 0.142f), new Vector3(0.22f, 0.018f, 0.02f), glassMat);
            CreatePart("ShadeLeft", headPivot, PrimitiveType.Cube, new Vector3(-0.058f, 0.205f, 0.142f), new Vector3(0.085f, 0.048f, 0.02f), glassMat);
            CreatePart("ShadeRight", headPivot, PrimitiveType.Cube, new Vector3(0.058f, 0.205f, 0.142f), new Vector3(0.085f, 0.048f, 0.02f), glassMat);
        }
        leftShoulder = CreatePivot("LeftShoulder", torsoPivot, new Vector3(-0.27f, 0.44f, 0f));
        BuildArm(leftShoulder, shirtMat, skinMat);
        rightShoulder = CreatePivot("RightShoulder", torsoPivot, new Vector3(0.27f, 0.44f, 0f));
        BuildArm(rightShoulder, shirtMat, skinMat);
        leftHip = CreatePivot("LeftHip", rigRoot, new Vector3(-0.105f, 0.86f, 0f));
        BuildLeg(leftHip, pantsMat, shoeMat, soleMat);
        rightHip = CreatePivot("RightHip", rigRoot, new Vector3(0.105f, 0.86f, 0f));
        BuildLeg(rightHip, pantsMat, shoeMat, soleMat);
    }
    private void CachePivots()
    {
        if (rigRoot == null) return;
        torsoPivot = rigRoot.Find("TorsoPivot");
        if (torsoPivot != null) { leftShoulder = torsoPivot.Find("LeftShoulder"); rightShoulder = torsoPivot.Find("RightShoulder"); }
        leftHip = rigRoot.Find("LeftHip");
        rightHip = rigRoot.Find("RightHip");
    }
    private void BuildArm(Transform shoulder, Material sleeveMat, Material skinMat)
    {
        CreatePart("Sleeve", shoulder, PrimitiveType.Capsule, new Vector3(0f, -0.11f, 0f), new Vector3(0.125f, 0.12f, 0.125f), sleeveMat);
        CreatePart("Forearm", shoulder, PrimitiveType.Capsule, new Vector3(0f, -0.31f, 0.015f), new Vector3(0.10f, 0.13f, 0.10f), skinMat);
        CreatePart("Hand", shoulder, PrimitiveType.Sphere, new Vector3(0f, -0.46f, 0.025f), new Vector3(0.095f, 0.11f, 0.085f), skinMat);
    }
    private void BuildLeg(Transform hip, Material pantsMat, Material shoeMat, Material soleMat)
    {
        CreatePart("Thigh", hip, PrimitiveType.Capsule, new Vector3(0f, -0.20f, 0f), new Vector3(0.155f, 0.21f, 0.155f), pantsMat);
        CreatePart("Shin", hip, PrimitiveType.Capsule, new Vector3(0f, -0.54f, 0f), new Vector3(0.135f, 0.20f, 0.135f), pantsMat);
        CreatePart("Shoe", hip, PrimitiveType.Cube, new Vector3(0f, -0.79f, 0.045f), new Vector3(0.145f, 0.09f, 0.26f), shoeMat);
        CreatePart("Sole", hip, PrimitiveType.Cube, new Vector3(0f, -0.845f, 0.045f), new Vector3(0.15f, 0.025f, 0.27f), soleMat);
    }
    private Transform CreatePivot(string objName, Transform parent, Vector3 localPos) { GameObject go = new GameObject(objName); go.transform.SetParent(parent, false); go.transform.localPosition = localPos; return go.transform; }
    private void CreatePart(string partName, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        Collider col = part.GetComponent<Collider>();
        if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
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
            float legAngle = Mathf.Sin(walkCycle) * legSwingAngle;
            float armAngle = -Mathf.Sin(walkCycle) * armSwingAngle;
            leftHip.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
            rightHip.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
            if (leftShoulder != null) leftShoulder.localRotation = Quaternion.Euler(armAngle, 0f, -4f);
            if (rightShoulder != null) rightShoulder.localRotation = Quaternion.Euler(-armAngle, 0f, 4f);
            if (torsoPivot != null) torsoPivot.localPosition = new Vector3(0f, baseTorsoY + Mathf.Abs(Mathf.Cos(walkCycle)) * 0.028f, 0f);
        }
        else
        {
            float t = 1f - Mathf.Exp(-10f * Time.deltaTime);
            leftHip.localRotation = Quaternion.Slerp(leftHip.localRotation, Quaternion.identity, t);
            rightHip.localRotation = Quaternion.Slerp(rightHip.localRotation, Quaternion.identity, t);
            if (leftShoulder != null) leftShoulder.localRotation = Quaternion.Slerp(leftShoulder.localRotation, Quaternion.Euler(0f, 0f, -4f), t);
            if (rightShoulder != null) rightShoulder.localRotation = Quaternion.Slerp(rightShoulder.localRotation, Quaternion.Euler(0f, 0f, 4f), t);
            if (torsoPivot != null) torsoPivot.localPosition = new Vector3(0f, baseTorsoY + Mathf.Sin(Time.time * 2.2f) * 0.008f, 0f);
        }
    }
}

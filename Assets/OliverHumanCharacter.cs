using UnityEngine;
public class OliverHumanCharacter : MonoBehaviour
{
    private Transform chest, neck, head, armL, foreArmL, armR, foreArmR, thighL, calfL, thighR, calfR;
    private bool isSwimming, isRiding; private Vector3 lastPos; private float animT;
    private void Awake() { BuildRealisticOliver(); }
    private void Start() { lastPos = transform.position; }
    public void SetSwimmingState(bool s) { isSwimming = s; }
    public void SetRidingState(bool r) { isRiding = r; }
    private void BuildRealisticOliver()
    {
        foreach (MeshRenderer mr in GetComponentsInChildren<MeshRenderer>(true)) mr.enabled = false;
        Transform old = transform.Find("OliverRealisticRig"); if (old != null) Destroy(old.gameObject);
        GameObject rig = new GameObject("OliverRealisticRig"); rig.transform.SetParent(transform, false); rig.transform.localPosition = new Vector3(0f, -0.92f, 0f);
        Material skin = Mat(new Color(0.90f, 0.71f, 0.56f), 0.35f, false);
        Material shirt = Mat(new Color(0.06f, 0.64f, 0.72f), 0.25f, false);
        Material undershirt = Mat(new Color(0.96f, 0.97f, 0.98f), 0.2f, false);
        Material jeans = Mat(new Color(0.11f, 0.17f, 0.30f), 0.22f, false);
        Material beltM = Mat(new Color(0.14f, 0.10f, 0.08f), 0.4f, false);
        Material gold = Mat(new Color(0.95f, 0.80f, 0.25f), 0.85f, false);
        Material shoeM = Mat(new Color(0.95f, 0.95f, 0.97f), 0.45f, false);
        Material hairM = Mat(new Color(0.10f, 0.08f, 0.07f), 0.3f, false);
        Material eyeM = Mat(new Color(0.08f, 0.08f, 0.10f), 0.8f, false);
        Part(PrimitiveType.Cube, "Pelvis", rig.transform, new Vector3(0f, 0.92f, 0f), new Vector3(0.38f, 0.16f, 0.22f), jeans);
        Part(PrimitiveType.Cube, "Belt", rig.transform, new Vector3(0f, 0.99f, 0f), new Vector3(0.395f, 0.05f, 0.235f), beltM);
        Part(PrimitiveType.Cube, "Buckle", rig.transform, new Vector3(0f, 0.99f, 0.12f), new Vector3(0.07f, 0.055f, 0.02f), gold);
        chest = Joint("ChestJoint", rig.transform, new Vector3(0f, 1.00f, 0f));
        Part(PrimitiveType.Cube, "LowerTorso", chest, new Vector3(0f, 0.14f, 0f), new Vector3(0.39f, 0.26f, 0.22f), shirt);
        Part(PrimitiveType.Cube, "UpperChest", chest, new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.24f, 0.25f), shirt);
        Part(PrimitiveType.Cube, "VNeckTee", chest, new Vector3(0f, 0.34f, 0.122f), new Vector3(0.13f, 0.22f, 0.02f), undershirt);
        Part(PrimitiveType.Cube, "CollarL", chest, new Vector3(-0.09f, 0.46f, 0.11f), new Vector3(0.08f, 0.06f, 0.06f), shirt).transform.localRotation = Quaternion.Euler(15f, 0f, -18f);
        Part(PrimitiveType.Cube, "CollarR", chest, new Vector3(0.09f, 0.46f, 0.11f), new Vector3(0.08f, 0.06f, 0.06f), shirt).transform.localRotation = Quaternion.Euler(15f, 0f, 18f);
        neck = Joint("NeckJoint", chest, new Vector3(0f, 0.48f, 0f));
        Part(PrimitiveType.Cylinder, "NeckCyl", neck, new Vector3(0f, 0.05f, 0f), new Vector3(0.12f, 0.06f, 0.12f), skin);
        head = Joint("HeadJoint", neck, new Vector3(0f, 0.11f, 0f));
        Part(PrimitiveType.Sphere, "Cranium", head, new Vector3(0f, 0.13f, 0f), new Vector3(0.23f, 0.26f, 0.24f), skin);
        Part(PrimitiveType.Cube, "Jaw", head, new Vector3(0f, 0.05f, 0.03f), new Vector3(0.16f, 0.10f, 0.17f), skin);
        Part(PrimitiveType.Cube, "Nose", head, new Vector3(0f, 0.12f, 0.12f), new Vector3(0.03f, 0.05f, 0.04f), skin);
        Part(PrimitiveType.Sphere, "EyeL", head, new Vector3(-0.045f, 0.145f, 0.105f), new Vector3(0.026f, 0.022f, 0.02f), eyeM);
        Part(PrimitiveType.Sphere, "EyeR", head, new Vector3(0.045f, 0.145f, 0.105f), new Vector3(0.026f, 0.022f, 0.02f), eyeM);
        Part(PrimitiveType.Sphere, "HairTop", head, new Vector3(0f, 0.19f, -0.01f), new Vector3(0.245f, 0.17f, 0.255f), hairM);
        Part(PrimitiveType.Cube, "HairQuiff", head, new Vector3(0f, 0.24f, 0.05f), new Vector3(0.17f, 0.07f, 0.16f), hairM).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        armL = Joint("ShoulderL", chest, new Vector3(-0.27f, 0.41f, 0f));
        Part(PrimitiveType.Sphere, "DeltoidL", armL, Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), shirt);
        Part(PrimitiveType.Cylinder, "SleeveL", armL, new Vector3(0f, -0.08f, 0f), new Vector3(0.12f, 0.08f, 0.12f), shirt);
        Part(PrimitiveType.Cylinder, "UpperArmL", armL, new Vector3(0f, -0.17f, 0f), new Vector3(0.10f, 0.11f, 0.10f), skin);
        foreArmL = Joint("ElbowL", armL, new Vector3(0f, -0.28f, 0f));
        Part(PrimitiveType.Cylinder, "ForeArmL", foreArmL, new Vector3(0f, -0.11f, 0f), new Vector3(0.088f, 0.11f, 0.088f), skin);
        Part(PrimitiveType.Cube, "Watch", foreArmL, new Vector3(0f, -0.20f, 0f), new Vector3(0.095f, 0.03f, 0.095f), gold);
        Part(PrimitiveType.Cube, "HandL", foreArmL, new Vector3(0f, -0.25f, 0.01f), new Vector3(0.075f, 0.09f, 0.095f), skin);
        armR = Joint("ShoulderR", chest, new Vector3(0.27f, 0.41f, 0f));
        Part(PrimitiveType.Sphere, "DeltoidR", armR, Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), shirt);
        Part(PrimitiveType.Cylinder, "SleeveR", armR, new Vector3(0f, -0.08f, 0f), new Vector3(0.12f, 0.08f, 0.12f), shirt);
        Part(PrimitiveType.Cylinder, "UpperArmR", armR, new Vector3(0f, -0.17f, 0f), new Vector3(0.10f, 0.11f, 0.10f), skin);
        foreArmR = Joint("ElbowR", armR, new Vector3(0f, -0.28f, 0f));
        Part(PrimitiveType.Cylinder, "ForeArmR", foreArmR, new Vector3(0f, -0.11f, 0f), new Vector3(0.088f, 0.11f, 0.088f), skin);
        Part(PrimitiveType.Cube, "HandR", foreArmR, new Vector3(0f, -0.25f, 0.01f), new Vector3(0.075f, 0.09f, 0.095f), skin);
        thighL = Joint("HipL", rig.transform, new Vector3(-0.105f, 0.86f, 0f));
        Part(PrimitiveType.Cylinder, "ThighMeshL", thighL, new Vector3(0f, -0.20f, 0f), new Vector3(0.155f, 0.21f, 0.165f), jeans);
        calfL = Joint("KneeL", thighL, new Vector3(0f, -0.41f, 0f));
        Part(PrimitiveType.Cylinder, "CalfMeshL", calfL, new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.19f, 0.14f), jeans);
        Part(PrimitiveType.Cube, "ShoeL", calfL, new Vector3(0f, -0.40f, 0.045f), new Vector3(0.135f, 0.085f, 0.24f), shoeM);
        thighR = Joint("HipR", rig.transform, new Vector3(0.105f, 0.86f, 0f));
        Part(PrimitiveType.Cylinder, "ThighMeshR", thighR, new Vector3(0f, -0.20f, 0f), new Vector3(0.155f, 0.21f, 0.165f), jeans);
        calfR = Joint("KneeR", thighR, new Vector3(0f, -0.41f, 0f));
        Part(PrimitiveType.Cylinder, "CalfMeshR", calfR, new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.19f, 0.14f), jeans);
        Part(PrimitiveType.Cube, "ShoeR", calfR, new Vector3(0f, -0.40f, 0.045f), new Vector3(0.135f, 0.085f, 0.24f), shoeM);
    }
    private void Update()
    {
        if (chest == null) return;
        Vector3 d = transform.position - lastPos; d.y = 0f; float spd = d.magnitude / Mathf.Max(Time.deltaTime, 0.0001f); lastPos = transform.position;
        animT += Time.deltaTime * Mathf.Clamp(spd * 1.4f, 1.5f, 11f);
        if (isRiding)
        {
            chest.localRotation = Quaternion.Euler(18f, 0f, 0f); head.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            armL.localRotation = Quaternion.Euler(-62f, 12f, -10f); foreArmL.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            armR.localRotation = Quaternion.Euler(-62f, -12f, 10f); foreArmR.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            thighL.localRotation = Quaternion.Euler(-52f, 16f, -12f); calfL.localRotation = Quaternion.Euler(64f, 0f, 0f);
            thighR.localRotation = Quaternion.Euler(-52f, -16f, 12f); calfR.localRotation = Quaternion.Euler(64f, 0f, 0f);
            return;
        }
        if (isSwimming)
        {
            chest.localRotation = Quaternion.Euler(76f, Mathf.Sin(animT * 0.8f) * 12f, 0f); head.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            armL.localRotation = Quaternion.Euler(-150f + Mathf.Sin(animT) * 55f, 0f, -12f); foreArmL.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            armR.localRotation = Quaternion.Euler(-150f - Mathf.Sin(animT) * 55f, 0f, 12f); foreArmR.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            thighL.localRotation = Quaternion.Euler(70f + Mathf.Sin(animT * 1.6f) * 22f, 0f, 0f); calfL.localRotation = Quaternion.Euler(15f, 0f, 0f);
            thighR.localRotation = Quaternion.Euler(70f - Mathf.Sin(animT * 1.6f) * 22f, 0f, 0f); calfR.localRotation = Quaternion.Euler(15f, 0f, 0f);
            return;
        }
        if (spd > 0.25f)
        {
            float amp = Mathf.Clamp(spd * 5.2f, 22f, 48f); float s = Mathf.Sin(animT); float c = Mathf.Cos(animT);
            chest.localRotation = Quaternion.Euler(6f, -s * 7f, 0f); head.localRotation = Quaternion.Euler(-4f, s * 5f, 0f);
            thighL.localRotation = Quaternion.Euler(s * amp, 0f, 0f); calfL.localRotation = Quaternion.Euler(Mathf.Max(0f, -c * amp * 1.1f), 0f, 0f);
            thighR.localRotation = Quaternion.Euler(-s * amp, 0f, 0f); calfR.localRotation = Quaternion.Euler(Mathf.Max(0f, c * amp * 1.1f), 0f, 0f);
            armL.localRotation = Quaternion.Euler(-s * amp * 0.85f, 0f, -4f); foreArmL.localRotation = Quaternion.Euler(-18f - Mathf.Max(0f, s * 22f), 0f, 0f);
            armR.localRotation = Quaternion.Euler(s * amp * 0.85f, 0f, 4f); foreArmR.localRotation = Quaternion.Euler(-18f - Mathf.Max(0f, -s * 22f), 0f, 0f);
        }
        else
        {
            float br = Mathf.Sin(Time.time * 2.2f);
            chest.localRotation = Quaternion.Euler(br * 1.8f, 0f, 0f); head.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.9f) * 8f, 0f);
            armL.localRotation = Quaternion.Euler(0f, 0f, -4f - br * 1.5f); foreArmL.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            armR.localRotation = Quaternion.Euler(0f, 0f, 4f + br * 1.5f); foreArmR.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            thighL.localRotation = Quaternion.identity; calfL.localRotation = Quaternion.identity;
            thighR.localRotation = Quaternion.identity; calfR.localRotation = Quaternion.identity;
        }
    }
    private Transform Joint(string n, Transform p, Vector3 lp) { GameObject g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = lp; return g.transform; }
    private GameObject Part(PrimitiveType t, string n, Transform p, Vector3 lp, Vector3 sc, Material m) { GameObject g = GameObject.CreatePrimitive(t); g.name = n; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = sc; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
    private Material Mat(Color c, float sm, bool em) { Shader s = Shader.Find("Universal Render Pipeline/Lit"); if (s == null) s = Shader.Find("Standard"); Material m = new Material(s); m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm); return m; }
}

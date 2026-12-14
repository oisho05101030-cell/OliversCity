using UnityEngine;
using System.Collections.Generic;
public class RealisticBeachAndBotanicalUpgrade : MonoBehaviour
{
    private enum Gender { Female, Male }
    private enum Role { BeachSunbatheBack, BeachSunbatheStomach, BeachSitChair, BeachTalk, BeachPhoto, BeachKid, CityWalker, CityJogger, CityTalker, CityPhoto, CityPolice, CityMedical }
    private struct RiggedNpc
    {
        public Transform root, spine, head, lArm, rArm, lLeg, rLeg, lKnee, rKnee, lElbow, rElbow;
        public Quaternion baseSpine, baseHead, baseLArm, baseRArm, baseLLeg, baseRLeg, baseLKnee, baseRKnee, baseLElbow, baseRElbow;
        public Role role;
        public float phase;
    }
    private struct PatrolWalker
    {
        public Transform root;
        public Vector3[] corners;
        public int targetIdx;
        public float speed;
        public float baseY;
    }
    private readonly List<RiggedNpc> riggedNpcs = new List<RiggedNpc>();
    private readonly List<PatrolWalker> walkers = new List<PatrolWalker>();
    private readonly List<Transform> swayCrowns = new List<Transform>();
    private readonly List<float> swayPhases = new List<float>();
    private Transform camTf;
    private Material barkMat, palmBarkMat, leafDarkMat, leafMidMat, leafBrightMat, palmLeafMat, bushMat, woodMat, fabricWhiteMat, sandCastleMat, darkGlassMat, lipMat, shoeMat;
    private Material[] blossomMats, stripeMats, skinMats, swimMats, clothTopMats, pantsMats, hairMats;
    private Mesh palmFrondMesh, fanLeafMesh, umbrellaCanopyMesh, blobMeshA, blobMeshB, blobMeshC;
    private Mesh femaleTorsoMesh, maleTorsoMesh, childTorsoMesh, limbMesh, bikiniBottomMesh, shortsPelvisMesh, shortsLegMesh;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (FindAnyObjectByType<RealisticBeachAndBotanicalUpgrade>() != null) return;
        GameObject go = new GameObject("RealisticBeachAndBotanicalSystem");
        go.AddComponent<RealisticBeachAndBotanicalUpgrade>();
    }
    private void Start()
    {
        if (Camera.main != null) camTf = Camera.main.transform;
        InitMaterialsAndMeshes();
        UpgradeExistingTreesAndOldBeach();
        BuildDecoratedBeachAndPeople();
        PopulateViceCityPedestrians();
    }
    private Material MakeLitMat(Color c, float smoothness)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        m.enableInstancing = true;
        return m;
    }
    private void InitMaterialsAndMeshes()
    {
        barkMat = MakeLitMat(new Color(0.36f, 0.24f, 0.14f), 0.12f);
        palmBarkMat = MakeLitMat(new Color(0.48f, 0.36f, 0.24f), 0.14f);
        leafDarkMat = MakeLitMat(new Color(0.09f, 0.36f, 0.13f), 0.20f);
        leafMidMat = MakeLitMat(new Color(0.16f, 0.50f, 0.18f), 0.24f);
        leafBrightMat = MakeLitMat(new Color(0.28f, 0.64f, 0.22f), 0.26f);
        palmLeafMat = MakeLitMat(new Color(0.15f, 0.55f, 0.19f), 0.24f);
        bushMat = MakeLitMat(new Color(0.13f, 0.44f, 0.16f), 0.20f);
        woodMat = MakeLitMat(new Color(0.66f, 0.46f, 0.26f), 0.18f);
        fabricWhiteMat = MakeLitMat(new Color(0.92f, 0.91f, 0.88f), 0.14f);
        sandCastleMat = MakeLitMat(new Color(0.84f, 0.74f, 0.52f), 0.10f);
        darkGlassMat = MakeLitMat(new Color(0.05f, 0.06f, 0.08f), 0.82f);
        lipMat = MakeLitMat(new Color(0.74f, 0.34f, 0.36f), 0.32f);
        shoeMat = MakeLitMat(new Color(0.16f, 0.17f, 0.20f), 0.26f);
        blossomMats = new Material[] { MakeLitMat(new Color(0.92f, 0.26f, 0.22f), 0.20f), MakeLitMat(new Color(0.95f, 0.46f, 0.66f), 0.20f), MakeLitMat(new Color(0.96f, 0.78f, 0.20f), 0.20f) };
        stripeMats = new Material[] { MakeLitMat(new Color(0.88f, 0.22f, 0.24f), 0.18f), MakeLitMat(new Color(0.08f, 0.64f, 0.82f), 0.18f), MakeLitMat(new Color(0.94f, 0.70f, 0.14f), 0.18f), MakeLitMat(new Color(0.16f, 0.70f, 0.42f), 0.18f) };
        skinMats = new Material[] { MakeLitMat(new Color(0.92f, 0.75f, 0.63f), 0.24f), MakeLitMat(new Color(0.85f, 0.66f, 0.51f), 0.25f), MakeLitMat(new Color(0.76f, 0.55f, 0.39f), 0.25f), MakeLitMat(new Color(0.62f, 0.42f, 0.28f), 0.25f), MakeLitMat(new Color(0.45f, 0.30f, 0.20f), 0.25f) };
        swimMats = new Material[] { MakeLitMat(new Color(0.90f, 0.16f, 0.34f), 0.22f), MakeLitMat(new Color(0.06f, 0.68f, 0.80f), 0.22f), MakeLitMat(new Color(0.94f, 0.72f, 0.14f), 0.22f), MakeLitMat(new Color(0.14f, 0.28f, 0.62f), 0.22f), MakeLitMat(new Color(0.14f, 0.64f, 0.38f), 0.22f), MakeLitMat(new Color(0.15f, 0.16f, 0.18f), 0.20f) };
        clothTopMats = new Material[] { MakeLitMat(new Color(0.86f, 0.88f, 0.90f), 0.18f), MakeLitMat(new Color(0.18f, 0.36f, 0.58f), 0.18f), MakeLitMat(new Color(0.78f, 0.22f, 0.26f), 0.18f), MakeLitMat(new Color(0.20f, 0.54f, 0.36f), 0.18f), MakeLitMat(new Color(0.92f, 0.62f, 0.18f), 0.18f), MakeLitMat(new Color(0.22f, 0.22f, 0.25f), 0.18f) };
        pantsMats = new Material[] { MakeLitMat(new Color(0.18f, 0.26f, 0.40f), 0.16f), MakeLitMat(new Color(0.24f, 0.24f, 0.27f), 0.16f), MakeLitMat(new Color(0.58f, 0.52f, 0.42f), 0.16f), MakeLitMat(new Color(0.14f, 0.16f, 0.20f), 0.16f) };
        hairMats = new Material[] { MakeLitMat(new Color(0.08f, 0.07f, 0.07f), 0.24f), MakeLitMat(new Color(0.22f, 0.13f, 0.07f), 0.24f), MakeLitMat(new Color(0.42f, 0.24f, 0.11f), 0.24f), MakeLitMat(new Color(0.72f, 0.56f, 0.26f), 0.24f), MakeLitMat(new Color(0.68f, 0.68f, 0.70f), 0.22f) };
        blobMeshA = BuildOrganicFoliageBlobMesh(11); blobMeshB = BuildOrganicFoliageBlobMesh(29); blobMeshC = BuildOrganicFoliageBlobMesh(53);
        palmFrondMesh = BuildLushPalmFrondMesh(); fanLeafMesh = BuildLushFanLeafMesh(); umbrellaCanopyMesh = BuildUmbrellaMesh();
        femaleTorsoMesh = BuildLatheMesh(new float[]{0.00f,0.06f,0.14f,0.25f,0.36f,0.47f,0.54f}, new float[]{0.148f,0.172f,0.158f,0.112f,0.134f,0.158f,0.105f}, new float[]{0.102f,0.115f,0.108f,0.085f,0.095f,0.092f,0.070f}, 16, "FemaleTorso");
        maleTorsoMesh = BuildLatheMesh(new float[]{0.00f,0.08f,0.18f,0.32f,0.46f,0.56f,0.60f}, new float[]{0.148f,0.158f,0.150f,0.168f,0.198f,0.210f,0.120f}, new float[]{0.102f,0.110f,0.104f,0.115f,0.128f,0.110f,0.080f}, 16, "MaleTorso");
        childTorsoMesh = BuildLatheMesh(new float[]{0.00f,0.10f,0.24f,0.38f,0.46f}, new float[]{0.130f,0.134f,0.132f,0.140f,0.098f}, new float[]{0.096f,0.100f,0.098f,0.096f,0.072f}, 14, "ChildTorso");
        limbMesh = BuildLatheMesh(new float[]{-1.00f,-0.92f,-0.50f,-0.08f,0.00f}, new float[]{0.038f,0.064f,0.080f,0.094f,0.068f}, new float[]{0.038f,0.064f,0.080f,0.094f,0.068f}, 12, "SmoothLimb");
        bikiniBottomMesh = BuildLatheMesh(new float[]{-0.01f,0.045f,0.105f,0.142f}, new float[]{0.146f,0.180f,0.172f,0.154f}, new float[]{0.108f,0.124f,0.118f,0.108f}, 16, "BikiniBottom");
        shortsPelvisMesh = BuildLatheMesh(new float[]{-0.02f,0.06f,0.14f,0.175f}, new float[]{0.156f,0.170f,0.166f,0.160f}, new float[]{0.110f,0.120f,0.116f,0.112f}, 16, "ShortsPelvis");
        shortsLegMesh = BuildLatheMesh(new float[]{-0.62f,-0.45f,-0.10f,0.02f}, new float[]{0.102f,0.106f,0.112f,0.100f}, new float[]{0.102f,0.106f,0.112f,0.100f}, 12, "ShortsLeg");
    }
    private void UpgradeExistingTreesAndOldBeach()
    {
        System.Random rng = new System.Random(2026);
        List<Vector3> cityTreeSpots = new List<Vector3>();
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null) continue;
            if (t.name == "UmbPole" || t.name == "UmbTop" || t.name == "Lounger")
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            else if (t.name.StartsWith("Tree_"))
            {
                Vector3 p = t.position;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                if (Mathf.Abs(p.x) <= 176f && Mathf.Abs(p.z) <= 176f) cityTreeSpots.Add(p);
            }
        }
        GameObject cityTreesRoot = new GameObject("UpgradedCityLeafyTrees");
        for (int i = 0; i < cityTreeSpots.Count; i++) SpawnLushBotanicalTree(cityTreesRoot.transform, cityTreeSpots[i], rng.Next(5), rng);
    }
    private float SampleGroundY(Vector3 pos, float fallbackY)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(pos.x, 18f, pos.z), Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
        float bestY = fallbackY;
        bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit h = hits[i];
            if (h.collider == null || h.collider.name.StartsWith("WaterRipple")) continue;
            if (h.normal.y < 0.80f) continue;
            if (h.point.y >= -0.25f && h.point.y <= 1.50f) { if (!found || h.point.y > bestY) { bestY = h.point.y; found = true; } }
        }
        return bestY;
    }
    private void BuildDecoratedBeachAndPeople()
    {
        GameObject root = new GameObject("DecoratedBeachWorld");
        System.Random rng = new System.Random(9091);
        int spotIndex = 0;
        for (int side = 0; side < 4; side++)
        {
            for (int along = -140; along <= 140; along += 56)
            {
                if (Mathf.Abs(along) < 16) continue;
                float jitter = (float)(rng.NextDouble() * 3.0 - 1.5);
                Vector3 basePos = Vector3.zero;
                float oceanYaw = 0f;
                if (side == 0) { basePos = new Vector3(along, 0.04f, 198f + jitter); oceanYaw = 0f; }
                else if (side == 1) { basePos = new Vector3(along, 0.04f, -198f - jitter); oceanYaw = 180f; }
                else if (side == 2) { basePos = new Vector3(198f + jitter, 0.04f, along); oceanYaw = 90f; }
                else { basePos = new Vector3(-198f - jitter, 0.04f, along); oceanYaw = -90f; }
                basePos.y = SampleGroundY(basePos, 0.04f);
                Vector3 rightDir = Quaternion.Euler(0f, oceanYaw, 0f) * Vector3.right;
                Vector3 fwdDir = Quaternion.Euler(0f, oceanYaw, 0f) * Vector3.forward;
                Vector3 treePos = basePos + rightDir * 6.0f - fwdDir * 6.5f;
                treePos.y = SampleGroundY(treePos, basePos.y);
                SpawnLushBotanicalTree(root.transform, treePos, (spotIndex % 3 == 0) ? 0 : (spotIndex % 5), rng);
                Material stripe = stripeMats[spotIndex % stripeMats.Length];
                BuildUmbrellaLoungerAndCrowd(root.transform, basePos, oceanYaw, stripe, spotIndex, rng);
                spotIndex++;
            }
        }
        BuildLifeguardTower(root.transform, new Vector3(0f, SampleGroundY(new Vector3(0f, 5f, 200f), 0.04f), 200f), 0f);
        BuildLifeguardTower(root.transform, new Vector3(200f, SampleGroundY(new Vector3(200f, 5f, 0f), 0.04f), 0f), 90f);
    }
    private void BuildUmbrellaLoungerAndCrowd(Transform parent, Vector3 pos, float oceanYaw, Material stripe, int idx, System.Random rng)
    {
        GameObject set = new GameObject("BeachSpot_" + idx);
        set.transform.SetParent(parent, false);
        set.transform.position = pos;
        set.transform.rotation = Quaternion.Euler(0f, oceanYaw, 0f);
        MakePart("UmbrellaPole", set.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.35f, 0f), new Vector3(0.08f, 1.35f, 0.08f), Quaternion.Euler(0f, 0f, 6f), woodMat, false);
        GameObject canopy = new GameObject("UmbrellaCanopy");
        canopy.transform.SetParent(set.transform, false);
        canopy.transform.localPosition = new Vector3(-0.14f, 2.55f, 0f);
        canopy.transform.localRotation = Quaternion.Euler(0f, idx * 25f, 6f);
        canopy.AddComponent<MeshFilter>().sharedMesh = umbrellaCanopyMesh;
        canopy.AddComponent<MeshRenderer>().sharedMaterials = new Material[] { stripe, fabricWhiteMat };
        MakePart("LoungerFrame1", set.transform, PrimitiveType.Cube, new Vector3(-1.35f, 0.22f, 0.20f), new Vector3(0.86f, 0.12f, 2.05f), Quaternion.identity, woodMat, false);
        MakePart("LoungerBack1", set.transform, PrimitiveType.Cube, new Vector3(-1.35f, 0.44f, -0.62f), new Vector3(0.84f, 0.10f, 0.65f), Quaternion.Euler(26f, 0f, 0f), woodMat, false);
        MakePart("Towel1", set.transform, PrimitiveType.Cube, new Vector3(-1.35f, 0.29f, 0.24f), new Vector3(0.76f, 0.03f, 1.84f), Quaternion.identity, stripe, false);
        MakePart("Pillow1", set.transform, PrimitiveType.Cube, new Vector3(-1.35f, 0.48f, -0.56f), new Vector3(0.46f, 0.10f, 0.28f), Quaternion.Euler(26f, 0f, 0f), fabricWhiteMat, false);
        Gender g1 = (idx % 3 != 2) ? Gender.Female : Gender.Male;
        Role r1 = (g1 == Gender.Female && idx % 2 == 1) ? Role.BeachSunbatheStomach : Role.BeachSunbatheBack;
        SpawnRealisticHumanoid(set.transform, new Vector3(-1.35f, 0.38f, 0.12f), 0f, g1, r1, rng);
        if (idx % 2 == 0)
        {
            MakePart("BeachMat2", set.transform, PrimitiveType.Cube, new Vector3(1.35f, 0.02f, 0.45f), new Vector3(1.02f, 0.02f, 2.02f), Quaternion.Euler(0f, 10f, 0f), stripeMats[(idx + 1) % stripeMats.Length], false);
            MakePart("MatPillow2", set.transform, PrimitiveType.Cube, new Vector3(1.22f, 0.06f, -0.32f), new Vector3(0.45f, 0.08f, 0.26f), Quaternion.Euler(0f, 10f, 0f), fabricWhiteMat, false);
            Gender g2 = (idx % 4 == 0) ? Gender.Female : Gender.Male;
            SpawnRealisticHumanoid(set.transform, new Vector3(1.35f, 0.12f, 0.36f), 10f, g2, g2 == Gender.Female ? Role.BeachSunbatheStomach : Role.BeachSunbatheBack, rng);
        }
        else
        {
            MakePart("BeachChair", set.transform, PrimitiveType.Cube, new Vector3(1.28f, 0.26f, 0.10f), new Vector3(0.70f, 0.08f, 0.70f), Quaternion.identity, woodMat, false);
            MakePart("BeachChairBack", set.transform, PrimitiveType.Cube, new Vector3(1.28f, 0.56f, -0.22f), new Vector3(0.70f, 0.58f, 0.08f), Quaternion.Euler(-12f, 0f, 0f), woodMat, false);
            SpawnRealisticHumanoid(set.transform, new Vector3(1.28f, 0.36f, 0.08f), -8f, (idx % 4 == 1) ? Gender.Male : Gender.Female, Role.BeachSitChair, rng);
        }
        if (idx % 3 == 0)
        {
            MakePart("Surfboard", set.transform, PrimitiveType.Cube, new Vector3(2.85f, 0.85f, -0.55f), new Vector3(0.54f, 1.90f, 0.07f), Quaternion.Euler(-12f, 22f, 8f), stripe, false);
            SpawnRealisticHumanoid(set.transform, new Vector3(2.40f, 0f, 1.95f), 145f, Gender.Male, Role.BeachTalk, rng);
            SpawnRealisticHumanoid(set.transform, new Vector3(3.10f, 0f, 2.55f), -35f, Gender.Female, Role.BeachTalk, rng);
        }
        else if (idx % 3 == 1)
        {
            BuildSandcastle(set.transform, new Vector3(0.15f, 0f, 2.35f));
            MakePart("BeachBall", set.transform, PrimitiveType.Sphere, new Vector3(0.85f, 0.22f, 2.55f), new Vector3(0.42f, 0.42f, 0.42f), Quaternion.identity, stripeMats[(idx + 2) % stripeMats.Length], false);
            SpawnRealisticHumanoid(set.transform, new Vector3(-0.35f, 0f, 2.25f), 65f, (idx % 2 == 0) ? Gender.Male : Gender.Female, Role.BeachKid, rng);
        }
        else
        {
            SpawnRealisticHumanoid(set.transform, new Vector3(0.20f, 0f, 2.75f), 5f, (idx % 2 == 0) ? Gender.Female : Gender.Male, Role.BeachPhoto, rng);
        }
    }
    private void PopulateViceCityPedestrians()
    {
        GameObject cityCrowdRoot = new GameObject("ViceCityPedestrianCrowd");
        System.Random rng = new System.Random(7788);
        List<Bounds> paths = new List<Bounds>();
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null) continue;
            Renderer r = t.GetComponent<Renderer>();
            if (r == null) continue;
            string n = t.name.ToLower();
            if (n.Contains("sidewalk") || n.Contains("pavement") || n.Contains("footpath") || n.Contains("curb") || n.Contains("block"))
            {
                if (r.bounds.size.x >= 4f && r.bounds.size.z >= 4f && r.bounds.max.y < 3f) paths.Add(r.bounds);
            }
        }
        if (paths.Count == 0)
        {
            for (float gx = -120f; gx <= 120f; gx += 60f)
            {
                for (float gz = -120f; gz <= 120f; gz += 60f)
                {
                    float gy = SampleGroundY(new Vector3(gx, 0.2f, gz), 0.12f);
                    paths.Add(new Bounds(new Vector3(gx, gy, gz), new Vector3(18f, 0.2f, 18f)));
                }
            }
        }
        int spawned = 0;
        for (int i = 0; i < paths.Count && spawned < 48; i++)
        {
            Bounds sb = paths[i];
            float y = SampleGroundY(sb.center, sb.max.y);
            float pad = Mathf.Min(1.25f, Mathf.Min(sb.extents.x, sb.extents.z) * 0.22f);
            Vector3[] loop = new Vector3[]
            {
                new Vector3(sb.min.x + pad, y, sb.min.z + pad),
                new Vector3(sb.max.x - pad, y, sb.min.z + pad),
                new Vector3(sb.max.x - pad, y, sb.max.z - pad),
                new Vector3(sb.min.x + pad, y, sb.max.z - pad)
            };
            int c0 = i % 4;
            int c1 = (c0 + 1) % 4;
            Vector3 pA = Vector3.Lerp(loop[c0], loop[c1], 0.35f);
            bool jog = (i % 3 == 0);
            Role walkRole = jog ? Role.CityJogger : Role.CityWalker;
            GameObject npcA = SpawnRealisticHumanoid(cityCrowdRoot.transform, pA, 0f, (i % 2 == 0) ? Gender.Female : Gender.Male, walkRole, rng);
            if (npcA != null) { walkers.Add(new PatrolWalker { root = npcA.transform, corners = loop, targetIdx = c1, speed = jog ? 4.2f : 2.1f, baseY = y }); spawned++; }
            if (spawned < 48)
            {
                int c2 = (c0 + 2) % 4;
                int c3 = (c0 + 3) % 4;
                Vector3 pB = Vector3.Lerp(loop[c2], loop[c3], 0.65f);
                GameObject npcB = SpawnRealisticHumanoid(cityCrowdRoot.transform, pB, 0f, (i % 2 == 1) ? Gender.Female : Gender.Male, Role.CityWalker, rng);
                if (npcB != null) { walkers.Add(new PatrolWalker { root = npcB.transform, corners = loop, targetIdx = c3, speed = 1.95f, baseY = y }); spawned++; }
            }
        }
    }
    private GameObject SpawnRealisticHumanoid(Transform parent, Vector3 localPos, float localYaw, Gender gender, Role role, System.Random rng)
    {
        GameObject person = new GameObject("CodeRealisticNPC_" + gender + "_" + role);
        person.transform.SetParent(parent, false);
        person.transform.localPosition = localPos;
        person.transform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
        bool isKid = (role == Role.BeachKid);
        bool isBeach = (role == Role.BeachSunbatheBack || role == Role.BeachSunbatheStomach || role == Role.BeachSitChair || role == Role.BeachTalk || role == Role.BeachPhoto || role == Role.BeachKid);
        float hs = isKid ? 0.66f : (gender == Gender.Female ? Mathf.Lerp(0.95f, 1.00f, (float)rng.NextDouble()) : Mathf.Lerp(1.01f, 1.07f, (float)rng.NextDouble()));
        Material skin = skinMats[rng.Next(skinMats.Length)];
        Material swim = swimMats[rng.Next(swimMats.Length)];
        Material topMat = (role == Role.CityPolice) ? pantsMats[0] : (role == Role.CityMedical) ? fabricWhiteMat : clothTopMats[rng.Next(clothTopMats.Length)];
        Material botMat = (role == Role.CityPolice) ? pantsMats[0] : (role == Role.CityMedical) ? clothTopMats[1] : pantsMats[rng.Next(pantsMats.Length)];
        Material hair = hairMats[rng.Next(hairMats.Length)];
        float thighLen = 0.45f * hs; float shinLen = 0.44f * hs; float legTotal = thighLen + shinLen;
        float uArmLen = 0.30f * hs; float fArmLen = 0.27f * hs;
        float torsoH = (isKid ? 0.46f : (gender == Gender.Female ? 0.54f : 0.60f)) * hs;
        GameObject bodyRoot = new GameObject("PelvisRoot"); bodyRoot.transform.SetParent(person.transform, false);
        if (role == Role.BeachSunbatheBack) { bodyRoot.transform.localPosition = Vector3.zero; bodyRoot.transform.localRotation = Quaternion.Euler(localPos.y > 0.25f ? -82f : -90f, 0f, 0f); }
        else if (role == Role.BeachSunbatheStomach) { bodyRoot.transform.localPosition = Vector3.zero; bodyRoot.transform.localRotation = Quaternion.Euler(90f, 180f, 0f); }
        else if (role == Role.BeachSitChair) { bodyRoot.transform.localPosition = Vector3.zero; bodyRoot.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f); }
        else { bodyRoot.transform.localPosition = new Vector3(0f, legTotal + 0.04f, 0f); bodyRoot.transform.localRotation = Quaternion.identity; }
        GameObject spine = new GameObject("Spine"); spine.transform.SetParent(bodyRoot.transform, false); spine.transform.localPosition = Vector3.zero;
        Mesh tMesh = isKid ? childTorsoMesh : (gender == Gender.Female ? femaleTorsoMesh : maleTorsoMesh);
        AddMeshChild("Torso", spine.transform, Vector3.zero, Quaternion.identity, new Vector3(hs, hs, hs), tMesh, skin);
        if (isBeach)
        {
            if (gender == Gender.Female && !isKid)
            {
                AddMeshChild("BikiniBottom", spine.transform, Vector3.zero, Quaternion.identity, new Vector3(hs, hs, hs), bikiniBottomMesh, swim);
                MakePart("BikiniCupL", spine.transform, PrimitiveType.Sphere, new Vector3(-0.066f * hs, 0.385f * hs, 0.080f * hs), new Vector3(0.125f * hs, 0.118f * hs, 0.110f * hs), Quaternion.identity, swim, false);
                MakePart("BikiniCupR", spine.transform, PrimitiveType.Sphere, new Vector3(0.066f * hs, 0.385f * hs, 0.080f * hs), new Vector3(0.125f * hs, 0.118f * hs, 0.110f * hs), Quaternion.identity, swim, false);
                MakePart("BikiniBand", spine.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.380f * hs, 0f), new Vector3(0.282f * hs, 0.013f * hs, 0.194f * hs), Quaternion.identity, swim, false);
            }
            else AddMeshChild("BeachShorts", spine.transform, Vector3.zero, Quaternion.identity, new Vector3(hs, hs, hs), shortsPelvisMesh, swim);
        }
        else { AddMeshChild("Shirt", spine.transform, Vector3.zero, Quaternion.identity, new Vector3(hs * 1.04f, hs, hs * 1.04f), tMesh, topMat); AddMeshChild("PantsPelvis", spine.transform, Vector3.zero, Quaternion.identity, new Vector3(hs * 1.02f, hs, hs * 1.02f), shortsPelvisMesh, botMat); }
        float headScale = (isKid ? 0.21f : 0.205f) * hs;
        GameObject headPivot = new GameObject("HeadPivot"); headPivot.transform.SetParent(spine.transform, false); headPivot.transform.localPosition = new Vector3(0f, torsoH + 0.045f * hs, 0f);
        MakePart("Neck", spine.transform, PrimitiveType.Cylinder, new Vector3(0f, torsoH + 0.01f * hs, 0f), new Vector3(0.092f * hs, 0.052f * hs, 0.092f * hs), Quaternion.identity, skin, false);
        MakePart("Head", headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, headScale * 0.56f, 0f), new Vector3(headScale * 0.88f, headScale * 1.12f, headScale * 0.96f), Quaternion.identity, skin, false);
        MakePart("Nose", headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, headScale * 0.54f, headScale * 0.47f), new Vector3(headScale * 0.12f, headScale * 0.16f, headScale * 0.15f), Quaternion.identity, skin, false);
        MakePart("Mouth", headPivot.transform, PrimitiveType.Cube, new Vector3(0f, headScale * 0.36f, headScale * 0.43f), new Vector3(headScale * 0.22f, headScale * 0.045f, headScale * 0.07f), Quaternion.identity, gender == Gender.Female ? lipMat : barkMat, false);
        if (gender == Gender.Female)
        {
            MakePart("HairCrown", headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, headScale * 0.65f, -headScale * 0.06f), new Vector3(headScale * 0.98f, headScale * 1.06f, headScale * 1.02f), Quaternion.identity, hair, false);
            if (rng.Next(2) == 0) MakePart("LongHair", headPivot.transform, PrimitiveType.Capsule, new Vector3(0f, headScale * 0.05f, -headScale * 0.34f), new Vector3(headScale * 0.90f, headScale * 0.78f, headScale * 0.48f), Quaternion.Euler(10f, 0f, 0f), hair, false);
            else MakePart("HairBun", headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, headScale * 1.16f, -headScale * 0.24f), new Vector3(headScale * 0.52f, headScale * 0.50f, headScale * 0.52f), Quaternion.identity, hair, false);
        }
        else MakePart("MaleHair", headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, headScale * 0.72f, -headScale * 0.04f), new Vector3(headScale * 0.94f, headScale * 0.76f, headScale * 0.98f), Quaternion.identity, hair, false);
        if (isBeach && !isKid && rng.Next(2) == 0) MakePart("Shades", headPivot.transform, PrimitiveType.Cube, new Vector3(0f, headScale * 0.60f, headScale * 0.46f), new Vector3(headScale * 0.74f, headScale * 0.17f, headScale * 0.09f), Quaternion.identity, darkGlassMat, false);
        else { MakePart("EyeL", headPivot.transform, PrimitiveType.Sphere, new Vector3(-headScale * 0.16f, headScale * 0.60f, headScale * 0.43f), new Vector3(headScale * 0.10f, headScale * 0.10f, headScale * 0.05f), Quaternion.identity, darkGlassMat, false); MakePart("EyeR", headPivot.transform, PrimitiveType.Sphere, new Vector3(headScale * 0.16f, headScale * 0.60f, headScale * 0.43f), new Vector3(headScale * 0.10f, headScale * 0.10f, headScale * 0.05f), Quaternion.identity, darkGlassMat, false); }
        float shX = (gender == Gender.Female ? 0.180f : 0.222f) * hs; float shY = torsoH - 0.062f * hs; float armThick = (gender == Gender.Female ? 0.52f : 0.65f) * hs;
        Material sleeveMat = isBeach ? null : topMat;
        Transform lArm = BuildLimbChain("LeftArm", spine.transform, new Vector3(-shX, shY, 0f), uArmLen, fArmLen, armThick, skin, sleeveMat, null, false, isBeach);
        Transform rArm = BuildLimbChain("RightArm", spine.transform, new Vector3(shX, shY, 0f), uArmLen, fArmLen, armThick, skin, sleeveMat, null, false, isBeach);
        float hipX = (gender == Gender.Female ? 0.098f : 0.102f) * hs; float legThick = (gender == Gender.Female ? 0.84f : 0.92f) * hs;
        Material upperLegCloth = !isBeach ? botMat : (gender == Gender.Male || isKid ? swim : null); Material lowerLegCloth = !isBeach ? botMat : null;
        Transform lLeg = BuildLimbChain("LeftLeg", bodyRoot.transform, new Vector3(-hipX, 0.02f * hs, 0f), thighLen, shinLen, legThick, skin, upperLegCloth, lowerLegCloth, true, isBeach);
        Transform rLeg = BuildLimbChain("RightLeg", bodyRoot.transform, new Vector3(hipX, 0.02f * hs, 0f), thighLen, shinLen, legThick, skin, upperLegCloth, lowerLegCloth, true, isBeach);
        Transform lElbow = lArm.Find("LowerJoint"); Transform rElbow = rArm.Find("LowerJoint"); Transform lKnee = lLeg.Find("LowerJoint"); Transform rKnee = rLeg.Find("LowerJoint");
        if (role == Role.BeachSunbatheBack) { lArm.localRotation = Quaternion.Euler(-150f, 0f, -18f); lElbow.localRotation = Quaternion.Euler(-65f, 0f, 25f); rArm.localRotation = Quaternion.Euler(-12f, 0f, 16f); rElbow.localRotation = Quaternion.Euler(-15f, 0f, 0f); lLeg.localRotation = Quaternion.Euler(-30f, 0f, -4f); lKnee.localRotation = Quaternion.Euler(56f, 0f, 0f); rLeg.localRotation = Quaternion.Euler(0f, 0f, 5f); rKnee.localRotation = Quaternion.Euler(4f, 0f, 0f); headPivot.transform.localRotation = Quaternion.Euler(14f, (float)(rng.NextDouble() * 30.0 - 15.0), 0f); }
        else if (role == Role.BeachSunbatheStomach) { spine.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f); headPivot.transform.localRotation = Quaternion.Euler(-22f, 25f, 0f); lArm.localRotation = Quaternion.Euler(-70f, 0f, -24f); lElbow.localRotation = Quaternion.Euler(-85f, 0f, 22f); rArm.localRotation = Quaternion.Euler(-70f, 0f, 24f); rElbow.localRotation = Quaternion.Euler(-85f, 0f, -22f); lLeg.localRotation = Quaternion.Euler(0f, 0f, -4f); lKnee.localRotation = Quaternion.Euler(48f, 0f, 0f); }
        else if (role == Role.BeachSitChair) { lLeg.localRotation = Quaternion.Euler(-86f, 0f, -5f); lKnee.localRotation = Quaternion.Euler(84f, 0f, 0f); rLeg.localRotation = Quaternion.Euler(-86f, 0f, 5f); rKnee.localRotation = Quaternion.Euler(84f, 0f, 0f); lArm.localRotation = Quaternion.Euler(-34f, 0f, -12f); lElbow.localRotation = Quaternion.Euler(-40f, 0f, 10f); rArm.localRotation = Quaternion.Euler(-34f, 0f, 12f); rElbow.localRotation = Quaternion.Euler(-40f, 0f, -10f); }
        else if (role == Role.BeachPhoto || role == Role.CityPhoto) { lArm.localRotation = Quaternion.Euler(-68f, 0f, 14f); lElbow.localRotation = Quaternion.Euler(-45f, 0f, 10f); rArm.localRotation = Quaternion.Euler(-68f, 0f, -14f); rElbow.localRotation = Quaternion.Euler(-45f, 0f, -10f); MakePart("PhoneCam", rElbow, PrimitiveType.Cube, new Vector3(-0.04f, -fArmLen, 0.05f), new Vector3(0.08f, 0.13f, 0.02f), Quaternion.identity, darkGlassMat, false); }
        else if (role == Role.BeachTalk || role == Role.CityTalker || role == Role.CityPolice || role == Role.CityMedical) { lArm.localRotation = Quaternion.Euler(-24f, 0f, -8f); lElbow.localRotation = Quaternion.Euler(-48f, 0f, 10f); rArm.localRotation = Quaternion.Euler(-38f, 0f, 10f); rElbow.localRotation = Quaternion.Euler(-62f, 0f, -10f); }
        else { lElbow.localRotation = Quaternion.Euler(-22f, 0f, 0f); rElbow.localRotation = Quaternion.Euler(-22f, 0f, 0f); }
        riggedNpcs.Add(new RiggedNpc { root = person.transform, spine = spine.transform, head = headPivot.transform, lArm = lArm, rArm = rArm, lLeg = lLeg, rLeg = rLeg, lKnee = lKnee, rKnee = rKnee, lElbow = lElbow, rElbow = rElbow, baseSpine = spine.transform.localRotation, baseHead = headPivot.transform.localRotation, baseLArm = lArm.localRotation, baseRArm = rArm.localRotation, baseLLeg = lLeg.localRotation, baseRLeg = rLeg.localRotation, baseLKnee = lKnee.localRotation, baseRKnee = rKnee.localRotation, baseLElbow = lElbow.localRotation, baseRElbow = rElbow.localRotation, role = role, phase = (float)(rng.NextDouble() * 6.28) });
        return person;
    }
    private Transform BuildLimbChain(string name, Transform parent, Vector3 localPos, float upperLen, float lowerLen, float thick, Material skin, Material upperCloth, Material lowerCloth, bool isLeg, bool isBeach)
    {
        GameObject upper = new GameObject(name); upper.transform.SetParent(parent, false); upper.transform.localPosition = localPos;
        AddMeshChild("UpperSeg", upper.transform, Vector3.zero, Quaternion.identity, new Vector3(thick, upperLen, thick), limbMesh, upperCloth != null ? upperCloth : skin);
        if (isLeg && upperCloth != null && isBeach) AddMeshChild("ShortsSeg", upper.transform, Vector3.zero, Quaternion.identity, new Vector3(thick * 1.05f, upperLen, thick * 1.05f), shortsLegMesh, upperCloth);
        GameObject lower = new GameObject("LowerJoint"); lower.transform.SetParent(upper.transform, false); lower.transform.localPosition = new Vector3(0f, -upperLen, 0f);
        AddMeshChild("LowerSeg", lower.transform, Vector3.zero, Quaternion.identity, new Vector3(thick * 0.84f, lowerLen, thick * 0.84f), limbMesh, lowerCloth != null ? lowerCloth : skin);
        if (isLeg) MakePart("Foot", lower.transform, PrimitiveType.Cube, new Vector3(0f, -lowerLen - 0.02f, 0.06f * thick), new Vector3(0.085f * thick, 0.05f * thick, 0.19f * thick), Quaternion.identity, isBeach ? skin : shoeMat, false);
        else MakePart("Hand", lower.transform, PrimitiveType.Sphere, new Vector3(0f, -lowerLen - 0.02f, 0f), new Vector3(0.072f * thick, 0.092f * thick, 0.058f * thick), Quaternion.identity, skin, false);
        return upper.transform;
    }
    private void BuildSandcastle(Transform parent, Vector3 localPos)
    {
        GameObject sc = new GameObject("Sandcastle"); sc.transform.SetParent(parent, false); sc.transform.localPosition = localPos;
        MakePart("Base", sc.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.70f, 0.24f, 0.70f), Quaternion.identity, sandCastleMat, false);
        MakePart("Keep", sc.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(0.32f, 0.20f, 0.32f), Quaternion.identity, sandCastleMat, false);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) MakePart("Turret", sc.transform, PrimitiveType.Cylinder, new Vector3(x * 0.30f, 0.22f, z * 0.30f), new Vector3(0.18f, 0.22f, 0.18f), Quaternion.identity, sandCastleMat, false);
    }
    private void BuildLifeguardTower(Transform parent, Vector3 pos, float yaw)
    {
        GameObject tw = new GameObject("LifeguardTower"); tw.transform.SetParent(parent, false); tw.transform.position = pos; tw.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) MakePart("Leg", tw.transform, PrimitiveType.Cylinder, new Vector3(x * 1.1f, 1.4f, z * 1.1f), new Vector3(0.14f, 1.4f, 0.14f), Quaternion.identity, woodMat, true);
        MakePart("Deck", tw.transform, PrimitiveType.Cube, new Vector3(0f, 2.8f, 0f), new Vector3(2.8f, 0.16f, 2.8f), Quaternion.identity, woodMat, true);
        MakePart("CabinBack", tw.transform, PrimitiveType.Cube, new Vector3(0f, 3.65f, -1.1f), new Vector3(2.4f, 1.6f, 0.14f), Quaternion.identity, fabricWhiteMat, false);
        MakePart("CabinLeft", tw.transform, PrimitiveType.Cube, new Vector3(-1.1f, 3.65f, 0f), new Vector3(0.14f, 1.6f, 2.2f), Quaternion.identity, fabricWhiteMat, false);
        MakePart("CabinRight", tw.transform, PrimitiveType.Cube, new Vector3(1.1f, 3.65f, 0f), new Vector3(0.14f, 1.6f, 2.2f), Quaternion.identity, fabricWhiteMat, false);
        MakePart("Roof", tw.transform, PrimitiveType.Cube, new Vector3(0f, 4.55f, 0.1f), new Vector3(2.9f, 0.18f, 3.1f), Quaternion.Euler(8f, 0f, 0f), stripeMats[0], false);
    }
    private void SpawnLushBotanicalTree(Transform parent, Vector3 pos, int species, System.Random rng)
    {
        float scale = Mathf.Lerp(0.92f, 1.32f, (float)rng.NextDouble()); float yaw = (float)(rng.NextDouble() * 360.0);
        GameObject tree = new GameObject("LushBotanicalTree_S" + species); tree.transform.SetParent(parent, false); tree.transform.position = pos; tree.transform.rotation = Quaternion.Euler(0f, yaw, 0f); tree.transform.localScale = Vector3.one * scale;
        GameObject crown = new GameObject("LeafCrown"); crown.transform.SetParent(tree.transform, false);
        if (species == 0)
        {
            Transform cur = tree.transform; float lean = Mathf.Lerp(2.0f, 3.8f, (float)rng.NextDouble());
            for (int s = 0; s < 7; s++) { float rad = Mathf.Lerp(0.28f, 0.12f, s / 6f); MakePart("PalmSeg_" + s, cur, PrimitiveType.Cylinder, new Vector3(0f, 0.48f, 0f), new Vector3(rad * 2f, 0.52f, rad * 2f), Quaternion.identity, palmBarkMat, s == 0); GameObject next = new GameObject("Joint_" + s); next.transform.SetParent(cur, false); next.transform.localPosition = new Vector3(0f, 0.96f, 0f); next.transform.localRotation = Quaternion.Euler(lean, 0f, 0f); cur = next.transform; }
            crown.transform.SetParent(cur, false); crown.transform.localPosition = Vector3.zero;
            for (int c = 0; c < 6; c++) { float ca = c * 60f * Mathf.Deg2Rad; MakePart("Coconut_" + c, crown.transform, PrimitiveType.Sphere, new Vector3(Mathf.Cos(ca) * 0.24f, -0.14f, Mathf.Sin(ca) * 0.24f), new Vector3(0.28f, 0.30f, 0.28f), Quaternion.identity, barkMat, false); }
            for (int f = 0; f < 14; f++) { float tierPitch = f < 7 ? 16f : 42f; float fYaw = f * (360f / 7f) + (f >= 7 ? 25f : 0f); AddMeshChild("PalmFrond_" + f, crown.transform, Vector3.zero, Quaternion.Euler(tierPitch, fYaw, 0f), Vector3.one, palmFrondMesh, f % 2 == 0 ? palmLeafMat : leafBrightMat); }
            AddMeshChild("BaseBush", tree.transform, new Vector3(0.35f, 0.22f, 0.20f), Quaternion.identity, new Vector3(0.75f, 0.45f, 0.75f), blobMeshA, bushMat);
        }
        else if (species == 1)
        {
            MakePart("ShadeTrunk", tree.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.55f, 0f), new Vector3(0.62f, 1.55f, 0.62f), Quaternion.identity, barkMat, true); crown.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            AddMeshChild("CanopyCore", crown.transform, new Vector3(0f, 1.45f, 0f), Quaternion.identity, new Vector3(2.35f, 1.65f, 2.35f), blobMeshA, leafDarkMat);
            for (int b = 0; b < 6; b++) { float ba = b * 60f; Quaternion bRot = Quaternion.Euler(36f, ba, 0f); MakePart("Limb_" + b, crown.transform, PrimitiveType.Cylinder, bRot * new Vector3(0f, 0.90f, 0f), new Vector3(0.24f, 0.92f, 0.24f), bRot, barkMat, false); Vector3 tip = bRot * new Vector3(0f, 1.72f, 0f); AddMeshChild("CanopyMid_" + b, crown.transform, tip, Quaternion.Euler(0f, ba, 0f), new Vector3(1.65f, 1.25f, 1.65f), (b % 2 == 0) ? blobMeshB : blobMeshC, leafMidMat); AddMeshChild("CanopySun_" + b, crown.transform, tip + new Vector3(0f, 0.65f, 0f), Quaternion.Euler(0f, ba + 30f, 0f), new Vector3(1.25f, 0.95f, 1.25f), blobMeshA, leafBrightMat); }
            AddMeshChild("CanopyCrownTop", crown.transform, new Vector3(0f, 2.55f, 0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(1.75f, 1.15f, 1.75f), blobMeshC, leafBrightMat);
        }
        else if (species == 2)
        {
            MakePart("PineTrunk", tree.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.85f, 0f), new Vector3(0.36f, 2.85f, 0.36f), Quaternion.identity, barkMat, true); crown.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            for (int tier = 0; tier < 6; tier++) { float u = tier / 5f; float ty = tier * 0.88f; float rad = Mathf.Lerp(2.15f, 0.55f, u); int clusters = tier < 4 ? 6 : 4; Material m = (tier % 2 == 0) ? leafDarkMat : leafMidMat; AddMeshChild("PineCenter_" + tier, crown.transform, new Vector3(0f, ty + 0.15f, 0f), Quaternion.Euler(0f, tier * 33f, 0f), new Vector3(rad * 0.85f, 0.58f, rad * 0.85f), blobMeshA, m); for (int k = 0; k < clusters; k++) { float ang = (k * (360f / clusters) + tier * 30f) * Mathf.Deg2Rad; Vector3 p = new Vector3(Mathf.Cos(ang) * rad * 0.55f, ty, Mathf.Sin(ang) * rad * 0.55f); AddMeshChild("PineBough_" + tier + "_" + k, crown.transform, p, Quaternion.Euler(0f, k * 60f, 0f), new Vector3(rad * 0.58f, 0.42f, rad * 0.58f), (k % 2 == 0) ? blobMeshB : blobMeshC, (tier >= 4) ? leafBrightMat : m); } }
            AddMeshChild("PineTip", crown.transform, new Vector3(0f, 5.25f, 0f), Quaternion.identity, new Vector3(0.52f, 0.72f, 0.52f), blobMeshB, leafBrightMat);
        }
        else if (species == 3)
        {
            MakePart("BlossomTrunk", tree.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.35f, 0f), new Vector3(0.42f, 1.35f, 0.42f), Quaternion.identity, barkMat, true); crown.transform.localPosition = new Vector3(0f, 2.15f, 0f); Material flMat = blossomMats[rng.Next(blossomMats.Length)];
            AddMeshChild("BlossomBase", crown.transform, new Vector3(0f, 1.25f, 0f), Quaternion.identity, new Vector3(1.95f, 1.25f, 1.95f), blobMeshA, leafDarkMat);
            for (int b = 0; b < 5; b++) { float ba = b * 72f; Quaternion bRot = Quaternion.Euler(38f, ba, 0f); MakePart("Fork_" + b, crown.transform, PrimitiveType.Cylinder, bRot * new Vector3(0f, 0.80f, 0f), new Vector3(0.18f, 0.82f, 0.18f), bRot, barkMat, false); Vector3 tip = bRot * new Vector3(0f, 1.50f, 0f); AddMeshChild("BlossomLeaf_" + b, crown.transform, tip, Quaternion.Euler(0f, ba, 0f), new Vector3(1.38f, 0.92f, 1.38f), blobMeshB, leafMidMat); AddMeshChild("BlossomBloom_" + b, crown.transform, tip + new Vector3(0f, 0.48f, 0f), Quaternion.Euler(0f, ba + 35f, 0f), new Vector3(1.28f, 0.88f, 1.28f), blobMeshC, flMat); }
            AddMeshChild("BlossomTop", crown.transform, new Vector3(0f, 2.20f, 0f), Quaternion.identity, new Vector3(1.45f, 0.95f, 1.45f), blobMeshA, flMat);
        }
        else
        {
            MakePart("FanTrunk", tree.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.5f, 0f), new Vector3(0.46f, 2.5f, 0.46f), Quaternion.identity, palmBarkMat, true); MakePart("Crownshaft", tree.transform, PrimitiveType.Cylinder, new Vector3(0f, 5.1f, 0f), new Vector3(0.38f, 0.48f, 0.38f), Quaternion.identity, leafMidMat, false); crown.transform.localPosition = new Vector3(0f, 5.35f, 0f);
            for (int f = 0; f < 14; f++) { float pitch = f < 7 ? 16f : 44f; float fYaw = f * (360f / 7f) + (f >= 7 ? 26f : 0f); AddMeshChild("FanLeaf_" + f, crown.transform, Vector3.zero, Quaternion.Euler(pitch, fYaw, 0f), Vector3.one, fanLeafMesh, f % 2 == 0 ? palmLeafMat : leafBrightMat); }
            AddMeshChild("ShrubA", crown.transform, new Vector3(-0.45f, 0.26f, 0.35f), Quaternion.identity, new Vector3(0.85f, 0.52f, 0.85f), blobMeshB, bushMat);
            AddMeshChild("ShrubB", crown.transform, new Vector3(0.48f, 0.22f, -0.30f), Quaternion.identity, new Vector3(0.70f, 0.44f, 0.70f), blobMeshC, leafMidMat);
        }
        swayCrowns.Add(crown.transform); swayPhases.Add((float)(rng.NextDouble() * 6.28));
    }
    private void Update()
    {
        float t = Time.time; float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (camTf == null && Camera.main != null) camTf = Camera.main.transform;
        Vector3 camPos = camTf != null ? camTf.position : Vector3.zero;
        for (int i = 0; i < walkers.Count; i++) { PatrolWalker w = walkers[i]; if (w.root == null) continue; Vector3 target = w.corners[w.targetIdx]; Vector3 curP = w.root.position; Vector3 toTarget = new Vector3(target.x - curP.x, 0f, target.z - curP.z); float dist = toTarget.magnitude; if (dist < 0.45f) { w.targetIdx = (w.targetIdx + 1) % w.corners.Length; walkers[i] = w; } else { Vector3 dir = toTarget / dist; Vector3 nextP = curP + dir * (w.speed * dt); nextP.y = w.baseY; w.root.position = nextP; Quaternion wantRot = Quaternion.LookRotation(dir, Vector3.up); w.root.rotation = Quaternion.Slerp(w.root.rotation, wantRot, Mathf.Clamp01(dt * 12f)); } }
        for (int i = 0; i < riggedNpcs.Count; i++) { RiggedNpc p = riggedNpcs[i]; if (p.root == null || (p.root.position - camPos).sqrMagnitude > 40000f) continue; if (p.role == Role.CityWalker || p.role == Role.CityJogger) { float spd = (p.role == Role.CityJogger) ? 11.0f : 6.8f; float amp = (p.role == Role.CityJogger) ? 48f : 34f; float sw = Mathf.Sin(t * spd + p.phase); if (p.lLeg != null) p.lLeg.localRotation = Quaternion.Euler(sw * amp, 0f, 0f); if (p.rLeg != null) p.rLeg.localRotation = Quaternion.Euler(-sw * amp, 0f, 0f); if (p.lKnee != null) p.lKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, -sw) * amp * 1.15f, 0f, 0f); if (p.rKnee != null) p.rKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, sw) * amp * 1.15f, 0f, 0f); if (p.lArm != null) p.lArm.localRotation = Quaternion.Euler(-sw * amp * 0.85f, 0f, -6f); if (p.rArm != null) p.rArm.localRotation = Quaternion.Euler(sw * amp * 0.85f, 0f, 6f); if (p.spine != null) p.spine.localRotation = p.baseSpine * Quaternion.Euler(0f, sw * 6f, 0f); } else if (p.role == Role.BeachTalk || p.role == Role.CityTalker || p.role == Role.CityPolice || p.role == Role.CityMedical) { float s = Mathf.Sin(t * 2.8f + p.phase); float s2 = Mathf.Sin(t * 3.9f + p.phase * 1.3f); if (p.rArm != null) p.rArm.localRotation = p.baseRArm * Quaternion.Euler(s2 * 18f, 0f, s * 8f); if (p.lArm != null) p.lArm.localRotation = p.baseLArm * Quaternion.Euler(-s * 14f, 0f, 0f); if (p.head != null) p.head.localRotation = p.baseHead * Quaternion.Euler(s2 * 8f, s * 12f, 0f); } else if (p.role == Role.BeachPhoto || p.role == Role.CityPhoto) { float s = Mathf.Sin(t * 2.2f + p.phase); if (p.head != null) p.head.localRotation = p.baseHead * Quaternion.Euler(s * 5f, s * 8f, 0f); } else { float s = Mathf.Sin(t * 1.8f + p.phase); if (p.head != null) p.head.localRotation = p.baseHead * Quaternion.Euler(0f, s * 10f, 0f); } }
        for (int i = 0; i < swayCrowns.Count; i++) { if (swayCrowns[i] == null) continue; float ph = swayPhases[i]; swayCrowns[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.15f + ph) * 2.0f, 0f, Mathf.Cos(t * 0.92f + ph) * 2.0f); }
    }
    private GameObject MakePart(string name, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool keepCollider) { GameObject go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat; if (!keepCollider) { Collider c = go.GetComponent<Collider>(); if (c != null) Destroy(c); } return go; }
    private void AddMeshChild(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Mesh mesh, Material mat) { GameObject go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale; go.AddComponent<MeshFilter>().sharedMesh = mesh; MeshRenderer mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
    private static void AddDoubleSidedTri(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 p0, Vector3 p1, Vector3 p2) { Vector3 cross = Vector3.Cross(p1 - p0, p2 - p0); Vector3 fn = cross.sqrMagnitude > 1e-8f ? cross.normalized : Vector3.up; int b = v.Count; v.Add(p0); v.Add(p1); v.Add(p2); n.Add(fn); n.Add(fn); n.Add(fn); uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(0.5f, 1f)); t.Add(b); t.Add(b + 1); t.Add(b + 2); int b2 = v.Count; v.Add(p0); v.Add(p2); v.Add(p1); n.Add(-fn); n.Add(-fn); n.Add(-fn); uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0.5f, 1f)); uv.Add(new Vector2(1f, 0f)); t.Add(b2); t.Add(b2 + 1); t.Add(b2 + 2); }
    private Mesh BuildLatheMesh(float[] ys, float[] rxs, float[] rzs, int segs, string name) { List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>(); int rings = ys.Length; for (int r = 0; r < rings; r++) for (int s = 0; s < segs; s++) { float a = (float)s / segs * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(a) * rxs[r], ys[r], Mathf.Sin(a) * rzs[r])); } int botIdx = v.Count; v.Add(new Vector3(0f, ys[0], 0f)); int topIdx = v.Count; v.Add(new Vector3(0f, ys[rings - 1], 0f)); for (int r = 0; r < rings - 1; r++) for (int s = 0; s < segs; s++) { int s1 = (s + 1) % segs; int v00 = r * segs + s; int v01 = r * segs + s1; int v10 = (r + 1) * segs + s; int v11 = (r + 1) * segs + s1; t.Add(v00); t.Add(v10); t.Add(v11); t.Add(v00); t.Add(v11); t.Add(v01); } int topRing = (rings - 1) * segs; for (int s = 0; s < segs; s++) { int s1 = (s + 1) % segs; t.Add(botIdx); t.Add(s); t.Add(s1); t.Add(topIdx); t.Add(topRing + s1); t.Add(topRing + s); } Mesh m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    private Mesh BuildOrganicFoliageBlobMesh(int seed) { int lat = 9; int lon = 14; List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>(); for (int i = 0; i <= lat; i++) { float phi = Mathf.Lerp(-Mathf.PI * 0.48f, Mathf.PI * 0.48f, (float)i / lat); float y = Mathf.Sin(phi); float cr = Mathf.Cos(phi); for (int j = 0; j < lon; j++) { float th = (float)j / lon * Mathf.PI * 2f; Vector3 dir = new Vector3(Mathf.Cos(th) * cr, y, Mathf.Sin(th) * cr); float bump = 1.0f + 0.18f * Mathf.Sin(dir.x * 5.2f + seed) * Mathf.Cos(dir.y * 4.8f - seed * 0.5f) + 0.13f * Mathf.Cos(dir.z * 6.3f + dir.x * 3.1f + seed); v.Add(new Vector3(dir.x * 1.12f, dir.y * 0.88f, dir.z * 1.12f) * bump); } } int botIdx = v.Count; v.Add(new Vector3(0f, -0.92f, 0f)); int topIdx = v.Count; v.Add(new Vector3(0f, 0.92f, 0f)); for (int i = 0; i < lat; i++) for (int j = 0; j < lon; j++) { int j1 = (j + 1) % lon; int v00 = i * lon + j; int v01 = i * lon + j1; int v10 = (i + 1) * lon + j; int v11 = (i + 1) * lon + j1; t.Add(v00); t.Add(v10); t.Add(v11); t.Add(v00); t.Add(v11); t.Add(v01); } int topRing = lat * lon; for (int j = 0; j < lon; j++) { int j1 = (j + 1) % lon; t.Add(botIdx); t.Add(j); t.Add(j1); t.Add(topIdx); t.Add(topRing + j1); t.Add(topRing + j); } Mesh m = new Mesh { name = "OrganicFoliageBlob_" + seed }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    private Mesh BuildLushPalmFrondMesh() { List<Vector3> v = new List<Vector3>(); List<Vector3> n = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>(); int pairs = 16; float len = 3.05f; for (int i = 0; i < pairs; i++) { float u = (float)i / (pairs - 1); float z = 0.16f + u * len; float droop = Mathf.Sin(u * Mathf.PI * 0.85f) * 0.42f - u * u * 1.10f; float bladeLen = Mathf.Sin(Mathf.Clamp01(u * 1.08f + 0.08f) * Mathf.PI * 0.86f) * 0.82f + 0.18f; float halfW = 0.095f; for (int side = -1; side <= 1; side += 2) { Vector3 r0 = new Vector3(0f, droop, z - halfW); Vector3 r1 = new Vector3(0f, droop, z + halfW); Vector3 mid0 = new Vector3(side * bladeLen * 0.55f, droop + 0.04f, z - halfW * 0.55f + 0.08f); Vector3 mid1 = new Vector3(side * bladeLen * 0.55f, droop + 0.04f, z + halfW * 0.55f + 0.08f); Vector3 tip = new Vector3(side * bladeLen, droop - bladeLen * 0.36f, z + 0.22f); AddDoubleSidedTri(v, n, uv, t, r0, r1, mid1); AddDoubleSidedTri(v, n, uv, t, r0, mid1, mid0); AddDoubleSidedTri(v, n, uv, t, mid0, mid1, tip); } } Mesh m = new Mesh { name = "LushPalmFrond" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
    private Mesh BuildLushFanLeafMesh() { List<Vector3> v = new List<Vector3>(); List<Vector3> n = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>(); int rays = 9; float stalk = 1.15f; for (int i = 0; i < rays; i++) { float ang = Mathf.Lerp(-68f, 68f, (float)i / (rays - 1)) * Mathf.Deg2Rad; Vector3 root = new Vector3(0f, 0.12f, stalk); Vector3 tip = root + new Vector3(Mathf.Sin(ang) * 1.12f, -0.22f, Mathf.Cos(ang) * 1.12f); Vector3 perp = new Vector3(Mathf.Cos(ang) * 0.19f, 0.04f, -Mathf.Sin(ang) * 0.19f); AddDoubleSidedTri(v, n, uv, t, root, root + perp, tip); AddDoubleSidedTri(v, n, uv, t, root, tip, root - perp); } Mesh m = new Mesh { name = "LushFanPalmLeaf" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
    private Mesh BuildUmbrellaMesh() { List<Vector3> v = new List<Vector3>(); List<Vector3> n = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t0 = new List<int>(); List<int> t1 = new List<int>(); int segs = 12; Vector3 top = new Vector3(0f, 0.56f, 0f); for (int i = 0; i < segs; i++) { float a0 = (float)i / segs * Mathf.PI * 2f; float a1 = (float)(i + 1) / segs * Mathf.PI * 2f; Vector3 p1 = new Vector3(Mathf.Cos(a0) * 1.65f, 0f, Mathf.Sin(a0) * 1.65f); Vector3 p2 = new Vector3(Mathf.Cos(a1) * 1.65f, 0f, Mathf.Sin(a1) * 1.65f); AddDoubleSidedTri(v, n, uv, (i % 2 == 0) ? t0 : t1, top, p2, p1); } Mesh m = new Mesh { name = "StripedUmbrellaClean" }; m.subMeshCount = 2; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t0, 0); m.SetTriangles(t1, 1); m.RecalculateBounds(); return m; }
}

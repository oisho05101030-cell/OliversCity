using UnityEngine;
using System.Collections.Generic;
[ExecuteAlways]
public class OliversCityGenerator : MonoBehaviour
{
    [Header("Olivers City Settings")]
    [SerializeField] private int gridHalfSize = 3;
    [SerializeField] private float blockSpacing = 38f;
    [SerializeField] private float roadWidth = 11f;
    [SerializeField] private int citySeed = 42;
    [SerializeField] private bool hideStarterBlocks = true;
    private bool needsRebuild;
    private Dictionary<string, Material> mats = new Dictionary<string, Material>();
    private void OnEnable() { if (!Application.isPlaying) needsRebuild = true; else if (transform.Find("OliversCityRoot") == null) GenerateCity(); }
    private void OnValidate() { if (!Application.isPlaying) needsRebuild = true; }
    private void Start() { if (transform.Find("OliversCityRoot") == null) GenerateCity(); }
    private void Update() { if (!Application.isPlaying && needsRebuild) { needsRebuild = false; GenerateCity(); } }
    [ContextMenu("Rebuild Olivers City")]
    public void GenerateCity()
    {
        Transform old = transform.Find("OliversCityRoot");
        if (old != null) { if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); }
        if (hideStarterBlocks)
        {
            string[] starters = new string[] { "CityGround", "Building1", "Building1 (1)", "Building1 (2)" };
            for (int i = 0; i < starters.Length; i++) { GameObject g = GameObject.Find(starters[i]); if (g != null) g.SetActive(false); }
        }
        mats.Clear();
        GameObject rootObj = new GameObject("OliversCityRoot");
        Transform root = rootObj.transform;
        root.SetParent(transform, false);
        root.localPosition = Vector3.zero;
        float totalSpan = (gridHalfSize * 2 + 1) * blockSpacing;
        Material roadMat = GetMat("RoadAsphalt", new Color(0.14f, 0.15f, 0.18f), 0.18f, false);
        Material lineMat = GetMat("RoadWhite", new Color(0.95f, 0.95f, 0.93f), 0.2f, false);
        Material yellowMat = GetMat("RoadYellow", new Color(0.96f, 0.76f, 0.16f), 0.2f, false);
        Material sidewalkMat = GetMat("Sidewalk", new Color(0.76f, 0.75f, 0.72f), 0.12f, false);
        Material grassMat = GetMat("ParkGrass", new Color(0.16f, 0.54f, 0.24f), 0.15f, false);
        Material waterMat = GetMat("FountainWater", new Color(0.15f, 0.78f, 0.95f), 0.9f, true);
        Material roofMat = GetMat("RoofTrim", new Color(0.22f, 0.24f, 0.28f), 0.25f, false);
        Material windowMat = GetMat("WindowGlow", new Color(0.58f, 0.85f, 0.98f), 0.85f, true);
        Material trunkMat = GetMat("PalmTrunk", new Color(0.42f, 0.29f, 0.18f), 0.1f, false);
        Material leafMat = GetMat("PalmLeaf", new Color(0.14f, 0.58f, 0.25f), 0.25f, false);
        Material poleMat = GetMat("MetalPole", new Color(0.18f, 0.20f, 0.24f), 0.65f, false);
        Material bulbMat = GetMat("LampBulb", new Color(1.0f, 0.92f, 0.65f), 0.9f, true);
        Material neonCyan = GetMat("NeonCyan", new Color(0.05f, 0.92f, 1.0f), 0.9f, true);
        Material neonPink = GetMat("NeonPink", new Color(1.0f, 0.20f, 0.62f), 0.9f, true);
        Material neonGold = GetMat("NeonGold", new Color(1.0f, 0.82f, 0.15f), 0.9f, true);
        Material boardDark = GetMat("BoardDark", new Color(0.08f, 0.09f, 0.14f), 0.4f, false);
        Color[] buildingColors = new Color[] { new Color(0.96f, 0.56f, 0.54f), new Color(0.28f, 0.78f, 0.80f), new Color(0.96f, 0.82f, 0.45f), new Color(0.93f, 0.91f, 0.86f), new Color(0.46f, 0.68f, 0.94f), new Color(0.84f, 0.56f, 0.88f) };
        CreateBox("CityAsphaltBase", root, new Vector3(0f, -0.08f, 0f), new Vector3(totalSpan + 24f, 0.20f, totalSpan + 24f), roadMat, true);
        for (int i = -gridHalfSize; i <= gridHalfSize; i++)
        {
            float pos = i * blockSpacing;
            CreateBox("CenterLineX_" + i, root, new Vector3(0f, 0.023f, pos), new Vector3(totalSpan, 0.006f, 0.24f), yellowMat, false);
            CreateBox("CenterLineZ_" + i, root, new Vector3(pos, 0.023f, 0f), new Vector3(0.24f, 0.006f, totalSpan), yellowMat, false);
            for (int j = -gridHalfSize; j <= gridHalfSize; j++)
            {
                float cross = j * blockSpacing;
                CreateBox("CrosswalkN_" + i + "_" + j, root, new Vector3(pos, 0.024f, cross + roadWidth * 0.55f), new Vector3(roadWidth - 1.6f, 0.006f, 1.2f), lineMat, false);
                CreateBox("CrosswalkE_" + i + "_" + j, root, new Vector3(pos + roadWidth * 0.55f, 0.024f, cross), new Vector3(1.2f, 0.006f, roadWidth - 1.6f), lineMat, false);
            }
        }
        System.Random rng = new System.Random(citySeed);
        float blockSize = blockSpacing - roadWidth;
        for (int bx = -gridHalfSize; bx < gridHalfSize; bx++)
        {
            for (int bz = -gridHalfSize; bz < gridHalfSize; bz++)
            {
                float cx = (bx + 0.5f) * blockSpacing;
                float cz = (bz + 0.5f) * blockSpacing;
                GameObject blockObj = new GameObject("CityBlock_" + bx + "_" + bz);
                Transform blockT = blockObj.transform;
                blockT.SetParent(root, false);
                blockT.localPosition = new Vector3(cx, 0f, cz);
                CreateBox("Sidewalk", blockT, new Vector3(0f, 0.10f, 0f), new Vector3(blockSize, 0.18f, blockSize), sidewalkMat, true);
                if (bx == 0 && bz == 0) BuildCentralParkAndMonument(blockT, blockSize, grassMat, waterMat, trunkMat, leafMat, poleMat, bulbMat, boardDark, neonCyan, neonPink, neonGold);
                else if (bx == -1 && bz == 0) BuildHospitalBlock(blockT, blockSize, trunkMat, leafMat, poleMat, bulbMat, neonCyan);
                else if (bx == 0 && bz == -1) BuildPoliceAndJailBlock(blockT, blockSize, poleMat, bulbMat, neonCyan);
                else if (bx == -1 && bz == -1) BuildGunShopBlock(blockT, blockSize, poleMat, bulbMat, boardDark, neonGold, neonPink);
                else BuildCommercialBlock(blockT, blockSize, bx, bz, rng, buildingColors, roofMat, windowMat, trunkMat, leafMat, poleMat, bulbMat, boardDark, neonCyan, neonPink, neonGold);
            }
        }
    }
    private void BuildCentralParkAndMonument(Transform parent, float blockSize, Material grassMat, Material waterMat, Material trunkMat, Material leafMat, Material poleMat, Material bulbMat, Material boardDark, Material neonCyan, Material neonPink, Material neonGold)
    {
        CreateBox("CentralParkLawn", parent, new Vector3(0f, 0.21f, 0f), new Vector3(blockSize - 3.6f, 0.08f, blockSize - 3.6f), grassMat, true);
        CreateBox("FountainRim", parent, new Vector3(0f, 0.45f, 0f), new Vector3(6.4f, 0.5f, 6.4f), GetMat("Marble", new Color(0.92f, 0.92f, 0.94f), 0.4f, false), true);
        CreateBox("FountainWater", parent, new Vector3(0f, 0.58f, 0f), new Vector3(5.6f, 0.35f, 5.6f), waterMat, false);
        CreateBox("FountainSpout", parent, new Vector3(0f, 1.35f, 0f), new Vector3(0.9f, 1.8f, 0.9f), waterMat, false);
        float c = blockSize * 0.5f - 2.6f;
        CreateBox("MonumentBase", parent, new Vector3(-c + 3.5f, 0.85f, -c + 3.5f), new Vector3(9.5f, 1.3f, 2.4f), boardDark, true);
        CreateBox("MonumentFrame", parent, new Vector3(-c + 3.5f, 2.65f, -c + 3.5f), new Vector3(9.8f, 2.4f, 0.45f), neonPink, false);
        CreateBox("MonumentBack", parent, new Vector3(-c + 3.5f, 2.65f, -c + 3.5f), new Vector3(9.3f, 2.0f, 0.52f), boardDark, false);
        CreateSignText("MonumentTitle", parent, "OLIVER'S CITY", new Vector3(-c + 3.5f, 2.85f, -c + 3.5f), new Vector3(0f, 45f, 0f), 0.14f, Color.cyan, true);
        CreateSignText("MonumentSub", parent, "PARADISE BAY", new Vector3(-c + 3.5f, 2.05f, -c + 3.5f), new Vector3(0f, 45f, 0f), 0.075f, new Color(1f, 0.85f, 0.2f), true);
        BuildBillboard(parent, new Vector3(4.5f, 0.2f, -c + 1.2f), 0f, "WELCOME TO OLIVER'S CITY", "THE CITY THAT NEVER SLEEPS", boardDark, neonCyan, poleMat);
        float edge = blockSize * 0.5f - 1.2f;
        BuildPalmTree(parent, new Vector3(edge, 0.20f, edge), trunkMat, leafMat);
        BuildPalmTree(parent, new Vector3(-edge, 0.20f, edge), trunkMat, leafMat);
        BuildPalmTree(parent, new Vector3(edge, 0.20f, -edge), trunkMat, leafMat);
        BuildStreetLamp(parent, new Vector3(0f, 0.20f, -edge), 1f, poleMat, bulbMat);
        BuildStreetLamp(parent, new Vector3(-edge, 0.20f, 0f), 1f, poleMat, bulbMat);
    }
    private void BuildHospitalBlock(Transform parent, float blockSize, Material trunkMat, Material leafMat, Material poleMat, Material bulbMat, Material neonCyan)
    {
        Material hospWhite = GetMat("HospWhite", new Color(0.96f, 0.97f, 0.99f), 0.35f, false);
        Material hospRed = GetMat("HospRed", new Color(0.90f, 0.14f, 0.18f), 0.4f, true);
        Material healGlow = GetMat("HealGlow", new Color(0.15f, 0.95f, 0.45f), 0.9f, true);
        CreateBox("HospitalMain", parent, new Vector3(-1.5f, 7.2f, 2.0f), new Vector3(16f, 14f, 12f), hospWhite, true);
        CreateBox("HospitalStripe", parent, new Vector3(-1.5f, 12.2f, 2.0f), new Vector3(16.2f, 0.9f, 12.2f), hospRed, false);
        CreateBox("HospitalCanopy", parent, new Vector3(-1.5f, 3.6f, -5.8f), new Vector3(8.5f, 0.5f, 4.2f), hospRed, true);
        CreateBox("CanopyPillarL", parent, new Vector3(-5.2f, 1.9f, -7.4f), new Vector3(0.45f, 3.4f, 0.45f), hospWhite, true);
        CreateBox("CanopyPillarR", parent, new Vector3(2.2f, 1.9f, -7.4f), new Vector3(0.45f, 3.4f, 0.45f), hospWhite, true);
        CreateBox("RedCrossV", parent, new Vector3(-1.5f, 8.2f, -4.1f), new Vector3(1.1f, 3.4f, 0.3f), hospRed, false);
        CreateBox("RedCrossH", parent, new Vector3(-1.5f, 8.2f, -4.1f), new Vector3(3.4f, 1.1f, 0.3f), hospRed, false);
        CreateSignText("HospitalSign", parent, "OLIVER'S CITY HOSPITAL", new Vector3(-1.5f, 4.35f, -7.95f), Vector3.zero, 0.085f, Color.white, true);
        CreateBox("HospitalRespawnPad", parent, new Vector3(-1.5f, 0.22f, -6.2f), new Vector3(2.6f, 0.06f, 2.6f), healGlow, false);
        BuildAmbulance(parent, new Vector3(7.8f, 0.20f, -4.5f), hospWhite, hospRed, neonCyan);
        float edge = blockSize * 0.5f - 1.2f;
        BuildPalmTree(parent, new Vector3(-edge, 0.20f, -edge), trunkMat, leafMat);
        BuildStreetLamp(parent, new Vector3(edge, 0.20f, -edge), -1f, poleMat, bulbMat);
    }
    private void BuildAmbulance(Transform parent, Vector3 pos, Material whiteMat, Material redMat, Material blueLight)
    {
        GameObject amb = new GameObject("ParkedAmbulance");
        amb.transform.SetParent(parent, false);
        amb.transform.localPosition = pos;
        CreateBox("AmbBody", amb.transform, new Vector3(0f, 1.25f, -0.4f), new Vector3(2.3f, 1.8f, 4.2f), whiteMat, true);
        CreateBox("AmbCab", amb.transform, new Vector3(0f, 1.05f, 2.2f), new Vector3(2.2f, 1.4f, 1.4f), whiteMat, true);
        CreateBox("AmbStripe", amb.transform, new Vector3(0f, 1.15f, -0.4f), new Vector3(2.36f, 0.35f, 4.25f), redMat, false);
        CreateBox("AmbCrossV", amb.transform, new Vector3(0f, 1.45f, -0.4f), new Vector3(2.38f, 0.9f, 0.28f), redMat, false);
        CreateBox("AmbCrossH", amb.transform, new Vector3(0f, 1.45f, -0.4f), new Vector3(2.38f, 0.28f, 0.9f), redMat, false);
        CreateBox("AmbSirenR", amb.transform, new Vector3(-0.55f, 2.22f, 1.3f), new Vector3(0.45f, 0.22f, 0.35f), redMat, false);
        CreateBox("AmbSirenB", amb.transform, new Vector3(0.55f, 2.22f, 1.3f), new Vector3(0.45f, 0.22f, 0.35f), blueLight, false);
        CreateSignText("AmbLabel", amb.transform, "OLIVER'S CITY EMS", new Vector3(0f, 1.75f, -0.4f), new Vector3(0f, 90f, 0f), 0.045f, Color.red, true);
    }
    private void BuildPoliceAndJailBlock(Transform parent, float blockSize, Material poleMat, Material bulbMat, Material neonCyan)
    {
        Material polBlue = GetMat("PoliceBlue", new Color(0.10f, 0.24f, 0.56f), 0.35f, false);
        Material polWhite = GetMat("PoliceWhite", new Color(0.94f, 0.95f, 0.98f), 0.3f, false);
        Material jailWall = GetMat("JailConcrete", new Color(0.36f, 0.38f, 0.42f), 0.15f, false);
        Material redBeacon = GetMat("PoliceRed", new Color(0.95f, 0.12f, 0.16f), 0.9f, true);
        CreateBox("PoliceStation", parent, new Vector3(-4.2f, 5.2f, 2.5f), new Vector3(12.5f, 10f, 11f), polBlue, true);
        CreateBox("PoliceTrim", parent, new Vector3(-4.2f, 2.2f, 2.5f), new Vector3(12.7f, 3.8f, 11.2f), polWhite, false);
        CreateBox("PoliceBeacon", parent, new Vector3(-4.2f, 10.6f, -2.5f), new Vector3(1.4f, 0.5f, 0.6f), neonCyan, false);
        CreateSignText("PoliceSign", parent, "OLIVER'S CITY POLICE", new Vector3(-4.2f, 5.6f, -3.15f), Vector3.zero, 0.08f, Color.cyan, true);
        CreateBox("JailYardFloor", parent, new Vector3(6.8f, 0.25f, 2.0f), new Vector3(8.5f, 0.12f, 11.5f), jailWall, true);
        CreateBox("JailBackWall", parent, new Vector3(6.8f, 2.6f, 7.6f), new Vector3(8.5f, 4.8f, 0.4f), jailWall, true);
        CreateBox("JailSideWall", parent, new Vector3(10.9f, 2.6f, 2.0f), new Vector3(0.4f, 4.8f, 11.5f), jailWall, true);
        for (int b = -4; b <= 4; b++) { CreateBox("JailBar_" + b, parent, new Vector3(6.8f + b * 0.85f, 2.4f, -3.6f), new Vector3(0.12f, 4.4f, 0.12f), poleMat, true); }
        CreateBox("JailHeader", parent, new Vector3(6.8f, 4.7f, -3.6f), new Vector3(8.6f, 0.65f, 0.35f), jailWall, true);
        CreateSignText("JailSign", parent, "OLIVER'S CITY JAIL", new Vector3(6.8f, 4.7f, -3.82f), Vector3.zero, 0.075f, new Color(1f, 0.78f, 0.2f), true);
        CreateBox("PatrolCarBody", parent, new Vector3(-4.5f, 0.85f, -7.5f), new Vector3(2.1f, 0.9f, 4.3f), polBlue, true);
        CreateBox("PatrolCarRoof", parent, new Vector3(-4.5f, 1.45f, -7.7f), new Vector3(1.85f, 0.65f, 2.1f), polWhite, false);
        CreateBox("PatrolLightB", parent, new Vector3(-4.9f, 1.85f, -7.7f), new Vector3(0.45f, 0.18f, 0.3f), neonCyan, false);
        CreateBox("PatrolLightR", parent, new Vector3(-4.1f, 1.85f, -7.7f), new Vector3(0.45f, 0.18f, 0.3f), redBeacon, false);
        float edge = blockSize * 0.5f - 1.2f;
        BuildStreetLamp(parent, new Vector3(-edge, 0.20f, -edge), 1f, poleMat, bulbMat);
    }
    private void BuildGunShopBlock(Transform parent, float blockSize, Material poleMat, Material bulbMat, Material boardDark, Material neonGold, Material neonPink)
    {
        Material shopWall = GetMat("GunShopWall", new Color(0.16f, 0.17f, 0.20f), 0.3f, false);
        Material shopCrimson = GetMat("GunShopCrimson", new Color(0.76f, 0.12f, 0.16f), 0.4f, false);
        CreateBox("GunShopBuilding", parent, new Vector3(0f, 3.8f, 1.5f), new Vector3(15f, 7.2f, 11f), shopWall, true);
        CreateBox("GunShopRoofTrim", parent, new Vector3(0f, 7.5f, 1.5f), new Vector3(15.4f, 0.6f, 11.4f), shopCrimson, false);
        CreateBox("GunShopBoard", parent, new Vector3(0f, 5.8f, -4.15f), new Vector3(11.5f, 1.8f, 0.35f), boardDark, false);
        CreateSignText("GunShopTitle", parent, "OLIVER'S CITY AMMU-ZONE", new Vector3(0f, 6.0f, -4.38f), Vector3.zero, 0.075f, new Color(1f, 0.84f, 0.15f), true);
        CreateSignText("GunShopSub", parent, "WEAPONS & ARMOR", new Vector3(0f, 5.3f, -4.38f), Vector3.zero, 0.055f, new Color(1f, 0.35f, 0.45f), true);
        CreateBox("RoofRifleStock", parent, new Vector3(-1.8f, 8.6f, -2.5f), new Vector3(2.2f, 0.55f, 0.3f), neonGold, false);
        CreateBox("RoofRifleBarrel", parent, new Vector3(1.1f, 8.75f, -2.5f), new Vector3(3.8f, 0.24f, 0.24f), neonPink, false);
        CreateBox("GunShopMarker", parent, new Vector3(0f, 0.24f, -6.2f), new Vector3(2.4f, 0.08f, 2.4f), neonGold, false);
        float edge = blockSize * 0.5f - 1.2f;
        BuildStreetLamp(parent, new Vector3(edge, 0.20f, -edge), -1f, poleMat, bulbMat);
    }
    private void BuildCommercialBlock(Transform blockT, float blockSize, int bx, int bz, System.Random rng, Color[] buildingColors, Material roofMat, Material windowMat, Material trunkMat, Material leafMat, Material poleMat, Material bulbMat, Material boardDark, Material neonCyan, Material neonPink, Material neonGold)
    {
        Vector2[] lotOffsets = new Vector2[] { new Vector2(-6.4f, -6.4f), new Vector2(6.4f, -6.4f), new Vector2(-6.4f, 6.4f), new Vector2(6.4f, 6.4f) };
        for (int l = 0; l < lotOffsets.Length; l++)
        {
            float w = NextRange(rng, 8.4f, 10.6f);
            float d = NextRange(rng, 8.4f, 10.6f);
            float h = NextRange(rng, 11f, 34f);
            Color bCol = buildingColors[rng.Next(buildingColors.Length)];
            Material bMat = GetMat("BMat_" + ColorUtility.ToHtmlStringRGB(bCol), bCol, 0.22f, false);
            Vector3 bPos = new Vector3(lotOffsets[l].x, 0.19f + h * 0.5f, lotOffsets[l].y);
            CreateBox("Building_" + l, blockT, bPos, new Vector3(w, h, d), bMat, true);
            CreateBox("Roof_" + l, blockT, new Vector3(bPos.x, 0.19f + h + 0.25f, bPos.z), new Vector3(w + 0.4f, 0.5f, d + 0.4f), roofMat, false);
            int floors = Mathf.FloorToInt(h / 4f);
            for (int f = 1; f < floors; f++)
            {
                float wy = 0.19f + f * 3.8f;
                CreateBox("WinX_" + l + "_" + f, blockT, new Vector3(bPos.x, wy, bPos.z), new Vector3(w + 0.08f, 1.1f, d * 0.72f), windowMat, false);
                CreateBox("WinZ_" + l + "_" + f, blockT, new Vector3(bPos.x, wy, bPos.z), new Vector3(w * 0.72f, 1.1f, d + 0.08f), windowMat, false);
            }
            if (l == 0 && (Mathf.Abs(bx + bz) % 2 == 0))
            {
                Material frame = (bx % 2 == 0) ? neonCyan : neonPink;
                string sub = (bz % 2 == 0) ? "WELCOME TO" : "LIVE FREE IN";
                BuildBillboard(blockT, new Vector3(bPos.x, 0.19f + h + 0.5f, bPos.z), (bx * 90f), sub, "OLIVER'S CITY", boardDark, frame, poleMat);
            }
        }
        float edge = blockSize * 0.5f - 1.15f;
        BuildPalmTree(blockT, new Vector3(-edge, 0.19f, -edge), trunkMat, leafMat);
        BuildPalmTree(blockT, new Vector3(edge, 0.19f, edge), trunkMat, leafMat);
        BuildStreetLamp(blockT, new Vector3(-edge, 0.19f, edge), 1f, poleMat, bulbMat);
        BuildStreetLamp(blockT, new Vector3(edge, 0.19f, -edge), -1f, poleMat, bulbMat);
    }
    private void BuildBillboard(Transform parent, Vector3 basePos, float yRot, string topLine, string mainLine, Material boardMat, Material neonFrame, Material poleMat)
    {
        GameObject bb = new GameObject("OliversCityBillboard");
        bb.transform.SetParent(parent, false);
        bb.transform.localPosition = basePos;
        bb.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
        CreateBox("BBPostL", bb.transform, new Vector3(-2.6f, 1.2f, 0f), new Vector3(0.25f, 2.4f, 0.25f), poleMat, false);
        CreateBox("BBPostR", bb.transform, new Vector3(2.6f, 1.2f, 0f), new Vector3(0.25f, 2.4f, 0.25f), poleMat, false);
        CreateBox("BBFrame", bb.transform, new Vector3(0f, 3.3f, 0f), new Vector3(7.4f, 2.6f, 0.28f), neonFrame, false);
        CreateBox("BBFace", bb.transform, new Vector3(0f, 3.3f, 0f), new Vector3(7.0f, 2.2f, 0.34f), boardMat, false);
        CreateSignText("BBTop", bb.transform, topLine, new Vector3(0f, 3.72f, 0f), Vector3.zero, 0.055f, new Color(1f, 0.86f, 0.25f), true);
        CreateSignText("BBMain", bb.transform, mainLine, new Vector3(0f, 3.05f, 0f), Vector3.zero, 0.095f, Color.white, true);
    }
    private void CreateSignText(string objName, Transform parent, string text, Vector3 localPos, Vector3 localEuler, float charSize, Color color, bool doubleSided)
    {
        int sides = doubleSided ? 2 : 1;
        for (int s = 0; s < sides; s++)
        {
            GameObject go = new GameObject(objName + "_" + s);
            go.transform.SetParent(parent, false);
            float zOffset = (s == 0) ? -0.22f : 0.22f;
            Quaternion rot = Quaternion.Euler(localEuler) * Quaternion.Euler(0f, (s == 0) ? 0f : 180f, 0f);
            go.transform.localRotation = rot;
            go.transform.localPosition = localPos + (Quaternion.Euler(localEuler) * new Vector3(0f, 0f, zOffset));
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
        }
    }
    private void BuildPalmTree(Transform parent, Vector3 basePos, Material trunkMat, Material leafMat)
    {
        CreateBox("PalmTrunk", parent, basePos + new Vector3(0f, 2.4f, 0f), new Vector3(0.32f, 4.8f, 0.32f), trunkMat, true);
        CreateBox("PalmCrown1", parent, basePos + new Vector3(0f, 4.9f, 0f), new Vector3(2.8f, 0.35f, 0.75f), leafMat, false);
        CreateBox("PalmCrown2", parent, basePos + new Vector3(0f, 4.9f, 0f), new Vector3(0.75f, 0.35f, 2.8f), leafMat, false);
        CreateBox("PalmTop", parent, basePos + new Vector3(0f, 5.2f, 0f), new Vector3(1.5f, 0.45f, 1.5f), leafMat, false);
    }
    private void BuildStreetLamp(Transform parent, Vector3 basePos, float armDir, Material poleMat, Material bulbMat)
    {
        CreateBox("LampPole", parent, basePos + new Vector3(0f, 2.6f, 0f), new Vector3(0.16f, 5.2f, 0.16f), poleMat, true);
        CreateBox("LampArm", parent, basePos + new Vector3(armDir * 0.7f, 5.15f, 0f), new Vector3(1.5f, 0.12f, 0.12f), poleMat, false);
        CreateBox("LampBulb", parent, basePos + new Vector3(armDir * 1.25f, 5.05f, 0f), new Vector3(0.45f, 0.14f, 0.24f), bulbMat, false);
    }
    private void CreateBox(string objName, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool withCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objName;
        if (!withCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
        }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;
    }
    private Material GetMat(string key, Color col, float smoothness, bool emissive)
    {
        Material existing;
        if (mats.TryGetValue(key, out existing) && existing != null) return existing;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader);
        m.name = key;
        m.color = col;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * 0.75f);
        }
        mats[key] = m;
        return m;
    }
    private float NextRange(System.Random r, float min, float max) { return min + (float)r.NextDouble() * (max - min); }
}

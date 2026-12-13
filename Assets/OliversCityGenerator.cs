using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using System.Collections.Generic;
[ExecuteAlways]
public class OliversCityGenerator : MonoBehaviour
{
    [Header("Olivers City & Beach")]
    [SerializeField] private int gridHalfSize = 3;
    [SerializeField] private float blockSpacing = 40f;
    [SerializeField] private float roadWidth = 12f;
    [SerializeField] private int citySeed = 42;
    private bool needsRebuild;
    private Font uiFont;
    private Dictionary<string, Material> mats = new Dictionary<string, Material>();
    private void OnEnable() { if (!Application.isPlaying) needsRebuild = true; else if (transform.Find("OliversCityRoot") == null) GenerateCity(); }
    private void OnValidate() { if (!Application.isPlaying) needsRebuild = true; }
    private void Start() { if (transform.Find("OliversCityRoot") == null) GenerateCity(); }
    private void Update() { if (!Application.isPlaying && needsRebuild) { needsRebuild = false; GenerateCity(); } }
    [ContextMenu("Rebuild Olivers City")]
    public void GenerateCity()
    {
        Transform old = transform.Find("OliversCityRoot"); if (old != null) { if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); }
        string[] starters = new string[] { "CityGround", "Building1", "Building1 (1)", "Building1 (2)" };
        for (int i = 0; i < starters.Length; i++) { GameObject g = GameObject.Find(starters[i]); if (g != null) g.SetActive(false); }
        mats.Clear(); uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 72);
        ApplyAtmosphere();
        GameObject rootObj = new GameObject("OliversCityRoot"); Transform root = rootObj.transform; root.SetParent(transform, false);
        BuildLayout(root);
    }
    private void ApplyAtmosphere()
    {
        QualitySettings.antiAliasing = 4;
        Shader sky = Shader.Find("Skybox/Procedural");
        if (sky != null) { Material m = new Material(sky); if (m.HasProperty("_SunSize")) m.SetFloat("_SunSize", 0.045f); if (m.HasProperty("_AtmosphereThickness")) m.SetFloat("_AtmosphereThickness", 1.1f); if (m.HasProperty("_SkyTint")) m.SetColor("_SkyTint", new Color(0.24f, 0.56f, 0.94f)); if (m.HasProperty("_GroundColor")) m.SetColor("_GroundColor", new Color(0.95f, 0.65f, 0.45f)); if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", 1.18f); RenderSettings.skybox = m; }
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.58f, 0.75f, 0.95f); RenderSettings.ambientEquatorColor = new Color(0.85f, 0.78f, 0.72f); RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.30f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.76f, 0.84f, 0.94f); RenderSettings.fogStartDistance = 120f; RenderSettings.fogEndDistance = 320f;
        Light sun = RenderSettings.sun; if (sun == null) { Light[] ls = FindObjectsByType<Light>(FindObjectsSortMode.None); for (int i = 0; i < ls.Length; i++) if (ls[i].type == LightType.Directional) { sun = ls[i]; break; } }
        if (sun != null) { sun.color = new Color(1.0f, 0.94f, 0.84f); sun.intensity = 1.5f; sun.transform.rotation = Quaternion.Euler(40f, -32f, 0f); sun.shadows = LightShadows.Soft; }
    }
    private void BuildLayout(Transform root)
    {
        float totalSpan = (gridHalfSize * 2 + 1) * blockSpacing;
        Material roadMat = GetTexMat("RoadTex", CreateAsphaltTex(), Color.white, 0.25f, false, new Vector2(totalSpan / 10f, totalSpan / 10f));
        Material lineMat = GetMat("RoadWhite", new Color(0.96f, 0.96f, 0.94f), 0.25f, false);
        Material yellowMat = GetMat("RoadYellow", new Color(0.98f, 0.78f, 0.14f), 0.25f, false);
        Material sidewalkMat = GetTexMat("SidewalkTex", CreatePavingTex(), new Color(0.88f, 0.87f, 0.84f), 0.2f, false, new Vector2(6f, 6f));
        Material curbMat = GetMat("CurbStone", new Color(0.55f, 0.56f, 0.58f), 0.2f, false);
        CreateBox("CityAsphaltBase", root, new Vector3(0f, -0.08f, 0f), new Vector3(totalSpan + 24f, 0.20f, totalSpan + 24f), roadMat, true);
        for (int i = -gridHalfSize; i <= gridHalfSize; i++)
        {
            float pos = i * blockSpacing;
            CreateBox("YellowX1_" + i, root, new Vector3(0f, 0.023f, pos - 0.18f), new Vector3(totalSpan, 0.006f, 0.14f), yellowMat, false);
            CreateBox("YellowX2_" + i, root, new Vector3(0f, 0.023f, pos + 0.18f), new Vector3(totalSpan, 0.006f, 0.14f), yellowMat, false);
            CreateBox("YellowZ1_" + i, root, new Vector3(pos - 0.18f, 0.023f, 0f), new Vector3(0.14f, 0.006f, totalSpan), yellowMat, false);
            CreateBox("YellowZ2_" + i, root, new Vector3(pos + 0.18f, 0.023f, 0f), new Vector3(0.14f, 0.006f, totalSpan), yellowMat, false);
            for (int j = -gridHalfSize; j <= gridHalfSize; j++) { float cross = j * blockSpacing; for (int s = -3; s <= 3; s++) { CreateBox("ZN_" + i + "_" + j + "_" + s, root, new Vector3(pos + s * 1.35f, 0.024f, cross + roadWidth * 0.56f), new Vector3(0.75f, 0.006f, 2.2f), lineMat, false); CreateBox("ZE_" + i + "_" + j + "_" + s, root, new Vector3(pos + roadWidth * 0.56f, 0.024f, cross + s * 1.35f), new Vector3(2.2f, 0.006f, 0.75f), lineMat, false); } }
        }
        System.Random rng = new System.Random(citySeed); float blockSize = blockSpacing - roadWidth;
        for (int bx = -gridHalfSize; bx < gridHalfSize; bx++) for (int bz = -gridHalfSize; bz < gridHalfSize; bz++)
        {
            GameObject bo = new GameObject("CityBlock_" + bx + "_" + bz); Transform bt = bo.transform; bt.SetParent(root, false); bt.localPosition = new Vector3((bx + 0.5f) * blockSpacing, 0f, (bz + 0.5f) * blockSpacing);
            CreateBox("Curb", bt, new Vector3(0f, 0.08f, 0f), new Vector3(blockSize + 0.35f, 0.14f, blockSize + 0.35f), curbMat, true);
            CreateBox("Sidewalk", bt, new Vector3(0f, 0.13f, 0f), new Vector3(blockSize, 0.16f, blockSize), sidewalkMat, true);
            if (bx == 0 && bz == 0) BuildCentralPark(bt, blockSize, rng);
            else if (bx == -1 && bz == 0) BuildWalkableHospital(bt, blockSize, rng);
            else if (bx == 0 && bz == -1) BuildWalkablePoliceAndJail(bt, blockSize, rng);
            else if (bx == -1 && bz == -1) BuildWalkableGunShop(bt, blockSize, rng);
            else BuildModernTowers(bt, blockSize, bx, bz, rng);
        }
        BuildGrandBeach(root, totalSpan, rng);
    }
    private void BuildWalkableHospital(Transform parent, float blockSize, System.Random rng)
    {
        Material wall = GetTexMat("HospWall", CreateGlassTex(new Color(0.96f, 0.97f, 0.99f), new Color(0.30f, 0.62f, 0.85f), 6, 4), Color.white, 0.4f, false, new Vector2(2f, 2f));
        Material white = GetMat("HospW", new Color(0.96f, 0.97f, 0.99f), 0.35f, false); Material red = GetMat("HospR", new Color(0.92f, 0.14f, 0.18f), 0.45f, true);
        Material floor = GetMat("HospFloor", new Color(0.84f, 0.92f, 0.95f), 0.6f, false); Material heal = GetMat("HealPad", new Color(0.12f, 0.96f, 0.45f), 0.95f, true);
        CreateBox("HospFloor", parent, new Vector3(-1.5f, 0.22f, 2.5f), new Vector3(17f, 0.08f, 12f), floor, true);
        CreateBox("HospLeftWall", parent, new Vector3(-6.8f, 2.3f, -3.3f), new Vector3(6.4f, 4.2f, 0.45f), wall, true);
        CreateBox("HospRightWall", parent, new Vector3(3.8f, 2.3f, -3.3f), new Vector3(6.4f, 4.2f, 0.45f), wall, true);
        CreateBox("HospUpper", parent, new Vector3(-1.5f, 10.2f, 2.5f), new Vector3(17f, 11.6f, 12f), wall, true);
        CreateBox("HospBackWall", parent, new Vector3(-1.5f, 2.3f, 8.3f), new Vector3(17f, 4.2f, 0.45f), wall, true);
        CreateBox("HospSideL", parent, new Vector3(-9.8f, 2.3f, 2.5f), new Vector3(0.45f, 4.2f, 12f), wall, true);
        CreateBox("HospSideR", parent, new Vector3(6.8f, 2.3f, 2.5f), new Vector3(0.45f, 4.2f, 12f), wall, true);
        CreateBox("DoorFrameL", parent, new Vector3(-3.55f, 2.1f, -3.3f), new Vector3(0.25f, 3.8f, 0.55f), red, true);
        CreateBox("DoorFrameR", parent, new Vector3(0.55f, 2.1f, -3.3f), new Vector3(0.25f, 3.8f, 0.55f), red, true);
        CreateBox("ReceptionDesk", parent, new Vector3(-1.5f, 0.75f, 4.2f), new Vector3(5.2f, 1.1f, 1.2f), red, true);
        CreateBox("MedicalBed1", parent, new Vector3(-6.5f, 0.65f, 4.5f), new Vector3(1.6f, 0.8f, 2.8f), white, true);
        CreateBox("MedicalBed2", parent, new Vector3(3.5f, 0.65f, 4.5f), new Vector3(1.6f, 0.8f, 2.8f), white, true);
        CreateBox("HospCanopy", parent, new Vector3(-1.5f, 4.1f, -5.6f), new Vector3(9.6f, 0.5f, 4.4f), red, true);
        CreateBox("RedCrossV", parent, new Vector3(-1.5f, 10.5f, -3.6f), new Vector3(1.2f, 3.8f, 0.35f), red, false); CreateBox("RedCrossH", parent, new Vector3(-1.5f, 10.5f, -3.6f), new Vector3(3.8f, 1.2f, 0.35f), red, false);
        CreateHDSign("HospSign", parent, "OLIVER'S CITY HOSPITAL", new Vector3(-1.5f, 4.75f, -7.85f), Vector3.zero, 9.4f, 1.1f, 64, Color.white, 0.05f, false);
        CreateBox("HealZoneInside", parent, new Vector3(-1.5f, 0.27f, 1.2f), new Vector3(3.2f, 0.06f, 3.2f), heal, false);
        BuildVehicle(parent, "ParkedAmbulance", new Vector3(9.0f, 0.21f, -4.5f), white, red, GetMat("Cyan", Color.cyan, 0.9f, true), "OLIVER'S CITY EMS");
    }
    private void BuildWalkablePoliceAndJail(Transform parent, float blockSize, System.Random rng)
    {
        Material polTex = GetTexMat("PolTex", CreateGlassTex(new Color(0.12f, 0.26f, 0.58f), new Color(0.55f, 0.80f, 0.98f), 5, 3), Color.white, 0.4f, false, new Vector2(2f, 1.5f));
        Material blue = GetMat("PolB", new Color(0.10f, 0.24f, 0.56f), 0.4f, false); Material white = GetMat("PolW", new Color(0.95f, 0.96f, 0.99f), 0.35f, false);
        Material jail = GetMat("JailC", new Color(0.36f, 0.38f, 0.42f), 0.2f, false); Material pole = GetMat("PoleM", new Color(0.18f, 0.20f, 0.24f), 0.7f, false);
        CreateBox("PolFloor", parent, new Vector3(-4.4f, 0.22f, 2.5f), new Vector3(12.5f, 0.08f, 11f), white, true);
        CreateBox("PolWallL", parent, new Vector3(-8.4f, 2.2f, -2.8f), new Vector3(4.5f, 4.0f, 0.45f), polTex, true);
        CreateBox("PolWallR", parent, new Vector3(-0.4f, 2.2f, -2.8f), new Vector3(4.5f, 4.0f, 0.45f), polTex, true);
        CreateBox("PolUpper", parent, new Vector3(-4.4f, 7.6f, 2.5f), new Vector3(12.5f, 6.8f, 11f), polTex, true);
        CreateBox("PolBack", parent, new Vector3(-4.4f, 2.2f, 7.8f), new Vector3(12.5f, 4.0f, 0.45f), polTex, true);
        CreateBox("PolSideL", parent, new Vector3(-10.4f, 2.2f, 2.5f), new Vector3(0.45f, 4.0f, 11f), polTex, true);
        CreateBox("PolDesk", parent, new Vector3(-4.4f, 0.75f, 3.8f), new Vector3(4.5f, 1.1f, 1.1f), blue, true);
        CreateHDSign("PolSign", parent, "OLIVER'S CITY POLICE", new Vector3(-4.4f, 4.35f, -3.15f), Vector3.zero, 8.4f, 1.0f, 60, Color.cyan, 0.05f, false);
        CreateBox("JailFloor", parent, new Vector3(7.0f, 0.25f, 2.0f), new Vector3(8.8f, 0.12f, 11.5f), jail, true);
        CreateBox("JailBack", parent, new Vector3(7.0f, 2.7f, 7.6f), new Vector3(8.8f, 5.0f, 0.45f), jail, true);
        CreateBox("JailSide", parent, new Vector3(11.2f, 2.7f, 2.0f), new Vector3(0.45f, 5.0f, 11.5f), jail, true);
        for (int b = -4; b <= 4; b++) { if (b == 0 || b == 1) continue; CreateBox("JailBar_" + b, parent, new Vector3(7.0f + b * 0.88f, 2.5f, -3.6f), new Vector3(0.12f, 4.6f, 0.12f), pole, true); }
        CreateBox("JailHead", parent, new Vector3(7.0f, 4.9f, -3.6f), new Vector3(8.9f, 0.75f, 0.4f), jail, true);
        CreateHDSign("JailSign", parent, "OLIVER'S CITY JAIL", new Vector3(7.0f, 4.9f, -3.82f), Vector3.zero, 8.4f, 0.7f, 56, new Color(1f, 0.80f, 0.18f), 0.05f, false);
        BuildVehicle(parent, "ParkedPoliceCar", new Vector3(-4.6f, 0.21f, -7.8f), blue, white, GetMat("RedB", Color.red, 0.9f, true), "POLICE");
    }
    private void BuildWalkableGunShop(Transform parent, float blockSize, System.Random rng)
    {
        Material wall = GetTexMat("GunWall", CreateGlassTex(new Color(0.18f, 0.19f, 0.23f), new Color(0.95f, 0.65f, 0.20f), 4, 2), Color.white, 0.35f, false, new Vector2(2f, 1f));
        Material crim = GetMat("Crim", new Color(0.82f, 0.14f, 0.18f), 0.45f, false); Material gold = GetMat("Gold", new Color(1f, 0.82f, 0.15f), 0.9f, true);
        CreateBox("ShopFloor", parent, new Vector3(0f, 0.22f, 1.5f), new Vector3(15.5f, 0.08f, 11f), GetMat("ShopFl", new Color(0.24f, 0.25f, 0.28f), 0.4f, false), true);
        CreateBox("ShopFrontL", parent, new Vector3(-4.8f, 2.1f, -3.8f), new Vector3(5.8f, 3.8f, 0.45f), wall, true);
        CreateBox("ShopFrontR", parent, new Vector3(4.8f, 2.1f, -3.8f), new Vector3(5.8f, 3.8f, 0.45f), wall, true);
        CreateBox("ShopUpper", parent, new Vector3(0f, 5.9f, 1.5f), new Vector3(15.5f, 3.8f, 11f), wall, true);
        CreateBox("ShopBack", parent, new Vector3(0f, 2.1f, 6.8f), new Vector3(15.5f, 3.8f, 0.45f), wall, true);
        CreateBox("ShopSideL", parent, new Vector3(-7.5f, 2.1f, 1.5f), new Vector3(0.45f, 3.8f, 11f), wall, true);
        CreateBox("ShopSideR", parent, new Vector3(7.5f, 2.1f, 1.5f), new Vector3(0.45f, 3.8f, 11f), wall, true);
        CreateBox("WeaponCounter", parent, new Vector3(0f, 0.75f, 3.2f), new Vector3(6.5f, 1.1f, 1.2f), crim, true);
        CreateBox("BuyMarkerInside", parent, new Vector3(0f, 0.27f, 1.2f), new Vector3(2.8f, 0.06f, 2.8f), gold, false);
        CreateHDSign("GunTitle", parent, "OLIVER'S CITY AMMU-ZONE", new Vector3(0f, 6.45f, -4.15f), Vector3.zero, 11.8f, 1.1f, 62, new Color(1f, 0.85f, 0.15f), 0.05f, false);
    }
    private void BuildGrandBeach(Transform root, float totalSpan, System.Random rng)
    {
        GameObject beach = new GameObject("OliversCityBeach"); beach.transform.SetParent(root, false);
        Material sand = GetTexMat("BeachSand", CreateSandTex(), Color.white, 0.12f, false, new Vector2(18f, 36f));
        Material water = GetMat("OceanWater", new Color(0.06f, 0.62f, 0.86f, 0.88f), 0.94f, true);
        Material deepWater = GetMat("DeepOcean", new Color(0.03f, 0.32f, 0.64f), 0.92f, false);
        Material wood = GetMat("PierWood", new Color(0.48f, 0.32f, 0.18f), 0.2f, false);
        Material white = GetMat("BeachW", Color.white, 0.3f, false); Material red = GetMat("BeachR", new Color(0.95f, 0.18f, 0.24f), 0.3f, false);
        CreateBox("Boardwalk", beach.transform, new Vector3(135.5f, 0.12f, 0f), new Vector3(7f, 0.24f, totalSpan + 24f), GetTexMat("BWalk", CreatePavingTex(), new Color(0.92f, 0.86f, 0.78f), 0.25f, false, new Vector2(2f, 40f)), true);
        GameObject sandSlope = CreateBox("GoldenSandBeach", beach.transform, new Vector3(154f, -0.45f, 0f), new Vector3(34f, 0.5f, totalSpan + 24f), sand, true);
        sandSlope.transform.localRotation = Quaternion.Euler(0f, 0f, -3.2f);
        CreateBox("TurquoiseShallow", beach.transform, new Vector3(195f, -0.05f, 0f), new Vector3(80f, 0.2f, totalSpan + 40f), water, false);
        CreateBox("DeepBlueSea", beach.transform, new Vector3(260f, -0.25f, 0f), new Vector3(90f, 0.2f, totalSpan + 60f), deepWater, false);
        CreateBox("OceanFloor", beach.transform, new Vector3(210f, -2.2f, 0f), new Vector3(140f, 0.5f, totalSpan + 60f), sand, true);
        CreateBox("WoodenPier", beach.transform, new Vector3(165f, 0.65f, 0f), new Vector3(34f, 0.28f, 5.2f), wood, true);
        for (int p = 0; p < 6; p++) { CreateBox("PierPostL_" + p, beach.transform, new Vector3(150f + p * 6f, -0.5f, -2.3f), new Vector3(0.35f, 2.4f, 0.35f), wood, false); CreateBox("PierPostR_" + p, beach.transform, new Vector3(150f + p * 6f, -0.5f, 2.3f), new Vector3(0.35f, 2.4f, 0.35f), wood, false); }
        CreateBox("LifeguardDeck", beach.transform, new Vector3(143f, 2.4f, -24f), new Vector3(4.2f, 0.3f, 4.2f), white, true);
        CreateBox("LifeguardHut", beach.transform, new Vector3(143f, 3.6f, -24f), new Vector3(3.4f, 2.1f, 3.4f), red, true);
        CreateHDSign("LifeguardSign", beach.transform, "OLIVER'S CITY BEACH", new Vector3(143f, 5.1f, -24f), new Vector3(0f, 90f, 0f), 7.5f, 1.0f, 54, Color.cyan, 1.8f, true);
        for (int z = -110; z <= 110; z += 22)
        {
            if (Mathf.Abs(z) < 8) continue;
            BuildVariedTree(beach.transform, new Vector3(137.5f, 0.24f, z), rng, 0);
            CreateBox("UmbrellaPole_" + z, beach.transform, new Vector3(144.5f, 1.1f, z + 4f), new Vector3(0.12f, 2.2f, 0.12f), white, false);
            CreateSphere("UmbrellaTop_" + z, beach.transform, new Vector3(144.5f, 2.15f, z + 4f), new Vector3(1.5f, 0.45f, 1.5f), (z % 44 == 0) ? red : GetMat("BeachCyan", Color.cyan, 0.4f, false));
            CreateBox("Lounger1_" + z, beach.transform, new Vector3(144.5f, 0.28f, z + 2.2f), new Vector3(0.85f, 0.22f, 1.9f), white, true);
            CreateBox("Lounger2_" + z, beach.transform, new Vector3(144.5f, 0.28f, z + 5.8f), new Vector3(0.85f, 0.22f, 1.9f), white, true);
        }
    }
    private void BuildCentralPark(Transform parent, float blockSize, System.Random rng)
    {
        Material grass = GetTexMat("GrassT", CreateGrassTex(), Color.white, 0.15f, false, new Vector2(5f, 5f));
        Material water = GetMat("FountW", new Color(0.12f, 0.80f, 0.98f), 0.92f, true); Material marble = GetMat("Marble", new Color(0.94f, 0.94f, 0.96f), 0.5f, false);
        Material board = GetMat("BoardD", new Color(0.07f, 0.08f, 0.13f), 0.45f, false); Material pink = GetMat("NeonP", new Color(1.0f, 0.20f, 0.62f), 0.95f, true);
        CreateBox("ParkLawn", parent, new Vector3(0f, 0.23f, 0f), new Vector3(blockSize - 3.6f, 0.08f, blockSize - 3.6f), grass, true);
        CreateBox("FountainRim", parent, new Vector3(0f, 0.45f, 2.5f), new Vector3(7.4f, 0.48f, 7.4f), marble, true);
        CreateBox("FountainWater", parent, new Vector3(0f, 0.58f, 2.5f), new Vector3(6.6f, 0.34f, 6.6f), water, false);
        float frontZ = -blockSize * 0.5f + 2.8f;
        CreateBox("MonBase", parent, new Vector3(0f, 0.75f, frontZ), new Vector3(13.5f, 1.1f, 2.2f), marble, true);
        CreateBox("MonFrame", parent, new Vector3(0f, 2.95f, frontZ), new Vector3(13.2f, 3.2f, 0.52f), pink, false);
        CreateBox("MonScreen", parent, new Vector3(0f, 2.95f, frontZ), new Vector3(12.5f, 2.7f, 0.62f), board, false);
        CreateHDSign("MonTitle", parent, "OLIVER'S CITY", new Vector3(0f, 3.30f, frontZ), Vector3.zero, 12.0f, 1.5f, 115, Color.cyan, 0.36f, true);
        CreateHDSign("MonSub", parent, "WELCOME TO PARADISE BAY", new Vector3(0f, 2.20f, frontZ), Vector3.zero, 12.0f, 0.8f, 48, new Color(1f, 0.86f, 0.22f), 0.36f, true);
        float edge = blockSize * 0.5f - 1.4f;
        BuildVariedTree(parent, new Vector3(edge, 0.21f, edge), rng, 0); BuildVariedTree(parent, new Vector3(-edge, 0.21f, edge), rng, 2);
        BuildVariedTree(parent, new Vector3(edge, 0.21f, -edge), rng, 1); BuildVariedTree(parent, new Vector3(-edge, 0.21f, -edge), rng, 3);
    }
    private void BuildModernTowers(Transform blockT, float blockSize, int bx, int bz, System.Random rng)
    {
        Color[] wp = new Color[] { new Color(0.92f, 0.54f, 0.50f), new Color(0.24f, 0.68f, 0.74f), new Color(0.92f, 0.78f, 0.44f), new Color(0.86f, 0.85f, 0.82f), new Color(0.36f, 0.56f, 0.82f), new Color(0.74f, 0.50f, 0.80f) };
        Color[] gp = new Color[] { new Color(0.14f, 0.34f, 0.52f), new Color(0.18f, 0.46f, 0.58f), new Color(0.22f, 0.28f, 0.42f) };
        Material roof = GetMat("RoofT", new Color(0.20f, 0.22f, 0.26f), 0.3f, false); Material board = GetMat("BoardD", new Color(0.07f, 0.08f, 0.13f), 0.45f, false);
        Material cyan = GetMat("NeonC", Color.cyan, 0.95f, true); Material pink = GetMat("NeonP", new Color(1.0f, 0.20f, 0.62f), 0.95f, true); Material pole = GetMat("PoleM", new Color(0.18f, 0.20f, 0.24f), 0.7f, false);
        Vector2[] lots = new Vector2[] { new Vector2(-6.8f, -6.8f), new Vector2(6.8f, -6.8f), new Vector2(-6.8f, 6.8f), new Vector2(6.8f, 6.8f) };
        for (int l = 0; l < 4; l++)
        {
            float w = NextRange(rng, 9.2f, 11.4f), d = NextRange(rng, 9.2f, 11.4f), h = NextRange(rng, 14f, 38f);
            Color wc = wp[rng.Next(wp.Length)], gc = gp[rng.Next(gp.Length)];
            Material tm = GetTexMat("Tw_" + ColorUtility.ToHtmlStringRGB(wc) + "_" + ColorUtility.ToHtmlStringRGB(gc), CreateGlassTex(wc, gc, 5, 6), Color.white, 0.45f, false, new Vector2(2f, Mathf.Max(2f, h / 8f)));
            Vector3 bp = new Vector3(lots[l].x, 0.21f + h * 0.5f, lots[l].y);
            CreateBox("Tower_" + l, blockT, bp, new Vector3(w, h, d), tm, true);
            CreateBox("Parapet_" + l, blockT, new Vector3(bp.x, 0.21f + h + 0.35f, bp.z), new Vector3(w + 0.5f, 0.7f, d + 0.5f), roof, false);
            if (l == 0 && (Mathf.Abs(bx + bz) % 2 == 0)) { CreateBox("BBFrame", blockT, new Vector3(bp.x, 0.21f + h + 3.2f, bp.z), new Vector3(9.4f, 3.1f, 0.32f), (bx % 2 == 0) ? cyan : pink, false); CreateBox("BBFace", blockT, new Vector3(bp.x, 0.21f + h + 3.2f, bp.z), new Vector3(8.9f, 2.65f, 0.42f), board, false); CreateHDSign("BBTxt", blockT, "OLIVER'S CITY", new Vector3(bp.x, 0.21f + h + 3.2f, bp.z), new Vector3(0f, bx * 90f, 0f), 8.6f, 1.2f, 88, Color.white, 0.25f, true); }
        }
        float edge = blockSize * 0.5f - 1.35f;
        BuildVariedTree(blockT, new Vector3(-edge, 0.21f, -edge), rng, -1); BuildVariedTree(blockT, new Vector3(edge, 0.21f, edge), rng, -1);
    }
    private void BuildVariedTree(Transform parent, Vector3 basePos, System.Random rng, int forced)
    {
        int t = forced >= 0 ? forced : rng.Next(4); float sc = NextRange(rng, 0.9f, 1.35f);
        GameObject tree = new GameObject("Tree_" + t); tree.transform.SetParent(parent, false); tree.transform.localPosition = basePos; tree.transform.localRotation = Quaternion.Euler(0f, NextRange(rng, 0f, 360f), 0f); tree.transform.localScale = Vector3.one * sc;
        Material bark = GetMat("Bark", new Color(0.36f, 0.25f, 0.15f), 0.12f, false);
        if (t == 0) { Transform cur = tree.transform; for (int s = 0; s < 5; s++) { CreateCyl("Seg_" + s, cur, new Vector3(0f, 0.52f, 0f), Mathf.Lerp(0.22f, 0.12f, s / 4f), 1.08f, bark, s == 0); GameObject nx = new GameObject("P_" + s); nx.transform.SetParent(cur, false); nx.transform.localPosition = new Vector3(0f, 1.02f, 0f); nx.transform.localRotation = Quaternion.Euler(2.5f, 0f, 0f); cur = nx.transform; } Material fr = GetMat("Frond", new Color(0.15f, 0.62f, 0.24f), 0.25f, false); for (int f = 0; f < 8; f++) { GameObject arm = new GameObject("F_" + f); arm.transform.SetParent(cur, false); arm.transform.localRotation = Quaternion.Euler(28f, f * 45f, 0f); CreateSphere("B_" + f, arm.transform, new Vector3(0f, 0.1f, 1.1f), new Vector3(0.32f, 0.08f, 1.2f), fr); } }
        else if (t == 1) { CreateCyl("Trunk", tree.transform, new Vector3(0f, 1.35f, 0f), 0.28f, 2.7f, bark, true); Material g1 = GetMat("G1", new Color(0.12f, 0.54f, 0.20f), 0.22f, false); CreateSphere("C1", tree.transform, new Vector3(0f, 3.4f, 0f), new Vector3(1.65f, 1.35f, 1.65f), g1); CreateSphere("C2", tree.transform, new Vector3(-1.0f, 3.0f, 0.4f), new Vector3(1.15f, 1.0f, 1.15f), g1); CreateSphere("C3", tree.transform, new Vector3(1.0f, 3.1f, -0.4f), new Vector3(1.15f, 1.0f, 1.15f), g1); }
        else if (t == 2) { CreateCyl("Trunk", tree.transform, new Vector3(0f, 1.25f, 0f), 0.22f, 2.5f, bark, true); Material pk = GetMat("Pk", new Color(0.96f, 0.42f, 0.68f), 0.25f, false); CreateSphere("B1", tree.transform, new Vector3(0f, 3.15f, 0f), new Vector3(1.55f, 1.20f, 1.55f), pk); CreateSphere("B2", tree.transform, new Vector3(-0.95f, 2.85f, -0.35f), new Vector3(1.05f, 0.90f, 1.05f), pk); }
        else { CreateCyl("Trunk", tree.transform, new Vector3(0f, 1.1f, 0f), 0.22f, 2.2f, bark, true); Material pn = GetMat("Pn", new Color(0.09f, 0.40f, 0.22f), 0.2f, false); CreateSphere("T1", tree.transform, new Vector3(0f, 2.3f, 0f), new Vector3(1.45f, 0.85f, 1.45f), pn); CreateSphere("T2", tree.transform, new Vector3(0f, 3.3f, 0f), new Vector3(1.05f, 0.85f, 1.05f), pn); CreateSphere("T3", tree.transform, new Vector3(0f, 4.2f, 0f), new Vector3(0.65f, 0.75f, 0.65f), pn); }
    }
    private void BuildVehicle(Transform p, string n, Vector3 pos, Material mainM, Material accM, Material sirM, string lbl)
    {
        GameObject v = new GameObject(n); v.transform.SetParent(p, false); v.transform.localPosition = pos;
        CreateBox("Chassis", v.transform, new Vector3(0f, 0.68f, 0f), new Vector3(2.12f, 0.72f, 4.55f), mainM, true);
        CreateBox("Cabin", v.transform, new Vector3(0f, 1.32f, -0.22f), new Vector3(1.88f, 0.66f, 2.45f), accM, false);
        CreateBox("Windshield", v.transform, new Vector3(0f, 1.28f, 1.02f), new Vector3(1.76f, 0.54f, 0.12f), GetMat("Glass", new Color(0.10f, 0.18f, 0.28f), 0.92f, false), false);
        CreateBox("SirenBar", v.transform, new Vector3(0f, 1.72f, -0.22f), new Vector3(0.95f, 0.18f, 0.28f), sirM, false);
        Vector3[] wp = new Vector3[] { new Vector3(-1.05f, 0.42f, 1.35f), new Vector3(1.05f, 0.42f, 1.35f), new Vector3(-1.05f, 0.42f, -1.35f), new Vector3(1.05f, 0.42f, -1.35f) };
        Material tire = GetMat("Tire", new Color(0.08f, 0.08f, 0.09f), 0.2f, false); Material rim = GetMat("Rim", new Color(0.85f, 0.87f, 0.90f), 0.9f, false);
        for (int w = 0; w < 4; w++) { GameObject wh = CreateCyl("Wheel_" + w, v.transform, wp[w], 0.42f, 0.28f, tire, false); wh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); CreateCyl("Rim_" + w, wh.transform, Vector3.zero, 0.24f, 0.30f, rim, false); }
        CreateHDSign("SideLabel", v.transform, lbl, new Vector3(1.08f, 0.74f, 0f), new Vector3(0f, -90f, 0f), 3.2f, 0.5f, 34, Color.white, 0.03f, false);
    }
    private void CreateHDSign(string n, Transform p, string txt, Vector3 lp, Vector3 le, float wm, float hm, int fs, Color col, float zo, bool dbl)
    {
        for (int s = 0; s < (dbl ? 2 : 1); s++) { GameObject co = new GameObject(n + "_" + s); co.transform.SetParent(p, false); co.transform.localRotation = Quaternion.Euler(le) * Quaternion.Euler(0f, s == 0 ? 0f : 180f, 0f); co.transform.localPosition = lp + (Quaternion.Euler(le) * new Vector3(0f, 0f, (s == 0 ? -1f : 1f) * zo)); Canvas cv = co.AddComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace; RectTransform rt = co.GetComponent<RectTransform>(); rt.sizeDelta = new Vector2(wm * 100f, hm * 100f); rt.localScale = Vector3.one * 0.01f; GameObject to = new GameObject("L"); to.transform.SetParent(co.transform, false); Text t = to.AddComponent<Text>(); t.font = uiFont; t.text = txt; t.fontSize = fs; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.color = col; Outline ol = to.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.9f); ol.effectDistance = new Vector2(3, -3); RectTransform trt = to.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero; }
    }
    private GameObject CreateBox(string n, Transform p, Vector3 lp, Vector3 sc, Material m, bool col) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; if (!col) DestroySafe(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = sc; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
    private GameObject CreateCyl(string n, Transform p, Vector3 lp, float r, float h, Material m, bool col) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n; if (!col) DestroySafe(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f); g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
    private void CreateSphere(string n, Transform p, Vector3 lp, Vector3 rad, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = n; DestroySafe(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = rad * 2f; g.GetComponent<MeshRenderer>().sharedMaterial = m; }
    private void DestroySafe(Object o) { if (o != null) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); } }
    private Texture2D CreateAsphaltTex() { Texture2D t = new Texture2D(128, 128); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float n = (((x * 73 + y * 137) % 19) - 9) * 0.0025f; t.SetPixel(x, y, new Color(0.15f + n, 0.16f + n, 0.19f + n)); } t.Apply(); return t; }
    private Texture2D CreatePavingTex() { Texture2D t = new Texture2D(128, 128); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { bool s = (x % 32 == 0) || (y % 32 == 0); float v = s ? 0.62f : 0.85f; t.SetPixel(x, y, new Color(v, v * 0.98f, v * 0.94f)); } t.Apply(); return t; }
    private Texture2D CreateGrassTex() { Texture2D t = new Texture2D(128, 128); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float n = (((x * 41 + y * 97) % 17) - 8) * 0.004f; t.SetPixel(x, y, new Color(0.15f + n, 0.56f + n, 0.22f + n)); } t.Apply(); return t; }
    private Texture2D CreateSandTex() { Texture2D t = new Texture2D(128, 128); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float n = (((x * 53 + y * 89) % 15) - 7) * 0.003f; t.SetPixel(x, y, new Color(0.95f + n, 0.85f + n, 0.58f + n)); } t.Apply(); return t; }
    private Texture2D CreateGlassTex(Color w, Color g, int cols, int rows) { Texture2D t = new Texture2D(256, 256); int cw = 256 / cols, ch = 256 / rows; for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { int lx = x % cw, ly = y % ch; bool win = lx > cw * 0.16f && lx < cw * 0.84f && ly > ch * 0.20f && ly < ch * 0.82f; t.SetPixel(x, y, win ? ((((x / cw) * 7 + (y / ch) * 13) % 5 == 0) ? new Color(1f, 0.92f, 0.68f) : g) : w); } t.Apply(); return t; }
    private Material GetTexMat(string k, Texture2D t, Color c, float sm, bool em, Vector2 tl) { Material m = GetMat(k, c, sm, em); m.mainTexture = t; m.mainTextureScale = tl; if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", tl); } return m; }
    private Material GetMat(string k, Color c, float sm, bool em) { Material ex; if (mats.TryGetValue(k, out ex) && ex != null) return ex; Shader s = Shader.Find("Universal Render Pipeline/Lit"); if (s == null) s = Shader.Find("Standard"); Material m = new Material(s); m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm); if (em) { m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 0.8f); } mats[k] = m; return m; }
    private float NextRange(System.Random r, float min, float max) { return min + (float)r.NextDouble() * (max - min); }
}

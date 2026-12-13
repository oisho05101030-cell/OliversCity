using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using System.Collections.Generic;
[ExecuteAlways]
public class OliversCityGenerator : MonoBehaviour
{
    private const string CITY_VER = "CityVer_v6_ViceIslandArchipelago";
    [SerializeField] private int citySeed = 42;
    private bool needsRebuild;
    private Font uiFont;
    private Dictionary<string, Material> mats = new Dictionary<string, Material>();
    private List<Transform> bdFlags = new List<Transform>();
    private List<Transform> skyPlanes = new List<Transform>();
    private List<MeshRenderer> tlRed = new List<MeshRenderer>(), tlYel = new List<MeshRenderer>(), tlGrn = new List<MeshRenderer>();
    private bool IsOutdated() { Transform r = transform.Find("OliversCityRoot"); return r == null || r.Find(CITY_VER) == null; }
    private void OnEnable() { if (IsOutdated()) { if (Application.isPlaying) GenerateCity(); else needsRebuild = true; } }
    private void OnValidate() { if (!Application.isPlaying) needsRebuild = true; }
    private void Start() { if (IsOutdated()) GenerateCity(); else CacheAnim(); }
    private void Update()
    {
        if (!Application.isPlaying) { if (needsRebuild || IsOutdated()) { needsRebuild = false; GenerateCity(); } return; }
        float t = Time.time;
        for (int i = 0; i < bdFlags.Count; i++) if (bdFlags[i] != null) bdFlags[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 3.4f + i) * 14f, Mathf.Cos(t * 2.6f + i) * 3f);
        for (int i = 0; i < skyPlanes.Count; i++) { Transform p = skyPlanes[i]; if (p == null) continue; p.Translate(Vector3.forward * (26f + i * 4f) * Time.deltaTime, Space.Self); if (p.position.x > 220f) p.position = new Vector3(-220f, p.position.y, p.position.z); }
        int phase = Mathf.FloorToInt(t % 10f);
        bool isGrn = phase < 4, isYel = phase == 4, isRed = phase >= 5;
        for (int i = 0; i < tlGrn.Count; i++) if (tlGrn[i] != null) tlGrn[i].enabled = isGrn;
        for (int i = 0; i < tlYel.Count; i++) if (tlYel[i] != null) tlYel[i].enabled = isYel;
        for (int i = 0; i < tlRed.Count; i++) if (tlRed[i] != null) tlRed[i].enabled = isRed;
    }
    private void CacheAnim() { bdFlags.Clear(); skyPlanes.Clear(); tlRed.Clear(); tlYel.Clear(); tlGrn.Clear(); Transform r = transform.Find("OliversCityRoot"); if (r == null) return; foreach (Transform t in r.GetComponentsInChildren<Transform>(true)) { if (t.name == "BDFlagCloth") bdFlags.Add(t); else if (t.name.StartsWith("SkyAirliner_")) skyPlanes.Add(t); else if (t.name == "TL_Red") tlRed.Add(t.GetComponent<MeshRenderer>()); else if (t.name == "TL_Yel") tlYel.Add(t.GetComponent<MeshRenderer>()); else if (t.name == "TL_Grn") tlGrn.Add(t.GetComponent<MeshRenderer>()); } }
    [ContextMenu("Rebuild Olivers City")]
    public void GenerateCity()
    {
        Transform old = transform.Find("OliversCityRoot"); if (old != null) DestroySafe(old.gameObject);
        string[] starters = new string[] { "CityGround", "Building1", "Building1 (1)", "Building1 (2)" };
        for (int i = 0; i < starters.Length; i++) { GameObject g = GameObject.Find(starters[i]); if (g != null) g.SetActive(false); }
        mats.Clear(); bdFlags.Clear(); skyPlanes.Clear(); tlRed.Clear(); tlYel.Clear(); tlGrn.Clear();
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 72);
        ApplyAtmosphere();
        GameObject rootObj = new GameObject("OliversCityRoot"); Transform root = rootObj.transform; root.SetParent(transform, false);
        new GameObject(CITY_VER).transform.SetParent(root, false);
        System.Random rng = new System.Random(citySeed);
        BuildOceanAnd4SideBeaches(root, rng);
        BuildWestIsland(root, rng);
        BuildEastIsland(root, rng);
        BuildBridgesAndBayIslands(root, rng);
        GameObject ol = GameObject.Find("Oliver"); if (ol != null && Application.isPlaying && ol.transform.position.sqrMagnitude < 4f) { CharacterController cc = ol.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; ol.transform.position = new Vector3(-75f, 1.5f, -5f); if (cc != null) cc.enabled = true; }
    }
    private void ApplyAtmosphere()
    {
        QualitySettings.antiAliasing = 4; Shader sky = Shader.Find("Skybox/Procedural");
        if (sky != null) { Material m = new Material(sky); if (m.HasProperty("_SunSize")) m.SetFloat("_SunSize", 0.045f); if (m.HasProperty("_AtmosphereThickness")) m.SetFloat("_AtmosphereThickness", 1.1f); if (m.HasProperty("_SkyTint")) m.SetColor("_SkyTint", new Color(0.24f, 0.58f, 0.96f)); if (m.HasProperty("_GroundColor")) m.SetColor("_GroundColor", new Color(0.95f, 0.68f, 0.48f)); if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", 1.18f); RenderSettings.skybox = m; }
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.60f, 0.78f, 0.96f); RenderSettings.ambientEquatorColor = new Color(0.86f, 0.80f, 0.74f); RenderSettings.ambientGroundColor = new Color(0.30f, 0.29f, 0.32f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.95f); RenderSettings.fogStartDistance = 160f; RenderSettings.fogEndDistance = 420f;
        Light sun = RenderSettings.sun; if (sun == null) { Light[] ls = FindObjectsByType<Light>(FindObjectsSortMode.None); for (int i = 0; i < ls.Length; i++) if (ls[i].type == LightType.Directional) { sun = ls[i]; break; } }
        if (sun != null) { sun.color = new Color(1.0f, 0.94f, 0.84f); sun.intensity = 1.5f; sun.transform.rotation = Quaternion.Euler(40f, -32f, 0f); sun.shadows = LightShadows.Soft; }
    }
    private void BuildOceanAnd4SideBeaches(Transform root, System.Random rng)
    {
        GameObject sea = new GameObject("FourSideOceanAndBeaches"); sea.transform.SetParent(root, false);
        Material water = GetMat("OceanW", new Color(0.06f, 0.62f, 0.88f, 0.90f), 0.95f, true);
        Material sand = GetTexMat("SandT", CreateSandTex(), Color.white, 0.15f, false, new Vector2(32f, 32f));
        CreateBox("OceanWaterSurface", sea.transform, new Vector3(0f, -0.05f, 0f), new Vector3(480f, 0.12f, 480f), water, false);
        CreateBox("OceanSeabed", sea.transform, new Vector3(0f, -2.2f, 0f), new Vector3(490f, 0.5f, 490f), sand, true);
        GameObject bN = new GameObject("InvisibleOceanBoundary_N"); bN.transform.SetParent(sea.transform, false); bN.transform.localPosition = new Vector3(0f, 15f, 236f); bN.AddComponent<BoxCollider>().size = new Vector3(480f, 40f, 4f);
        GameObject bS = new GameObject("InvisibleOceanBoundary_S"); bS.transform.SetParent(sea.transform, false); bS.transform.localPosition = new Vector3(0f, 15f, -236f); bS.AddComponent<BoxCollider>().size = new Vector3(480f, 40f, 4f);
        GameObject bE = new GameObject("InvisibleOceanBoundary_E"); bE.transform.SetParent(sea.transform, false); bE.transform.localPosition = new Vector3(236f, 15f, 0f); bE.AddComponent<BoxCollider>().size = new Vector3(4f, 40f, 480f);
        GameObject bW = new GameObject("InvisibleOceanBoundary_W"); bW.transform.SetParent(sea.transform, false); bW.transform.localPosition = new Vector3(-236f, 15f, 0f); bW.AddComponent<BoxCollider>().size = new Vector3(4f, 40f, 480f);
        CreateBeachRing(sea.transform, new Vector3(-92f, -0.35f, 0f), 146f, 340f, sand, rng, true);
        CreateBeachRing(sea.transform, new Vector3(92f, -0.35f, 0f), 146f, 340f, sand, rng, true);
        CreateBox("EastGrandBeachSlope", sea.transform, new Vector3(166f, -0.45f, 0f), new Vector3(28f, 0.5f, 330f), sand, true).transform.localRotation = Quaternion.Euler(0f, 0f, -3.5f);
        CreateBox("WestBeachSlope", sea.transform, new Vector3(-166f, -0.45f, 0f), new Vector3(24f, 0.5f, 310f), sand, true).transform.localRotation = Quaternion.Euler(0f, 0f, 3.5f);
        CreateBox("NorthBeachSlope", sea.transform, new Vector3(0f, -0.45f, 172f), new Vector3(330f, 0.5f, 24f), sand, true).transform.localRotation = Quaternion.Euler(3.5f, 0f, 0f);
        CreateBox("SouthBeachSlope", sea.transform, new Vector3(0f, -0.45f, -172f), new Vector3(330f, 0.5f, 24f), sand, true).transform.localRotation = Quaternion.Euler(-3.5f, 0f, 0f);
        for (int z = -130; z <= 130; z += 26) { BuildVariedTree(sea.transform, new Vector3(154f, 0.05f, z), rng, 0); BuildVariedTree(sea.transform, new Vector3(-154f, 0.05f, z), rng, 0); }
    }
    private void CreateBeachRing(Transform p, Vector3 c, float w, float d, Material sand, System.Random rng, bool col) { CreateBox("SandBase", p, c, new Vector3(w, 0.55f, d), sand, col); }
    private void BuildWestIsland(Transform root, System.Random rng)
    {
        GameObject wi = new GameObject("WestIsland"); wi.transform.SetParent(root, false);
        Material road = GetTexMat("RoadT", CreateAsphaltTex(), Color.white, 0.25f, false, new Vector2(12f, 30f));
        Material sw = GetTexMat("SideT", CreatePavingTex(), new Color(0.88f, 0.87f, 0.84f), 0.2f, false, new Vector2(6f, 6f));
        Material yel = GetMat("Yel", new Color(0.98f, 0.78f, 0.14f), 0.25f, false);
        CreateBox("WestAsphalt", wi.transform, new Vector3(-92f, -0.05f, 0f), new Vector3(124f, 0.16f, 316f), road, true);
        float[] xs = new float[] { -135f, -95f, -55f }; float[] zs = new float[] { -75f, -35f, 5f, 45f, 85f, 125f };
        for (int i = 0; i < xs.Length; i++) CreateBox("WLineZ_" + i, wi.transform, new Vector3(xs[i], 0.035f, 25f), new Vector3(0.22f, 0.006f, 240f), yel, false);
        for (int j = 0; j < zs.Length; j++) { CreateBox("WLineX_" + j, wi.transform, new Vector3(-92f, 0.035f, zs[j]), new Vector3(118f, 0.006f, 0.22f), yel, false); BuildTrafficLight(wi.transform, new Vector3(-89f, 0f, zs[j] + 6f)); }
        for (int ix = 0; ix < 2; ix++) for (int iz = 0; iz < 5; iz++)
        {
            float bx = -115f + ix * 40f, bz = -55f + iz * 40f;
            GameObject blk = new GameObject("WBlock_" + ix + "_" + iz); blk.transform.SetParent(wi.transform, false); blk.transform.localPosition = new Vector3(bx, 0f, bz);
            CreateBox("SW", blk.transform, new Vector3(0f, 0.10f, 0f), new Vector3(28f, 0.16f, 28f), sw, true);
            if (ix == 0 && iz == 1) BuildFurnishedHospital(blk.transform, rng);
            else if (ix == 0 && iz == 2) BuildFurnishedPoliceAndJail(blk.transform, rng);
            else if (ix == 1 && iz == 0) BuildFurnishedGunShop(blk.transform, rng);
            else BuildModernTowers(blk.transform, 28f, ix, iz, rng);
        }
        BuildAirportOnWest(wi.transform, rng);
    }
    private void BuildEastIsland(Transform root, System.Random rng)
    {
        GameObject ei = new GameObject("EastIsland"); ei.transform.SetParent(root, false);
        Material road = GetTexMat("RoadT", CreateAsphaltTex(), Color.white, 0.25f, false, new Vector2(12f, 30f));
        Material sw = GetTexMat("SideT", CreatePavingTex(), new Color(0.88f, 0.87f, 0.84f), 0.2f, false, new Vector2(6f, 6f));
        Material yel = GetMat("Yel", new Color(0.98f, 0.78f, 0.14f), 0.25f, false);
        CreateBox("EastAsphalt", ei.transform, new Vector3(92f, -0.05f, 0f), new Vector3(124f, 0.16f, 316f), road, true);
        float[] xs = new float[] { 55f, 95f, 135f }; float[] zs = new float[] { -115f, -75f, -35f, 5f, 45f, 85f, 125f };
        for (int i = 0; i < xs.Length; i++) CreateBox("ELineZ_" + i, ei.transform, new Vector3(xs[i], 0.035f, 5f), new Vector3(0.22f, 0.006f, 290f), yel, false);
        for (int j = 0; j < zs.Length; j++) { CreateBox("ELineX_" + j, ei.transform, new Vector3(92f, 0.035f, zs[j]), new Vector3(118f, 0.006f, 0.22f), yel, false); BuildTrafficLight(ei.transform, new Vector3(89f, 0f, zs[j] + 6f)); }
        for (int ix = 0; ix < 2; ix++) for (int iz = 0; iz < 6; iz++)
        {
            float bx = 75f + ix * 40f, bz = -95f + iz * 40f;
            GameObject blk = new GameObject("EBlock_" + ix + "_" + iz); blk.transform.SetParent(ei.transform, false); blk.transform.localPosition = new Vector3(bx, 0f, bz);
            CreateBox("SW", blk.transform, new Vector3(0f, 0.10f, 0f), new Vector3(28f, 0.16f, 28f), sw, true);
            if (ix == 0 && iz == 3) BuildCentralPark(blk.transform, 28f, rng);
            else if (ix == 1 && iz == 4) BuildSchoolBlock(blk.transform, rng);
            else if (ix == 1 && iz == 1) BuildFireStationBlock(blk.transform, rng);
            else if (ix == 0 && iz == 5) BuildOfficeTowerBlock(blk.transform, rng);
            else BuildModernTowers(blk.transform, 28f, ix + 3, iz, rng);
        }
    }
    private void BuildBridgesAndBayIslands(Transform root, System.Random rng)
    {
        GameObject br = new GameObject("BridgesAndBayIslands"); br.transform.SetParent(root, false);
        Material road = GetTexMat("RoadT", CreateAsphaltTex(), Color.white, 0.25f, false, new Vector2(8f, 2f));
        Material rail = GetMat("Rail", new Color(0.85f, 0.87f, 0.90f), 0.7f, false);
        Material grass = GetTexMat("GrassT", CreateGrassTex(), Color.white, 0.15f, false, new Vector2(4f, 4f));
        Material sand = GetTexMat("SandT", CreateSandTex(), Color.white, 0.15f, false, new Vector2(4f, 4f));
        float[] bzs = new float[] { -105f, -25f, 75f };
        for (int i = 0; i < bzs.Length; i++) { CreateBox("BridgeDeck_" + i, br.transform, new Vector3(0f, 0.25f, bzs[i]), new Vector3(68f, 0.35f, 11f), road, true); CreateBox("BridgeRailN_" + i, br.transform, new Vector3(0f, 0.9f, bzs[i] + 5.2f), new Vector3(68f, 1.0f, 0.35f), rail, true); CreateBox("BridgeRailS_" + i, br.transform, new Vector3(0f, 0.9f, bzs[i] - 5.2f), new Vector3(68f, 1.0f, 0.35f), rail, true); }
        CreateBox("StarfishSand", br.transform, new Vector3(0f, 0.05f, 25f), new Vector3(34f, 0.45f, 34f), sand, true);
        CreateBox("StarfishGrass", br.transform, new Vector3(0f, 0.22f, 25f), new Vector3(26f, 0.25f, 26f), grass, true);
        BuildVariedTree(br.transform, new Vector3(-6f, 0.34f, 20f), rng, 0); BuildVariedTree(br.transform, new Vector3(6f, 0.34f, 30f), rng, 2); BuildBangladeshFlag(br.transform, new Vector3(0f, 0.34f, 25f));
    }
    private void BuildAirportOnWest(Transform wi, System.Random rng)
    {
        GameObject ap = new GameObject("OliversInternationalAirport"); ap.transform.SetParent(wi, false);
        Material tarmac = GetTexMat("Tarmac", CreateAsphaltTex(), new Color(0.75f, 0.78f, 0.82f), 0.25f, false, new Vector2(14f, 8f));
        Material white = GetMat("RunW", Color.white, 0.3f, false); Material glass = GetTexMat("TermG", CreateGlassTex(new Color(0.16f, 0.36f, 0.56f), new Color(0.62f, 0.90f, 1.0f), 8, 3), Color.white, 0.75f, false, new Vector2(4f, 1.5f));
        CreateBox("AirportApron", ap.transform, new Vector3(-92f, 0.04f, -122f), new Vector3(116f, 0.14f, 64f), tarmac, true);
        for (int rx = -140; rx <= -44; rx += 14) CreateBox("RunDash_" + rx, ap.transform, new Vector3(rx, 0.12f, -138f), new Vector3(7.5f, 0.01f, 0.6f), white, false);
        CreateBox("AirportTerminal", ap.transform, new Vector3(-105f, 5.2f, -98f), new Vector3(34f, 10.0f, 11f), glass, true);
        CreateHDSign("AirportSign", ap.transform, "OLIVER'S INTERNATIONAL AIRPORT", new Vector3(-105f, 8.6f, -92.2f), new Vector3(0f, 180f, 0f), 26f, 1.6f, 70, Color.cyan, 0.05f, false);
        CreateBox("ATCTower", ap.transform, new Vector3(-68f, 11f, -98f), new Vector3(4.5f, 22f, 4.5f), white, true);
        CreateBox("ATCCab", ap.transform, new Vector3(-68f, 23.2f, -98f), new Vector3(7.2f, 3.2f, 7.2f), glass, false);
        BuildBangladeshFlag(ap.transform, new Vector3(-82f, 0.12f, -95f));
        BuildAirplane(ap.transform, "ParkedJet_1", new Vector3(-115f, 1.6f, -118f), Quaternion.Euler(0f, 90f, 0f), 0.95f);
        BuildAirplane(ap.transform, "ParkedJet_2", new Vector3(-62f, 1.6f, -118f), Quaternion.Euler(0f, 90f, 0f), 0.9f);
        for (int sp = 0; sp < 3; sp++) { GameObject p = BuildAirplane(ap.transform, "SkyAirliner_" + sp, new Vector3(-160f + sp * 130f, 68f + sp * 14f, -80f + sp * 85f), Quaternion.Euler(0f, 90f, 0f), 1.15f); skyPlanes.Add(p.transform); }
    }
    private void BuildFurnishedHospital(Transform parent, System.Random rng)
    {
        Material wall = GetTexMat("HospW", CreateGlassTex(new Color(0.96f, 0.97f, 0.99f), new Color(0.30f, 0.62f, 0.85f), 6, 4), Color.white, 0.4f, false, new Vector2(2f, 2f));
        Material white = GetMat("Wht", new Color(0.96f, 0.97f, 0.99f), 0.35f, false); Material red = GetMat("HRed", new Color(0.92f, 0.14f, 0.18f), 0.45f, true);
        Material floor = GetMat("HFlr", new Color(0.86f, 0.94f, 0.97f), 0.7f, false); Material glow = GetMat("CeilGlow", new Color(1f, 0.98f, 0.92f), 0.9f, true);
        Material heal = GetMat("HealP", new Color(0.12f, 0.96f, 0.45f), 0.95f, true); Material blue = GetMat("BedB", new Color(0.20f, 0.58f, 0.88f), 0.3f, false);
        CreateBox("HFloor", parent, new Vector3(0f, 0.20f, 2.5f), new Vector3(18f, 0.08f, 13f), floor, true);
        CreateBox("HWallL", parent, new Vector3(-5.8f, 2.3f, -3.8f), new Vector3(6.4f, 4.2f, 0.45f), wall, true);
        CreateBox("HWallR", parent, new Vector3(5.8f, 2.3f, -3.8f), new Vector3(6.4f, 4.2f, 0.45f), wall, true);
        CreateBox("HUpper", parent, new Vector3(0f, 9.8f, 2.5f), new Vector3(18f, 10.8f, 13f), wall, true);
        CreateBox("HBack", parent, new Vector3(0f, 2.3f, 8.8f), new Vector3(18f, 4.2f, 0.45f), wall, true);
        CreateBox("HSideL", parent, new Vector3(-8.8f, 2.3f, 2.5f), new Vector3(0.45f, 4.2f, 13f), wall, true);
        CreateBox("HSideR", parent, new Vector3(8.8f, 2.3f, 2.5f), new Vector3(0.45f, 4.2f, 13f), wall, true);
        CreateBox("HCeilLight1", parent, new Vector3(-3.5f, 4.32f, 2.5f), new Vector3(3.2f, 0.08f, 6.5f), glow, false);
        CreateBox("HCeilLight2", parent, new Vector3(3.5f, 4.32f, 2.5f), new Vector3(3.2f, 0.08f, 6.5f), glow, false);
        CreateBox("ReceptionDesk", parent, new Vector3(0f, 0.75f, 3.2f), new Vector3(5.4f, 1.1f, 1.3f), red, true);
        CreateBox("ReceptionTop", parent, new Vector3(0f, 1.32f, 3.2f), new Vector3(5.6f, 0.10f, 1.45f), white, false);
        CreateBox("PCMonitor1", parent, new Vector3(-1.4f, 1.65f, 3.2f), new Vector3(0.75f, 0.50f, 0.10f), GetMat("Scr", Color.cyan, 0.9f, true), false);
        CreateBox("PCMonitor2", parent, new Vector3(1.4f, 1.65f, 3.2f), new Vector3(0.75f, 0.50f, 0.10f), GetMat("Scr", Color.cyan, 0.9f, true), false);
        for (int b = 0; b < 4; b++) { float bx = (b < 2) ? -6.4f : 6.4f; float bz = (b % 2 == 0) ? 1.2f : 5.8f; CreateBox("BedFrame_" + b, parent, new Vector3(bx, 0.52f, bz), new Vector3(2.4f, 0.45f, 1.35f), white, true); CreateBox("Mattress_" + b, parent, new Vector3(bx, 0.82f, bz), new Vector3(2.2f, 0.22f, 1.25f), blue, false); CreateBox("Pillow_" + b, parent, new Vector3(bx + (bx < 0 ? -0.8f : 0.8f), 0.98f, bz), new Vector3(0.45f, 0.16f, 0.85f), white, false); }
        CreateBox("WaitBenchL", parent, new Vector3(-5.8f, 0.52f, -2.2f), new Vector3(3.4f, 0.45f, 0.85f), blue, true);
        CreateBox("WaitBenchR", parent, new Vector3(5.8f, 0.52f, -2.2f), new Vector3(3.4f, 0.45f, 0.85f), blue, true);
        CreateBox("HealZone", parent, new Vector3(0f, 0.25f, 0.2f), new Vector3(3.0f, 0.06f, 3.0f), heal, false);
        CreateBox("HCanopy", parent, new Vector3(0f, 4.1f, -5.8f), new Vector3(9.6f, 0.5f, 4.0f), red, true);
        CreateBox("RCrossV", parent, new Vector3(0f, 10.2f, -4.1f), new Vector3(1.2f, 3.8f, 0.35f), red, false); CreateBox("RCrossH", parent, new Vector3(0f, 10.2f, -4.1f), new Vector3(3.8f, 1.2f, 0.35f), red, false);
        CreateHDSign("HospSign", parent, "OLIVER'S CITY HOSPITAL", new Vector3(0f, 4.75f, -7.85f), Vector3.zero, 9.6f, 1.1f, 64, Color.white, 0.05f, false);
        BuildBangladeshFlag(parent, new Vector3(-11.5f, 0.18f, -11.5f));
        BuildSculptedCar(parent, "ParkedAmbulance", new Vector3(9.2f, 0.04f, -7.2f), white, red, GetMat("Cyan", Color.cyan, 0.9f, true), "AMBULANCE", false, true);
    }
    private void BuildFurnishedPoliceAndJail(Transform parent, System.Random rng)
    {
        Material polTex = GetTexMat("PolT", CreateGlassTex(new Color(0.12f, 0.26f, 0.58f), new Color(0.55f, 0.80f, 0.98f), 5, 3), Color.white, 0.4f, false, new Vector2(2f, 1.5f));
        Material blue = GetMat("PolB", new Color(0.10f, 0.24f, 0.56f), 0.4f, false); Material white = GetMat("Wht", new Color(0.96f, 0.97f, 0.99f), 0.35f, false);
        Material jail = GetMat("JailC", new Color(0.34f, 0.36f, 0.40f), 0.2f, false); Material pole = GetMat("PoleM", new Color(0.18f, 0.20f, 0.24f), 0.7f, false);
        Material glow = GetMat("CeilGlow", new Color(1f, 0.98f, 0.92f), 0.9f, true); Material wood = GetMat("DeskW", new Color(0.45f, 0.30f, 0.18f), 0.3f, false);
        CreateBox("PFloor", parent, new Vector3(-4.4f, 0.20f, 2.5f), new Vector3(12.5f, 0.08f, 11f), white, true);
        CreateBox("PWallL", parent, new Vector3(-8.4f, 2.2f, -2.8f), new Vector3(4.5f, 4.0f, 0.45f), polTex, true);
        CreateBox("PWallR", parent, new Vector3(-0.4f, 2.2f, -2.8f), new Vector3(4.5f, 4.0f, 0.45f), polTex, true);
        CreateBox("PUpper", parent, new Vector3(-4.4f, 7.6f, 2.5f), new Vector3(12.5f, 6.8f, 11f), polTex, true);
        CreateBox("PBack", parent, new Vector3(-4.4f, 2.2f, 7.8f), new Vector3(12.5f, 4.0f, 0.45f), polTex, true);
        CreateBox("PSideL", parent, new Vector3(-10.4f, 2.2f, 2.5f), new Vector3(0.45f, 4.0f, 11f), polTex, true);
        CreateBox("PCeil", parent, new Vector3(-4.4f, 4.12f, 2.5f), new Vector3(6.5f, 0.08f, 6.5f), glow, false);
        CreateBox("PFrontDesk", parent, new Vector3(-4.4f, 0.75f, 3.2f), new Vector3(5.0f, 1.1f, 1.2f), blue, true);
        CreateBox("PComp", parent, new Vector3(-4.4f, 1.55f, 3.2f), new Vector3(0.8f, 0.5f, 0.12f), GetMat("Scr", Color.cyan, 0.9f, true), false);
        CreateBox("DetDesk1", parent, new Vector3(-7.6f, 0.65f, 5.6f), new Vector3(2.2f, 0.8f, 1.2f), wood, true);
        CreateBox("DetDesk2", parent, new Vector3(-1.4f, 0.65f, 5.6f), new Vector3(2.2f, 0.8f, 1.2f), wood, true);
        CreateHDSign("PolSign", parent, "OLIVER'S CITY POLICE", new Vector3(-4.4f, 4.35f, -3.15f), Vector3.zero, 8.4f, 1.0f, 60, Color.cyan, 0.05f, false);
        CreateBox("JFloor", parent, new Vector3(7.0f, 0.22f, 2.0f), new Vector3(8.8f, 0.10f, 11.5f), jail, true);
        CreateBox("JBack", parent, new Vector3(7.0f, 2.7f, 7.6f), new Vector3(8.8f, 5.0f, 0.45f), jail, true);
        CreateBox("JSide", parent, new Vector3(11.2f, 2.7f, 2.0f), new Vector3(0.45f, 5.0f, 11.5f), jail, true);
        CreateBox("JRoof", parent, new Vector3(7.0f, 5.0f, 2.0f), new Vector3(8.8f, 0.35f, 11.5f), jail, true);
        CreateBox("JLight", parent, new Vector3(7.0f, 4.78f, 2.0f), new Vector3(4.2f, 0.08f, 5.5f), glow, false);
        for (int c = 0; c < 3; c++) { float cz = -0.8f + c * 3.2f; CreateBox("CellDiv_" + c, parent, new Vector3(8.4f, 2.2f, cz - 1.5f), new Vector3(5.2f, 3.8f, 0.22f), jail, true); CreateBox("JailBunk_" + c, parent, new Vector3(9.4f, 0.55f, cz), new Vector3(2.2f, 0.45f, 1.1f), pole, true); CreateBox("JailMatt_" + c, parent, new Vector3(9.4f, 0.82f, cz), new Vector3(2.0f, 0.16f, 0.95f), blue, false); }
        for (int b = -4; b <= 4; b++) { if (b == -1 || b == 0) continue; CreateBox("JailBar_" + b, parent, new Vector3(7.0f + b * 0.88f, 2.5f, -3.6f), new Vector3(0.12f, 4.6f, 0.12f), pole, true); }
        CreateHDSign("JailSign", parent, "OLIVER'S CITY JAIL", new Vector3(7.0f, 4.9f, -3.82f), Vector3.zero, 8.4f, 0.7f, 56, new Color(1f, 0.80f, 0.18f), 0.05f, false);
        BuildBangladeshFlag(parent, new Vector3(-11.5f, 0.18f, -11.5f));
        BuildSculptedCar(parent, "ParkedPoliceCar", new Vector3(-4.6f, 0.04f, -8.2f), blue, white, GetMat("RedB", Color.red, 0.9f, true), "POLICE", false, true);
    }
    private void BuildFurnishedGunShop(Transform parent, System.Random rng)
    {
        Material wall = GetTexMat("GunW", CreateGlassTex(new Color(0.18f, 0.19f, 0.23f), new Color(0.95f, 0.65f, 0.20f), 4, 2), Color.white, 0.35f, false, new Vector2(2f, 1f));
        Material crim = GetMat("Crim", new Color(0.75f, 0.12f, 0.16f), 0.3f, false); Material gold = GetMat("Gold", new Color(1f, 0.82f, 0.15f), 0.9f, true);
        Material steel = GetMat("GunMet", new Color(0.14f, 0.15f, 0.18f), 0.85f, false); Material glass = GetMat("CaseG", new Color(0.65f, 0.90f, 1f, 0.45f), 0.95f, true);
        CreateBox("SFloor", parent, new Vector3(0f, 0.20f, 1.5f), new Vector3(15.5f, 0.08f, 11f), crim, true);
        CreateBox("SFrontL", parent, new Vector3(-4.8f, 2.1f, -3.8f), new Vector3(5.8f, 3.8f, 0.45f), wall, true);
        CreateBox("SFrontR", parent, new Vector3(4.8f, 2.1f, -3.8f), new Vector3(5.8f, 3.8f, 0.45f), wall, true);
        CreateBox("SUpper", parent, new Vector3(0f, 5.9f, 1.5f), new Vector3(15.5f, 3.8f, 11f), wall, true);
        CreateBox("SBack", parent, new Vector3(0f, 2.1f, 6.8f), new Vector3(15.5f, 3.8f, 0.45f), wall, true);
        CreateBox("SSideL", parent, new Vector3(-7.5f, 2.1f, 1.5f), new Vector3(0.45f, 3.8f, 11f), wall, true);
        CreateBox("SSideR", parent, new Vector3(7.5f, 2.1f, 1.5f), new Vector3(0.45f, 3.8f, 11f), wall, true);
        CreateBox("SCeilLight", parent, new Vector3(0f, 3.92f, 1.5f), new Vector3(8.5f, 0.08f, 6.0f), GetMat("CeilGlow", new Color(1f, 0.98f, 0.92f), 0.9f, true), false);
        CreateBox("GlassCounter", parent, new Vector3(0f, 0.65f, 2.8f), new Vector3(7.2f, 0.9f, 1.3f), steel, true);
        CreateBox("GlassTop", parent, new Vector3(0f, 1.18f, 2.8f), new Vector3(7.2f, 0.22f, 1.3f), glass, false);
        for (int g = -3; g <= 3; g++) { CreateBox("DisplayRifle_" + g, parent, new Vector3(g * 0.95f, 1.15f, 2.8f), new Vector3(0.14f, 0.10f, 0.95f), gold, false); CreateBox("WallRackGun_" + g, parent, new Vector3(g * 1.6f, 2.3f, 6.45f), new Vector3(1.15f, 0.18f, 0.14f), steel, false); }
        CreateBox("BuyPad", parent, new Vector3(0f, 0.25f, 0.8f), new Vector3(2.8f, 0.06f, 2.4f), gold, false);
        CreateHDSign("GunTitle", parent, "OLIVER'S CITY AMMU-ZONE", new Vector3(0f, 6.45f, -4.15f), Vector3.zero, 11.8f, 1.1f, 62, new Color(1f, 0.85f, 0.15f), 0.05f, false);
        BuildSculptedCar(parent, "ParkedSportsCar", new Vector3(0f, 0.04f, -8.5f), GetMat("SpRed", new Color(0.95f, 0.12f, 0.18f), 0.88f, false), GetMat("SpBlk", new Color(0.10f, 0.11f, 0.13f), 0.85f, false), gold, "INFERNO GT", true, false);
    }
    private void BuildSchoolBlock(Transform parent, System.Random rng) { Material sw = GetTexMat("SchT", CreateGlassTex(new Color(0.96f, 0.84f, 0.46f), new Color(0.26f, 0.56f, 0.78f), 6, 3), Color.white, 0.35f, false, new Vector2(2f, 1.5f)); CreateBox("SchoolMain", parent, new Vector3(0f, 4.5f, 4.5f), new Vector3(20f, 8.6f, 9f), sw, true); CreateBox("SchoolRoof", parent, new Vector3(0f, 9.0f, 4.5f), new Vector3(20.8f, 0.6f, 9.8f), GetMat("SchR", new Color(0.78f, 0.24f, 0.18f), 0.3f, false), false); CreateBox("SchoolYard", parent, new Vector3(0f, 0.20f, -4.5f), new Vector3(18f, 0.06f, 8f), GetTexMat("GrassT", CreateGrassTex(), Color.white, 0.15f, false, new Vector2(3f, 2f)), true); CreateHDSign("SchoolSign", parent, "OLIVER'S CITY SCHOOL", new Vector3(0f, 6.2f, -0.15f), Vector3.zero, 13.5f, 1.2f, 66, Color.white, 0.05f, false); BuildBangladeshFlag(parent, new Vector3(-7.5f, 0.18f, -8.5f)); BuildVariedTree(parent, new Vector3(9.5f, 0.18f, -8.5f), rng, 1); }
    private void BuildFireStationBlock(Transform parent, System.Random rng) { Material fb = GetTexMat("FireT", CreateGlassTex(new Color(0.76f, 0.16f, 0.16f), new Color(0.95f, 0.88f, 0.72f), 4, 3), Color.white, 0.35f, false, new Vector2(2f, 1.5f)); CreateBox("FireUpper", parent, new Vector3(0f, 6.4f, 2.5f), new Vector3(17f, 5.2f, 11f), fb, true); CreateBox("FireBack", parent, new Vector3(0f, 2.0f, 7.8f), new Vector3(17f, 3.8f, 0.45f), fb, true); CreateBox("FireSideL", parent, new Vector3(-8.2f, 2.0f, 2.5f), new Vector3(0.45f, 3.8f, 11f), fb, true); CreateBox("FireSideR", parent, new Vector3(8.2f, 2.0f, 2.5f), new Vector3(0.45f, 3.8f, 11f), fb, true); CreateHDSign("FireSign", parent, "OLIVER'S CITY FIRE STATION", new Vector3(0f, 5.2f, -3.15f), Vector3.zero, 14.5f, 1.1f, 60, new Color(1f, 0.88f, 0.2f), 0.05f, false); BuildBangladeshFlag(parent, new Vector3(-11.2f, 0.18f, -10.5f)); BuildSculptedCar(parent, "ParkedFireTruck", new Vector3(-4.2f, 0.04f, -6.5f), GetMat("FireR", new Color(0.92f, 0.12f, 0.12f), 0.6f, false), GetMat("FireY", new Color(0.98f, 0.82f, 0.12f), 0.7f, false), GetMat("RedB", Color.red, 0.9f, true), "FIRE RESCUE", false, true); }
    private void BuildOfficeTowerBlock(Transform parent, System.Random rng) { Material ot = GetTexMat("OffT", CreateGlassTex(new Color(0.14f, 0.28f, 0.46f), new Color(0.45f, 0.82f, 0.98f), 6, 8), Color.white, 0.75f, false, new Vector2(2f, 5f)); CreateBox("OfficeTower", parent, new Vector3(0f, 22.0f, 2.0f), new Vector3(16f, 43.6f, 13f), ot, true); CreateHDSign("OfficeSign", parent, "OLIVER'S CORPORATE OFFICE", new Vector3(0f, 5.2f, -4.65f), Vector3.zero, 14.5f, 1.1f, 60, Color.cyan, 0.05f, false); BuildBangladeshFlag(parent, new Vector3(-10.5f, 0.18f, -9.5f)); BuildSculptedCar(parent, "ParkedOfficeSedan", new Vector3(4.5f, 0.04f, -8.5f), GetMat("OffBlk", new Color(0.10f, 0.11f, 0.14f), 0.88f, false), GetMat("OffSlv", new Color(0.75f, 0.78f, 0.82f), 0.88f, false), GetMat("Cyan", Color.cyan, 0.9f, true), "CEO GT", true, false); }
    private void BuildCentralPark(Transform parent, float blockSize, System.Random rng) { CreateBox("ParkLawn", parent, new Vector3(0f, 0.20f, 0f), new Vector3(blockSize - 3.6f, 0.08f, blockSize - 3.6f), GetTexMat("GrassT", CreateGrassTex(), Color.white, 0.15f, false, new Vector2(5f, 5f)), true); CreateBox("FountainRim", parent, new Vector3(0f, 0.45f, 2.5f), new Vector3(7.4f, 0.48f, 7.4f), GetMat("Marble", new Color(0.94f, 0.94f, 0.96f), 0.5f, false), true); CreateBox("FountainWater", parent, new Vector3(0f, 0.58f, 2.5f), new Vector3(6.6f, 0.34f, 6.6f), GetMat("FountW", new Color(0.12f, 0.80f, 0.98f), 0.92f, true), false); float frontZ = -blockSize * 0.5f + 2.8f; CreateBox("MonFrame", parent, new Vector3(0f, 2.95f, frontZ), new Vector3(13.2f, 3.2f, 0.52f), GetMat("NeonP", new Color(1.0f, 0.20f, 0.62f), 0.95f, true), false); CreateBox("MonScreen", parent, new Vector3(0f, 2.95f, frontZ), new Vector3(12.5f, 2.7f, 0.62f), GetMat("BoardD", new Color(0.07f, 0.08f, 0.13f), 0.45f, false), false); CreateHDSign("MonTitle", parent, "OLIVER'S CITY", new Vector3(0f, 3.30f, frontZ), Vector3.zero, 12.0f, 1.5f, 115, Color.cyan, 0.36f, true); CreateHDSign("MonSub", parent, "WELCOME TO PARADISE BAY", new Vector3(0f, 2.20f, frontZ), Vector3.zero, 12.0f, 0.8f, 48, new Color(1f, 0.86f, 0.22f), 0.36f, true); BuildBangladeshFlag(parent, new Vector3(-9.5f, 0.18f, -9.5f)); float edge = blockSize * 0.5f - 1.4f; BuildVariedTree(parent, new Vector3(edge, 0.18f, edge), rng, 0); BuildVariedTree(parent, new Vector3(-edge, 0.18f, edge), rng, 2); BuildVariedTree(parent, new Vector3(edge, 0.18f, -edge), rng, 1); }
    private void BuildModernTowers(Transform blockT, float blockSize, int bx, int bz, System.Random rng) { Color[] wp = new Color[] { new Color(0.92f, 0.54f, 0.50f), new Color(0.24f, 0.68f, 0.74f), new Color(0.92f, 0.78f, 0.44f), new Color(0.86f, 0.85f, 0.82f), new Color(0.36f, 0.56f, 0.82f), new Color(0.74f, 0.50f, 0.80f) }; Color[] gp = new Color[] { new Color(0.14f, 0.34f, 0.52f), new Color(0.18f, 0.46f, 0.58f), new Color(0.22f, 0.28f, 0.42f) }; Vector2[] lots = new Vector2[] { new Vector2(-6.8f, -6.8f), new Vector2(6.8f, -6.8f), new Vector2(-6.8f, 6.8f), new Vector2(6.8f, 6.8f) }; for (int l = 0; l < 4; l++) { float w = NextRange(rng, 9.2f, 11.4f), d = NextRange(rng, 9.2f, 11.4f), h = NextRange(rng, 14f, 36f); Color wc = wp[rng.Next(wp.Length)], gc = gp[rng.Next(gp.Length)]; Material tm = GetTexMat("Tw_" + ColorUtility.ToHtmlStringRGB(wc) + "_" + ColorUtility.ToHtmlStringRGB(gc), CreateGlassTex(wc, gc, 5, 6), Color.white, 0.45f, false, new Vector2(2f, Mathf.Max(2f, h / 8f))); CreateBox("Tower_" + l, blockT, new Vector3(lots[l].x, 0.18f + h * 0.5f, lots[l].y), new Vector3(w, h, d), tm, true); } float edge = blockSize * 0.5f - 1.35f; BuildVariedTree(blockT, new Vector3(-edge, 0.18f, -edge), rng, -1); BuildVariedTree(blockT, new Vector3(edge, 0.18f, edge), rng, -1); }
    private GameObject BuildAirplane(Transform parent, string name, Vector3 pos, Quaternion rot, float scale) { GameObject pl = new GameObject(name); pl.transform.SetParent(parent, false); pl.transform.position = pos; pl.transform.rotation = rot; pl.transform.localScale = Vector3.one * scale; Material body = GetMat("JetW", new Color(0.97f, 0.98f, 1.0f), 0.7f, false); Material blue = GetMat("JetB", new Color(0.08f, 0.36f, 0.78f), 0.6f, false); Material red = GetMat("JetR", new Color(0.92f, 0.14f, 0.18f), 0.6f, false); Material dark = GetMat("JetD", new Color(0.15f, 0.17f, 0.20f), 0.5f, false); CreateCyl("Fuselage", pl.transform, Vector3.zero, 1.45f, 18f, body, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f); CreateSphere("NoseCone", pl.transform, new Vector3(0f, 0f, 9.2f), new Vector3(1.42f, 1.35f, 2.2f), body); CreateBox("MainWings", pl.transform, new Vector3(0f, -0.2f, 0.5f), new Vector3(22f, 0.26f, 3.4f), blue, false); CreateBox("TailFin", pl.transform, new Vector3(0f, 2.4f, -7.6f), new Vector3(0.28f, 4.2f, 2.6f), red, false); CreateBox("TailWing", pl.transform, new Vector3(0f, 0.4f, -7.8f), new Vector3(7.5f, 0.22f, 1.6f), blue, false); CreateCyl("EngineL", pl.transform, new Vector3(-4.5f, -0.8f, 1.2f), 0.55f, 2.2f, dark, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f); CreateCyl("EngineR", pl.transform, new Vector3(4.5f, -0.8f, 1.2f), 0.55f, 2.2f, dark, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f); return pl; }
    private void BuildBangladeshFlag(Transform parent, Vector3 basePos) { GameObject fp = new GameObject("BangladeshFlag"); fp.transform.SetParent(parent, false); fp.transform.localPosition = basePos; CreateCyl("Pole", fp.transform, new Vector3(0f, 3.6f, 0f), 0.08f, 7.2f, GetMat("FlagPole", new Color(0.84f, 0.86f, 0.90f), 0.9f, false), true); CreateSphere("Finial", fp.transform, new Vector3(0f, 7.3f, 0f), new Vector3(0.16f, 0.16f, 0.16f), GetMat("Gold", new Color(1f, 0.82f, 0.15f), 0.9f, true)); GameObject cloth = new GameObject("BDFlagCloth"); cloth.transform.SetParent(fp.transform, false); cloth.transform.localPosition = new Vector3(0f, 6.2f, 0f); CreateBox("GreenField", cloth.transform, new Vector3(1.35f, 0f, 0f), new Vector3(2.7f, 1.62f, 0.05f), GetMat("BDGreen", new Color(0.0f, 0.42f, 0.29f), 0.25f, false), false); CreateCyl("RedSun", cloth.transform, new Vector3(1.22f, 0f, 0f), 0.54f, 0.07f, GetMat("BDRed", new Color(0.95f, 0.16f, 0.25f), 0.25f, false), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f); bdFlags.Add(cloth.transform); }
    private void BuildTrafficLight(Transform parent, Vector3 pos) { GameObject tl = new GameObject("TrafficLight"); tl.transform.SetParent(parent, false); tl.transform.localPosition = pos; Material pole = GetMat("PoleM", new Color(0.18f, 0.20f, 0.24f), 0.7f, false); CreateBox("TLPost", tl.transform, new Vector3(0f, 2.6f, 0f), new Vector3(0.18f, 5.2f, 0.18f), pole, true); CreateBox("TLArm", tl.transform, new Vector3(-1.4f, 5.0f, 0f), new Vector3(2.8f, 0.14f, 0.14f), pole, false); CreateBox("TLBox", tl.transform, new Vector3(-2.4f, 4.5f, 0f), new Vector3(0.45f, 1.25f, 0.45f), pole, false); tlRed.Add(CreateSphere("TL_Red", tl.transform, new Vector3(-2.4f, 4.88f, 0f), new Vector3(0.24f, 0.16f, 0.24f), GetMat("TLR", Color.red, 0.95f, true)).GetComponent<MeshRenderer>()); tlYel.Add(CreateSphere("TL_Yel", tl.transform, new Vector3(-2.4f, 4.50f, 0f), new Vector3(0.24f, 0.16f, 0.24f), GetMat("TLY", Color.yellow, 0.95f, true)).GetComponent<MeshRenderer>()); tlGrn.Add(CreateSphere("TL_Grn", tl.transform, new Vector3(-2.4f, 4.12f, 0f), new Vector3(0.24f, 0.16f, 0.24f), GetMat("TLG", Color.green, 0.95f, true)).GetComponent<MeshRenderer>()); }
    private void BuildSculptedCar(Transform p, string n, Vector3 pos, Material bodyM, Material roofM, Material sirM, string lbl, bool sp, bool em)
    {
        GameObject v = new GameObject(n); v.transform.SetParent(p, false); v.transform.localPosition = pos;
        Material trim = GetMat("Trim", new Color(0.10f, 0.11f, 0.14f), 0.5f, false); Material glass = GetMat("Glass", new Color(0.08f, 0.16f, 0.26f), 0.95f, false);
        Material head = GetMat("HeadL", new Color(1f, 0.96f, 0.84f), 0.95f, true); Material tail = GetMat("TailL", new Color(0.95f, 0.10f, 0.12f), 0.9f, true);
        CreateBox("MainBody", v.transform, new Vector3(0f, 0.50f, 0f), new Vector3(2.04f, 0.44f, 4.55f), bodyM, true);
        CreateBox("HoodSlope", v.transform, new Vector3(0f, 0.68f, 1.48f), new Vector3(1.94f, 0.20f, 1.42f), bodyM, false).transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
        CreateBox("TrunkDeck", v.transform, new Vector3(0f, 0.70f, -1.62f), new Vector3(1.92f, 0.22f, 1.15f), bodyM, false);
        CreateBox("BumpF", v.transform, new Vector3(0f, 0.36f, 2.30f), new Vector3(2.08f, 0.22f, 0.18f), trim, false);
        CreateBox("BumpR", v.transform, new Vector3(0f, 0.36f, -2.30f), new Vector3(2.08f, 0.22f, 0.18f), trim, false);
        CreateBox("Grille", v.transform, new Vector3(0f, 0.52f, 2.28f), new Vector3(1.05f, 0.18f, 0.08f), trim, false);
        CreateBox("RoofCap", v.transform, new Vector3(0f, sp ? 1.08f : 1.18f, -0.22f), new Vector3(1.66f, 0.10f, 1.75f), roofM, false);
        CreateBox("GlassCore", v.transform, new Vector3(0f, sp ? 0.88f : 0.94f, -0.20f), new Vector3(1.74f, sp ? 0.34f : 0.44f, 2.25f), glass, false);
        CreateBox("PillarL", v.transform, new Vector3(-0.84f, 0.92f, 0.62f), new Vector3(0.08f, 0.46f, 0.10f), roofM, false).transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
        CreateBox("PillarR", v.transform, new Vector3(0.84f, 0.92f, 0.62f), new Vector3(0.08f, 0.46f, 0.10f), roofM, false).transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
        CreateBox("HeadL", v.transform, new Vector3(-0.74f, 0.56f, 2.28f), new Vector3(0.42f, 0.15f, 0.08f), head, false);
        CreateBox("HeadR", v.transform, new Vector3(0.74f, 0.56f, 2.28f), new Vector3(0.42f, 0.15f, 0.08f), head, false);
        CreateBox("TailL", v.transform, new Vector3(-0.74f, 0.58f, -2.28f), new Vector3(0.46f, 0.15f, 0.08f), tail, false);
        CreateBox("TailR", v.transform, new Vector3(0.74f, 0.58f, -2.28f), new Vector3(0.46f, 0.15f, 0.08f), tail, false);
        if (sp) CreateBox("Spoiler", v.transform, new Vector3(0f, 0.96f, -2.12f), new Vector3(1.94f, 0.08f, 0.28f), roofM, false);
        if (em) CreateBox("SirenBar", v.transform, new Vector3(0f, 1.28f, -0.22f), new Vector3(0.95f, 0.14f, 0.24f), sirM, false);
        Vector3[] wp = new Vector3[] { new Vector3(-1.02f, 0.38f, 1.38f), new Vector3(1.02f, 0.38f, 1.38f), new Vector3(-1.02f, 0.38f, -1.38f), new Vector3(1.02f, 0.38f, -1.38f) };
        Material tire = GetMat("Tire", new Color(0.08f, 0.08f, 0.09f), 0.25f, false); Material rim = GetMat("Rim", new Color(0.88f, 0.90f, 0.94f), 0.95f, false);
        for (int w = 0; w < 4; w++) { GameObject hub = new GameObject("WheelHub_" + w); hub.transform.SetParent(v.transform, false); hub.transform.localPosition = wp[w]; GameObject spin = new GameObject("WheelSpin"); spin.transform.SetParent(hub.transform, false); CreateCyl("Tire", spin.transform, Vector3.zero, 0.38f, 0.24f, tire, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f); CreateCyl("Rim", spin.transform, Vector3.zero, 0.24f, 0.26f, rim, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f); CreateBox("SpokeA", spin.transform, Vector3.zero, new Vector3(0.28f, 0.42f, 0.05f), trim, false); CreateBox("SpokeB", spin.transform, Vector3.zero, new Vector3(0.28f, 0.05f, 0.42f), trim, false); }
        CreateHDSign("SideLabel", v.transform, lbl, new Vector3(1.04f, 0.50f, 0f), new Vector3(0f, -90f, 0f), 2.8f, 0.36f, 26, Color.white, 0.02f, false);
    }
    private void BuildVariedTree(Transform parent, Vector3 basePos, System.Random rng, int forced) { int t = forced >= 0 ? forced : rng.Next(4); float sc = NextRange(rng, 0.9f, 1.35f); GameObject tree = new GameObject("Tree_" + t); tree.transform.SetParent(parent, false); tree.transform.localPosition = basePos; tree.transform.localRotation = Quaternion.Euler(0f, NextRange(rng, 0f, 360f), 0f); tree.transform.localScale = Vector3.one * sc; Material bark = GetMat("Bark", new Color(0.36f, 0.25f, 0.15f), 0.12f, false); if (t == 0) { Transform cur = tree.transform; for (int s = 0; s < 5; s++) { CreateCyl("Seg_" + s, cur, new Vector3(0f, 0.52f, 0f), Mathf.Lerp(0.22f, 0.12f, s / 4f), 1.08f, bark, s == 0); GameObject nx = new GameObject("P_" + s); nx.transform.SetParent(cur, false); nx.transform.localPosition = new Vector3(0f, 1.02f, 0f); nx.transform.localRotation = Quaternion.Euler(2.5f, 0f, 0f); cur = nx.transform; } Material fr = GetMat("Frond", new Color(0.15f, 0.62f, 0.24f), 0.25f, false); for (int f = 0; f < 8; f++) { GameObject arm = new GameObject("F_" + f); arm.transform.SetParent(cur, false); arm.transform.localRotation = Quaternion.Euler(28f, f * 45f, 0f); CreateSphere("B_" + f, arm.transform, new Vector3(0f, 0.1f, 1.1f), new Vector3(0.32f, 0.08f, 1.2f), fr); } } else if (t == 1) { CreateCyl("Trunk", tree.transform, new Vector3(0f, 1.35f, 0f), 0.28f, 2.7f, bark, true); Material g1 = GetMat("G1", new Color(0.12f, 0.54f, 0.20f), 0.22f, false); CreateSphere("C1", tree.transform, new Vector3(0f, 3.4f, 0f), new Vector3(1.65f, 1.35f, 1.65f), g1); CreateSphere("C2", tree.transform, new Vector3(-1.0f, 3.0f, 0.4f), new Vector3(1.15f, 1.0f, 1.15f), g1); } else if (t == 2) { CreateCyl("Trunk", tree.transform, new Vector3(0f, 1.25f, 0f), 0.22f, 2.5f, bark, true); Material pk = GetMat("Pk", new Color(0.96f, 0.42f, 0.68f), 0.25f, false); CreateSphere("B1", tree.transform, new Vector3(0f, 3.15f, 0f), new Vector3(1.55f, 1.20f, 1.55f), pk); } else { CreateCyl("Trunk", tree.transform, new Vector3(0f, 1.1f, 0f), 0.22f, 2.2f, bark, true); Material pn = GetMat("Pn", new Color(0.09f, 0.40f, 0.22f), 0.2f, false); CreateSphere("T1", tree.transform, new Vector3(0f, 2.3f, 0f), new Vector3(1.45f, 0.85f, 1.45f), pn); CreateSphere("T2", tree.transform, new Vector3(0f, 3.3f, 0f), new Vector3(1.05f, 0.85f, 1.05f), pn); } }
    private void CreateHDSign(string n, Transform p, string txt, Vector3 lp, Vector3 le, float wm, float hm, int fs, Color col, float zo, bool dbl) { for (int s = 0; s < (dbl ? 2 : 1); s++) { GameObject co = new GameObject(n + "_" + s); co.transform.SetParent(p, false); co.transform.localRotation = Quaternion.Euler(le) * Quaternion.Euler(0f, s == 0 ? 0f : 180f, 0f); co.transform.localPosition = lp + (Quaternion.Euler(le) * new Vector3(0f, 0f, (s == 0 ? -1f : 1f) * zo)); Canvas cv = co.AddComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace; RectTransform rt = co.GetComponent<RectTransform>(); rt.sizeDelta = new Vector2(wm * 100f, hm * 100f); rt.localScale = Vector3.one * 0.01f; GameObject to = new GameObject("L"); to.transform.SetParent(co.transform, false); Text t = to.AddComponent<Text>(); t.font = uiFont; t.text = txt; t.fontSize = fs; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.color = col; Outline ol = to.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.9f); ol.effectDistance = new Vector2(3, -3); RectTransform trt = to.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero; } }
    private GameObject CreateBox(string n, Transform p, Vector3 lp, Vector3 sc, Material m, bool col) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; if (!col) DestroySafe(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = sc; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
    private GameObject CreateCyl(string n, Transform p, Vector3 lp, float r, float h, Material m, bool col) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n; if (!col) DestroySafe(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f); g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
    private GameObject CreateSphere(string n, Transform p, Vector3 lp, Vector3 rad, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = n; DestroySafe(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = rad * 2f; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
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

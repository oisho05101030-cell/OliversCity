using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
[DefaultExecutionOrder(500)]
public class DhakaMetroRailAndCityLifeSystem : MonoBehaviour
{
    public static bool ExternalVehicleLock = false;
    public static bool IsPlayerInMetroOrBike = false;
    private class MetroStation { public string name; public float routeS; public Vector3 platformPos, stairBottomPos, ticketCounterPos; public Transform doorL, doorR; public Vector3 doorLClosed, doorRClosed; }
    private class BenchSpot { public Transform root; public Vector3 seatPos; public Quaternion seatRot; }
    private class StreetStall { public Vector3 pos; public string name, food; public int price; }
    private class AddaNpc { public Transform root, head, rArm; public float phase; public string line; public bool seated; }
    private class SteamPuff { public Transform tf; public Vector3 origin; public float age, life; }
    private Transform worldRoot, playerTf, camTf, trainRoot, activeBike, activeBikeShell, seatedOliverProxy;
    private Camera mainCam;
    private MonoBehaviour oliverCtrl;
    private CharacterController playerCC;
    private AudioSource metroMoveSrc, paSrc;
    private AudioClip metroLoopClip, chimeClip, doorBeepClip, sizzleClip;
    private readonly List<MonoBehaviour> pausedCamScripts = new List<MonoBehaviour>();
    private readonly List<Renderer> hiddenPlayerRends = new List<Renderer>();
    private readonly List<Transform> hiddenNpcRiders = new List<Transform>();
    private readonly List<Vector3> routePts = new List<Vector3>();
    private readonly List<float> routeDists = new List<float>();
    private readonly List<MetroStation> stations = new List<MetroStation>();
    private readonly List<Transform> trainCoaches = new List<Transform>();
    private readonly List<Transform> coachDoorsL = new List<Transform>();
    private readonly List<Transform> coachDoorsR = new List<Transform>();
    private readonly List<Vector3> coachDoorsLBase = new List<Vector3>();
    private readonly List<Vector3> coachDoorsRBase = new List<Vector3>();
    private readonly List<BenchSpot> benches = new List<BenchSpot>();
    private readonly List<StreetStall> stalls = new List<StreetStall>();
    private readonly List<AddaNpc> npcs = new List<AddaNpc>();
    private readonly List<SteamPuff> steams = new List<SteamPuff>();
    private readonly List<Transform> bikeRoots = new List<Transform>();
    private float totalRouteLen = 450f, viaductY = 10.6f, trainS = 28f, trainSpeed = 0f, stationStopTimer = 6.5f, doorOpenAmt = 0f;
    private float camYawOff = 0f, camPitchOff = 6f, stuckTimer = 0f, noticeTimer = 0f, paTimer = 0f, bikeScanTimer = 0f;
    private int trainDir = 1, curStationIdx = 0, nextStationIdx = 1, metroCamMode = 0, singleTickets = 2;
    private bool trainStopped = true, ridingMetro = false, sittingBench = false, doorBeepPlayed = false;
    private BenchSpot activeBench;
    private Vector3 savedSitPos;
    private string noticeMsg = "", paBannerMsg = "";
    private Material mConcrete, mTileFloor, mDarkSteel, mGlass, mMrtGreen, mMrtRed, mMrtWhite, mRailSteel, mYellowLine, mWood, mIron, mJacketRed, mJeans, mShoe, mTinRoof, mWarmGlow, mCupMat, mSteamMat, mCoconutGreen, mChiliRed;
    private Material[] mSkins, mHairs, mShirtMats, mPantMats;
    private GUIStyle boxStyle, textStyle, hudBoxStyle, hudTitleStyle, hudSubStyle, bubBoxStyle, bubTextStyle, paBoxStyle, paTextStyle;
    private Texture2D darkTex, greenTex, bubTex, paTex;
    private static readonly string[] StationNames = new string[] { "UTTARA CENTER", "MIRPUR 10", "FARMGATE", "MOTIJHEEL" };
    private static readonly string[] StationBangla = new string[] { "Uttara Center (Airport)", "Mirpur Dosh", "Farmgate", "Motijheel" };
    private static readonly string[] AddaLines = new string[] { "Mama ek cup lebu chaa!", "Metro train asche, dorja khulbe!", "Airport theke Motijheel soja metro!", "Jhalmuri ta sera hoise!", "Ticket kete platform e uthen!" };
    private static readonly float[] CoachOffsets = new float[] { -9.6f, -3.2f, 3.2f, 9.6f };
    private static readonly Dictionary<string, string> Font5x5 = new Dictionary<string, string> {
        {"A","0111010001111111000110001"},{"B","1111010001111101000111110"},{"C","0111110000100001000001111"},{"D","1111010001100011000111110"},
        {"E","1111110000111101000011111"},{"F","1111110000111101000010000"},{"G","0111110000101111000101110"},{"H","1000110001111111000110001"},
        {"I","1111100100001000010011111"},{"J","0011100010000101001001100"},{"K","1000110010111001001010001"},{"L","1000010000100001000011111"},
        {"M","1000111011101011000110001"},{"N","1000111001101011001110001"},{"O","0111010001100011000101110"},{"P","1111010001111101000010000"},
        {"Q","0111010001101011001001101"},{"R","1111010001111101001010001"},{"S","0111110000011100000111110"},{"T","1111100100001000010000100"},
        {"U","1000110001100011000101110"},{"V","1000110001100010101000100"},{"W","1000110001101011101110001"},{"X","1000101010001000101010001"},
        {"Y","1000101010001000010000100"},{"Z","1111100010001000100011111"},{"0","0111010011101011100101110"},{"1","0010001100001000010001110"},
        {"2","1111000001011101000011111"},{"3","1111000001011100000111110"},{"4","1000110001111110000100001"},{"5","1111110000111100000111110"},
        {"6","0111010000111101000101110"},{"7","1111100001000100010000100"},{"8","0111010001011101000101110"},{"9","0111010001011110000101110"},
        {"-","0000000000111110000000000"},{" ","0000000000000000000000000"}
    };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (FindAnyObjectByType<DhakaMetroRailAndCityLifeSystem>() != null) return;
        GameObject go = new GameObject("DhakaTransitRunner");
        go.AddComponent<DhakaMetroRailAndCityLifeSystem>();
    }
    private IEnumerator Start()
    {
        InitMaterials();
        InitMetroAudio();
        worldRoot = new GameObject("DhakaTransitWorldRoot").transform;
        yield return new WaitForSeconds(0.55f);
        LocatePlayerAndCamera();
        DisableBrokenOldMetro();
        BuildCurvedCityRoute();
        BuildGrandViaductAndStations();
        BuildArticulatedMetroTrain();
        BuildFootpathFoodAndBenches();
        ScanCityBikes();
        yield return new WaitForSeconds(1.2f);
        DisableBrokenOldMetro();
        ScanCityBikes();
    }
    private Material MakeMat(Color c, float metal, float smooth, Color? em = null)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh); m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (em.HasValue && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", em.Value); }
        m.enableInstancing = true; return m;
    }
    private void InitMaterials()
    {
        mConcrete = MakeMat(new Color(0.76f, 0.78f, 0.80f), 0.05f, 0.34f);
        mTileFloor = MakeMat(new Color(0.88f, 0.89f, 0.90f), 0.08f, 0.62f);
        mDarkSteel = MakeMat(new Color(0.16f, 0.19f, 0.24f), 0.78f, 0.68f);
        mGlass = MakeMat(new Color(0.16f, 0.42f, 0.58f), 0.20f, 0.95f);
        mMrtGreen = MakeMat(new Color(0.02f, 0.50f, 0.26f), 0.28f, 0.78f);
        mMrtRed = MakeMat(new Color(0.88f, 0.10f, 0.15f), 0.32f, 0.82f);
        mMrtWhite = MakeMat(new Color(0.96f, 0.97f, 0.98f), 0.34f, 0.88f);
        mRailSteel = MakeMat(new Color(0.56f, 0.59f, 0.63f), 0.92f, 0.86f);
        mYellowLine = MakeMat(new Color(0.98f, 0.80f, 0.08f), 0.05f, 0.45f, new Color(0.38f, 0.28f, 0.02f));
        mWood = MakeMat(new Color(0.50f, 0.29f, 0.14f), 0.02f, 0.32f);
        mIron = MakeMat(new Color(0.11f, 0.12f, 0.14f), 0.72f, 0.55f);
        mJacketRed = MakeMat(new Color(0.84f, 0.10f, 0.12f), 0.18f, 0.55f);
        mJeans = MakeMat(new Color(0.12f, 0.18f, 0.34f), 0.04f, 0.24f);
        mShoe = MakeMat(new Color(0.09f, 0.09f, 0.11f), 0.10f, 0.45f);
        mTinRoof = MakeMat(new Color(0.32f, 0.44f, 0.54f), 0.62f, 0.52f);
        mWarmGlow = MakeMat(new Color(1.0f, 0.92f, 0.68f), 0.05f, 0.92f, new Color(2.5f, 2.0f, 1.0f));
        mCupMat = MakeMat(new Color(0.95f, 0.93f, 0.89f), 0.05f, 0.72f);
        mSteamMat = MakeMat(new Color(0.92f, 0.95f, 0.98f), 0f, 0.1f, new Color(0.45f, 0.48f, 0.52f));
        mCoconutGreen = MakeMat(new Color(0.24f, 0.62f, 0.18f), 0.04f, 0.42f);
        mChiliRed = MakeMat(new Color(0.90f, 0.16f, 0.12f), 0.05f, 0.55f);
        mSkins = new Material[] { MakeMat(new Color(0.76f, 0.56f, 0.41f), 0f, 0.24f), MakeMat(new Color(0.68f, 0.48f, 0.34f), 0f, 0.24f), MakeMat(new Color(0.83f, 0.64f, 0.48f), 0f, 0.24f) };
        mHairs = new Material[] { MakeMat(new Color(0.08f, 0.07f, 0.07f), 0.05f, 0.35f), MakeMat(new Color(0.18f, 0.13f, 0.09f), 0.05f, 0.35f) };
        mShirtMats = new Material[] { MakeMat(new Color(0.94f, 0.95f, 0.97f), 0f, 0.22f), MakeMat(new Color(0.16f, 0.44f, 0.78f), 0f, 0.22f), MakeMat(new Color(0.10f, 0.56f, 0.34f), 0f, 0.22f), MakeMat(new Color(0.88f, 0.62f, 0.14f), 0f, 0.22f), MakeMat(new Color(0.76f, 0.18f, 0.42f), 0f, 0.22f) };
        mPantMats = new Material[] { MakeMat(new Color(0.14f, 0.20f, 0.36f), 0f, 0.22f), MakeMat(new Color(0.20f, 0.18f, 0.16f), 0f, 0.22f), MakeMat(new Color(0.15f, 0.15f, 0.18f), 0f, 0.22f) };
        darkTex = MakeTex(new Color(0.04f, 0.08f, 0.12f, 0.88f)); greenTex = MakeTex(new Color(0.02f, 0.38f, 0.20f, 0.92f));
        bubTex = MakeTex(new Color(0.05f, 0.10f, 0.16f, 0.84f)); paTex = MakeTex(new Color(0.72f, 0.08f, 0.12f, 0.92f));
    }
    private Texture2D MakeTex(Color c) { Texture2D t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
    private void InitMetroAudio()
    {
        metroLoopClip = BuildMetroLoopClip(); chimeClip = BuildMrtChimeClip(); doorBeepClip = BuildDoorBeepClip(); sizzleClip = BuildSizzleClip();
        metroMoveSrc = gameObject.AddComponent<AudioSource>(); metroMoveSrc.clip = metroLoopClip; metroMoveSrc.loop = true; metroMoveSrc.spatialBlend = 0f; metroMoveSrc.playOnAwake = false; metroMoveSrc.volume = 0f; metroMoveSrc.Play();
        paSrc = gameObject.AddComponent<AudioSource>(); paSrc.loop = false; paSrc.spatialBlend = 0f; paSrc.playOnAwake = false;
    }
    private AudioClip BuildMetroLoopClip()
    {
        int sr = 22050, len = sr * 3; float[] d = new float[len]; System.Random rng = new System.Random(707); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float wn = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.05f * (wn - lp); float m = Mathf.Sin(t * 185f * Mathf.PI * 2f) * 0.14f + Mathf.Sin(t * 92f * Mathf.PI * 2f) * 0.12f; float cl = (Mathf.Abs((t % 0.75f) - 0.05f) < 0.025f) ? lp * 0.6f : 0f; d[i] = Mathf.Clamp((lp * 0.8f + m + cl) * 0.72f, -0.9f, 0.9f); }
        AudioClip c = AudioClip.Create("DhakaMetroLoop", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildMrtChimeClip()
    {
        int sr = 22050, len = (int)(sr * 1.05f); float[] d = new float[len]; float[] ns = new float[] { 659.25f, 830.61f, 987.77f };
        for (int i = 0; i < len; i++) { float t = (float)i / sr; int ni = Mathf.Clamp((int)(t / 0.32f), 0, 2); float lt = t - ni * 0.32f; d[i] = Mathf.Sin(t * ns[ni] * Mathf.PI * 2f) * Mathf.Exp(-lt * 4.6f) * 0.45f; }
        AudioClip c = AudioClip.Create("DhakaMrtChime", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildDoorBeepClip()
    {
        int sr = 22050, len = (int)(sr * 1.0f); float[] d = new float[len];
        for (int i = 0; i < len; i++) { float t = (float)i / sr; d[i] = ((t % 0.25f) < 0.12f ? 1f : 0f) * Mathf.Sin(t * 1120f * Mathf.PI * 2f) * 0.28f; }
        AudioClip c = AudioClip.Create("DhakaMrtDoorBeep", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildSizzleClip()
    {
        int sr = 22050, len = (int)(sr * 0.65f); float[] d = new float[len]; System.Random rng = new System.Random(303); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float wn = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.35f * (wn - lp); d[i] = (wn - lp * 0.5f) * 0.25f * Mathf.Sin((t / 0.65f) * Mathf.PI); }
        AudioClip c = AudioClip.Create("StreetFoodSizzle", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private Texture2D CreateSignTexture(string text, Color bg, Color fg, Color stripe)
    {
        int w = 256, h = 64; Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false); Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = (y >= h - 7 || y < 5) ? stripe : bg;
        string up = text.ToUpper(); int sc = up.Length > 13 ? 2 : 3; int cw = 5 * sc; int gap = sc;
        int sx0 = Mathf.Max(6, (w - (up.Length * (cw + gap) - gap)) / 2); int sy0 = (h - 5 * sc) / 2;
        for (int ci = 0; ci < up.Length; ci++)
        {
            string key = up.Substring(ci, 1); string g; if (!Font5x5.TryGetValue(key, out g)) g = Font5x5[" "];
            for (int r = 0; r < 5; r++) for (int col = 0; col < 5; col++) if (g[r * 5 + col] == 49)
                for (int sy = 0; sy < sc; sy++) for (int sx = 0; sx < sc; sx++) { int pxX = sx0 + ci * (cw + gap) + col * sc + sx; int pxY = sy0 + (4 - r) * sc + sy; if (pxX >= 0 && pxX < w && pxY >= 0 && pxY < h) px[pxY * w + pxX] = fg; }
        }
        tex.SetPixels(px); tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp; tex.Apply(); return tex;
    }
    private void BuildTextSign(Transform parent, Vector3 lp, Quaternion lr, Vector3 sz, string text, Color bg, Color fg, Color stripe)
    {
        GameObject b = MakePrim("SignBack", parent, PrimitiveType.Cube, lp, sz, lr, mDarkSteel, false);
        Texture2D tex = CreateSignTexture(text, bg, fg, stripe);
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Texture"); if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh); m.color = Color.white; m.mainTexture = tex;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white); if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        for (int s = -1; s <= 1; s += 2)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "SignFace"; q.transform.SetParent(b.transform, false);
            q.transform.localPosition = new Vector3(0f, 0f, s * 0.56f); q.transform.localRotation = (s > 0) ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            q.transform.localScale = new Vector3(0.96f, 0.90f, 1f); Collider col = q.GetComponent<Collider>(); if (col != null) Destroy(col); q.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
    private GameObject MakePrim(string nm, Transform p, PrimitiveType pt, Vector3 pos, Vector3 sc, Quaternion rot, Material mat, bool keepCol)
    {
        GameObject g = GameObject.CreatePrimitive(pt); g.name = nm; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = sc;
        g.GetComponent<Renderer>().sharedMaterial = mat; if (!keepCol) { Collider c = g.GetComponent<Collider>(); if (c != null) Destroy(c); } return g;
    }
    private void LocatePlayerAndCamera()
    {
        if (Camera.main != null) { mainCam = Camera.main; camTf = mainCam.transform; }
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        { if (mb != null && mb.GetType().Name.Contains("OliverController")) { oliverCtrl = mb; playerTf = mb.transform; playerCC = mb.GetComponent<CharacterController>(); break; } }
    }
    private void PauseExternalCameras(bool pause)
    {
        if (pause)
        {
            pausedCamScripts.Clear();
            if (mainCam != null)
            {
                foreach (var mb in mainCam.GetComponents<MonoBehaviour>())
                {
                    if (mb == null || mb == this || !mb.enabled) continue; string ns = mb.GetType().Namespace ?? "";
                    if (ns.StartsWith("UnityEngine")) continue; mb.enabled = false; pausedCamScripts.Add(mb);
                }
            }
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb == null || mb == this || !mb.enabled) continue; string tn = mb.GetType().Name;
                if (tn.Contains("CameraFollow") || tn.Contains("CamFollow") || tn.Contains("CameraController")) { mb.enabled = false; pausedCamScripts.Add(mb); }
            }
        }
        else
        {
            for (int i = 0; i < pausedCamScripts.Count; i++) if (pausedCamScripts[i] != null) pausedCamScripts[i].enabled = true;
            pausedCamScripts.Clear();
        }
    }
    private void DisableBrokenOldMetro()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null || !t.gameObject.activeInHierarchy || t == transform || t.IsChildOf(transform)) continue;
            if (worldRoot != null && (t == worldRoot || t.IsChildOf(worldRoot))) continue;
            string n = t.name.ToLower();
            if (n.Contains("terrain") || n.Contains("trail") || n.Contains("guardrail") || n.Contains("handrail") || n.Contains("portrait")) continue;
            if (n.Contains("metro") || n.Contains("monorail") || n.Contains("skytrain") || n.Contains("viaduct") || n.Contains("traincar") || n.Contains("train_") || n == "train" || n.Contains("railtrack") || n.Contains("elevatedrail"))
                t.gameObject.SetActive(false);
        }
    }
    private float SampleGroundY(Vector3 pos, float fb)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(pos.x, 22f, pos.z), Vector3.down, 36f, ~0, QueryTriggerInteraction.Ignore);
        float best = fb; bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i]; if (h.collider == null || h.normal.y < 0.85f) continue;
            if (worldRoot != null && h.collider.transform.IsChildOf(worldRoot)) continue;
            string cn = h.collider.name.ToLower();
            if (cn.Contains("water") || cn.Contains("car") || cn.Contains("bike") || cn.Contains("ped") || cn.Contains("citizen")) continue;
            if (h.point.y >= -0.3f && h.point.y <= 1.5f && (!found || h.point.y > best)) { best = h.point.y; found = true; }
        }
        return best;
    }
    private bool HasBuildingAt(Vector3 pos, float rad, float checkY)
    {
        Collider[] cols = Physics.OverlapSphere(new Vector3(pos.x, checkY, pos.z), rad, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < cols.Length; i++)
        {
            var c = cols[i]; if (c == null || (worldRoot != null && c.transform.IsChildOf(worldRoot))) continue;
            if (playerTf != null && (c.transform == playerTf || c.transform.IsChildOf(playerTf))) continue;
            string n = c.name.ToLower();
            if (n.Contains("road") || n.Contains("asphalt") || n.Contains("ground") || n.Contains("floor") || n.Contains("sand") || n.Contains("water") || n.Contains("sidewalk") || n.Contains("curb") || n.Contains("stripe") || n.Contains("car") || n.Contains("bike") || n.Contains("ped") || n.Contains("citizen")) continue;
            if (c.bounds.size.y > 0.8f && c.bounds.max.y > 0.85f) return true;
        }
        return false;
    }
    private bool IsRoadAsphaltAt(Vector3 pos)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(pos.x, 8f, pos.z), Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore);
        bool sawWalk = false, sawRoad = false; float topY = -5f;
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i]; if (h.collider == null || h.normal.y < 0.85f || h.point.y > 1.5f) continue;
            if (worldRoot != null && h.collider.transform.IsChildOf(worldRoot)) continue;
            string n = h.collider.name.ToLower();
            if (n.Contains("sidewalk") || n.Contains("footpath") || n.Contains("pavement") || n.Contains("plaza") || n.Contains("park") || n.Contains("grass")) { sawWalk = true; if (h.point.y > topY) topY = h.point.y; }
            else if (n.Contains("road") || n.Contains("asphalt") || n.Contains("lane") || n.Contains("street") || n.Contains("crosswalk") || n.Contains("stripe")) sawRoad = true;
        }
        return sawRoad && !(sawWalk && topY >= 0.09f);
    }
    private Vector3 FindFootpathSpot(Vector3 pref, float rad, out Vector3 faceDir)
    {
        faceDir = Vector3.forward;
        for (float r = 2f; r <= 48f; r += 4f)
        {
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f; Vector3 p = pref + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (Mathf.Abs(p.x) > 105f || Mathf.Abs(p.z) > 105f) continue;
                if (HasBuildingAt(p, rad, 2.2f) || IsRoadAsphaltAt(p)) continue;
                p.y = SampleGroundY(p, 0.14f); faceDir = (Vector3.zero - new Vector3(p.x, 0f, p.z)).normalized; if (faceDir.sqrMagnitude < 0.01f) faceDir = Vector3.forward; return p;
            }
        }
        pref.y = SampleGroundY(pref, 0.14f); return pref;
    }
    private void BuildCurvedCityRoute()
    {
        Vector3 airPos = new Vector3(0f, 0f, 118f); bool foundAir = false;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null || (worldRoot != null && t.IsChildOf(worldRoot))) continue; string n = t.name.ToLower();
            if (n.Contains("airport") || n.Contains("runway") || n.Contains("terminal") || n.Contains("hangar"))
            { Vector3 p = new Vector3(t.position.x, 0f, t.position.z); if (p.magnitude > 28f && p.magnitude < 185f) { airPos = p; foundAir = true; break; } }
        }
        Vector3 airDir = airPos.normalized; if (airDir.sqrMagnitude < 0.01f) airDir = Vector3.forward;
        Vector3 u = -airDir; Vector3 r = Vector3.Cross(Vector3.up, u).normalized;
        float startRad = foundAir ? Mathf.Clamp(airPos.magnitude - 16f, 88f, 128f) : 112f;
        Vector3 c0 = -u * startRad - r * 26f; Vector3 c1 = u * 72f - r * 26f; Vector3 c2 = u * 72f + r * 108f; Vector3 c3 = -u * 92f + r * 108f;
        c0.y = viaductY; c1.y = viaductY; c2.y = viaductY; c3.y = viaductY;
        routePts.Clear(); routeDists.Clear();
        List<Vector3> ctrl = new List<Vector3> { c0, c1, c2, c3 }; float rad = 24f;
        AddLinePoints(c0, c1 - u * rad, 4f);
        AddFilletPoints(c1 - u * rad, c1, c1 + r * rad, 10);
        AddLinePoints(c1 + r * rad, c2 - r * rad, 4f);
        AddFilletPoints(c2 - r * rad, c2, c2 - u * rad, 10);
        AddLinePoints(c2 - u * rad, c3, 4f);
        float acc = 0f; routeDists.Add(0f);
        for (int i = 1; i < routePts.Count; i++) { acc += Vector3.Distance(routePts[i - 1], routePts[i]); routeDists.Add(acc); }
        totalRouteLen = acc;
    }
    private void AddLinePoints(Vector3 a, Vector3 b, float step)
    {
        float d = Vector3.Distance(a, b); int n = Mathf.Max(2, Mathf.CeilToInt(d / step));
        for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, (float)i / n); if (routePts.Count == 0 || Vector3.Distance(routePts[routePts.Count - 1], p) > 0.4f) routePts.Add(p); }
    }
    private void AddFilletPoints(Vector3 a, Vector3 corner, Vector3 b, int segs)
    {
        for (int i = 1; i <= segs; i++)
        { float t = (float)i / segs; Vector3 p = (1f - t) * (1f - t) * a + 2f * (1f - t) * t * corner + t * t * b; if (routePts.Count == 0 || Vector3.Distance(routePts[routePts.Count - 1], p) > 0.4f) routePts.Add(p); }
    }
    private void SampleRoute(float dist, out Vector3 pos, out Vector3 fwd)
    {
        dist = Mathf.Clamp(dist, 0f, totalRouteLen);
        for (int i = 1; i < routeDists.Count; i++)
        {
            if (dist <= routeDists[i])
            {
                float seg = Mathf.Max(0.001f, routeDists[i] - routeDists[i - 1]); float f = (dist - routeDists[i - 1]) / seg;
                pos = Vector3.Lerp(routePts[i - 1], routePts[i], f); fwd = (routePts[i] - routePts[i - 1]).normalized; return;
            }
        }
        pos = routePts[routePts.Count - 1]; fwd = (routePts[routePts.Count - 1] - routePts[routePts.Count - 2]).normalized;
    }
    private void BuildGrandViaductAndStations()
    {
        GameObject vg = new GameObject("DhakaMRT6_GrandViaduct"); vg.transform.SetParent(worldRoot, false);
        float pillarAcc = 0f;
        for (int i = 0; i < routePts.Count - 1; i++)
        {
            Vector3 a = routePts[i], b = routePts[i + 1], mid = (a + b) * 0.5f, dir = b - a; float len = dir.magnitude; if (len < 0.2f) continue;
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            MakePrim("Deck", vg.transform, PrimitiveType.Cube, mid - Vector3.up * 0.36f, new Vector3(4.6f, 0.72f, len + 0.35f), rot, mConcrete, true);
            Vector3 rt = rot * Vector3.right;
            MakePrim("GreenTrimL", vg.transform, PrimitiveType.Cube, mid - rt * 2.34f - Vector3.up * 0.12f, new Vector3(0.08f, 0.30f, len + 0.3f), rot, mMrtGreen, false);
            MakePrim("GreenTrimR", vg.transform, PrimitiveType.Cube, mid + rt * 2.34f - Vector3.up * 0.12f, new Vector3(0.08f, 0.30f, len + 0.3f), rot, mMrtGreen, false);
            MakePrim("RailL", vg.transform, PrimitiveType.Cube, mid - rt * 0.74f + Vector3.up * 0.08f, new Vector3(0.14f, 0.14f, len + 0.2f), rot, mRailSteel, false);
            MakePrim("RailR", vg.transform, PrimitiveType.Cube, mid + rt * 0.74f + Vector3.up * 0.08f, new Vector3(0.14f, 0.14f, len + 0.2f), rot, mRailSteel, false);
            pillarAcc += len;
            if (pillarAcc >= 18f)
            {
                pillarAcc = 0f; float gy = SampleGroundY(mid, 0f); float h = (viaductY - 0.7f) - gy;
                if (h > 1.5f) { MakePrim("Pillar", vg.transform, PrimitiveType.Cylinder, new Vector3(mid.x, gy + h * 0.5f, mid.z), new Vector3(1.05f, h * 0.5f, 1.05f), Quaternion.identity, mConcrete, true); MakePrim("Band", vg.transform, PrimitiveType.Cube, new Vector3(mid.x, gy + 1.3f, mid.z), new Vector3(1.18f, 0.48f, 1.18f), rot, mMrtGreen, false); }
            }
        }
        stations.Clear();
        float[] stDists = new float[] { 26f, 128f, totalRouteLen * 0.54f, totalRouteLen - 28f };
        for (int i = 0; i < 4; i++) BuildGrandStation(StationNames[i], stDists[i], i);
        curStationIdx = 0; nextStationIdx = 1; trainDir = 1; trainS = stations[0].routeS; trainStopped = true; stationStopTimer = 6.0f;
    }
    private void BuildGrandStation(string stName, float stS, int stIdx)
    {
        Vector3 pos, fwd; SampleRoute(stS, out pos, out fwd); Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
        Vector3 rt = rot * Vector3.right; int pSide = !HasBuildingAt(pos + rt * 6f, 3f, 4f) ? 1 : -1;
        GameObject st = new GameObject("MRT_Station_" + stName.Replace(" ", "_")); st.transform.SetParent(worldRoot, false);
        st.transform.position = new Vector3(pos.x, 0f, pos.z); st.transform.rotation = rot;
        float platX = pSide * 5.4f; float platY = viaductY + 0.12f; float gy = SampleGroundY(pos, 0f); int stairDir = (stIdx == 3) ? -1 : 1;
        MakePrim("PlatformDeck", st.transform, PrimitiveType.Cube, new Vector3(platX, platY - 0.28f, 0f), new Vector3(6.6f, 0.56f, 30.0f), Quaternion.identity, mTileFloor, true);
        MakePrim("YellowLine", st.transform, PrimitiveType.Cube, new Vector3(platX - pSide * 2.95f, platY + 0.02f, 0f), new Vector3(0.28f, 0.03f, 29.4f), Quaternion.identity, mYellowLine, false);
        float psdX = platX - pSide * 3.18f;
        MakePrim("PsdWallA", st.transform, PrimitiveType.Cube, new Vector3(psdX, platY + 1.15f, -9.8f), new Vector3(0.14f, 2.3f, 10.2f), Quaternion.identity, mGlass, true);
        MakePrim("PsdWallB", st.transform, PrimitiveType.Cube, new Vector3(psdX, platY + 1.15f, 9.8f), new Vector3(0.14f, 2.3f, 10.2f), Quaternion.identity, mGlass, true);
        Transform dL = MakePrim("PsdDoorL", st.transform, PrimitiveType.Cube, new Vector3(psdX, platY + 1.15f, -2.35f), new Vector3(0.12f, 2.2f, 4.6f), Quaternion.identity, mMrtGreen, false).transform;
        Transform dR = MakePrim("PsdDoorR", st.transform, PrimitiveType.Cube, new Vector3(psdX, platY + 1.15f, 2.35f), new Vector3(0.12f, 2.2f, 4.6f), Quaternion.identity, mMrtGreen, false).transform;
        MakePrim("CanopyRoof", st.transform, PrimitiveType.Cube, new Vector3(platX * 0.70f, platY + 4.45f, 0f), new Vector3(12.2f, 0.34f, 32.0f), Quaternion.Euler(0f, 0f, -pSide * 4f), mMrtWhite, false);
        MakePrim("CanopyG", st.transform, PrimitiveType.Cube, new Vector3(platX + pSide * 3.35f, platY + 4.15f, 0f), new Vector3(0.24f, 0.62f, 32.2f), Quaternion.identity, mMrtGreen, false);
        MakePrim("CanopyR", st.transform, PrimitiveType.Cube, new Vector3(platX + pSide * 3.42f, platY + 3.74f, 0f), new Vector3(0.18f, 0.24f, 32.2f), Quaternion.identity, mMrtRed, false);
        MakePrim("LightBar", st.transform, PrimitiveType.Cube, new Vector3(platX, platY + 4.18f, 0f), new Vector3(0.42f, 0.10f, 26f), Quaternion.identity, mWarmGlow, false);
        BuildTextSign(st.transform, new Vector3(platX + pSide * 3.55f, platY + 4.05f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(11.4f, 1.80f, 0.26f), "MRT-6 " + stName, new Color(0.02f, 0.36f, 0.20f), Color.white, new Color(0.88f, 0.12f, 0.16f));
        float ticketZ = stairDir * 9.8f; float boothX = platX + pSide * 1.95f;
        MakePrim("TicketBooth", st.transform, PrimitiveType.Cube, new Vector3(boothX, platY + 0.55f, ticketZ), new Vector3(2.0f, 1.10f, 3.4f), Quaternion.identity, mMrtGreen, true);
        MakePrim("TicketGlass", st.transform, PrimitiveType.Cube, new Vector3(boothX, platY + 1.65f, ticketZ), new Vector3(1.9f, 1.10f, 3.3f), Quaternion.identity, mGlass, false);
        BuildTextSign(st.transform, new Vector3(boothX - pSide * 1.05f, platY + 2.35f, ticketZ), Quaternion.Euler(0f, 90f, 0f), new Vector3(3.2f, 0.65f, 0.14f), "TICKET COUNTER", new Color(0.82f, 0.12f, 0.16f), Color.white, new Color(0.02f, 0.46f, 0.24f));
        SpawnRealisticHuman(st.transform, new Vector3(boothX, platY, ticketZ), (pSide > 0) ? -90f : 90f, stIdx * 7 + 1, false, false);
        for (int q = 0; q < 2; q++) SpawnRealisticHuman(st.transform, new Vector3(boothX - pSide * (1.8f + q * 0.9f), platY, ticketZ), (pSide > 0) ? 90f : -90f, stIdx * 7 + 2 + q, false, false);
        GameObject wb = new GameObject("WaitBench"); wb.transform.SetParent(st.transform, false); wb.transform.localPosition = new Vector3(platX + pSide * 2.0f, platY, -4.5f); wb.transform.localRotation = Quaternion.Euler(0f, (pSide > 0) ? -90f : 90f, 0f);
        MakePrim("Seat", wb.transform, PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(3.2f, 0.08f, 0.56f), Quaternion.identity, mMrtGreen, false);
        MakePrim("Back", wb.transform, PrimitiveType.Cube, new Vector3(0f, 0.82f, -0.25f), new Vector3(3.2f, 0.44f, 0.07f), Quaternion.Euler(-10f, 0f, 0f), mRailSteel, false);
        SpawnRealisticHuman(wb.transform, new Vector3(-0.9f, 0.52f, 0.04f), 8f, stIdx * 5 + 1, true, false);
        SpawnRealisticHuman(wb.transform, new Vector3(0.4f, 0.52f, 0.04f), -12f, stIdx * 5 + 2, true, true);
        float zTop = stairDir * 15.0f; float runLen = 22.0f; float zBot = zTop + stairDir * runLen; float rise = Mathf.Max(2.5f, platY - gy);
        float rampLen = Mathf.Sqrt(runLen * runLen + rise * rise); float slopeDeg = Mathf.Atan2(rise, runLen) * Mathf.Rad2Deg;
        Vector3 rampMid = new Vector3(platX, gy + rise * 0.5f - 0.15f, 0.5f * (zTop + zBot)); Quaternion rampRot = Quaternion.Euler(stairDir * slopeDeg, 0f, 0f);
        GameObject rampCol = MakePrim("StairRampCol", st.transform, PrimitiveType.Cube, rampMid, new Vector3(3.2f, 0.34f, rampLen + 0.6f), rampRot, mConcrete, true); rampCol.GetComponent<Renderer>().enabled = false;
        for (int k = 0; k < 28; k++) { float f = (k + 0.5f) / 28f; MakePrim("Step", st.transform, PrimitiveType.Cube, new Vector3(platX, Mathf.Lerp(gy + 0.15f, platY - 0.12f, f), Mathf.Lerp(zBot, zTop, f)), new Vector3(3.15f, 0.32f, (runLen / 28f) + 0.16f), Quaternion.identity, mTileFloor, false); }
        BuildTextSign(st.transform, new Vector3(platX, gy + 3.75f, zBot), Quaternion.identity, new Vector3(4.8f, 1.20f, 0.24f), stName + " METRO", new Color(0.02f, 0.36f, 0.20f), Color.white, new Color(0.88f, 0.12f, 0.16f));
        stations.Add(new MetroStation { name = stName, routeS = stS, platformPos = st.transform.TransformPoint(new Vector3(platX, platY + 0.15f, 0f)), stairBottomPos = st.transform.TransformPoint(new Vector3(platX, gy + 0.15f, zBot + stairDir * 2.4f)), ticketCounterPos = st.transform.TransformPoint(new Vector3(boothX - pSide * 1.6f, platY + 0.15f, ticketZ)), doorL = dL, doorR = dR, doorLClosed = dL.localPosition, doorRClosed = dR.localPosition });
    }
    private void BuildArticulatedMetroTrain()
    {
        GameObject tr = new GameObject("DhakaMRT6_Train"); tr.transform.SetParent(worldRoot, false); trainRoot = tr.transform;
        trainCoaches.Clear(); coachDoorsL.Clear(); coachDoorsR.Clear(); coachDoorsLBase.Clear(); coachDoorsRBase.Clear();
        for (int i = 0; i < 4; i++)
        {
            GameObject c = new GameObject("MRTCoach_" + i); c.transform.SetParent(trainRoot, false);
            MakePrim("Bogie", c.transform, PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(2.45f, 0.45f, 5.75f), Quaternion.identity, mDarkSteel, false);
            MakePrim("Floor", c.transform, PrimitiveType.Cube, new Vector3(0f, 0.65f, 0f), new Vector3(2.90f, 0.16f, 5.88f), Quaternion.identity, mMrtWhite, false);
            MakePrim("Roof", c.transform, PrimitiveType.Cube, new Vector3(0f, 3.10f, 0f), new Vector3(2.80f, 0.24f, 5.86f), Quaternion.identity, mMrtWhite, false);
            MakePrim("AC", c.transform, PrimitiveType.Cube, new Vector3(0f, 3.30f, 0f), new Vector3(1.55f, 0.22f, 2.8f), Quaternion.identity, mConcrete, false);
            for (int side = -1; side <= 1; side += 2)
            {
                MakePrim("WallF", c.transform, PrimitiveType.Cube, new Vector3(side * 1.40f, 1.85f, 2.0f), new Vector3(0.10f, 2.25f, 1.85f), Quaternion.identity, mMrtWhite, false);
                MakePrim("WallB", c.transform, PrimitiveType.Cube, new Vector3(side * 1.40f, 1.85f, -2.0f), new Vector3(0.10f, 2.25f, 1.85f), Quaternion.identity, mMrtWhite, false);
                MakePrim("BandG", c.transform, PrimitiveType.Cube, new Vector3(side * 1.46f, 1.25f, 0f), new Vector3(0.04f, 0.34f, 5.86f), Quaternion.identity, mMrtGreen, false);
                MakePrim("BandR", c.transform, PrimitiveType.Cube, new Vector3(side * 1.47f, 1.50f, 0f), new Vector3(0.04f, 0.16f, 5.86f), Quaternion.identity, mMrtRed, false);
                MakePrim("WinF", c.transform, PrimitiveType.Cube, new Vector3(side * 1.43f, 2.15f, 2.0f), new Vector3(0.06f, 0.88f, 1.45f), Quaternion.identity, mGlass, false);
                MakePrim("WinB", c.transform, PrimitiveType.Cube, new Vector3(side * 1.43f, 2.15f, -2.0f), new Vector3(0.06f, 0.88f, 1.45f), Quaternion.identity, mGlass, false);
                Transform dl = MakePrim("CoachDoorL", c.transform, PrimitiveType.Cube, new Vector3(side * 1.38f, 1.82f, -0.52f), new Vector3(0.08f, 2.12f, 1.02f), Quaternion.identity, mMrtGreen, false).transform;
                Transform dr = MakePrim("CoachDoorR", c.transform, PrimitiveType.Cube, new Vector3(side * 1.38f, 1.82f, 0.52f), new Vector3(0.08f, 2.12f, 1.02f), Quaternion.identity, mMrtGreen, false).transform;
                coachDoorsL.Add(dl); coachDoorsR.Add(dr); coachDoorsLBase.Add(dl.localPosition); coachDoorsRBase.Add(dr.localPosition);
            }
            if (i == 0 || i == 3)
            {
                float sgn = (i == 3) ? 1f : -1f;
                MakePrim("Nose", c.transform, PrimitiveType.Cube, new Vector3(0f, 1.72f, sgn * 3.15f), new Vector3(2.78f, 2.20f, 0.68f), Quaternion.Euler(sgn * 14f, 0f, 0f), mMrtWhite, false);
                MakePrim("FrontGlass", c.transform, PrimitiveType.Cube, new Vector3(0f, 2.16f, sgn * 3.44f), new Vector3(2.26f, 0.94f, 0.14f), Quaternion.Euler(sgn * 14f, 0f, 0f), mGlass, false);
                MakePrim("HeadlightL", c.transform, PrimitiveType.Cube, new Vector3(-0.88f, 1.12f, sgn * 3.47f), new Vector3(0.36f, 0.18f, 0.10f), Quaternion.identity, mWarmGlow, false);
                MakePrim("HeadlightR", c.transform, PrimitiveType.Cube, new Vector3(0.88f, 1.12f, sgn * 3.47f), new Vector3(0.36f, 0.18f, 0.10f), Quaternion.identity, mWarmGlow, false);
            }
            trainCoaches.Add(c.transform);
        }
        PositionAllCoaches();
    }
    private void PositionAllCoaches()
    {
        for (int i = 0; i < trainCoaches.Count; i++)
        {
            Vector3 p, f; SampleRoute(trainS + CoachOffsets[i], out p, out f);
            trainCoaches[i].position = p + Vector3.up * 0.16f;
            if (f.sqrMagnitude > 0.001f) trainCoaches[i].rotation = Quaternion.LookRotation(f, Vector3.up);
        }
    }
    private void SpawnRealisticHuman(Transform parent, Vector3 localPos, float yaw, int seed, bool seated, bool withCup)
    {
        GameObject h = new GameObject(seated ? "SeatedHuman" : "StandingHuman"); h.transform.SetParent(parent, false);
        h.transform.localPosition = localPos; h.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Material skin = mSkins[seed % mSkins.Length], hair = mHairs[seed % mHairs.Length], shirt = mShirtMats[seed % mShirtMats.Length], pants = mPantMats[seed % mPantMats.Length];
        float hipY = seated ? 0.08f : 0.90f;
        MakePrim("Pelvis", h.transform, PrimitiveType.Capsule, new Vector3(0f, hipY, 0f), new Vector3(0.30f, 0.14f, 0.22f), Quaternion.Euler(0f, 0f, 90f), pants, false);
        MakePrim("Chest", h.transform, PrimitiveType.Capsule, new Vector3(0f, hipY + 0.34f, 0f), new Vector3(0.34f, 0.24f, 0.22f), Quaternion.identity, shirt, false);
        MakePrim("Neck", h.transform, PrimitiveType.Cylinder, new Vector3(0f, hipY + 0.58f, 0f), new Vector3(0.10f, 0.07f, 0.10f), Quaternion.identity, skin, false);
        Transform hd = new GameObject("Head").transform; hd.SetParent(h.transform, false); hd.localPosition = new Vector3(0f, hipY + 0.72f, 0.01f);
        MakePrim("Skull", hd, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.21f, 0.24f, 0.22f), Quaternion.identity, skin, false);
        MakePrim("Hair", hd, PrimitiveType.Sphere, new Vector3(0f, 0.05f, -0.02f), new Vector3(0.22f, 0.18f, 0.22f), Quaternion.identity, hair, false);
        MakePrim("EyeL", hd, PrimitiveType.Sphere, new Vector3(-0.045f, 0.015f, 0.095f), Vector3.one * 0.025f, Quaternion.identity, mIron, false);
        MakePrim("EyeR", hd, PrimitiveType.Sphere, new Vector3(0.045f, 0.015f, 0.095f), Vector3.one * 0.025f, Quaternion.identity, mIron, false);
        Transform rArm = new GameObject("RArm").transform; rArm.SetParent(h.transform, false); rArm.localPosition = new Vector3(0.21f, hipY + 0.46f, 0f);
        MakePrim("ArmR", rArm, PrimitiveType.Capsule, new Vector3(0f, -0.22f, seated ? 0.14f : 0.04f), new Vector3(0.09f, 0.24f, 0.09f), Quaternion.Euler(seated ? -48f : -12f, 0f, -6f), shirt, false);
        MakePrim("ArmL", h.transform, PrimitiveType.Capsule, new Vector3(-0.21f, hipY + 0.24f, seated ? 0.12f : 0.04f), new Vector3(0.09f, 0.24f, 0.09f), Quaternion.Euler(seated ? -44f : -10f, 0f, 6f), shirt, false);
        if (withCup) MakePrim("TeaCup", rArm, PrimitiveType.Cylinder, new Vector3(-0.02f, -0.34f, 0.28f), new Vector3(0.07f, 0.06f, 0.07f), Quaternion.identity, mCupMat, false);
        for (int s = -1; s <= 1; s += 2)
        {
            if (seated) { MakePrim("Thigh", h.transform, PrimitiveType.Capsule, new Vector3(s * 0.10f, 0.06f, 0.20f), new Vector3(0.12f, 0.22f, 0.12f), Quaternion.Euler(86f, 0f, 0f), pants, false); MakePrim("Calf", h.transform, PrimitiveType.Capsule, new Vector3(s * 0.10f, -0.22f, 0.39f), new Vector3(0.10f, 0.22f, 0.10f), Quaternion.identity, pants, false); MakePrim("Shoe", h.transform, PrimitiveType.Cube, new Vector3(s * 0.10f, -0.44f, 0.45f), new Vector3(0.10f, 0.08f, 0.22f), Quaternion.identity, mShoe, false); }
            else { MakePrim("Leg", h.transform, PrimitiveType.Capsule, new Vector3(s * 0.095f, 0.46f, 0f), new Vector3(0.115f, 0.42f, 0.115f), Quaternion.identity, pants, false); MakePrim("Shoe", h.transform, PrimitiveType.Cube, new Vector3(s * 0.095f, 0.04f, 0.05f), new Vector3(0.10f, 0.08f, 0.22f), Quaternion.identity, mShoe, false); }
        }
        npcs.Add(new AddaNpc { root = h.transform, head = hd, rArm = rArm, phase = seed * 1.15f, line = AddaLines[seed % AddaLines.Length], seated = seated });
    }
    private void BuildFootpathFoodAndBenches()
    {
        Vector3 fd; Vector3 p0 = playerTf != null ? playerTf.position : Vector3.zero;
        BuildStreetFoodStall(FindFootpathSpot(p0 + new Vector3(14f, 0f, 10f), 2.2f, out fd), Quaternion.LookRotation(fd, Vector3.up), "MAMA CHAA ADDA", "Lebu Chaa & Singara", 30, 0);
        BuildStreetFoodStall(FindFootpathSpot(p0 + new Vector3(-16f, 0f, 14f), 2.0f, out fd), Quaternion.LookRotation(fd, Vector3.up), "DHAKA JHALMURI", "Spicy Jhalmuri", 25, 1);
        BuildStreetFoodStall(FindFootpathSpot(new Vector3(32f, 0f, 22f), 2.0f, out fd), Quaternion.LookRotation(fd, Vector3.up), "BHAPA PITHA", "Hot Bhapa Pitha", 35, 2);
        BuildStreetFoodStall(FindFootpathSpot(new Vector3(-28f, 0f, -24f), 2.0f, out fd), Quaternion.LookRotation(fd, Vector3.up), "DAAB SHORBOT", "Fresh Green Daab", 60, 3);
        for (int i = 0; i < stations.Count; i++) { Vector3 fp = FindFootpathSpot(stations[i].stairBottomPos + new Vector3(5f, 0f, 4f), 1.5f, out fd); BuildBenchWithAdda(fp, Quaternion.LookRotation(fd, Vector3.up), i); }
    }
    private void BuildStreetFoodStall(Vector3 pos, Quaternion rot, string title, string food, int price, int style)
    {
        GameObject m = new GameObject("FootpathStall_" + title.Replace(" ", "")); m.transform.SetParent(worldRoot, false); m.transform.position = pos; m.transform.rotation = rot;
        Material bodyM = (style == 0) ? mWood : ((style == 1) ? mMrtGreen : ((style == 2) ? mChiliRed : mCoconutGreen));
        MakePrim("Counter", m.transform, PrimitiveType.Cube, new Vector3(0f, 0.54f, 0f), new Vector3(2.3f, 1.05f, 1.05f), Quaternion.identity, bodyM, true);
        MakePrim("Roof", m.transform, PrimitiveType.Cube, new Vector3(0f, 2.50f, 0.10f), new Vector3(3.0f, 0.12f, 2.0f), Quaternion.Euler(10f, 0f, 0f), mTinRoof, false);
        MakePrim("Kettle", m.transform, PrimitiveType.Cylinder, new Vector3(-0.55f, 1.24f, 0.1f), new Vector3(0.36f, 0.22f, 0.36f), Quaternion.identity, mRailSteel, false);
        BuildTextSign(m.transform, new Vector3(0f, 2.86f, 0.85f), Quaternion.identity, new Vector3(2.8f, 0.66f, 0.14f), title, (style % 2 == 0) ? new Color(0.76f, 0.12f, 0.14f) : new Color(0.02f, 0.40f, 0.22f), Color.white, new Color(0.98f, 0.80f, 0.10f));
        SpawnRealisticHuman(m.transform, new Vector3(0f, 0f, -0.25f), 0f, 40 + style * 3, false, false);
        if (style == 0 || style == 2) for (int sp = 0; sp < 3; sp++) { Transform st = MakePrim("Steam", m.transform, PrimitiveType.Sphere, new Vector3(-0.55f, 1.48f, 0.1f), Vector3.one * 0.14f, Quaternion.identity, mSteamMat, false).transform; steams.Add(new SteamPuff { tf = st, origin = new Vector3(-0.55f, 1.48f, 0.1f), age = sp * 0.55f, life = 1.7f }); }
        stalls.Add(new StreetStall { pos = pos, name = title, food = food, price = price });
    }
    private void BuildBenchWithAdda(Vector3 pos, Quaternion rot, int idx)
    {
        GameObject b = new GameObject("CityAddaBench_" + idx); b.transform.SetParent(worldRoot, false); b.transform.position = pos; b.transform.rotation = rot;
        MakePrim("Seat", b.transform, PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(2.15f, 0.08f, 0.50f), Quaternion.identity, mWood, true);
        MakePrim("Back", b.transform, PrimitiveType.Cube, new Vector3(0f, 0.84f, -0.26f), new Vector3(2.15f, 0.36f, 0.07f), Quaternion.Euler(-12f, 0f, 0f), mWood, false);
        MakePrim("LegL", b.transform, PrimitiveType.Cube, new Vector3(-0.90f, 0.36f, 0f), new Vector3(0.09f, 0.72f, 0.50f), Quaternion.identity, mIron, false);
        MakePrim("LegR", b.transform, PrimitiveType.Cube, new Vector3(0.90f, 0.36f, 0f), new Vector3(0.09f, 0.72f, 0.50f), Quaternion.identity, mIron, false);
        benches.Add(new BenchSpot { root = b.transform, seatPos = b.transform.TransformPoint(new Vector3(0.58f, 0.52f, 0.06f)), seatRot = rot });
        SpawnRealisticHuman(b.transform, new Vector3(-0.52f, 0.52f, 0.04f), 14f, 10 + idx * 2, true, true);
    }
    private void ScanCityBikes()
    {
        bikeRoots.Clear();
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        { if (t == null || (worldRoot != null && t.IsChildOf(worldRoot))) continue; string n = t.name.ToLower(); if ((n.Contains("sportbike") || n.Contains("police bike") || n == "bike" || n.StartsWith("parkedbike")) && !n.Contains("shell") && !n.Contains("rider") && (t.parent == null || !t.parent.name.ToLower().Contains("bike"))) bikeRoots.Add(t); }
    }
    private Transform BuildSeatedOliverRider(Transform shellParent)
    {
        GameObject r = new GameObject("SeatedOliverBikeRider"); r.transform.SetParent(shellParent, false); r.transform.localPosition = new Vector3(0f, 0.84f, -0.22f);
        MakePrim("Torso", r.transform, PrimitiveType.Capsule, new Vector3(0f, 0.34f, 0.14f), new Vector3(0.34f, 0.26f, 0.22f), Quaternion.Euler(26f, 0f, 0f), mJacketRed, false);
        MakePrim("Helmet", r.transform, PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0.30f), new Vector3(0.27f, 0.26f, 0.30f), Quaternion.identity, mJacketRed, false);
        MakePrim("ArmL", r.transform, PrimitiveType.Capsule, new Vector3(-0.22f, 0.36f, 0.36f), new Vector3(0.095f, 0.25f, 0.095f), Quaternion.Euler(70f, 10f, 0f), mJacketRed, false);
        MakePrim("ArmR", r.transform, PrimitiveType.Capsule, new Vector3(0.22f, 0.36f, 0.36f), new Vector3(0.095f, 0.25f, 0.095f), Quaternion.Euler(70f, -10f, 0f), mJacketRed, false);
        MakePrim("LegL", r.transform, PrimitiveType.Capsule, new Vector3(-0.22f, -0.14f, 0.18f), new Vector3(0.11f, 0.34f, 0.11f), Quaternion.Euler(20f, 0f, 0f), mJeans, false);
        MakePrim("LegR", r.transform, PrimitiveType.Capsule, new Vector3(0.22f, -0.14f, 0.18f), new Vector3(0.11f, 0.34f, 0.11f), Quaternion.Euler(20f, 0f, 0f), mJeans, false);
        return r.transform;
    }
    private void UpdateBikePosture(float dt)
    {
        bikeScanTimer -= dt; if (bikeScanTimer <= 0f) { ScanCityBikes(); bikeScanTimer = 3.5f; }
        Transform det = null;
        if (playerTf != null && !ridingMetro && !sittingBench && !ExternalVehicleLock && !RealisticDesiVehiclesAndRidersUpgrade.PlayerDrivingDesi)
        {
            bool inVeh = (oliverCtrl != null && !oliverCtrl.enabled) || (playerCC != null && !playerCC.enabled);
            if (inVeh) { float best = 6.25f; for (int i = 0; i < bikeRoots.Count; i++) { var b = bikeRoots[i]; if (b == null) continue; float sq = (b.position - playerTf.position).sqrMagnitude; if (sq < best) { best = sq; det = b; } } }
        }
        if (det != activeBike)
        {
            RestoreBikeRiderState(); activeBike = det;
            if (activeBike != null)
            {
                activeBikeShell = activeBike.Find("UpgradedBikeShell"); seatedOliverProxy = BuildSeatedOliverRider(activeBikeShell != null ? activeBikeShell : activeBike);
                foreach (var r in playerTf.GetComponentsInChildren<Renderer>(true)) { if (r != null && r.enabled && (seatedOliverProxy == null || !r.transform.IsChildOf(seatedOliverProxy))) { r.enabled = false; hiddenPlayerRends.Add(r); } }
                foreach (var t in activeBike.GetComponentsInChildren<Transform>(true)) { if (t != null && t.name == "BikeNPCRider" && t.gameObject.activeSelf) { t.gameObject.SetActive(false); hiddenNpcRiders.Add(t); } }
            }
        }
    }
    private void RestoreBikeRiderState()
    {
        for (int i = 0; i < hiddenPlayerRends.Count; i++) if (hiddenPlayerRends[i] != null) hiddenPlayerRends[i].enabled = true; hiddenPlayerRends.Clear();
        for (int i = 0; i < hiddenNpcRiders.Count; i++) if (hiddenNpcRiders[i] != null) hiddenNpcRiders[i].gameObject.SetActive(true); hiddenNpcRiders.Clear();
        if (seatedOliverProxy != null) { Destroy(seatedOliverProxy.gameObject); seatedOliverProxy = null; } activeBike = null; activeBikeShell = null; stuckTimer = 0f;
    }
    private void PlayPAAnnouncement(string msg, bool isDoorBeep)
    {
        paBannerMsg = msg; paTimer = 5.5f; if (paSrc == null) return;
        if (isDoorBeep && doorBeepClip != null) paSrc.PlayOneShot(doorBeepClip, 0.58f); else if (chimeClip != null) paSrc.PlayOneShot(chimeClip, 0.68f);
    }
    private void ApplyDoors(int stIdx, float amt)
    {
        if (stIdx >= 0 && stIdx < stations.Count) { var st = stations[stIdx]; if (st.doorL != null) st.doorL.localPosition = st.doorLClosed + new Vector3(0f, 0f, -amt * 3.1f); if (st.doorR != null) st.doorR.localPosition = st.doorRClosed + new Vector3(0f, 0f, amt * 3.1f); }
        for (int i = 0; i < coachDoorsL.Count; i++) { if (coachDoorsL[i] != null) coachDoorsL[i].localPosition = coachDoorsLBase[i] + new Vector3(0f, 0f, -amt * 0.85f); if (coachDoorsR[i] != null) coachDoorsR[i].localPosition = coachDoorsRBase[i] + new Vector3(0f, 0f, amt * 0.85f); }
    }
    private void UpdateMetroTrainAndSound(float dt)
    {
        if (trainCoaches.Count < 4 || stations.Count < 4) return;
        if (trainStopped)
        {
            trainSpeed = 0f; stationStopTimer -= dt; bool closing = (stationStopTimer <= 1.7f);
            if (closing && !doorBeepPlayed) { doorBeepPlayed = true; if (ridingMetro || FindBoardableStation() != null) PlayPAAnnouncement("PA: Dorja bondho hocche, shabdhane daraben | Doors closing!", true); }
            doorOpenAmt = Mathf.MoveTowards(doorOpenAmt, closing ? 0f : 1f, dt * 2.2f); ApplyDoors(curStationIdx, doorOpenAmt);
            if (stationStopTimer <= 0f)
            {
                ApplyDoors(curStationIdx, 0f); trainStopped = false; doorBeepPlayed = false;
                if (curStationIdx == 3) trainDir = -1; else if (curStationIdx == 0) trainDir = 1; nextStationIdx = curStationIdx + trainDir;
                if (ridingMetro) PlayPAAnnouncement("PA: Agami Station " + StationBangla[nextStationIdx] + " | Next: " + stations[nextStationIdx].name, false);
            }
        }
        else
        {
            float targetS = stations[nextStationIdx].routeS; float dist = Mathf.Abs(targetS - trainS);
            float wantSpd = (dist < 22f) ? Mathf.Clamp(dist * 1.2f, 2.8f, 28f) : 28f;
            trainSpeed = Mathf.MoveTowards(trainSpeed, wantSpd, dt * 13f); trainS = Mathf.MoveTowards(trainS, targetS, trainSpeed * dt);
            if (Mathf.Abs(trainS - targetS) < 0.1f)
            {
                trainS = targetS; trainSpeed = 0f; trainStopped = true; curStationIdx = nextStationIdx; stationStopTimer = 8.0f; doorOpenAmt = 0f; doorBeepPlayed = false;
                if (ridingMetro || FindBoardableStation() != null) PlayPAAnnouncement("PA: " + StationBangla[curStationIdx] + " Station! Dorja khulche | Press [F] to Board/Exit", false);
            }
        }
        PositionAllCoaches();
        if (metroMoveSrc != null && camTf != null && trainCoaches.Count > 1)
        {
            float d = Vector3.Distance(camTf.position, trainCoaches[1].position); float sn = Mathf.Clamp01(trainSpeed / 26f);
            metroMoveSrc.volume = Mathf.Lerp(metroMoveSrc.volume, ridingMetro ? (0.14f + sn * 0.34f) : (d < 50f ? (1f - d / 50f) * (0.08f + sn * 0.36f) : 0f), dt * 4f);
            metroMoveSrc.pitch = Mathf.Lerp(metroMoveSrc.pitch, 0.72f + sn * 0.56f, dt * 3f);
        }
    }
    private MetroStation FindBoardableStation()
    {
        if (playerTf == null || !trainStopped || curStationIdx < 0 || curStationIdx >= stations.Count) return null;
        var st = stations[curStationIdx];
        bool onPlat = Vector3.Distance(playerTf.position, st.platformPos) < 16f && Mathf.Abs(playerTf.position.y - st.platformPos.y) < 4f;
        bool atGate = Vector3.Distance(playerTf.position, st.stairBottomPos) < 6.5f;
        return (onPlat || atGate) ? st : null;
    }
    private MetroStation FindNearestTicketCounter()
    { if (playerTf == null) return null; for (int i = 0; i < stations.Count; i++) if (Vector3.Distance(playerTf.position, stations[i].ticketCounterPos) < 4.5f) return stations[i]; return null; }
    private StreetStall FindNearestStall(float maxD)
    { if (playerTf == null) return null; StreetStall best = null; float bSq = maxD * maxD; for (int i = 0; i < stalls.Count; i++) { float sq = (stalls[i].pos - playerTf.position).sqrMagnitude; if (sq < bSq) { bSq = sq; best = stalls[i]; } } return best; }
    private BenchSpot FindNearestBench(float maxD)
    { if (playerTf == null) return null; BenchSpot best = null; float bSq = maxD * maxD; for (int i = 0; i < benches.Count; i++) { float sq = (benches[i].seatPos - playerTf.position).sqrMagnitude; if (sq < bSq) { bSq = sq; best = benches[i]; } } return best; }
    private void BoardMetro()
    {
        if (playerTf == null) return; if (sittingBench) ExitBench();
        ridingMetro = true; metroCamMode = 0; camYawOff = 0f; camPitchOff = 6f;
        if (oliverCtrl != null) oliverCtrl.enabled = false; if (playerCC != null) playerCC.enabled = false; PauseExternalCameras(true);
        PlayPAAnnouncement("PA: Dhaka Metro Rail (MRT-6) e shagotom! [V] Change View | Drag Mouse: Look", false);
    }
    private void ExitMetro()
    {
        if (!ridingMetro || playerTf == null) return;
        if (!trainStopped) { ShowNotice("Train cholche! " + stations[nextStationIdx].name + " station e thamle namte parben.", 3.2f); return; }
        ridingMetro = false; playerTf.position = stations[curStationIdx].platformPos + new Vector3(0f, 0.35f, 0f);
        if (playerCC != null) playerCC.enabled = true; if (oliverCtrl != null) oliverCtrl.enabled = true; PauseExternalCameras(false);
        PlayPAAnnouncement("PA: Apni " + StationBangla[curStationIdx] + " Station e nemechen!", false);
    }
    private void SitOnBench(BenchSpot b)
    { if (playerTf == null || b == null) return; sittingBench = true; activeBench = b; savedSitPos = playerTf.position; if (oliverCtrl != null) oliverCtrl.enabled = false; if (playerCC != null) playerCC.enabled = false; playerTf.position = b.seatPos - Vector3.up * 0.35f; playerTf.rotation = b.seatRot; ShowNotice("Footpath Adda! Press [C] to Stand Up.", 3.2f); }
    private void ExitBench()
    { if (!sittingBench) return; sittingBench = false; if (playerTf != null) playerTf.position = savedSitPos; if (playerCC != null) playerCC.enabled = true; if (oliverCtrl != null) oliverCtrl.enabled = true; activeBench = null; }
    private void ShowNotice(string m, float dur) { noticeMsg = m; noticeTimer = dur; }
    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f); float t = Time.time;
        if (playerTf == null) LocatePlayerAndCamera();
        if (noticeTimer > 0f) noticeTimer -= dt; if (paTimer > 0f) paTimer -= dt;
        IsPlayerInMetroOrBike = ridingMetro || activeBike != null || sittingBench;
        UpdateBikePosture(dt); UpdateMetroTrainAndSound(dt);
        for (int i = 0; i < npcs.Count; i++) { var a = npcs[i]; if (a.head != null) a.head.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.2f + a.phase) * 6f, Mathf.Sin(t + a.phase) * 20f, 0f); if (a.rArm != null) a.rArm.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.5f + a.phase) * 9f, 0f, 0f); }
        for (int i = 0; i < steams.Count; i++) { var sp = steams[i]; if (sp.tf == null) continue; sp.age += dt; if (sp.age >= sp.life) sp.age = 0f; float f = sp.age / sp.life; sp.tf.localPosition = sp.origin + new Vector3(Mathf.Sin(t * 2f + i) * 0.1f * f, f * 0.9f, 0f); sp.tf.localScale = Vector3.one * Mathf.Lerp(0.1f, 0.26f, f) * (1f - f * 0.5f); }
        var kb = Keyboard.current; if (kb == null || ExternalVehicleLock) return;
        bool fKey = kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
        if (ridingMetro)
        {
            if (kb.vKey.wasPressedThisFrame) { metroCamMode = (metroCamMode + 1) % 3; camYawOff = 0f; ShowNotice("Metro View: " + (metroCamMode == 0 ? "Panoramic City Skyline" : (metroCamMode == 1 ? "Front Driver Track View" : "High Aerial Drone")), 2.6f); }
            if (fKey) ExitMetro();
        }
        else if (activeBike == null && !RealisticDesiVehiclesAndRidersUpgrade.PlayerDrivingDesi)
        {
            if (fKey && FindBoardableStation() != null) BoardMetro();
            else if (kb.eKey.wasPressedThisFrame)
            {
                MetroStation tc = FindNearestTicketCounter();
                if (tc != null) { singleTickets++; if (paSrc != null && chimeClip != null) paSrc.PlayOneShot(chimeClip, 0.55f); ShowNotice("MRT Ticket Bought at " + tc.name + "! Total: " + singleTickets, 3.6f); }
                else { StreetStall st = FindNearestStall(4.5f); if (st != null) { if (paSrc != null && sizzleClip != null) paSrc.PlayOneShot(sizzleClip, 0.65f); ShowNotice("Ate " + st.food + " at " + st.name + " (Tk " + st.price + ")!", 3.6f); } }
            }
            else if (kb.cKey.wasPressedThisFrame) { if (sittingBench) ExitBench(); else { BenchSpot nb = FindNearestBench(2.8f); if (nb != null) SitOnBench(nb); } }
        }
    }
    private void LateUpdate()
    {
        if (mainCam == null && Camera.main != null) { mainCam = Camera.main; camTf = mainCam.transform; }
        if (ridingMetro && trainCoaches.Count >= 4 && playerTf != null)
        {
            Transform midCoach = trainCoaches[trainDir > 0 ? 2 : 1]; Transform leadCoach = trainCoaches[trainDir > 0 ? 3 : 0];
            playerTf.position = midCoach.position + Vector3.up * 1.1f;
            var ms = Mouse.current; if (ms != null && (ms.leftButton.isPressed || ms.rightButton.isPressed)) { Vector2 d = ms.delta.ReadValue(); camYawOff = Mathf.Clamp(camYawOff + d.x * 0.25f, -150f, 150f); camPitchOff = Mathf.Clamp(camPitchOff - d.y * 0.18f, -15f, 32f); }
            if (camTf != null)
            {
                mainCam.farClipPlane = Mathf.Max(mainCam.farClipPlane, 900f);
                Vector3 travelFwd = leadCoach.forward * (trainDir > 0 ? 1f : -1f); Vector3 rt = Vector3.Cross(Vector3.up, travelFwd);
                Vector3 wantPos, lookAt;
                if (metroCamMode == 0) { Vector3 orbit = Quaternion.Euler(camPitchOff, camYawOff, 0f) * (-travelFwd * 15.5f + rt * 6.2f + Vector3.up * 5.6f); wantPos = midCoach.position + orbit; lookAt = leadCoach.position + travelFwd * 14f + Vector3.up * 1.8f; }
                else if (metroCamMode == 1) { wantPos = leadCoach.position + travelFwd * 4.4f + Vector3.up * 2.8f; lookAt = wantPos + Quaternion.Euler(camPitchOff, camYawOff, 0f) * (travelFwd * 48f - Vector3.up * 4.0f); }
                else { wantPos = midCoach.position - travelFwd * 24f + rt * 15f + Vector3.up * 13.5f; lookAt = midCoach.position + travelFwd * 8f + Vector3.up * 1.6f; }
                camTf.position = Vector3.Lerp(camTf.position, wantPos, Time.deltaTime * 7.5f); camTf.LookAt(lookAt);
            }
        }
    }
    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
        if (boxStyle == null)
        {
            int fs = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.020f), 12, 18);
            boxStyle = new GUIStyle(GUI.skin.box) { normal = { background = darkTex } }; textStyle = new GUIStyle(GUI.skin.label) { fontSize = fs, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.96f, 0.98f, 0.84f, 1f) } };
            hudBoxStyle = new GUIStyle(GUI.skin.box) { normal = { background = greenTex } }; hudTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = fs + 1, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            hudSubStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(11, fs - 2), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.84f, 1f, 0.88f, 1f) } };
            bubBoxStyle = new GUIStyle(GUI.skin.box) { normal = { background = bubTex } }; bubTextStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(11, fs - 3), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.95f, 0.96f, 0.82f, 1f) } };
            paBoxStyle = new GUIStyle(GUI.skin.box) { normal = { background = paTex } }; paTextStyle = new GUIStyle(GUI.skin.label) { fontSize = fs, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        }
        if (ridingMetro && stations.Count >= 4)
        {
            float w = Mathf.Min(Screen.width * 0.86f, 800f); Rect hr = new Rect((Screen.width - w) * 0.5f, 52f, w, 66f); GUI.Box(hr, GUIContent.none, hudBoxStyle);
            string st = trainStopped ? ("STOPPED AT: " + stations[curStationIdx].name + "   |   PRESS [F] TO EXIT") : ("NEXT: " + stations[nextStationIdx].name + "   |   " + Mathf.RoundToInt(trainSpeed * 3.6f) + " KM/H");
            GUI.Label(new Rect(hr.x, hr.y + 4f, hr.width, 28f), "DHAKA METRO RAIL (MRT-6)   -   " + st, hudTitleStyle);
            GUI.Label(new Rect(hr.x, hr.y + 34f, hr.width, 24f), "UTTARA CENTER (AIRPORT) === MIRPUR 10 === FARMGATE === MOTIJHEEL   |   [V] View | Mouse: Look", hudSubStyle);
        }
        if (paTimer > 0f && !string.IsNullOrEmpty(paBannerMsg)) { float pw = Mathf.Min(Screen.width * 0.82f, 760f); Rect pr = new Rect((Screen.width - pw) * 0.5f, ridingMetro ? 124f : 52f, pw, 34f); GUI.Box(pr, GUIContent.none, paBoxStyle); GUI.Label(pr, paBannerMsg, paTextStyle); }
        else if (noticeTimer > 0f && !string.IsNullOrEmpty(noticeMsg)) { float nw = Mathf.Min(Screen.width * 0.78f, 680f); Rect nr = new Rect((Screen.width - nw) * 0.5f, ridingMetro ? 124f : 52f, nw, 34f); GUI.Box(nr, GUIContent.none, hudBoxStyle); GUI.Label(nr, noticeMsg, hudTitleStyle); }
        if (!ridingMetro && !ExternalVehicleLock)
        {
            string pr = ""; MetroStation bs = FindBoardableStation();
            if (bs != null) pr = "[F] Board Dhaka Metro Rail (Doors Open!)  |  " + bs.name;
            else if (FindNearestTicketCounter() != null) pr = "[E] Buy MRT-6 Ticket (Tk 40)";
            else { StreetStall st = FindNearestStall(4.5f); if (st != null) pr = "[E] Eat " + st.food + " at " + st.name + " (Tk " + st.price + ")"; else if (FindNearestBench(2.8f) != null) pr = "[C] Sit on Footpath Bench"; }
            if (!string.IsNullOrEmpty(pr)) { float pw = Mathf.Min(Screen.width * 0.78f, 660f); Rect r = new Rect((Screen.width - pw) * 0.5f, Screen.height - 96f, pw, 34f); GUI.Box(r, GUIContent.none, boxStyle); GUI.Label(r, pr, textStyle); }
        }
    }
    private void OnDestroy() { RestoreBikeRiderState(); PauseExternalCameras(false); if (darkTex != null) Destroy(darkTex); if (greenTex != null) Destroy(greenTex); if (bubTex != null) Destroy(bubTex); if (paTex != null) Destroy(paTex); }
}

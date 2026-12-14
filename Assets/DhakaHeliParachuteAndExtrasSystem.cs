using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
[DefaultExecutionOrder(550)]
public class DhakaHeliParachuteAndExtrasSystem : MonoBehaviour
{
    private class HelipadInfo { public string name; public Vector3 pos; public bool isRooftop; }
    private class FlyableHeli { public string name; public Transform root, mainRotor, tailRotor, pilotProxy, blurDisc, strobeTop; public Light searchLight; public GameObject searchCone; public Vector3 vel; public float yaw, pitch, roll, rpm; public bool lightOn; }
    private Transform worldRoot, playerTf, camTf, chuteRoot, brtcBusRoot, vipBeacon;
    private Camera mainCam;
    private MonoBehaviour oliverCtrl;
    private CharacterController playerCC;
    private AudioSource rotorSrc, windSrc, busSrc, sfxSrc;
    private AudioClip rotorClip, windClip, chuteOpenClip, fanfareClip, busLoopClip, hornClip;
    private readonly List<MonoBehaviour> pausedCamScripts = new List<MonoBehaviour>();
    private readonly List<HelipadInfo> helipads = new List<HelipadInfo>();
    private readonly List<FlyableHeli> helis = new List<FlyableHeli>();
    private readonly List<Renderer> hiddenPlayerRends = new List<Renderer>();
    private readonly List<Transform> windsocks = new List<Transform>();
    private readonly List<Renderer> padBeacons = new List<Renderer>();
    private FlyableHeli activeHeli;
    private bool skydiving = false, chuteOpen = false, ridingBus = false, vipActive = false, vipPicked = false;
    private int heliCamMode = 0, vipPickIdx = 0, vipDropIdx = 1, vipReward = 2000, heliMoney = 0, bullseyes = 0, busDir = 1;
    private float fallVelY = 0f, fallStartY = 0f, chuteYaw = 0f, busS = -40f, busLineX = 8f, noticeTimer = 0f, airTime = 0f, camOrbitYaw = 0f;
    private string noticeMsg = "", activeInputLabel = "HOVER";
    private Material mPadConcrete, mYellowH, mHeliRed, mHeliWhite, mHeliGreen, mHeliBlue, mDarkSteel, mSilver, mGlass, mBeaconRed, mBeaconGreen, mGoldGlow, mChuteRed, mChuteGreen, mChuteGold, mBusRed, mWood, mSearchConeMat, mSkin, mBlurMat;
    private GUIStyle boxStyle, titleStyle, subStyle, warnBox, warnText;
    private Texture2D darkTex, redTex;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (FindAnyObjectByType<DhakaHeliParachuteAndExtrasSystem>() != null) return;
        GameObject go = new GameObject("DhakaAviationRunner");
        go.AddComponent<DhakaHeliParachuteAndExtrasSystem>();
    }
    private IEnumerator Start()
    {
        InitMaterials(); InitAviationAudio();
        worldRoot = new GameObject("DhakaHeliAndSkyWorld").transform;
        yield return new WaitForSeconds(0.85f);
        LocatePlayerAndCamera();
        BuildGroundAndRooftopHelipads();
        BuildParachuteRig();
        BuildBrtcDoubleDeckerBus();
        vipBeacon = MakePrim("VIPHeliBeacon", worldRoot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.2f, 30f, 2.2f), Quaternion.identity, mGoldGlow, false).transform;
        vipBeacon.gameObject.SetActive(false);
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
        mPadConcrete = MakeMat(new Color(0.28f, 0.30f, 0.33f), 0.05f, 0.32f);
        mYellowH = MakeMat(new Color(0.98f, 0.80f, 0.08f), 0.05f, 0.55f, new Color(0.55f, 0.42f, 0.04f));
        mHeliRed = MakeMat(new Color(0.84f, 0.09f, 0.13f), 0.42f, 0.90f);
        mHeliWhite = MakeMat(new Color(0.96f, 0.97f, 0.99f), 0.32f, 0.92f);
        mHeliGreen = MakeMat(new Color(0.02f, 0.46f, 0.24f), 0.38f, 0.88f);
        mHeliBlue = MakeMat(new Color(0.07f, 0.22f, 0.58f), 0.44f, 0.90f);
        mDarkSteel = MakeMat(new Color(0.13f, 0.15f, 0.18f), 0.85f, 0.72f);
        mSilver = MakeMat(new Color(0.76f, 0.79f, 0.83f), 0.90f, 0.88f);
        mGlass = MakeMat(new Color(0.07f, 0.24f, 0.36f), 0.30f, 0.98f);
        mBeaconRed = MakeMat(Color.red, 0.1f, 0.9f, Color.red * 3.2f);
        mBeaconGreen = MakeMat(Color.green, 0.1f, 0.9f, Color.green * 2.8f);
        mGoldGlow = MakeMat(new Color(1.0f, 0.82f, 0.12f), 0.1f, 0.9f, new Color(2.8f, 2.0f, 0.2f));
        mChuteRed = MakeMat(new Color(0.90f, 0.12f, 0.16f), 0.02f, 0.30f);
        mChuteGreen = MakeMat(new Color(0.04f, 0.56f, 0.26f), 0.02f, 0.30f);
        mChuteGold = MakeMat(new Color(0.98f, 0.78f, 0.12f), 0.02f, 0.30f);
        mBusRed = MakeMat(new Color(0.82f, 0.09f, 0.12f), 0.28f, 0.78f);
        mWood = MakeMat(new Color(0.46f, 0.26f, 0.14f), 0.02f, 0.32f);
        mSearchConeMat = MakeMat(new Color(1.0f, 0.96f, 0.76f), 0f, 0.9f, new Color(1.6f, 1.5f, 1.0f));
        mSkin = MakeMat(new Color(0.75f, 0.55f, 0.39f), 0f, 0.24f);
        mBlurMat = MakeMat(new Color(0.22f, 0.24f, 0.26f, 0.28f), 0.1f, 0.8f);
        darkTex = MakeTex(new Color(0.04f, 0.07f, 0.12f, 0.88f)); redTex = MakeTex(new Color(0.74f, 0.08f, 0.12f, 0.92f));
    }
    private Texture2D MakeTex(Color c) { Texture2D t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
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
                { if (mb == null || mb == this || !mb.enabled) continue; string ns = mb.GetType().Namespace ?? ""; if (ns.StartsWith("UnityEngine")) continue; mb.enabled = false; pausedCamScripts.Add(mb); }
                if (mainCam.transform.parent != null)
                    foreach (var mb in mainCam.transform.parent.GetComponents<MonoBehaviour>())
                    { if (mb == null || mb == this || !mb.enabled) continue; string ns = mb.GetType().Namespace ?? ""; if (ns.StartsWith("UnityEngine")) continue; mb.enabled = false; pausedCamScripts.Add(mb); }
            }
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            { if (mb == null || mb == this || !mb.enabled) continue; string tn = mb.GetType().Name; if (tn.Contains("CameraFollow") || tn.Contains("CamFollow") || tn.Contains("CameraController") || tn.Contains("OrbitCam")) { mb.enabled = false; pausedCamScripts.Add(mb); } }
        }
        else { for (int i = 0; i < pausedCamScripts.Count; i++) if (pausedCamScripts[i] != null) pausedCamScripts[i].enabled = true; pausedCamScripts.Clear(); }
    }
    private void InitAviationAudio()
    {
        rotorClip = BuildHeliRotorClip(); windClip = BuildWindLoopClip(); chuteOpenClip = BuildChuteOpenClip(); fanfareClip = BuildFanfareClip(); busLoopClip = BuildBusLoopClip(); hornClip = BuildHornClip();
        rotorSrc = gameObject.AddComponent<AudioSource>(); rotorSrc.clip = rotorClip; rotorSrc.loop = true; rotorSrc.spatialBlend = 0f; rotorSrc.playOnAwake = false; rotorSrc.volume = 0f; rotorSrc.Play();
        windSrc = gameObject.AddComponent<AudioSource>(); windSrc.clip = windClip; windSrc.loop = true; windSrc.spatialBlend = 0f; windSrc.playOnAwake = false; windSrc.volume = 0f; windSrc.Play();
        busSrc = gameObject.AddComponent<AudioSource>(); busSrc.clip = busLoopClip; busSrc.loop = true; busSrc.spatialBlend = 0f; busSrc.playOnAwake = false; busSrc.volume = 0f; busSrc.Play();
        sfxSrc = gameObject.AddComponent<AudioSource>(); sfxSrc.loop = false; sfxSrc.spatialBlend = 0f; sfxSrc.playOnAwake = false;
    }
    private AudioClip BuildHeliRotorClip()
    {
        int sr = 22050, len = sr * 2; float[] d = new float[len]; System.Random rng = new System.Random(808); float lp = 0f, lp2 = 0f;
        for (int i = 0; i < len; i++)
        { float t = (float)i / sr; float wn = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.08f * (wn - lp); lp2 += 0.25f * (wn - lp2); float chop = Mathf.Exp(-((t * 11.5f) % 1f) * 6.5f); float th = (Mathf.Sin(t * 58f * Mathf.PI * 2f) * 0.55f + lp * 1.4f) * (0.30f + 0.85f * chop); float tb = Mathf.Sin(t * 210f * Mathf.PI * 2f) * 0.08f + (lp2 - lp) * 0.25f + Mathf.Sin(t * 680f * Mathf.PI * 2f) * 0.05f; d[i] = Mathf.Clamp((th + tb) * 0.85f, -0.95f, 0.95f); }
        AudioClip c = AudioClip.Create("HeliRotorChop", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildWindLoopClip()
    {
        int sr = 22050, len = sr * 3; float[] d = new float[len]; System.Random rng = new System.Random(515); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float wn = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.11f * (wn - lp); d[i] = Mathf.Clamp(lp * (0.75f + 0.25f * Mathf.Sin(t * 2.2f)), -0.9f, 0.9f); }
        AudioClip c = AudioClip.Create("SkyWind", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildChuteOpenClip()
    {
        int sr = 22050, len = (int)(sr * 0.72f); float[] d = new float[len]; System.Random rng = new System.Random(919); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float wn = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.14f * (wn - lp); float sn = (t < 0.14f) ? Mathf.Sin((t / 0.14f) * Mathf.PI) * 1.4f : Mathf.Exp(-(t - 0.14f) * 5.2f); d[i] = Mathf.Clamp((lp * 1.9f + Mathf.Sin(t * 95f * Mathf.PI * 2f) * 0.45f) * sn, -0.95f, 0.95f); }
        AudioClip c = AudioClip.Create("ChuteOpen", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildFanfareClip()
    {
        int sr = 22050, len = (int)(sr * 0.85f); float[] d = new float[len]; float[] ns = new float[] { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < len; i++) { float t = (float)i / sr; int k = Mathf.Clamp((int)(t / 0.20f), 0, 3); d[i] = Mathf.Sin(t * ns[k] * Mathf.PI * 2f) * Mathf.Exp(-(t - k * 0.20f) * 6f) * 0.42f; }
        AudioClip c = AudioClip.Create("Fanfare", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildBusLoopClip()
    {
        int sr = 22050, len = sr * 2; float[] d = new float[len]; System.Random rng = new System.Random(616); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float wn = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.04f * (wn - lp); d[i] = Mathf.Clamp((Mathf.Sin(t * 54f * Mathf.PI * 2f) * 0.26f + lp * 0.65f) * 0.7f, -0.85f, 0.85f); }
        AudioClip c = AudioClip.Create("BrtcBus", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip BuildHornClip()
    {
        int sr = 22050, len = (int)(sr * 0.55f); float[] d = new float[len];
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float e = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((0.55f - t) * 15f); d[i] = (Mathf.Sin(t * 392f * Mathf.PI * 2f) * 0.32f + Mathf.Sin(t * 493.88f * Mathf.PI * 2f) * 0.28f) * e; }
        AudioClip c = AudioClip.Create("BusHorn", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private float SampleGroundY(Vector3 pos, float fb)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(pos.x, 22f, pos.z), Vector3.down, 36f, ~0, QueryTriggerInteraction.Ignore);
        float best = fb; bool found = false;
        for (int i = 0; i < hits.Length; i++) { var h = hits[i]; if (h.collider == null || h.normal.y < 0.85f) continue; if (worldRoot != null && h.collider.transform.IsChildOf(worldRoot)) continue; string n = h.collider.name.ToLower(); if (n.Contains("water") || n.Contains("car") || n.Contains("bike") || n.Contains("ped") || n.Contains("citizen")) continue; if (h.point.y >= -0.3f && h.point.y <= 1.5f && (!found || h.point.y > best)) { best = h.point.y; found = true; } }
        return best;
    }
    private bool HasBuildingAt(Vector3 pos, float rad, float y)
    {
        Collider[] cols = Physics.OverlapSphere(new Vector3(pos.x, y, pos.z), rad, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < cols.Length; i++) { var c = cols[i]; if (c == null || (worldRoot != null && c.transform.IsChildOf(worldRoot))) continue; if (playerTf != null && (c.transform == playerTf || c.transform.IsChildOf(playerTf))) continue; string n = c.name.ToLower(); if (n.Contains("road") || n.Contains("asphalt") || n.Contains("ground") || n.Contains("floor") || n.Contains("sand") || n.Contains("water") || n.Contains("sidewalk") || n.Contains("curb") || n.Contains("stripe") || n.Contains("car") || n.Contains("bike") || n.Contains("ped") || n.Contains("citizen")) continue; if (c.bounds.size.y > 0.8f && c.bounds.max.y > 0.85f) return true; }
        return false;
    }
    private Vector3 FindClearHelipadSpot(Vector3 pref)
    {
        for (float r = 0f; r <= 65f; r += 6f)
        { int st = r < 1f ? 1 : 10; for (int i = 0; i < st; i++) { float a = i * Mathf.PI * 2f / st; Vector3 p = pref + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); if (Mathf.Abs(p.x) > 106f || Mathf.Abs(p.z) > 106f) continue; if (!HasBuildingAt(p, 6.2f, 3.5f) && !HasBuildingAt(p, 6.5f, 10.5f)) { p.y = SampleGroundY(p, 0.08f); return p; } } }
        pref.y = SampleGroundY(pref, 0.08f); return pref;
    }
    private void BuildGroundAndRooftopHelipads()
    {
        Vector3 p0 = playerTf != null ? playerTf.position : Vector3.zero;
        Vector3[] gPrefs = new Vector3[] { p0 + new Vector3(16f, 0f, 16f), new Vector3(-52f, 0f, 44f), new Vector3(54f, 0f, -46f) };
        string[] gNames = new string[] { "DHAKA CENTRAL HELIPAD", "UTTARA AIR BASE PAD", "MOTIJHEEL SKYPORT PAD" };
        Material[] hMats = new Material[] { mHeliRed, mHeliGreen, mHeliBlue };
        string[] hNames = new string[] { "Airbus H145 Dhaka Rescue", "Airbus H145 BD VIP", "Airbus H145 DMP Police" };
        for (int i = 0; i < 3; i++) { Vector3 gp = FindClearHelipadSpot(gPrefs[i]); BuildHelipadStructure(gNames[i], gp, false, false); SpawnRealisticHelicopter(hNames[i], gp + Vector3.up * 0.25f, hMats[i], mHeliWhite); }
        List<Bounds> roofs = new List<Bounds>();
        foreach (var col in FindObjectsByType<Collider>(FindObjectsSortMode.None))
        {
            if (col == null || !col.gameObject.activeInHierarchy || col.isTrigger || (worldRoot != null && col.transform.IsChildOf(worldRoot))) continue;
            string n = col.name.ToLower(); if (n.Contains("metro") || n.Contains("viaduct") || n.Contains("station") || n.Contains("tree") || n.Contains("palm") || n.Contains("water") || n.Contains("road") || n.Contains("plane") || n.Contains("beacon") || n.Contains("bridge") || n.Contains("arch")) continue;
            Bounds b = col.bounds; if (b.size.y >= 7.2f && b.max.y >= 8.0f && b.size.x >= 5.2f && b.size.z >= 5.2f && Mathf.Abs(b.center.x) < 105f && Mathf.Abs(b.center.z) < 105f) roofs.Add(b);
        }
        roofs.Sort((a, b) => b.max.y.CompareTo(a.max.y)); int added = 0;
        for (int i = 0; i < roofs.Count && added < 7; i++)
        {
            Vector3 rp = new Vector3(roofs[i].center.x, roofs[i].max.y + 0.05f, roofs[i].center.z); bool close = false;
            for (int k = 0; k < helipads.Count; k++) if (Vector2.Distance(new Vector2(helipads[k].pos.x, helipads[k].pos.z), new Vector2(rp.x, rp.z)) < 18f) { close = true; break; }
            if (close) continue; added++; BuildHelipadStructure("ROOFTOP TOWER PAD #" + added, rp, true, added <= 3);
            if (added == 1) SpawnRealisticHelicopter("Skyline Rooftop H145", rp + Vector3.up * 0.25f, mHeliRed, mYellowH);
        }
    }
    private void BuildHelipadStructure(string padName, Vector3 pos, bool isRoof, bool addCafe)
    {
        GameObject hp = new GameObject("Helipad_" + padName.Replace(" ", "_")); hp.transform.SetParent(worldRoot, false); hp.transform.position = pos;
        MakePrim("Deck", hp.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(9.6f, 0.24f, 9.6f), Quaternion.identity, mPadConcrete, true);
        MakePrim("RingOut", hp.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(7.6f, 0.03f, 7.6f), Quaternion.identity, mYellowH, false);
        MakePrim("RingIn", hp.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.27f, 0f), new Vector3(6.7f, 0.03f, 6.7f), Quaternion.identity, mPadConcrete, false);
        MakePrim("H_L", hp.transform, PrimitiveType.Cube, new Vector3(-1.35f, 0.30f, 0f), new Vector3(0.58f, 0.04f, 4.0f), Quaternion.identity, mYellowH, false);
        MakePrim("H_R", hp.transform, PrimitiveType.Cube, new Vector3(1.35f, 0.30f, 0f), new Vector3(0.58f, 0.04f, 4.0f), Quaternion.identity, mYellowH, false);
        MakePrim("H_M", hp.transform, PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f), new Vector3(2.8f, 0.04f, 0.58f), Quaternion.identity, mYellowH, false);
        for (int cx = -1; cx <= 1; cx += 2) for (int cz = -1; cz <= 1; cz += 2) padBeacons.Add(MakePrim("Beacon", hp.transform, PrimitiveType.Sphere, new Vector3(cx * 4.4f, 0.42f, cz * 4.4f), Vector3.one * 0.36f, Quaternion.identity, (cx * cz > 0) ? mBeaconRed : mBeaconGreen, false).GetComponent<Renderer>());
        MakePrim("WindPole", hp.transform, PrimitiveType.Cylinder, new Vector3(4.4f, 1.8f, -4.4f), new Vector3(0.10f, 1.7f, 0.10f), Quaternion.identity, mDarkSteel, false);
        windsocks.Add(MakePrim("Windsock", hp.transform, PrimitiveType.Cylinder, new Vector3(4.95f, 3.35f, -4.4f), new Vector3(0.32f, 0.72f, 0.32f), Quaternion.Euler(0f, 0f, 90f), mHeliRed, false).transform);
        if (isRoof) { MakePrim("JumpDeck", hp.transform, PrimitiveType.Cube, new Vector3(0f, 0.22f, 5.4f), new Vector3(2.8f, 0.16f, 2.2f), Quaternion.identity, mYellowH, true); if (addCafe) { MakePrim("CafeT", hp.transform, PrimitiveType.Cylinder, new Vector3(-3.6f, 0.65f, -3.5f), new Vector3(1.1f, 0.45f, 1.1f), Quaternion.identity, mWood, false); MakePrim("CafeU", hp.transform, PrimitiveType.Cylinder, new Vector3(-3.6f, 2.7f, -3.5f), new Vector3(2.4f, 0.12f, 2.4f), Quaternion.identity, mHeliGreen, false); } }
        helipads.Add(new HelipadInfo { name = padName, pos = pos + Vector3.up * 0.30f, isRooftop = isRoof });
    }
    private void SpawnRealisticHelicopter(string hName, Vector3 pos, Material bodyM, Material trimM)
    {
        GameObject h = new GameObject("FlyableHeli_" + hName.Replace(" ", "")); h.transform.SetParent(worldRoot, false); h.transform.position = pos;
        for (int s = -1; s <= 1; s += 2)
        {
            MakePrim("SkidRail", h.transform, PrimitiveType.Cylinder, new Vector3(s * 1.24f, 0.12f, 0.35f), new Vector3(0.14f, 2.25f, 0.14f), Quaternion.Euler(90f, 0f, 0f), mDarkSteel, false);
            MakePrim("SkidTip", h.transform, PrimitiveType.Cylinder, new Vector3(s * 1.24f, 0.28f, 2.75f), new Vector3(0.13f, 0.35f, 0.13f), Quaternion.Euler(48f, 0f, 0f), mSilver, false);
            MakePrim("SkidStep", h.transform, PrimitiveType.Cube, new Vector3(s * 1.38f, 0.38f, 0.45f), new Vector3(0.20f, 0.05f, 1.65f), Quaternion.identity, mSilver, false);
            MakePrim("StrutF", h.transform, PrimitiveType.Cylinder, new Vector3(s * 1.02f, 0.56f, 1.15f), new Vector3(0.10f, 0.52f, 0.10f), Quaternion.Euler(0f, 0f, s * 28f), mDarkSteel, false);
            MakePrim("StrutB", h.transform, PrimitiveType.Cylinder, new Vector3(s * 1.02f, 0.56f, -0.75f), new Vector3(0.10f, 0.52f, 0.10f), Quaternion.Euler(0f, 0f, s * 28f), mDarkSteel, false);
            MakePrim("SideDoorWin", h.transform, PrimitiveType.Cube, new Vector3(s * 1.12f, 1.56f, 0.35f), new Vector3(0.08f, 0.68f, 1.75f), Quaternion.identity, mGlass, false);
            MakePrim("NavLight", h.transform, PrimitiveType.Sphere, new Vector3(s * 1.22f, 1.25f, 0.65f), Vector3.one * 0.16f, Quaternion.identity, (s < 0) ? mBeaconRed : mBeaconGreen, false);
            MakePrim("TurbinePod", h.transform, PrimitiveType.Capsule, new Vector3(s * 0.48f, 2.38f, -0.25f), new Vector3(0.56f, 1.35f, 0.56f), Quaternion.Euler(90f, 0f, 0f), trimM, false);
            MakePrim("Exhaust", h.transform, PrimitiveType.Cylinder, new Vector3(s * 0.48f, 2.36f, -1.62f), new Vector3(0.28f, 0.35f, 0.28f), Quaternion.Euler(90f, s * 14f, 0f), mSilver, false);
        }
        MakePrim("MainFuselage", h.transform, PrimitiveType.Capsule, new Vector3(0f, 1.48f, 0.15f), new Vector3(2.22f, 2.45f, 1.65f), Quaternion.Euler(90f, 0f, 0f), bodyM, true);
        MakePrim("BellyFairing", h.transform, PrimitiveType.Sphere, new Vector3(0f, 1.02f, 0.30f), new Vector3(2.15f, 0.85f, 4.10f), Quaternion.identity, trimM, false);
        MakePrim("LiveryStripe", h.transform, PrimitiveType.Capsule, new Vector3(0f, 1.24f, 0.20f), new Vector3(2.28f, 2.25f, 0.45f), Quaternion.Euler(90f, 0f, 0f), trimM, false);
        MakePrim("NoseCone", h.transform, PrimitiveType.Sphere, new Vector3(0f, 1.28f, 2.45f), new Vector3(1.88f, 1.15f, 2.25f), Quaternion.Euler(8f, 0f, 0f), bodyM, false);
        MakePrim("BubbleCanopy", h.transform, PrimitiveType.Sphere, new Vector3(0f, 1.68f, 1.78f), new Vector3(1.96f, 1.32f, 2.35f), Quaternion.Euler(-12f, 0f, 0f), mGlass, false);
        MakePrim("CanopyPillarL", h.transform, PrimitiveType.Cylinder, new Vector3(-0.62f, 1.82f, 2.45f), new Vector3(0.06f, 0.65f, 0.06f), Quaternion.Euler(42f, -12f, 0f), mDarkSteel, false);
        MakePrim("CanopyPillarR", h.transform, PrimitiveType.Cylinder, new Vector3(0.62f, 1.82f, 2.45f), new Vector3(0.06f, 0.65f, 0.06f), Quaternion.Euler(42f, 12f, 0f), mDarkSteel, false);
        MakePrim("EngineCowling", h.transform, PrimitiveType.Capsule, new Vector3(0f, 2.36f, -0.30f), new Vector3(1.25f, 1.65f, 0.82f), Quaternion.Euler(90f, 0f, 0f), bodyM, false);
        MakePrim("TailBoom", h.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.66f, -4.15f), new Vector3(0.48f, 2.95f, 0.56f), Quaternion.Euler(88f, 0f, 0f), bodyM, false);
        MakePrim("TailStripe", h.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.66f, -3.55f), new Vector3(0.54f, 0.35f, 0.60f), Quaternion.Euler(88f, 0f, 0f), trimM, false);
        MakePrim("HStab", h.transform, PrimitiveType.Cube, new Vector3(0f, 1.68f, -5.25f), new Vector3(2.85f, 0.10f, 0.68f), Quaternion.identity, trimM, false);
        MakePrim("HStabTipL", h.transform, PrimitiveType.Cube, new Vector3(-1.42f, 1.82f, -5.28f), new Vector3(0.08f, 0.62f, 0.65f), Quaternion.identity, bodyM, false);
        MakePrim("HStabTipR", h.transform, PrimitiveType.Cube, new Vector3(1.42f, 1.82f, -5.28f), new Vector3(0.08f, 0.62f, 0.65f), Quaternion.identity, bodyM, false);
        MakePrim("VFin", h.transform, PrimitiveType.Cube, new Vector3(0f, 2.48f, -6.95f), new Vector3(0.24f, 2.25f, 1.15f), Quaternion.Euler(-20f, 0f, 0f), bodyM, false);
        MakePrim("FenestronRing", h.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.02f, -6.85f), new Vector3(1.22f, 0.22f, 1.22f), Quaternion.Euler(0f, 0f, 90f), trimM, false);
        Transform strobe = MakePrim("TailStrobe", h.transform, PrimitiveType.Sphere, new Vector3(0f, 3.62f, -7.35f), Vector3.one * 0.22f, Quaternion.identity, mBeaconRed, false).transform;
        MakePrim("RotorMast", h.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.94f, 0.10f), new Vector3(0.24f, 0.45f, 0.24f), Quaternion.identity, mDarkSteel, false);
        MakePrim("Swashplate", h.transform, PrimitiveType.Cylinder, new Vector3(0f, 3.18f, 0.10f), new Vector3(0.55f, 0.12f, 0.55f), Quaternion.identity, mSilver, false);
        Transform mr = new GameObject("MainRotorHub").transform; mr.SetParent(h.transform, false); mr.localPosition = new Vector3(0f, 3.36f, 0.10f);
        MakePrim("HubCap", mr, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.62f, 0.26f, 0.62f), Quaternion.identity, mDarkSteel, false);
        for (int b = 0; b < 4; b++)
        {
            Transform bl = new GameObject("Blade_" + b).transform; bl.SetParent(mr, false); bl.localRotation = Quaternion.Euler(0f, b * 90f, 0f);
            MakePrim("MainBlade", bl, PrimitiveType.Cube, new Vector3(0f, 0f, 2.75f), new Vector3(0.32f, 0.05f, 5.2f), Quaternion.Euler(0f, 0f, 5f), mDarkSteel, false);
            MakePrim("BladeTip", bl, PrimitiveType.Cube, new Vector3(0f, 0.01f, 5.15f), new Vector3(0.33f, 0.055f, 0.45f), Quaternion.Euler(0f, 0f, 5f), mYellowH, false);
        }
        Transform blur = MakePrim("RotorBlurDisc", mr, PrimitiveType.Cylinder, Vector3.zero, new Vector3(10.6f, 0.02f, 10.6f), Quaternion.identity, mBlurMat, false).transform; blur.gameObject.SetActive(false);
        Transform tr = new GameObject("TailRotorHub").transform; tr.SetParent(h.transform, false); tr.localPosition = new Vector3(0.26f, 2.02f, -6.85f);
        MakePrim("TBlade1", tr, PrimitiveType.Cube, Vector3.zero, new Vector3(0.06f, 0.96f, 0.16f), Quaternion.identity, mYellowH, false);
        MakePrim("TBlade2", tr, PrimitiveType.Cube, Vector3.zero, new Vector3(0.06f, 0.16f, 0.96f), Quaternion.identity, mYellowH, false);
        GameObject pilot = new GameObject("PilotOliver"); pilot.transform.SetParent(h.transform, false); pilot.transform.localPosition = new Vector3(0f, 1.44f, 1.45f);
        MakePrim("PilotTorso", pilot.transform, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.34f, 0.24f, 0.22f), Quaternion.identity, mHeliRed, false);
        MakePrim("PilotHead", pilot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0f), Vector3.one * 0.24f, Quaternion.identity, mSkin, false);
        pilot.SetActive(false);
        GameObject slObj = new GameObject("HeliSearchLight"); slObj.transform.SetParent(h.transform, false); slObj.transform.localPosition = new Vector3(0f, 0.85f, 2.55f); slObj.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);
        Light sl = slObj.AddComponent<Light>(); sl.type = LightType.Spot; sl.range = 100f; sl.spotAngle = 44f; sl.intensity = 20f; sl.color = new Color(1f, 0.96f, 0.84f); sl.enabled = false;
        GameObject cone = MakePrim("SearchCone", slObj.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 7.5f), new Vector3(1.8f, 7.5f, 1.8f), Quaternion.Euler(90f, 0f, 0f), mSearchConeMat, false); cone.SetActive(false);
        helis.Add(new FlyableHeli { name = hName, root = h.transform, mainRotor = mr, tailRotor = tr, pilotProxy = pilot.transform, blurDisc = blur, strobeTop = strobe, searchLight = sl, searchCone = cone });
    }
    private void BuildParachuteRig()
    {
        GameObject ch = new GameObject("DhakaParachuteCanopy"); ch.transform.SetParent(worldRoot, false); chuteRoot = ch.transform;
        Material[] cols = new Material[] { mChuteGreen, mChuteRed, mChuteGold, mChuteGreen, mChuteRed };
        for (int i = -2; i <= 2; i++)
        {
            float ang = i * 16f, x = i * 0.96f, y = 3.85f - Mathf.Abs(i) * 0.26f;
            MakePrim("Panel_" + i, chuteRoot, PrimitiveType.Cube, new Vector3(x, y, 0f), new Vector3(1.02f, 0.14f, 2.35f), Quaternion.Euler(0f, 0f, -ang), cols[i + 2], false);
            MakePrim("LineL_" + i, chuteRoot, PrimitiveType.Cylinder, new Vector3(x * 0.55f, y * 0.58f, 0.55f), new Vector3(0.025f, 1.55f, 0.025f), Quaternion.Euler(-12f, 0f, -i * 14f), mDarkSteel, false);
            MakePrim("LineR_" + i, chuteRoot, PrimitiveType.Cylinder, new Vector3(x * 0.55f, y * 0.58f, -0.55f), new Vector3(0.025f, 1.55f, 0.025f), Quaternion.Euler(12f, 0f, -i * 14f), mDarkSteel, false);
        }
        chuteRoot.gameObject.SetActive(false);
    }
    private void BuildBrtcDoubleDeckerBus()
    {
        GameObject b = new GameObject("BRTC_DoubleDecker_Bus"); b.transform.SetParent(worldRoot, false); brtcBusRoot = b.transform;
        brtcBusRoot.position = new Vector3(busLineX, SampleGroundY(new Vector3(busLineX, 0f, busS), 0.1f), busS);
        MakePrim("LowerBody", b.transform, PrimitiveType.Cube, new Vector3(0f, 1.35f, 0f), new Vector3(2.55f, 1.85f, 8.8f), Quaternion.identity, mBusRed, true);
        MakePrim("UpperBody", b.transform, PrimitiveType.Cube, new Vector3(0f, 3.15f, 0f), new Vector3(2.52f, 1.75f, 8.7f), Quaternion.identity, mBusRed, false);
        MakePrim("WhiteStripe", b.transform, PrimitiveType.Cube, new Vector3(0f, 2.26f, 0f), new Vector3(2.60f, 0.28f, 8.85f), Quaternion.identity, mHeliWhite, false);
        MakePrim("LowerGlass", b.transform, PrimitiveType.Cube, new Vector3(0f, 1.58f, 0.1f), new Vector3(2.58f, 0.72f, 7.6f), Quaternion.identity, mGlass, false);
        MakePrim("UpperGlass", b.transform, PrimitiveType.Cube, new Vector3(0f, 3.32f, 0.1f), new Vector3(2.56f, 0.78f, 7.8f), Quaternion.identity, mGlass, false);
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) MakePrim("Wheel", b.transform, PrimitiveType.Cylinder, new Vector3(sx * 1.24f, 0.45f, sz * 2.85f), new Vector3(0.88f, 0.22f, 0.88f), Quaternion.Euler(0f, 0f, 90f), mDarkSteel, false);
    }
    private FlyableHeli FindNearestHeli(float maxD)
    { if (playerTf == null) return null; FlyableHeli best = null; float bSq = maxD * maxD; for (int i = 0; i < helis.Count; i++) { float sq = (helis[i].root.position - playerTf.position).sqrMagnitude; if (sq < bSq) { bSq = sq; best = helis[i]; } } return best; }
    private void EnterHeli(FlyableHeli h)
    {
        if (h == null || playerTf == null) return;
        activeHeli = h; h.rpm = Mathf.Max(h.rpm, 0.68f); skydiving = false; chuteOpen = false; ridingBus = false; heliCamMode = 0; camOrbitYaw = 0f;
        DhakaMetroRailAndCityLifeSystem.ExternalVehicleLock = true;
        if (oliverCtrl != null) oliverCtrl.enabled = false; if (playerCC != null) playerCC.enabled = false; PauseExternalCameras(true);
        hiddenPlayerRends.Clear(); foreach (var r in playerTf.GetComponentsInChildren<Renderer>(true)) { if (r != null && r.enabled) { r.enabled = false; hiddenPlayerRends.Add(r); } }
        if (h.pilotProxy != null) h.pilotProxy.gameObject.SetActive(true);
        ShowNotice("FLYING " + h.name.ToUpper() + "! W/S=Up/Dn | A/D=L/R | 8/5=Fwd/Bwd | 4/6=Turn", 5.2f);
    }
    private void ExitOrJumpFromHeli()
    {
        if (activeHeli == null || playerTf == null) return;
        FlyableHeli h = activeHeli; float surfY = GetSurfaceBelow(h.root.position, h.root); float alt = h.root.position.y - surfY;
        if (h.pilotProxy != null) h.pilotProxy.gameObject.SetActive(false);
        for (int i = 0; i < hiddenPlayerRends.Count; i++) if (hiddenPlayerRends[i] != null) hiddenPlayerRends[i].enabled = true; hiddenPlayerRends.Clear(); activeHeli = null;
        if (alt > 4.2f) { playerTf.position = h.root.position - h.root.right * 2.8f - Vector3.up * 0.6f; StartSkydiving(h.root.position.y); }
        else { DhakaMetroRailAndCityLifeSystem.ExternalVehicleLock = false; playerTf.position = h.root.position + h.root.right * 3.0f + Vector3.up * 0.45f; if (playerCC != null) playerCC.enabled = true; if (oliverCtrl != null) oliverCtrl.enabled = true; PauseExternalCameras(false); ShowNotice("Landed & Exited " + h.name + "!", 3.0f); }
    }
    private void StartSkydiving(float startY)
    {
        skydiving = true; chuteOpen = false; fallVelY = -3.5f; fallStartY = startY; chuteYaw = playerTf.eulerAngles.y;
        DhakaMetroRailAndCityLifeSystem.ExternalVehicleLock = true; if (oliverCtrl != null) oliverCtrl.enabled = false; if (playerCC != null) playerCC.enabled = false; PauseExternalCameras(true);
        ShowNotice("SKYDIVING! Press [SPACE] to Open Parachute!", 5.0f);
    }
    private void DeployParachute()
    {
        if (!skydiving || chuteOpen) return; chuteOpen = true; fallVelY = -4.2f; if (chuteRoot != null) chuteRoot.gameObject.SetActive(true);
        if (sfxSrc != null && chuteOpenClip != null) sfxSrc.PlayOneShot(chuteOpenClip, 0.85f);
        ShowNotice("PARACHUTE OPEN! Steer W/A/S/D to Land on any Helipad H (+Tk 1,000)!", 4.8f);
    }
    private void FinishSkydiving(float landY)
    {
        skydiving = false; chuteOpen = false; if (chuteRoot != null) chuteRoot.gameObject.SetActive(false);
        DhakaMetroRailAndCityLifeSystem.ExternalVehicleLock = false; playerTf.position = new Vector3(playerTf.position.x, landY + 0.12f, playerTf.position.z);
        if (playerCC != null) playerCC.enabled = true; if (oliverCtrl != null) oliverCtrl.enabled = true; PauseExternalCameras(false);
        for (int i = 0; i < helipads.Count; i++)
            if (Vector2.Distance(new Vector2(playerTf.position.x, playerTf.position.z), new Vector2(helipads[i].pos.x, helipads[i].pos.z)) < 5.8f && (fallStartY - landY) > 12f)
            { bullseyes++; heliMoney += 1000; if (sfxSrc != null && fanfareClip != null) sfxSrc.PlayOneShot(fanfareClip, 0.8f); ShowNotice("PARACHUTE BULLSEYE ON " + helipads[i].name + "! +Tk 1,000!", 5.2f); return; }
        ShowNotice("Safe Parachute Landing!", 2.8f);
    }
    private void ToggleVipHeliMission()
    {
        if (helipads.Count < 2) return; if (vipActive) { vipActive = false; if (vipBeacon != null) vipBeacon.gameObject.SetActive(false); ShowNotice("VIP Air Taxi Cancelled.", 2.4f); return; }
        vipPickIdx = Random.Range(0, helipads.Count); vipDropIdx = (vipPickIdx + Random.Range(1, helipads.Count)) % helipads.Count; vipActive = true; vipPicked = false; vipReward = Random.Range(1500, 3001);
        if (vipBeacon != null) { vipBeacon.position = helipads[vipPickIdx].pos + Vector3.up * 30f; vipBeacon.gameObject.SetActive(true); }
        if (sfxSrc != null && fanfareClip != null) sfxSrc.PlayOneShot(fanfareClip, 0.65f);
        ShowNotice("VIP AIR TAXI: Land at " + helipads[vipPickIdx].name + " (Reward: Tk " + vipReward + ")", 5.2f);
    }
    private float GetSurfaceBelow(Vector3 pos, Transform ignoreRoot)
    {
        RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 1.4f, Vector3.down, 220f, ~0, QueryTriggerInteraction.Ignore);
        float best = 0.05f; bool found = false;
        for (int i = 0; i < hits.Length; i++) { var h = hits[i]; if (h.collider == null || h.normal.y < 0.75f) continue; if (ignoreRoot != null && (h.collider.transform == ignoreRoot || h.collider.transform.IsChildOf(ignoreRoot))) continue; if (playerTf != null && (h.collider.transform == playerTf || h.collider.transform.IsChildOf(playerTf))) continue; if (h.collider.name.Contains("Beacon") || h.collider.name.Contains("SearchCone") || h.collider.name.Contains("Water")) continue; if (!found || h.point.y > best) { best = h.point.y; found = true; } }
        return best;
    }
    private void UpdateHelicopters(float dt, float t)
    {
        var kb = Keyboard.current; float maxRpm = 0f, minDist = 999f;
        for (int i = 0; i < helis.Count; i++)
        {
            var h = helis[i]; if (h.root == null) continue; bool isAct = (h == activeHeli);
            h.rpm = Mathf.MoveTowards(h.rpm, isAct ? 1f : 0f, dt * (isAct ? 0.85f : 0.35f));
            if (h.mainRotor != null) h.mainRotor.Rotate(Vector3.up, h.rpm * 1550f * dt, Space.Self);
            if (h.tailRotor != null) h.tailRotor.Rotate(Vector3.right, h.rpm * 2100f * dt, Space.Self);
            if (h.blurDisc != null) h.blurDisc.gameObject.SetActive(h.rpm > 0.45f);
            if (h.strobeTop != null) h.strobeTop.gameObject.SetActive(((int)(t * 3.5f) % 2) == 0);
            if (isAct && kb != null)
            {
                bool up = kb.wKey.isPressed; bool dn = kb.sKey.isPressed; bool stL = kb.aKey.isPressed; bool stR = kb.dKey.isPressed;
                bool fwd = kb.numpad8Key.isPressed || kb.digit8Key.isPressed || kb.upArrowKey.isPressed;
                bool bwd = kb.numpad5Key.isPressed || kb.numpad2Key.isPressed || kb.digit5Key.isPressed || kb.digit2Key.isPressed || kb.downArrowKey.isPressed;
                bool trnL = kb.numpad4Key.isPressed || kb.digit4Key.isPressed || kb.leftArrowKey.isPressed;
                bool trnR = kb.numpad6Key.isPressed || kb.digit6Key.isPressed || kb.rightArrowKey.isPressed;
                float lift = (up ? 1f : 0f) - (dn ? 1f : 0f); float strafe = (stR ? 1f : 0f) - (stL ? 1f : 0f);
                float fwdIn = (fwd ? 1f : 0f) - (bwd ? 1f : 0f); float yawIn = (trnR ? 1f : 0f) - (trnL ? 1f : 0f);
                activeInputLabel = (up ? "UP " : "") + (dn ? "DOWN " : "") + (fwd ? "FWD(8) " : "") + (bwd ? "BACK(5) " : "") + (stL ? "LEFT(A) " : "") + (stR ? "RIGHT(D) " : "") + (trnL ? "TURN-L(4) " : "") + (trnR ? "TURN-R(6) " : "");
                if (string.IsNullOrEmpty(activeInputLabel)) activeInputLabel = "HOVERING";
                h.yaw += yawIn * 92f * dt;
                Vector3 fDir = Quaternion.Euler(0f, h.yaw, 0f) * Vector3.forward; Vector3 rDir = Quaternion.Euler(0f, h.yaw, 0f) * Vector3.right;
                float pwr = Mathf.Clamp(h.rpm * 1.4f, 0.55f, 1f);
                Vector3 wantHoriz = (fDir * (fwdIn * 38f) + rDir * (strafe * 26f)) * pwr;
                h.vel.x = Mathf.Lerp(h.vel.x, wantHoriz.x, dt * 4.2f); h.vel.z = Mathf.Lerp(h.vel.z, wantHoriz.z, dt * 4.2f);
                h.vel.y = Mathf.Lerp(h.vel.y, lift * 19f * pwr, dt * 5.2f);
                Vector3 nextPos = h.root.position + h.vel * dt;
                nextPos.x = Mathf.Clamp(nextPos.x, -175f, 175f); nextPos.z = Mathf.Clamp(nextPos.z, -175f, 175f);
                float surfY = GetSurfaceBelow(nextPos, h.root);
                if (nextPos.y < surfY + 0.05f) { nextPos.y = surfY + 0.05f; if (h.vel.y < 0f) h.vel.y = 0f; if (!fwd && !bwd && !stL && !stR) { h.vel.x *= 0.85f; h.vel.z *= 0.85f; } }
                nextPos.y = Mathf.Min(nextPos.y, 135f); h.root.position = nextPos;
                bool grounded = (nextPos.y - surfY) < 0.45f;
                h.pitch = Mathf.Lerp(h.pitch, (grounded && !fwd && !bwd) ? 0f : fwdIn * 16f, dt * 5.5f);
                h.roll = Mathf.Lerp(h.roll, (grounded && !stL && !stR) ? 0f : (-strafe * 16f - yawIn * 9f), dt * 5.5f);
                h.root.rotation = Quaternion.Euler(h.pitch, h.yaw, h.roll);
                if (playerTf != null) playerTf.position = h.root.position + Vector3.up * 1.2f;
                if (kb.hKey.wasPressedThisFrame) { h.lightOn = !h.lightOn; if (h.searchLight != null) h.searchLight.enabled = h.lightOn; if (h.searchCone != null) h.searchCone.SetActive(h.lightOn); ShowNotice("Searchlight: " + (h.lightOn ? "ON" : "OFF"), 2.0f); }
                if (kb.vKey.wasPressedThisFrame) { heliCamMode = (heliCamMode + 1) % 3; ShowNotice("Heli View: " + (heliCamMode == 0 ? "Chase View" : (heliCamMode == 1 ? "Cockpit View" : "Cinematic Orbit")), 2.2f); }
                if (vipActive && helipads.Count >= 2 && grounded)
                {
                    HelipadInfo tgt = helipads[vipPicked ? vipDropIdx : vipPickIdx];
                    if (Vector3.Distance(h.root.position, tgt.pos) < 7.2f)
                    {
                        if (!vipPicked) { vipPicked = true; if (vipBeacon != null) vipBeacon.position = helipads[vipDropIdx].pos + Vector3.up * 30f; if (sfxSrc != null && fanfareClip != null) sfxSrc.PlayOneShot(fanfareClip, 0.7f); ShowNotice("VIP BOARDED! Fly to " + helipads[vipDropIdx].name + " for Tk " + vipReward, 5.2f); }
                        else { vipActive = false; vipPicked = false; heliMoney += vipReward; if (vipBeacon != null) vipBeacon.gameObject.SetActive(false); if (sfxSrc != null && fanfareClip != null) sfxSrc.PlayOneShot(fanfareClip, 0.85f); ShowNotice("VIP DELIVERED! +Tk " + vipReward + " | Air Wallet: Tk " + heliMoney, 5.2f); }
                    }
                }
            }
            else
            {
                float surfY = GetSurfaceBelow(h.root.position, h.root);
                if (h.root.position.y > surfY + 0.15f) h.root.position = Vector3.MoveTowards(h.root.position, new Vector3(h.root.position.x, surfY + 0.05f, h.root.position.z), dt * 6f);
                h.root.rotation = Quaternion.Slerp(h.root.rotation, Quaternion.Euler(0f, h.yaw, 0f), dt * 3f);
            }
            if (camTf != null) { float d = Vector3.Distance(camTf.position, h.root.position); if (d < minDist) { minDist = d; maxRpm = h.rpm; } }
        }
        if (rotorSrc != null)
        {
            float v = (activeHeli != null) ? Mathf.Clamp01(0.14f + activeHeli.rpm * 0.64f) : ((minDist < 70f) ? (1f - minDist / 70f) * maxRpm * 0.6f : 0f);
            float ep = (activeHeli != null && kb != null && kb.wKey.isPressed) ? 0.16f : 0f;
            rotorSrc.volume = Mathf.Lerp(rotorSrc.volume, v, dt * 5f); rotorSrc.pitch = Mathf.Lerp(rotorSrc.pitch, 0.44f + (activeHeli != null ? activeHeli.rpm : maxRpm) * 0.66f + ep, dt * 4f);
        }
    }
    private void UpdateSkydiving(float dt)
    {
        var kb = Keyboard.current;
        if (skydiving && playerTf != null)
        {
            if (kb != null && !chuteOpen && kb.spaceKey.wasPressedThisFrame) DeployParachute();
            float trn = (kb != null) ? (((kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f) - ((kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f)) : 0f;
            float fwd = (kb != null) ? (((kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f) - ((kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f)) : 0f;
            chuteYaw += trn * (chuteOpen ? 70f : 92f) * dt; Vector3 mDir = Quaternion.Euler(0f, chuteYaw, 0f) * Vector3.forward;
            fallVelY = chuteOpen ? Mathf.Lerp(fallVelY, -4.6f, dt * 4f) : Mathf.Max(-28f, fallVelY - 12f * dt);
            Vector3 next = playerTf.position + mDir * ((chuteOpen ? (8.5f + fwd * 5f) : (fwd * 10f)) * dt) + Vector3.up * (fallVelY * dt);
            float landY = GetSurfaceBelow(next, null); if (next.y <= landY + 0.18f) { FinishSkydiving(landY); return; }
            playerTf.position = next; playerTf.rotation = Quaternion.Euler(chuteOpen ? 8f : 38f, chuteYaw, -trn * 14f);
            if (chuteRoot != null && chuteOpen) { chuteRoot.position = playerTf.position + Vector3.up * 0.6f; chuteRoot.rotation = Quaternion.Euler(0f, chuteYaw, -trn * 12f); }
        }
        else if (playerTf != null && activeHeli == null && !ridingBus && !DhakaMetroRailAndCityLifeSystem.IsPlayerInMetroOrBike)
        {
            float hA = playerTf.position.y - GetSurfaceBelow(playerTf.position, null);
            if (hA > 5.0f) { airTime += dt; if (airTime > 0.3f && kb != null && kb.spaceKey.wasPressedThisFrame) { StartSkydiving(playerTf.position.y); DeployParachute(); } } else airTime = 0f;
        }
        if (windSrc != null) { windSrc.volume = Mathf.Lerp(windSrc.volume, skydiving ? (chuteOpen ? 0.24f : 0.68f) : 0f, dt * 4f); windSrc.pitch = Mathf.Lerp(windSrc.pitch, chuteOpen ? 0.85f : 1.32f, dt * 3f); }
    }
    private void UpdateBrtcBus(float dt)
    {
        if (brtcBusRoot == null) return; busS += busDir * 10.5f * dt; if (busS > 82f) { busS = 82f; busDir = -1; } else if (busS < -82f) { busS = -82f; busDir = 1; }
        brtcBusRoot.position = new Vector3(busLineX, SampleGroundY(new Vector3(busLineX, 0f, busS), 0.1f), busS); brtcBusRoot.rotation = Quaternion.Euler(0f, (busDir > 0) ? 0f : 180f, 0f);
        if (ridingBus && playerTf != null) playerTf.position = brtcBusRoot.position + Vector3.up * 3.8f;
        if (busSrc != null && camTf != null) { float d = Vector3.Distance(camTf.position, brtcBusRoot.position); busSrc.volume = ridingBus ? 0.34f : (d < 32f ? (1f - d / 32f) * 0.24f : 0f); }
    }
    private void ToggleBrtcBus()
    {
        if (brtcBusRoot == null || playerTf == null) return;
        if (ridingBus) { ridingBus = false; DhakaMetroRailAndCityLifeSystem.ExternalVehicleLock = false; playerTf.position = brtcBusRoot.position + brtcBusRoot.right * 2.6f + Vector3.up * 0.35f; if (playerCC != null) playerCC.enabled = true; if (oliverCtrl != null) oliverCtrl.enabled = true; PauseExternalCameras(false); }
        else { ridingBus = true; DhakaMetroRailAndCityLifeSystem.ExternalVehicleLock = true; if (oliverCtrl != null) oliverCtrl.enabled = false; if (playerCC != null) playerCC.enabled = false; PauseExternalCameras(true); if (sfxSrc != null && hornClip != null) sfxSrc.PlayOneShot(hornClip, 0.72f); ShowNotice("BRTC DOUBLE-DECKER UPPER DECK! Press [F] to Exit", 4.0f); }
    }
    private void ShowNotice(string m, float dur) { noticeMsg = m; noticeTimer = dur; }
    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f); float t = Time.time;
        if (playerTf == null) LocatePlayerAndCamera(); if (noticeTimer > 0f) noticeTimer -= dt;
        for (int i = 0; i < windsocks.Count; i++) if (windsocks[i] != null) windsocks[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 3.2f + i) * 14f, 0f, 88f + Mathf.Cos(t * 2.5f + i) * 6f);
        bool blink = ((int)(t * 2.5f) % 2 == 0); for (int i = 0; i < padBeacons.Count; i++) if (padBeacons[i] != null) padBeacons[i].enabled = ((i % 2 == 0) ? blink : !blink);
        UpdateHelicopters(dt, t); UpdateSkydiving(dt); UpdateBrtcBus(dt);
        var kb = Keyboard.current; if (kb == null) return;
        if (kb.gKey.wasPressedThisFrame) ToggleVipHeliMission();
        bool fKey = kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
        if (fKey)
        {
            if (activeHeli != null) ExitOrJumpFromHeli(); else if (ridingBus) ToggleBrtcBus();
            else if (!skydiving && !DhakaMetroRailAndCityLifeSystem.IsPlayerInMetroOrBike)
            { FlyableHeli nh = FindNearestHeli(7.2f); if (nh != null) EnterHeli(nh); else if (brtcBusRoot != null && playerTf != null && Vector3.Distance(playerTf.position, brtcBusRoot.position) < 7.0f) ToggleBrtcBus(); }
        }
    }
    private void LateUpdate()
    {
        if (mainCam == null && Camera.main != null) { mainCam = Camera.main; camTf = mainCam.transform; }
        if (camTf == null) return;
        if (activeHeli != null)
        {
            mainCam.farClipPlane = Mathf.Max(mainCam.farClipPlane, 1000f);
            Vector3 f = Quaternion.Euler(0f, activeHeli.yaw, 0f) * Vector3.forward;
            if (heliCamMode == 0)
            {
                Vector3 want = activeHeli.root.position - f * 16.0f + Vector3.up * 5.6f;
                camTf.position = new Vector3(Mathf.Lerp(camTf.position.x, want.x, Time.deltaTime * 10f), Mathf.Lerp(camTf.position.y, want.y, Time.deltaTime * 18f), Mathf.Lerp(camTf.position.z, want.z, Time.deltaTime * 10f));
                camTf.LookAt(activeHeli.root.position + Vector3.up * 1.6f + f * 3.5f);
            }
            else if (heliCamMode == 1) { Vector3 want = activeHeli.root.position + activeHeli.root.forward * 2.5f + Vector3.up * 1.55f; camTf.position = want; camTf.LookAt(want + activeHeli.root.forward * 45f - Vector3.up * 3.5f); }
            else { camOrbitYaw += Time.deltaTime * 24f; Vector3 o = Quaternion.Euler(0f, activeHeli.yaw + camOrbitYaw, 0f) * Vector3.back; camTf.position = activeHeli.root.position + o * 18.5f + Vector3.up * 6.8f; camTf.LookAt(activeHeli.root.position + Vector3.up * 1.6f); }
        }
        else if (skydiving && playerTf != null)
        {
            Vector3 back = Quaternion.Euler(0f, chuteYaw, 0f) * Vector3.back;
            camTf.position = Vector3.Lerp(camTf.position, playerTf.position + back * (chuteOpen ? 10.5f : 7.5f) + Vector3.up * (chuteOpen ? 4.8f : 3.2f), Time.deltaTime * 9f);
            camTf.LookAt(playerTf.position + Vector3.up * 1.2f);
        }
        else if (ridingBus && brtcBusRoot != null) { camTf.position = Vector3.Lerp(camTf.position, brtcBusRoot.position + brtcBusRoot.forward * 2.2f + Vector3.up * 4.7f, Time.deltaTime * 8f); camTf.LookAt(brtcBusRoot.position + brtcBusRoot.forward * 32f + Vector3.up * 2.2f); }
    }
    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
        if (boxStyle == null)
        {
            int fs = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.019f), 11, 17);
            boxStyle = new GUIStyle(GUI.skin.box) { normal = { background = darkTex } }; titleStyle = new GUIStyle(GUI.skin.label) { fontSize = fs + 1, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.98f, 0.96f, 0.80f, 1f) } };
            subStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, fs - 2), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.84f, 0.96f, 1f, 1f) } };
            warnBox = new GUIStyle(GUI.skin.box) { normal = { background = redTex } }; warnText = new GUIStyle(GUI.skin.label) { fontSize = fs + 2, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        }
        if (activeHeli != null)
        {
            float alt = Mathf.Max(0f, activeHeli.root.position.y - GetSurfaceBelow(activeHeli.root.position, activeHeli.root));
            float w = Mathf.Min(Screen.width * 0.88f, 840f); Rect r = new Rect((Screen.width - w) * 0.5f, 54f, w, 72f); GUI.Box(r, GUIContent.none, boxStyle);
            GUI.Label(new Rect(r.x, r.y + 4f, r.width, 26f), activeHeli.name.ToUpper() + "  |  ALT: " + Mathf.RoundToInt(alt) + "m  |  SPD: " + Mathf.RoundToInt(activeHeli.vel.magnitude * 3.6f) + " KM/H  |  [" + activeInputLabel + "]", titleStyle);
            GUI.Label(new Rect(r.x, r.y + 34f, r.width, 28f), "W/S: Up/Down | A/D: Left/Right | 8/5 (Num or Top or Arrows): Fwd/Back | 4/6: Turn | [H] Light [V] Cam [G] VIP [F] Exit/Jump", subStyle);
        }
        else if (skydiving && playerTf != null)
        {
            float alt = Mathf.Max(0f, playerTf.position.y - GetSurfaceBelow(playerTf.position, null));
            Rect sr = new Rect((Screen.width - 620f) * 0.5f, 54f, 620f, 52f); GUI.Box(sr, GUIContent.none, chuteOpen ? boxStyle : warnBox);
            GUI.Label(sr, chuteOpen ? ("PARACHUTE GLIDING | ALT: " + Mathf.RoundToInt(alt) + "m | Steer W/A/S/D") : ("FREE-FALL! ALT: " + Mathf.RoundToInt(alt) + "m  >>> PRESS [SPACE] TO OPEN PARACHUTE! <<<"), warnText);
        }
        if (noticeTimer > 0f && !string.IsNullOrEmpty(noticeMsg)) { float nw = Mathf.Min(Screen.width * 0.80f, 740f); Rect nr = new Rect((Screen.width - nw) * 0.5f, 134f, nw, 34f); GUI.Box(nr, GUIContent.none, boxStyle); GUI.Label(nr, noticeMsg, titleStyle); }
        if (activeHeli == null && !skydiving && !ridingBus && !DhakaMetroRailAndCityLifeSystem.IsPlayerInMetroOrBike)
        {
            string pr = ""; FlyableHeli nh = FindNearestHeli(7.2f);
            if (nh != null) pr = "[F] Fly " + nh.name + " (W/S/A/D + 8/5/4/6)";
            else if (brtcBusRoot != null && playerTf != null && Vector3.Distance(playerTf.position, brtcBusRoot.position) < 7.0f) pr = "[F] Board Red BRTC Double-Decker Bus";
            else if (airTime > 0.25f) pr = "PRESS [SPACE] TO OPEN PARACHUTE!";
            if (!string.IsNullOrEmpty(pr)) { Rect r = new Rect((Screen.width - 660f) * 0.5f, Screen.height - 134f, 660f, 34f); GUI.Box(r, GUIContent.none, boxStyle); GUI.Label(r, pr, titleStyle); }
        }
    }
    private void OnDestroy() { DhakaMetroRailAndCityLifeSystem.ExternalVehicleLock = false; PauseExternalCameras(false); if (darkTex != null) Destroy(darkTex); if (redTex != null) Destroy(redTex); }
}

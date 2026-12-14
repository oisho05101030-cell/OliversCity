using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
public class RealisticCityAudioAndAmbienceUpgrade : MonoBehaviour
{
    private class SkyPlane { public Transform tf; public Vector3 start, end; public float speed, pauseTimer; public Renderer navRed, navGreen; }
    private Transform playerTf;
    private CharacterController playerCC;
    private readonly List<AudioSource> legacyOceanSources = new List<AudioSource>();
    private readonly List<Transform> metroRoots = new List<Transform>();
    private readonly List<Transform> extraPlaneRoots = new List<Transform>();
    private readonly List<SkyPlane> skyPlanes = new List<SkyPlane>();
    private AudioSource oceanSrc, carSrc, bikeSrc, cngSrc, jetSrc, sirenSrc, metroSrc, sfxSrc;
    private AudioClip stepAsphaltClip, stepSandClip, waterSplashClip, crashClip, bellClip, hornClip, birdClip;
    private Vector3 lastPlayerPos;
    private float stepAccum, birdTimer, cacheTimer;
    private int seenCrash, seenBell, seenHorn;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (FindAnyObjectByType<RealisticCityAudioAndAmbienceUpgrade>() != null) return;
        GameObject go = new GameObject("RealisticCityAudioSystem");
        go.AddComponent<RealisticCityAudioAndAmbienceUpgrade>();
    }
    private IEnumerator Start()
    {
        BuildAudioSourcesAndClips();
        SpawnAirplanes();
        yield return new WaitForSeconds(0.35f);
        LocatePlayerAndLegacyOcean();
        RefreshSceneTargets();
        yield return new WaitForSeconds(1.8f);
        LocatePlayerAndLegacyOcean();
        RefreshSceneTargets();
    }
    private AudioSource MakeLoopSrc(string nm, AudioClip clip)
    {
        GameObject g = new GameObject(nm); g.transform.SetParent(transform, false);
        AudioSource a = g.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.spatialBlend = 0f; a.volume = 0f; a.Play();
        return a;
    }
    private void BuildAudioSourcesAndClips()
    {
        sfxSrc = gameObject.AddComponent<AudioSource>(); sfxSrc.spatialBlend = 0f; sfxSrc.volume = 0.72f;
        oceanSrc = MakeLoopSrc("OceanWavesAudio", GenOceanWaves());
        carSrc = MakeLoopSrc("CarEngineAudio", GenSmoothEngine(48f, false));
        bikeSrc = MakeLoopSrc("BikeEngineAudio", GenSmoothEngine(86f, false));
        cngSrc = MakeLoopSrc("CngEngineAudio", GenSmoothEngine(68f, true));
        jetSrc = MakeLoopSrc("AirplaneJetAudio", GenJetRoar());
        sirenSrc = MakeLoopSrc("EmergencySirenAudio", GenSiren());
        metroSrc = MakeLoopSrc("MetroRailAudio", GenMetroLoop());
        stepAsphaltClip = GenFootstep(false);
        stepSandClip = GenFootstep(true);
        waterSplashClip = GenWaterSplash();
        crashClip = GenCarCrash();
        bellClip = GenBellClip();
        hornClip = GenHornClip();
        birdClip = GenBirdChirp();
        birdTimer = 6.0f;
    }
    private AudioClip GenOceanWaves()
    {
        int sr = 22050; int len = sr * 6; float[] d = new float[len]; System.Random rng = new System.Random(101); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp = lp * 0.95f + n * 0.05f; float swell = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 6f), 1.8f); d[i] = (lp * 2.1f + n * 0.05f) * swell * 0.55f; }
        AudioClip c = AudioClip.Create("ProximityOceanWaves", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenSmoothEngine(float f0, bool putter)
    {
        int sr = 22050; int len = sr * 2; float[] d = new float[len]; System.Random rng = new System.Random((int)f0); float lp = 0f, lp2 = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp = lp * 0.92f + n * 0.08f; float w = Mathf.Sin(t * 2f * Mathf.PI * f0) * 0.42f + Mathf.Sin(t * 2f * Mathf.PI * f0 * 2f) * 0.18f + lp * 0.55f; if (putter) w *= (0.62f + 0.38f * Mathf.Sin(t * 2f * Mathf.PI * 19f)); lp2 = lp2 * 0.80f + w * 0.20f; d[i] = Mathf.Clamp(lp2 * 0.42f, -0.85f, 0.85f); }
        AudioClip c = AudioClip.Create("SmoothEng_" + f0, len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenJetRoar()
    {
        int sr = 22050; int len = sr * 4; float[] d = new float[len]; System.Random rng = new System.Random(303); float lp1 = 0f, lp2 = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp1 = lp1 * 0.93f + n * 0.07f; lp2 = lp2 * 0.68f + n * 0.32f; float whine = Mathf.Sin(t * 2f * Mathf.PI * 220f) * 0.07f + Mathf.Sin(t * 2f * Mathf.PI * 440f) * 0.04f; d[i] = Mathf.Clamp((lp1 * 2.2f + lp2 * 0.52f + whine) * 0.70f, -0.95f, 0.95f); }
        AudioClip c = AudioClip.Create("JetPlaneRoar", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenSiren()
    {
        int sr = 22050; int len = sr * 2; float[] d = new float[len]; float ph = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float freq = 620f + 260f * Mathf.Sin(t * Mathf.PI * 2f); ph += 2f * Mathf.PI * freq / sr; d[i] = Mathf.Sin(ph) * 0.28f; }
        AudioClip c = AudioClip.Create("EmergencySiren", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenMetroLoop()
    {
        int sr = 22050; int len = sr * 2; float[] d = new float[len]; System.Random rng = new System.Random(404); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp = lp * 0.90f + n * 0.10f; float clack = (Mathf.Abs((t % 0.5f) - 0.08f) < 0.025f || Mathf.Abs((t % 0.5f) - 0.18f) < 0.025f) ? 1.8f : 0.7f; d[i] = (lp * 1.1f + Mathf.Sin(t * 2f * Mathf.PI * 82f) * 0.26f) * clack * 0.28f; }
        AudioClip c = AudioClip.Create("MetroRail", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenFootstep(bool sand)
    {
        int sr = 22050; int len = (int)(sr * (sand ? 0.16f : 0.11f)); float[] d = new float[len]; System.Random rng = new System.Random(sand ? 505 : 606); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float env = Mathf.Exp(-t * (sand ? 22f : 44f)); float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp = lp * (sand ? 0.70f : 0.85f) + n * (sand ? 0.30f : 0.15f); float thump = sand ? 0f : Mathf.Sin(t * 2f * Mathf.PI * 112f) * 0.55f; d[i] = (lp * (sand ? 0.95f : 0.65f) + thump) * env * 0.68f; }
        AudioClip c = AudioClip.Create(sand ? "StepSand" : "StepAsphalt", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenWaterSplash()
    {
        int sr = 22050; int len = (int)(sr * 0.34f); float[] d = new float[len]; System.Random rng = new System.Random(707); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float env = Mathf.Sin(Mathf.Min(1f, t / 0.06f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 8.5f); float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp = lp * 0.78f + n * 0.22f; d[i] = (lp * 0.85f + n * 0.25f) * env * 0.60f; }
        AudioClip c = AudioClip.Create("WaterSplash", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenCarCrash()
    {
        int sr = 22050; int len = (int)(sr * 1.10f); float[] d = new float[len]; System.Random rng = new System.Random(808); float lp = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp = lp * 0.82f + n * 0.18f; float boom = Mathf.Sin(t * 2f * Mathf.PI * 65f) * Mathf.Exp(-t * 10f) * 0.9f; float crunch = (lp * 1.2f + n * 0.55f) * Mathf.Exp(-t * 4.5f); float glass = (t > 0.12f ? Mathf.Sin(t * 2f * Mathf.PI * 3400f) * n * Mathf.Exp(-(t - 0.12f) * 9f) * 0.35f : 0f); d[i] = Mathf.Clamp((boom + crunch + glass) * 0.85f, -0.98f, 0.98f); }
        AudioClip c = AudioClip.Create("CarCrashSFX", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenBellClip()
    {
        int sr = 22050; int len = (int)(sr * 0.46f); float[] d = new float[len];
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float e1 = Mathf.Exp(-t * 15f); float e2 = t > 0.18f ? Mathf.Exp(-(t - 0.18f) * 15f) : 0f; float w = Mathf.Sin(t * 2f * Mathf.PI * 1980f) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 2960f) * 0.4f; d[i] = w * (e1 + e2) * 0.42f; }
        AudioClip c = AudioClip.Create("TungTungBell", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenHornClip()
    {
        int sr = 22050; int len = (int)(sr * 0.34f); float[] d = new float[len];
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float gate = (t < 0.12f || (t > 0.18f && t < 0.32f)) ? 1f : 0f; float w = Mathf.Sin(t * 2f * Mathf.PI * 440f) * 0.55f + Mathf.Sin(t * 2f * Mathf.PI * 554f) * 0.45f; d[i] = w * gate * 0.36f; }
        AudioClip c = AudioClip.Create("VehicleHorn", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private AudioClip GenBirdChirp()
    {
        int sr = 22050; int len = (int)(sr * 0.34f); float[] d = new float[len]; float ph = 0f;
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float e = (t < 0.13f) ? Mathf.Sin(t / 0.13f * Mathf.PI) : ((t > 0.18f && t < 0.31f) ? Mathf.Sin((t - 0.18f) / 0.13f * Mathf.PI) : 0f); float freq = 2650f + 900f * Mathf.Sin(t * 28f); ph += 2f * Mathf.PI * freq / sr; d[i] = Mathf.Sin(ph) * e * 0.12f; }
        AudioClip c = AudioClip.Create("BirdChirp", len, 1, sr, false); c.SetData(d, 0); return c;
    }
    private Material MakePlaneMat(Color c, Color? em = null)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh); m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.78f);
        if (em.HasValue && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", em.Value); }
        return m;
    }
    private GameObject PlanePart(string nm, Transform p, PrimitiveType pt, Vector3 pos, Vector3 sc, Quaternion rot, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(pt); g.name = nm; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = sc;
        g.GetComponent<Renderer>().sharedMaterial = m; Collider c = g.GetComponent<Collider>(); if (c != null) Destroy(c); return g;
    }
    private void SpawnAirplanes()
    {
        Material mWhite = MakePlaneMat(new Color(0.96f, 0.97f, 0.99f));
        Material mBlue = MakePlaneMat(new Color(0.08f, 0.36f, 0.80f));
        Material mRed = MakePlaneMat(new Color(0.84f, 0.10f, 0.14f));
        Material mGray = MakePlaneMat(new Color(0.55f, 0.58f, 0.62f));
        Material mTrail = MakePlaneMat(new Color(0.95f, 0.97f, 1.0f), new Color(0.75f, 0.80f, 0.86f));
        for (int i = 0; i < 2; i++)
        {
            GameObject root = new GameObject("SkyAirplaneRoot_" + i);
            Transform pt = root.transform; Material tailM = (i == 0) ? mRed : mBlue;
            PlanePart("Fuselage", pt, PrimitiveType.Capsule, Vector3.zero, new Vector3(2.2f, 9.0f, 2.2f), Quaternion.Euler(90f, 0f, 0f), mWhite);
            PlanePart("Wings", pt, PrimitiveType.Cube, new Vector3(0f, -0.1f, 0.6f), new Vector3(17.5f, 0.32f, 2.6f), Quaternion.identity, mWhite);
            PlanePart("TailWing", pt, PrimitiveType.Cube, new Vector3(0f, 0.4f, -7.2f), new Vector3(5.6f, 0.22f, 1.4f), Quaternion.identity, tailM);
            PlanePart("TailFin", pt, PrimitiveType.Cube, new Vector3(0f, 2.1f, -7.2f), new Vector3(0.30f, 3.4f, 2.0f), Quaternion.Euler(-16f, 0f, 0f), tailM);
            PlanePart("EngineL", pt, PrimitiveType.Cylinder, new Vector3(-4.2f, -0.7f, 0.8f), new Vector3(1.0f, 1.6f, 1.0f), Quaternion.Euler(90f, 0f, 0f), mGray);
            PlanePart("EngineR", pt, PrimitiveType.Cylinder, new Vector3(4.2f, -0.7f, 0.8f), new Vector3(1.0f, 1.6f, 1.0f), Quaternion.Euler(90f, 0f, 0f), mGray);
            PlanePart("ContrailL", pt, PrimitiveType.Cube, new Vector3(-4.2f, -0.7f, -26f), new Vector3(0.38f, 0.18f, 44f), Quaternion.identity, mTrail);
            PlanePart("ContrailR", pt, PrimitiveType.Cube, new Vector3(4.2f, -0.7f, -26f), new Vector3(0.38f, 0.18f, 44f), Quaternion.identity, mTrail);
            var nr = PlanePart("NavRed", pt, PrimitiveType.Sphere, new Vector3(-8.8f, 0f, 0.6f), new Vector3(0.65f, 0.65f, 0.65f), Quaternion.identity, MakePlaneMat(Color.red, Color.red * 3.5f)).GetComponent<Renderer>();
            var ng = PlanePart("NavGreen", pt, PrimitiveType.Sphere, new Vector3(8.8f, 0f, 0.6f), new Vector3(0.65f, 0.65f, 0.65f), Quaternion.identity, MakePlaneMat(Color.green, Color.green * 3.5f)).GetComponent<Renderer>();
            SkyPlane sp = new SkyPlane { tf = pt, speed = (i == 0 ? 34f : 30f), navRed = nr, navGreen = ng };
            if (i == 0) { sp.start = new Vector3(-135f, 52f, 12f); sp.end = new Vector3(280f, 54f, -18f); sp.pauseTimer = 0.5f; }
            else { sp.start = new Vector3(-20f, 64f, -260f); sp.end = new Vector3(24f, 64f, 260f); sp.pauseTimer = 10.0f; }
            pt.position = sp.start; pt.LookAt(sp.end);
            skyPlanes.Add(sp);
        }
    }
    private void LocatePlayerAndLegacyOcean()
    {
        legacyOceanSources.Clear();
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb == null) continue;
            string tn = mb.GetType().Name;
            if (tn.Contains("OliverController")) { playerTf = mb.transform; playerCC = mb.GetComponent<CharacterController>(); lastPlayerPos = playerTf.position; }
            if (tn.Contains("CityAudioEngine"))
            {
                foreach (var src in mb.GetComponents<AudioSource>())
                {
                    if (src != null && src.loop && src.clip != null && !src.clip.name.Contains("Eng") && !legacyOceanSources.Contains(src)) legacyOceanSources.Add(src);
                }
            }
        }
    }
    private void RefreshSceneTargets()
    {
        metroRoots.Clear(); extraPlaneRoots.Clear();
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null) continue;
            string nl = t.name.ToLower();
            if ((nl.Contains("metro") || nl.Contains("train")) && t.GetComponentInChildren<Renderer>() != null && !nl.Contains("system")) metroRoots.Add(t);
            else if ((nl.Contains("plane") || nl.Contains("aircraft") || nl.Contains("jet") || nl.Contains("boeing") || nl.Contains("airliner")) && !t.name.StartsWith("SkyAirplaneRoot_") && !nl.Contains("system") && !nl.Contains("audio") && t.GetComponentInChildren<Renderer>() != null) extraPlaneRoots.Add(t);
        }
    }
    private float NearestDist(List<Transform> list, Vector3 pos)
    {
        float best = 999f;
        for (int i = 0; i < list.Count; i++) { var t = list[i]; if (t == null) continue; float d = Vector3.Distance(pos, t.position); if (d < best) best = d; }
        return best;
    }
    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (playerTf == null) { LocatePlayerAndLegacyOcean(); return; }
        cacheTimer += dt; if (cacheTimer > 4.0f) { cacheTimer = 0f; RefreshSceneTargets(); }
        if (RealisticDesiVehiclesAndRidersUpgrade.CrashEventCounter != seenCrash) { seenCrash = RealisticDesiVehiclesAndRidersUpgrade.CrashEventCounter; sfxSrc.pitch = Random.Range(0.95f, 1.05f); sfxSrc.PlayOneShot(crashClip, 0.95f); }
        if (RealisticDesiVehiclesAndRidersUpgrade.BellEventCounter != seenBell) { seenBell = RealisticDesiVehiclesAndRidersUpgrade.BellEventCounter; sfxSrc.pitch = Random.Range(0.96f, 1.04f); sfxSrc.PlayOneShot(bellClip, 0.52f); }
        if (RealisticDesiVehiclesAndRidersUpgrade.HornEventCounter != seenHorn) { seenHorn = RealisticDesiVehiclesAndRidersUpgrade.HornEventCounter; sfxSrc.pitch = Random.Range(0.96f, 1.04f); sfxSrc.PlayOneShot(hornClip, 0.56f); }
        Vector3 p = playerTf.position;
        float edgeDist = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
        float radialDist = new Vector2(p.x, p.z).magnitude;
        float coastMetric = Mathf.Max(edgeDist, radialDist - 14f);
        float waterFactor = (coastMetric < 176f) ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(176f, 222f, coastMetric));
        oceanSrc.volume = Mathf.Lerp(oceanSrc.volume, waterFactor * 0.60f, dt * 4f);
        Vector3 delta = p - lastPlayerPos; lastPlayerPos = p;
        float horizMove = new Vector2(delta.x, delta.z).magnitude;
        float horizSpd = horizMove / Mathf.Max(dt, 0.001f);
        bool onFoot = (!RealisticDesiVehiclesAndRidersUpgrade.PlayerDrivingDesi && playerTf.gameObject.activeInHierarchy && (playerCC == null || playerCC.enabled) && horizSpd > 0.65f && horizSpd < 13.5f && Mathf.Abs(delta.y) < 0.16f);
        bool inWater = (radialDist > 218f || edgeDist > 216f || (edgeDist > 195f && p.y < 0.12f));
        if (onFoot)
        {
            stepAccum += horizMove;
            float stride = inWater ? 1.75f : (horizSpd > 6.5f ? 1.60f : 1.24f);
            if (stepAccum >= stride) { stepAccum = 0f; sfxSrc.pitch = Random.Range(0.92f, 1.08f); AudioClip cl = inWater ? waterSplashClip : (edgeDist > 176f ? stepSandClip : stepAsphaltClip); sfxSrc.PlayOneShot(cl, inWater ? 0.56f : (horizSpd > 6.5f ? 0.46f : 0.34f)); }
        }
        else stepAccum = 0f;
        float dCar = RealisticDesiVehiclesAndRidersUpgrade.NearestMovingCarDist;
        float dBike = RealisticDesiVehiclesAndRidersUpgrade.NearestMovingBikeDist;
        float dCng = RealisticDesiVehiclesAndRidersUpgrade.NearestMovingCngDist;
        float dSiren = RealisticDesiVehiclesAndRidersUpgrade.ActiveSirenDist;
        float dMetro = NearestDist(metroRoots, p);
        float carTarget = (dCar < 28f) ? Mathf.Pow(1f - dCar / 28f, 1.4f) * 0.24f : 0f;
        float bikeTarget = (dBike < 26f) ? Mathf.Pow(1f - dBike / 26f, 1.4f) * 0.22f : 0f;
        bool drivingCng = RealisticDesiVehiclesAndRidersUpgrade.PlayerDrivingDesi && RealisticDesiVehiclesAndRidersUpgrade.PlayerDesiKind == 2 && Mathf.Abs(RealisticDesiVehiclesAndRidersUpgrade.PlayerDesiSpeed) > 0.3f;
        float cngTarget = drivingCng ? 0.26f : ((dCng < 24f) ? Mathf.Pow(1f - dCng / 24f, 1.5f) * 0.18f : 0f);
        carSrc.volume = Mathf.Lerp(carSrc.volume, carTarget, dt * 5f);
        bikeSrc.volume = Mathf.Lerp(bikeSrc.volume, bikeTarget, dt * 5f);
        cngSrc.volume = Mathf.Lerp(cngSrc.volume, cngTarget, dt * 5f);
        cngSrc.pitch = Mathf.Lerp(cngSrc.pitch, drivingCng ? 0.90f + Mathf.Clamp01(Mathf.Abs(RealisticDesiVehiclesAndRidersUpgrade.PlayerDesiSpeed) / 16f) * 0.65f : 0.95f, dt * 4f);
        sirenSrc.volume = Mathf.Lerp(sirenSrc.volume, (dSiren < 90f) ? Mathf.Clamp01(1f - dSiren / 90f) * 0.34f : 0f, dt * 5f);
        metroSrc.volume = Mathf.Lerp(metroSrc.volume, (dMetro < 48f) ? Mathf.Clamp01(1f - dMetro / 48f) * 0.24f : 0f, dt * 4f);
        var kb = Keyboard.current;
        if (kb != null && kb.hKey.wasPressedThisFrame && dCar < 4.5f) { sfxSrc.pitch = 1f; sfxSrc.PlayOneShot(hornClip, 0.56f); }
        if (waterFactor < 0.15f) { birdTimer -= dt; if (birdTimer <= 0f) { sfxSrc.pitch = Random.Range(0.9f, 1.15f); sfxSrc.PlayOneShot(birdClip, 0.18f); birdTimer = Random.Range(9f, 16f); } }
        float nearestPlaneDist = NearestDist(extraPlaneRoots, p); float approachBias = 0f;
        bool blink = ((int)(Time.time * 3.2f) % 2 == 0);
        for (int i = 0; i < skyPlanes.Count; i++)
        {
            var sp = skyPlanes[i]; if (sp.tf == null) continue;
            if (sp.navRed != null) sp.navRed.enabled = blink; if (sp.navGreen != null) sp.navGreen.enabled = !blink;
            if (sp.pauseTimer > 0f) { sp.pauseTimer -= dt; continue; }
            Vector3 toEnd = sp.end - sp.tf.position;
            if (toEnd.magnitude < 10f) { sp.tf.position = sp.start; sp.tf.LookAt(sp.end); sp.pauseTimer = 8.0f; }
            else { Vector3 dir = toEnd.normalized; sp.tf.position += dir * (sp.speed * dt); float d = Vector3.Distance(p, sp.tf.position); if (d < nearestPlaneDist) { nearestPlaneDist = d; approachBias = Vector3.Dot(dir, (p - sp.tf.position).normalized); } }
        }
        float jetTarget = (nearestPlaneDist < 260f) ? Mathf.Pow(1f - nearestPlaneDist / 260f, 1.3f) * 0.62f : 0f;
        jetSrc.volume = Mathf.Lerp(jetSrc.volume, jetTarget, dt * 4f);
        jetSrc.pitch = Mathf.Lerp(jetSrc.pitch, 0.94f + approachBias * 0.14f, dt * 3f);
    }
    private void LateUpdate()
    {
        for (int i = 0; i < legacyOceanSources.Count; i++) { if (legacyOceanSources[i] != null) { legacyOceanSources[i].mute = true; legacyOceanSources[i].volume = 0f; } }
    }
}

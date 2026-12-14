using UnityEngine;
public class CityAudioEngine : MonoBehaviour
{
    private static CityAudioEngine inst;
    private AudioSource sfxSrc, engineSrc, oceanSrc;
    private AudioClip carEngineClip, bikeEngineClip, hornClip, sirenClip, pinClip, doorClip, skidClip, splashClip, jumpClip;
    private bool driving, isBikeMode, brakingMode; private float targetNormSpd, smoothRpm, skidCd;
    private Transform camT;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBoot()
    {
        Time.timeScale = 1f;
        foreach (var v in FindObjectsByType<VehicleEnterExit>(FindObjectsSortMode.None)) v.enabled = false;
        if (FindAnyObjectByType<CityAudioEngine>() == null)
        {
            GameObject go = new GameObject("CityAudioAndSystems"); DontDestroyOnLoad(go);
            go.AddComponent<CityAudioEngine>(); go.AddComponent<CityTrafficAndCarStealSystem>(); go.AddComponent<CityMapAndNavigationSystem>(); go.AddComponent<CityAirportSystem>(); go.AddComponent<CityMetroRailSystem>(); go.AddComponent<CityEnvironmentPolish>();
        }
        GameObject stray = GameObject.Find("OliverVisualRig"); if (stray != null) { stray.SetActive(false); Destroy(stray); }
        GameObject ol = GameObject.Find("Oliver");
        if (ol != null)
        {
            CharacterController cc = ol.GetComponent<CharacterController>(); if (cc == null) cc = ol.AddComponent<CharacterController>();
            cc.enabled = false; ol.transform.rotation = Quaternion.identity; Physics.SyncTransforms(); cc.enabled = true;
            OliverController oc = ol.GetComponent<OliverController>(); if (oc == null) oc = ol.AddComponent<OliverController>(); oc.enabled = true;
            OliverHumanCharacter oh = ol.GetComponent<OliverHumanCharacter>(); if (oh == null) oh = ol.AddComponent<OliverHumanCharacter>(); oh.enabled = true;
        }
        Camera mc = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (mc != null)
        {
            CityCameraFollow cf = mc.GetComponent<CityCameraFollow>();
            if (cf == null) cf = mc.gameObject.AddComponent<CityCameraFollow>();
            if (ol != null) cf.SetTarget(ol.transform, new Vector3(0f, 2.2f, -4.8f));
        }
    }
    private void Awake()
    {
        if (inst != null && inst != this) { Destroy(gameObject); return; } inst = this;
        Camera mc = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>(); if (mc != null) camT = mc.transform;
        sfxSrc = gameObject.AddComponent<AudioSource>(); sfxSrc.spatialBlend = 0f; sfxSrc.volume = 0.72f;
        engineSrc = gameObject.AddComponent<AudioSource>(); engineSrc.spatialBlend = 0f; engineSrc.loop = true; engineSrc.volume = 0f;
        oceanSrc = gameObject.AddComponent<AudioSource>(); oceanSrc.spatialBlend = 0f; oceanSrc.loop = true; oceanSrc.volume = 0.08f;
        carEngineClip = BuildEngineClip(52f, false); bikeEngineClip = BuildEngineClip(84f, true);
        hornClip = BuildDualHornClip(); sirenClip = BuildSweepClip(680f, 940f, 0.45f, 0.25f); pinClip = BuildSweepClip(580f, 1180f, 0.16f, 0.30f); doorClip = BuildDoorClip(); skidClip = BuildSkidClip(); splashClip = BuildSplashClip(); jumpClip = BuildSweepClip(220f, 520f, 0.13f, 0.32f);
        oceanSrc.clip = BuildOceanSurfClip(); oceanSrc.Play();
        engineSrc.clip = carEngineClip; engineSrc.Play();
    }
    private void Update()
    {
        if (skidCd > 0f) skidCd -= Time.deltaTime;
        AudioClip wantClip = isBikeMode ? bikeEngineClip : carEngineClip;
        if (engineSrc.clip != wantClip) { engineSrc.clip = wantClip; engineSrc.Play(); }
        float g = (targetNormSpd < 0.22f) ? (targetNormSpd / 0.22f) : ((targetNormSpd < 0.45f) ? ((targetNormSpd - 0.16f) / 0.29f) : ((targetNormSpd < 0.68f) ? ((targetNormSpd - 0.38f) / 0.30f) : ((targetNormSpd - 0.60f) / 0.26f)));
        float wantRpm = driving ? Mathf.Clamp01(0.15f + g * 0.85f) : 0f;
        smoothRpm = Mathf.Lerp(smoothRpm, wantRpm, 7.5f * Time.deltaTime);
        float targetVol = driving ? Mathf.Lerp(0.24f, 0.56f, smoothRpm) : 0f;
        engineSrc.volume = Mathf.Lerp(engineSrc.volume, targetVol, 8f * Time.deltaTime);
        engineSrc.pitch = Mathf.Lerp(isBikeMode ? 0.82f : 0.76f, isBikeMode ? 1.92f : 1.72f, smoothRpm);
        if (driving && brakingMode && targetNormSpd > 0.22f && skidCd <= 0f) { skidCd = 0.28f; sfxSrc.PlayOneShot(skidClip, 0.42f); }
        if (camT != null) { float edge = Mathf.Max(Mathf.Abs(camT.position.x), Mathf.Abs(camT.position.z)); oceanSrc.volume = Mathf.Lerp(0.05f, 0.32f, Mathf.InverseLerp(120f, 195f, edge)); }
    }
    public static void SetEngineState(bool active, float normSpeed, bool isBike = false, bool braking = false) { if (inst == null) return; inst.driving = active; inst.targetNormSpd = Mathf.Clamp01(normSpeed); inst.isBikeMode = isBike; inst.brakingMode = braking; }
    public static void PlayHorn() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.hornClip, 0.82f); }
    public static void PlaySirenPulse() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.sirenClip, 0.62f); }
    public static void PlayPinMark() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.pinClip, 0.70f); }
    public static void PlayDoor() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.doorClip, 0.72f); }
    public static void PlaySplash(float vol = 0.75f) { if (inst != null) inst.sfxSrc.PlayOneShot(inst.splashClip, vol); }
    public static void PlayJump(float vol = 0.65f) { if (inst != null) inst.sfxSrc.PlayOneShot(inst.jumpClip, vol); }
    private AudioClip BuildEngineClip(float baseHz, bool bike) { int sr = 44100; int len = sr * 2; float[] d = new float[len]; float lp = 0f; for (int i = 0; i < len; i++) { float t = (float)i / sr; float p = t * baseHz * Mathf.PI * 2f; float burble = 1f + 0.14f * Mathf.Sin(t * (bike ? 26f : 18f) * Mathf.PI * 2f); float raw = Mathf.Sin(p) * 0.48f + Mathf.Sin(p * 2f) * 0.32f + Mathf.Sin(p * 3f) * (bike ? 0.22f : 0.12f) + Mathf.Sin(p * 0.5f) * 0.25f; raw *= burble; lp = Mathf.Lerp(lp, raw, bike ? 0.26f : 0.18f); d[i] = Mathf.Clamp(lp * 0.85f, -0.95f, 0.95f); } AudioClip c = AudioClip.Create(bike ? "BikeEng" : "CarEng", len, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip BuildDualHornClip() { int sr = 44100; int len = (int)(sr * 0.28f); float[] d = new float[len]; for (int i = 0; i < len; i++) { float t = (float)i / sr; float env = Mathf.Sin(Mathf.Clamp01((float)i / len) * Mathf.PI); float w = Mathf.Sin(t * 410f * Mathf.PI * 2f) * 0.45f + Mathf.Sin(t * 515f * Mathf.PI * 2f) * 0.45f + Mathf.Sin(t * 820f * Mathf.PI * 2f) * 0.15f; d[i] = w * env * 0.42f; } AudioClip c = AudioClip.Create("Horn", len, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip BuildSkidClip() { int sr = 44100; int len = (int)(sr * 0.26f); float[] d = new float[len]; System.Random r = new System.Random(19); for (int i = 0; i < len; i++) { float t = (float)i / sr; float env = Mathf.Sin(((float)i / len) * Mathf.PI); float n = (float)(r.NextDouble() * 2.0 - 1.0); float screech = Mathf.Sin(t * 1450f * Mathf.PI * 2f) * 0.55f + n * 0.35f; d[i] = screech * env * 0.32f; } AudioClip c = AudioClip.Create("Skid", len, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip BuildSplashClip() { int sr = 44100; int len = (int)(sr * 0.34f); float[] d = new float[len]; System.Random r = new System.Random(31); float lp = 0f; for (int i = 0; i < len; i++) { float u = (float)i / len; float env = Mathf.Sin(Mathf.Clamp01(u * 6f) * Mathf.PI * 0.5f) * Mathf.Exp(-u * 4.5f); float n = (float)(r.NextDouble() * 2.0 - 1.0); lp = Mathf.Lerp(lp, n, 0.22f); d[i] = lp * env * 0.65f; } AudioClip c = AudioClip.Create("Splash", len, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip BuildSweepClip(float f0, float f1, float dur, float vol) { int sr = 44100; int len = (int)(sr * dur); float[] d = new float[len]; float ph = 0f; for (int i = 0; i < len; i++) { float u = (float)i / len; ph += Mathf.Lerp(f0, f1, u) / sr; d[i] = Mathf.Sin(ph * Mathf.PI * 2f) * Mathf.Sin(u * Mathf.PI) * vol; } AudioClip c = AudioClip.Create("Swp", len, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip BuildDoorClip() { int sr = 44100; int len = (int)(sr * 0.14f); float[] d = new float[len]; for (int i = 0; i < len; i++) { float u = (float)i / len; d[i] = Mathf.Sin(u * 28f) * Mathf.Exp(-u * 14f) * 0.55f; } AudioClip c = AudioClip.Create("Door", len, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip BuildOceanSurfClip() { int sr = 44100; int len = sr * 3; float[] d = new float[len]; System.Random r = new System.Random(7); float lp = 0f; for (int i = 0; i < len; i++) { float u = (float)i / len; float swell = 0.45f + 0.55f * Mathf.Sin(u * Mathf.PI * 2f); float n = (float)(r.NextDouble() * 2.0 - 1.0); lp = Mathf.Lerp(lp, n, 0.035f); d[i] = lp * swell * 0.45f; } AudioClip c = AudioClip.Create("Ocean", len, 1, sr, false); c.SetData(d, 0); return c; }
}

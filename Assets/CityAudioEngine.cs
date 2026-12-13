using UnityEngine;
public class CityAudioEngine : MonoBehaviour
{
    private static CityAudioEngine inst;
    private AudioSource sfxSrc, engineSrc, oceanSrc, birdSrc;
    private AudioClip jumpClip, splashClip, doorClip, hornClip, sirenClip, pinClip, chirpClip;
    private Transform oliverT; private float birdTimer;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() { if (FindFirstObjectByType<CityAudioEngine>() == null) { GameObject go = new GameObject("OliversCitySystems"); DontDestroyOnLoad(go); go.AddComponent<CityAudioEngine>(); go.AddComponent<CityTrafficAndCarStealSystem>(); go.AddComponent<CityMapAndNavigationSystem>(); go.AddComponent<CityLivingWorldSystem>(); } }
    private void Awake()
    {
        inst = this; sfxSrc = gameObject.AddComponent<AudioSource>(); sfxSrc.spatialBlend = 0f;
        engineSrc = gameObject.AddComponent<AudioSource>(); engineSrc.loop = true; engineSrc.volume = 0.10f; engineSrc.clip = MakeEngineClip();
        oceanSrc = gameObject.AddComponent<AudioSource>(); oceanSrc.loop = true; oceanSrc.volume = 0.0f; oceanSrc.clip = MakeOceanClip(); oceanSrc.Play();
        birdSrc = gameObject.AddComponent<AudioSource>(); birdSrc.spatialBlend = 0f; birdSrc.volume = 0.08f;
        jumpClip = MakeSoftChime(0.11f, 210f, 330f, 0.08f); splashClip = MakeWaterSplash(0.28f, 0.15f);
        doorClip = MakeSoftChime(0.14f, 180f, 110f, 0.15f); hornClip = MakeDualTone(0.22f, 349f, 440f, 0.15f);
        sirenClip = MakeDualTone(0.45f, 650f, 820f, 0.14f); pinClip = MakeSoftChime(0.18f, 523f, 784f, 0.14f);
        chirpClip = MakeBirdChirp();
    }
    private void Update() { if (oliverT == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) oliverT = o.transform; } if (oliverT != null && oceanSrc != null) { float edge = Mathf.Max(Mathf.Abs(oliverT.position.x) - 185f, Mathf.Abs(oliverT.position.z) - 185f); oceanSrc.volume = Mathf.Clamp01(edge / 30f) * 0.15f; } birdTimer -= Time.deltaTime; if (birdTimer <= 0f) { birdTimer = Random.Range(4.5f, 9.0f); if (birdSrc != null && chirpClip != null) birdSrc.PlayOneShot(chirpClip); } }
    public static void PlayFootstep(bool sand) { }
    public static void PlayJump() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.jumpClip); }
    public static void PlaySplash() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.splashClip); }
    public static void PlayDoor() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.doorClip); }
    public static void PlayHorn() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.hornClip); }
    public static void PlaySirenPulse() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.sirenClip); }
    public static void PlayPinMark() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.pinClip); }
    public static void SetEngineState(bool active, float speedRatio) { if (inst == null) return; if (active) { if (!inst.engineSrc.isPlaying) inst.engineSrc.Play(); inst.engineSrc.pitch = Mathf.Lerp(0.78f, 1.75f, speedRatio); } else if (inst.engineSrc.isPlaying) inst.engineSrc.Stop(); }
    private AudioClip MakeBirdChirp() { int sr = 22050, n = (int)(sr * 0.36f); float[] d = new float[n]; for (int i = 0; i < n; i++) { float t = (float)i / n; float seg = (t < 0.45f) ? (t / 0.45f) : ((t > 0.55f) ? ((t - 0.55f) / 0.45f) : -1f); if (seg >= 0f) { float env = Mathf.Sin(Mathf.PI * seg); float freq = Mathf.Lerp(2100f, 3200f, Mathf.Sin(Mathf.PI * seg)); d[i] = Mathf.Sin(2f * Mathf.PI * freq * t * 0.36f) * env * 0.14f; } } AudioClip c = AudioClip.Create("bd", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeWaterSplash(float dur, float amp) { int sr = 22050, n = (int)(sr * dur); float[] d = new float[n]; System.Random r = new System.Random(); float lp1 = 0f, lp2 = 0f; for (int i = 0; i < n; i++) { float env = Mathf.Sin(Mathf.PI * Mathf.Pow((float)i / n, 0.6f)); lp1 = Mathf.Lerp(lp1, (float)(r.NextDouble() * 2.0 - 1.0), 0.12f); lp2 = Mathf.Lerp(lp2, lp1, 0.12f); d[i] = lp2 * env * amp; } AudioClip c = AudioClip.Create("sp", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeSoftChime(float dur, float f1, float f2, float amp) { int sr = 22050, n = (int)(sr * dur); float[] d = new float[n]; for (int i = 0; i < n; i++) { float t = (float)i / n; float env = Mathf.Sin(Mathf.PI * t); d[i] = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(f1, f2, t) * t * dur) * env * amp; } AudioClip c = AudioClip.Create("ch", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeDualTone(float dur, float f1, float f2, float amp) { int sr = 22050, n = (int)(sr * dur); float[] d = new float[n]; for (int i = 0; i < n; i++) { float t = (float)i / sr; float env = Mathf.Sin(Mathf.PI * ((float)i / n)); d[i] = (Mathf.Sin(2f * Mathf.PI * f1 * t) + Mathf.Sin(2f * Mathf.PI * f2 * t)) * 0.5f * env * amp; } AudioClip c = AudioClip.Create("dt", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeEngineClip() { int sr = 22050, n = sr; float[] d = new float[n]; for (int i = 0; i < n; i++) { float t = (float)i / sr; d[i] = (Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 96f * t) * 0.3f) * 0.3f; } AudioClip c = AudioClip.Create("eg", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeOceanClip() { int sr = 22050, n = sr * 2; float[] d = new float[n]; System.Random r = new System.Random(); float lp = 0f; for (int i = 0; i < n; i++) { float wave = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.4f * i / sr); lp = Mathf.Lerp(lp, (float)(r.NextDouble() * 2.0 - 1.0), 0.05f); d[i] = lp * wave * 0.25f; } AudioClip c = AudioClip.Create("oc", n, 1, sr, false); c.SetData(d, 0); return c; }
}

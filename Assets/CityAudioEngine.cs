using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
public class CityAudioEngine : MonoBehaviour
{
    private static CityAudioEngine inst;
    private AudioSource sfxSrc, engineSrc, oceanSrc;
    private AudioClip stepClip, sandClip, jumpClip, splashClip, doorClip, hornClip, sirenClip;
    private Transform oliverT;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() { if (FindFirstObjectByType<CityAudioEngine>() == null) { GameObject go = new GameObject("OliversCityAudioAndTraffic"); DontDestroyOnLoad(go); go.AddComponent<CityAudioEngine>(); go.AddComponent<CityTrafficAndCarStealSystem>(); } }
    private void Awake()
    {
        inst = this; sfxSrc = gameObject.AddComponent<AudioSource>(); sfxSrc.spatialBlend = 0f;
        engineSrc = gameObject.AddComponent<AudioSource>(); engineSrc.loop = true; engineSrc.volume = 0.22f; engineSrc.clip = MakeEngineClip();
        oceanSrc = gameObject.AddComponent<AudioSource>(); oceanSrc.loop = true; oceanSrc.volume = 0.0f; oceanSrc.clip = MakeOceanClip(); oceanSrc.Play();
        stepClip = MakeNoiseBeep(0.07f, 140f, 0.28f); sandClip = MakeNoiseBeep(0.11f, 90f, 0.22f);
        jumpClip = MakeSweep(0.16f, 180f, 420f, 0.25f); splashClip = MakeNoiseBeep(0.32f, 260f, 0.38f);
        doorClip = MakeSweep(0.18f, 220f, 95f, 0.35f); hornClip = MakeTone(0.28f, 340f, 440f, 0.30f); sirenClip = MakeSweep(0.65f, 620f, 920f, 0.25f);
    }
    private void Update()
    {
        if (oliverT == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) oliverT = o.transform; }
        if (oliverT != null && oceanSrc != null) { float beachFactor = Mathf.Clamp01((oliverT.position.x - 125f) / 35f); oceanSrc.volume = beachFactor * 0.32f; }
    }
    public static void PlayFootstep(bool sand) { if (inst != null) inst.sfxSrc.PlayOneShot(sand ? inst.sandClip : inst.stepClip); }
    public static void PlayJump() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.jumpClip); }
    public static void PlaySplash() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.splashClip); }
    public static void PlayDoor() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.doorClip); }
    public static void PlayHorn() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.hornClip); }
    public static void PlaySirenPulse() { if (inst != null) inst.sfxSrc.PlayOneShot(inst.sirenClip); }
    public static void SetEngineState(bool active, float speedRatio) { if (inst == null) return; if (active) { if (!inst.engineSrc.isPlaying) inst.engineSrc.Play(); inst.engineSrc.pitch = Mathf.Lerp(0.75f, 1.95f, speedRatio); } else if (inst.engineSrc.isPlaying) inst.engineSrc.Stop(); }
    private AudioClip MakeNoiseBeep(float dur, float freq, float amp) { int sr = 22050, n = (int)(sr * dur); float[] d = new float[n]; System.Random r = new System.Random(); for (int i = 0; i < n; i++) { float env = 1f - (float)i / n; float nz = (float)(r.NextDouble() * 2.0 - 1.0); d[i] = (nz * 0.6f + Mathf.Sin(2f * Mathf.PI * freq * i / sr) * 0.4f) * env * amp; } AudioClip c = AudioClip.Create("c", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeSweep(float dur, float f1, float f2, float amp) { int sr = 22050, n = (int)(sr * dur); float[] d = new float[n]; for (int i = 0; i < n; i++) { float t = (float)i / n; float f = Mathf.Lerp(f1, f2, t); d[i] = Mathf.Sin(2f * Mathf.PI * f * t * dur) * (1f - t * 0.5f) * amp; } AudioClip c = AudioClip.Create("s", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeTone(float dur, float f1, float f2, float amp) { int sr = 22050, n = (int)(sr * dur); float[] d = new float[n]; for (int i = 0; i < n; i++) { float t = (float)i / sr; d[i] = (Mathf.Sin(2f * Mathf.PI * f1 * t) + Mathf.Sin(2f * Mathf.PI * f2 * t)) * 0.5f * amp; } AudioClip c = AudioClip.Create("t", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeEngineClip() { int sr = 22050, n = sr; float[] d = new float[n]; for (int i = 0; i < n; i++) { float t = (float)i / sr; d[i] = (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.4f) * 0.4f; } AudioClip c = AudioClip.Create("eng", n, 1, sr, false); c.SetData(d, 0); return c; }
    private AudioClip MakeOceanClip() { int sr = 22050, n = sr * 2; float[] d = new float[n]; System.Random r = new System.Random(); for (int i = 0; i < n; i++) { float wave = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.5f * i / sr); d[i] = (float)(r.NextDouble() * 2.0 - 1.0) * wave * 0.35f; } AudioClip c = AudioClip.Create("sea", n, 1, sr, false); c.SetData(d, 0); return c; }
}

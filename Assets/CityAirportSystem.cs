using UnityEngine;
using System.Collections.Generic;
public class CityAirportSystem : MonoBehaviour
{
    private class LivePlane { public Transform root, gear; public List<Renderer> strobes = new List<Renderer>(); public float phase; }
    private readonly List<LivePlane> livePlanes = new List<LivePlane>();
    private Transform radarDish, windsock;
    private Material matStrobeOn, matStrobeOff;
    private const float RunwayZ = -174f, TaxiZ = -157f, RunwayY = 0.38f, GearH = 2.04f;
    private void Start() { ClearAirportZone(); BuildAirport(); }
    private void ClearAirportZone()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null || t.name == "CityAirportPro") continue;
            string n = t.name;
            if (n == "Airport" || n.StartsWith("ParkedJet") || n.StartsWith("SkyAirliner") || n == "ATCRadar" || n.StartsWith("AirportTerminal")) { t.gameObject.SetActive(false); continue; }
            if (n == "Oliver" || n.Contains("Camera") || n.Contains("Light") || n.Contains("Ocean") || n.Contains("Water") || n.Contains("Sea") || n.Contains("Island") || n.Contains("Terrain") || n.Contains("Sand") || n.Contains("Beach") || n.Contains("CityAudio")) continue;
            Renderer r = t.GetComponent<Renderer>();
            if (r == null) continue;
            if (t.root != null && (t.root.name == "Oliver" || t.root.name == "CityAirportPro" || t.root.name == "CityAudioAndSystems")) continue;
            Bounds b = r.bounds;
            if (b.size.x > 160f || b.size.z > 160f) continue;
            if (Mathf.Abs(b.center.x) < 130f && b.center.z < -109f && b.center.z > -195f) t.gameObject.SetActive(false);
        }
    }
    private Material Mat(Color c, float sm = 0.2f, float met = 0f, bool emit = false, float eMul = 1.6f)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh); m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm); if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", sm);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
        if (emit) { m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * eMul); }
        return m;
    }
    private GameObject Box(string n, Transform p, Vector3 lp, Vector3 ls, Material m, bool col = true, Vector3 le = default)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n;
        if (!col) DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localEulerAngles = le; g.transform.localScale = ls;
        g.GetComponent<MeshRenderer>().sharedMaterial = m; return g;
    }
    private GameObject Cyl(string n, Transform p, Vector3 lp, Vector3 ls, Material m, bool col = false, Vector3 le = default)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n;
        if (!col) DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localEulerAngles = le; g.transform.localScale = ls;
        g.GetComponent<MeshRenderer>().sharedMaterial = m; return g;
    }
    private void BuildAirport()
    {
        GameObject rootGo = new GameObject("CityAirportPro"); Transform rt = rootGo.transform;
        Material grass = Mat(new Color(0.19f, 0.50f, 0.24f), 0.06f);
        Material tarmac = Mat(new Color(0.17f, 0.18f, 0.20f), 0.14f);
        Material apron = Mat(new Color(0.50f, 0.52f, 0.55f), 0.12f);
        Material white = Mat(new Color(0.95f, 0.96f, 0.98f), 0.22f);
        Material yellow = Mat(new Color(0.96f, 0.78f, 0.14f), 0.22f);
        Material concrete = Mat(new Color(0.76f, 0.78f, 0.80f), 0.14f);
        Material steel = Mat(new Color(0.52f, 0.56f, 0.62f), 0.65f, 0.72f);
        Material glass = Mat(new Color(0.12f, 0.38f, 0.56f), 0.92f, 0.55f);
        Material red = Mat(new Color(0.86f, 0.16f, 0.18f), 0.30f);
        Material bdGreen = Mat(new Color(0.00f, 0.42f, 0.28f), 0.20f);
        Material lightW = Mat(new Color(1f, 0.96f, 0.82f), 0.5f, 0f, true, 2.2f);
        Material lightB = Mat(new Color(0.20f, 0.68f, 1f), 0.5f, 0f, true, 2.0f);
        Material lightG = Mat(new Color(0.18f, 1f, 0.35f), 0.5f, 0f, true, 2.2f);
        Material lightR = Mat(new Color(1f, 0.20f, 0.20f), 0.5f, 0f, true, 2.2f);
        matStrobeOn = Mat(Color.white, 0.5f, 0f, true, 3.0f); matStrobeOff = Mat(new Color(0.3f, 0.3f, 0.35f), 0.3f);
        Box("AirfieldGrass", rt, new Vector3(0f, 0.14f, -150f), new Vector3(254f, 0.28f, 78f), grass, true);
        Box("GateRamp", rt, new Vector3(0f, 0.15f, -109.2f), new Vector3(26f, 0.28f, 4.4f), tarmac, true, new Vector3(-3.6f, 0f, 0f));
        Box("DropoffRoad", rt, new Vector3(0f, 0.31f, -113.2f), new Vector3(114f, 0.06f, 4.4f), tarmac, true);
        Box("ApronPad", rt, new Vector3(0f, 0.31f, -137.5f), new Vector3(148f, 0.06f, 27f), apron, true);
        Box("Taxiway", rt, new Vector3(0f, 0.34f, TaxiZ), new Vector3(218f, 0.06f, 9f), tarmac, true);
        Box("TaxiLine", rt, new Vector3(0f, 0.382f, TaxiZ), new Vector3(210f, 0.02f, 0.36f), yellow, false);
        foreach (float cx in new float[] { -102f, -40f, 40f, 102f }) { Box("Conn_" + cx, rt, new Vector3(cx, 0.34f, -165.5f), new Vector3(10f, 0.06f, 17f), tarmac, true); Box("ConnL_" + cx, rt, new Vector3(cx, 0.382f, -165.5f), new Vector3(0.36f, 0.02f, 15f), yellow, false); }
        Box("Runway", rt, new Vector3(0f, 0.35f, RunwayZ), new Vector3(228f, 0.06f, 18f), tarmac, true);
        Box("RwyEdgeN", rt, new Vector3(0f, 0.392f, RunwayZ + 8.3f), new Vector3(224f, 0.02f, 0.45f), white, false);
        Box("RwyEdgeS", rt, new Vector3(0f, 0.392f, RunwayZ - 8.3f), new Vector3(224f, 0.02f, 0.45f), white, false);
        for (float x = -90f; x <= 90f; x += 12f) Box("RwyDash", rt, new Vector3(x, 0.392f, RunwayZ), new Vector3(6.2f, 0.02f, 0.55f), white, false);
        foreach (float ex in new float[] { -107f, 107f }) { for (int k = -3; k <= 3; k++) Box("Piano", rt, new Vector3(ex, 0.392f, RunwayZ + k * 2.1f), new Vector3(7.4f, 0.02f, 0.92f), white, false); }
        foreach (float tx in new float[] { -78f, 78f }) { Box("TDZ_N", rt, new Vector3(tx, 0.392f, RunwayZ + 4.2f), new Vector3(9.5f, 0.02f, 1.4f), white, false); Box("TDZ_S", rt, new Vector3(tx, 0.392f, RunwayZ - 4.2f), new Vector3(9.5f, 0.02f, 1.4f), white, false); }
        for (float x = -110f; x <= 110f; x += 12f) { Box("RLN", rt, new Vector3(x, 0.56f, RunwayZ + 9.4f), new Vector3(0.30f, 0.42f, 0.30f), lightW, false); Box("RLS", rt, new Vector3(x, 0.56f, RunwayZ - 9.4f), new Vector3(0.30f, 0.42f, 0.30f), lightW, false); }
        for (float x = -104f; x <= 104f; x += 16f) Box("TXL", rt, new Vector3(x, 0.52f, TaxiZ + 4.9f), new Vector3(0.24f, 0.34f, 0.24f), lightB, false);
        for (int k = -3; k <= 3; k++) { Box("ThrW", rt, new Vector3(-114.5f, 0.56f, RunwayZ + k * 2.4f), new Vector3(0.34f, 0.42f, 0.34f), lightG, false); Box("ThrE", rt, new Vector3(114.5f, 0.56f, RunwayZ + k * 2.4f), new Vector3(0.34f, 0.42f, 0.34f), lightR, false); }
        for (int p = 0; p < 4; p++) Box("PAPI_" + p, rt, new Vector3(-92f, 0.65f, RunwayZ - 11.2f - p * 1.3f), new Vector3(0.50f, 0.50f, 0.50f), p < 2 ? lightW : lightR, false);
        BuildFenceLine(rt, new Vector3(-126f, 0.28f, -111f), new Vector3(-14f, 0.28f, -111f), concrete, steel, red);
        BuildFenceLine(rt, new Vector3(14f, 0.28f, -111f), new Vector3(126f, 0.28f, -111f), concrete, steel, red);
        BuildFenceLine(rt, new Vector3(-126f, 0.28f, -189f), new Vector3(126f, 0.28f, -189f), concrete, steel, red);
        BuildFenceLine(rt, new Vector3(-126f, 0.28f, -111f), new Vector3(-126f, 0.28f, -189f), concrete, steel, red);
        BuildFenceLine(rt, new Vector3(126f, 0.28f, -111f), new Vector3(126f, 0.28f, -189f), concrete, steel, red);
        Box("GatePillarL", rt, new Vector3(-13.5f, 3.1f, -111f), new Vector3(1.6f, 5.6f, 1.6f), concrete, true);
        Box("GatePillarR", rt, new Vector3(13.5f, 3.1f, -111f), new Vector3(1.6f, 5.6f, 1.6f), concrete, true);
        Box("GateArch", rt, new Vector3(0f, 5.7f, -111f), new Vector3(28.6f, 1.1f, 1.4f), glass, false);
        Box("GateStrip", rt, new Vector3(0f, 6.3f, -111f), new Vector3(28.8f, 0.24f, 1.5f), lightB, false);
        Box("TerminalBase", rt, new Vector3(0f, 4.3f, -119.5f), new Vector3(70f, 8.0f, 9.0f), concrete, true);
        Box("TerminalGlass", rt, new Vector3(0f, 4.6f, -119.5f), new Vector3(66f, 6.0f, 9.4f), glass, false);
        Box("TerminalRoof", rt, new Vector3(0f, 8.8f, -120f), new Vector3(76f, 0.9f, 13.5f), white, false);
        Box("TerminalAccent", rt, new Vector3(0f, 9.3f, -120f), new Vector3(76.4f, 0.22f, 13.8f), lightB, false);
        for (float x = -30f; x <= 30f; x += 10f) Box("TRib", rt, new Vector3(x, 4.7f, -119.5f), new Vector3(0.65f, 8.6f, 10.2f), steel, false);
        foreach (float jx in new float[] { -29.2f, 20.8f }) { Box("JetBridge_" + jx, rt, new Vector3(jx, 3.8f, -128.2f), new Vector3(2.4f, 2.4f, 8.6f), white, true); Box("JetLink_" + jx, rt, new Vector3(jx + 1.8f, 3.8f, -132.2f), new Vector3(3.0f, 2.2f, 2.2f), steel, false); Box("JBPillar_" + jx, rt, new Vector3(jx, 1.8f, -131.5f), new Vector3(0.55f, 3.2f, 0.55f), steel, false); }
        Box("ATCPillar", rt, new Vector3(58f, 10.8f, -121f), new Vector3(4.6f, 21f, 4.6f), concrete, true);
        Cyl("ATCCab", rt, new Vector3(58f, 23.1f, -121f), new Vector3(8.4f, 2.2f, 8.4f), glass, false);
        Cyl("ATCRoof", rt, new Vector3(58f, 25.4f, -121f), new Vector3(9.4f, 0.45f, 9.4f), white, false);
        radarDish = Box("ATCRadarPro", rt, new Vector3(58f, 26.8f, -121f), new Vector3(4.8f, 0.9f, 0.45f), yellow, false).transform;
        Box("ATCBeacon", rt, new Vector3(58f, 27.6f, -121f), new Vector3(0.5f, 0.5f, 0.5f), lightR, false);
        Box("Hangar", rt, new Vector3(-76f, 5.1f, -123f), new Vector3(26f, 9.6f, 16f), steel, true);
        Box("HangarRoof", rt, new Vector3(-76f, 10.3f, -123f), new Vector3(27.5f, 1.0f, 17f), white, false);
        Box("HangarDoor", rt, new Vector3(-76f, 4.1f, -131.1f), new Vector3(20f, 7.6f, 0.3f), tarmac, false);
        Cyl("WindsockPole", rt, new Vector3(78f, 3.5f, -163f), new Vector3(0.18f, 3.2f, 0.18f), white, false);
        windsock = Box("Windsock", rt, new Vector3(79.1f, 6.4f, -163f), new Vector3(2.2f, 0.55f, 0.55f), red, false).transform;
        Cyl("BDFlagPole", rt, new Vector3(18f, 4.8f, -113.5f), new Vector3(0.16f, 4.5f, 0.16f), steel, false);
        Box("BDFlag", rt, new Vector3(20.2f, 8.2f, -113.5f), new Vector3(4.2f, 2.5f, 0.08f), bdGreen, false);
        Cyl("BDFlagSun", rt, new Vector3(20.0f, 8.2f, -113.5f), new Vector3(1.45f, 0.09f, 1.45f), red, false, new Vector3(90f, 0f, 0f));
        BuildAirliner(rt, "GateAirliner_1", new Vector3(-25f, RunwayY + GearH, -139.5f), Quaternion.Euler(0f, 0f, 0f), false);
        BuildAirliner(rt, "GateAirliner_2", new Vector3(25f, RunwayY + GearH, -139.5f), Quaternion.Euler(0f, 0f, 0f), false);
        livePlanes.Add(BuildAirliner(rt, "ActiveAirliner_1", new Vector3(-102f, RunwayY + GearH, RunwayZ), Quaternion.Euler(0f, 90f, 0f), true, 0.18f));
        livePlanes.Add(BuildAirliner(rt, "ActiveAirliner_2", new Vector3(-102f, RunwayY + GearH, RunwayZ), Quaternion.Euler(0f, 90f, 0f), true, 0.72f));
    }
    private void BuildFenceLine(Transform rt, Vector3 a, Vector3 b, Material conc, Material steel, Material red)
    {
        Vector3 d = b - a; float len = d.magnitude; Vector3 mid = (a + b) * 0.5f; Quaternion rot = Quaternion.LookRotation(d.normalized, Vector3.up);
        GameObject fg = new GameObject("FenceSeg"); fg.transform.SetParent(rt, false); fg.transform.position = mid; fg.transform.rotation = rot;
        Box("WallBase", fg.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.42f, 0.70f, len), conc, true);
        Box("TopRail", fg.transform, new Vector3(0f, 2.75f, 0f), new Vector3(0.12f, 0.12f, len), steel, false);
        Box("MidRail", fg.transform, new Vector3(0f, 1.75f, 0f), new Vector3(0.10f, 0.10f, len), steel, false);
        Box("GuardWire", fg.transform, new Vector3(0f, 3.05f, 0f), new Vector3(0.28f, 0.08f, len), red, false);
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 8f));
        for (int i = 0; i <= posts; i++) { float z = Mathf.Lerp(-len * 0.5f, len * 0.5f, (float)i / posts); Box("Post", fg.transform, new Vector3(0f, 1.65f, z), new Vector3(0.18f, 3.1f, 0.18f), steel, false); }
    }
    private LivePlane BuildAirliner(Transform rt, string n, Vector3 pos, Quaternion rot, bool active, float startPhase = 0f)
    {
        GameObject go = new GameObject(n); go.transform.SetParent(rt, false); go.transform.position = pos; go.transform.rotation = rot;
        Transform t = go.transform;
        Material body = Mat(new Color(0.96f, 0.97f, 0.99f), 0.72f, 0.15f);
        Material belly = Mat(new Color(0.76f, 0.80f, 0.85f), 0.55f, 0.25f);
        Material wing = Mat(new Color(0.86f, 0.88f, 0.92f), 0.65f, 0.25f);
        Material cockpit = Mat(new Color(0.08f, 0.12f, 0.18f), 0.92f, 0.35f);
        Material tailG = Mat(new Color(0.02f, 0.48f, 0.32f), 0.55f, 0.15f);
        Material tailR = Mat(new Color(0.92f, 0.18f, 0.22f), 0.55f, 0.15f);
        Material eng = Mat(new Color(0.24f, 0.27f, 0.32f), 0.65f, 0.70f);
        Material tire = Mat(new Color(0.10f, 0.10f, 0.12f), 0.12f);
        Material navR = Mat(Color.red, 0.5f, 0f, true, 2.5f); Material navG = Mat(Color.green, 0.5f, 0f, true, 2.5f);
        Cyl("Fuselage", t, Vector3.zero, new Vector3(2.3f, 8.8f, 2.3f), body, !active, new Vector3(90f, 0f, 0f));
        GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(nose.GetComponent<Collider>()); nose.transform.SetParent(t, false); nose.transform.localPosition = new Vector3(0f, -0.08f, 8.8f); nose.transform.localScale = new Vector3(2.26f, 2.15f, 4.2f); nose.GetComponent<MeshRenderer>().sharedMaterial = body;
        GameObject tailC = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(tailC.GetComponent<Collider>()); tailC.transform.SetParent(t, false); tailC.transform.localPosition = new Vector3(0f, 0.22f, -8.8f); tailC.transform.localScale = new Vector3(2.1f, 1.9f, 5.2f); tailC.GetComponent<MeshRenderer>().sharedMaterial = body;
        Box("CockpitGlass", t, new Vector3(0f, 0.42f, 9.65f), new Vector3(1.55f, 0.45f, 1.25f), cockpit, false, new Vector3(16f, 0f, 0f));
        Box("LiveryStripe", t, new Vector3(0f, -0.15f, 0f), new Vector3(2.34f, 0.28f, 16.5f), tailG, false);
        Box("WindowBand", t, new Vector3(0f, 0.34f, 0.6f), new Vector3(2.33f, 0.22f, 13.5f), cockpit, false);
        Box("WingL", t, new Vector3(-5.8f, -0.35f, -0.5f), new Vector3(11.4f, 0.24f, 2.8f), wing, false, new Vector3(0f, 18f, -4f));
        Box("WingR", t, new Vector3(5.8f, -0.35f, -0.5f), new Vector3(11.4f, 0.24f, 2.8f), wing, false, new Vector3(0f, -18f, 4f));
        Box("WingletL", t, new Vector3(-11.1f, 0.35f, -2.2f), new Vector3(0.22f, 1.35f, 1.1f), tailR, false, new Vector3(0f, 0f, 14f));
        Box("WingletR", t, new Vector3(11.1f, 0.35f, -2.2f), new Vector3(0.22f, 1.35f, 1.1f), tailR, false, new Vector3(0f, 0f, -14f));
        Cyl("EngL", t, new Vector3(-3.6f, -0.95f, 0.8f), new Vector3(1.05f, 1.55f, 1.05f), eng, false, new Vector3(90f, 0f, 0f));
        Cyl("EngR", t, new Vector3(3.6f, -0.95f, 0.8f), new Vector3(1.05f, 1.55f, 1.05f), eng, false, new Vector3(90f, 0f, 0f));
        Box("HStabL", t, new Vector3(-2.6f, 0.45f, -9.8f), new Vector3(4.8f, 0.18f, 1.6f), wing, false, new Vector3(0f, 20f, 0f));
        Box("HStabR", t, new Vector3(2.6f, 0.45f, -9.8f), new Vector3(4.8f, 0.18f, 1.6f), wing, false, new Vector3(0f, -20f, 0f));
        Box("TailFin", t, new Vector3(0f, 2.45f, -9.4f), new Vector3(0.28f, 3.9f, 3.1f), tailG, false, new Vector3(-18f, 0f, 0f));
        Box("TailLogo", t, new Vector3(0f, 2.65f, -9.5f), new Vector3(0.32f, 1.35f, 1.35f), tailR, false, new Vector3(-18f, 0f, 0f));
        Box("NavL", t, new Vector3(-11.2f, -0.05f, -2.2f), new Vector3(0.32f, 0.32f, 0.32f), navR, false);
        Box("NavR", t, new Vector3(11.2f, -0.05f, -2.2f), new Vector3(0.32f, 0.32f, 0.32f), navG, false);
        LivePlane lp = new LivePlane { root = t, phase = startPhase };
        lp.strobes.Add(Box("StrobeL", t, new Vector3(-11.2f, 0.95f, -2.2f), new Vector3(0.28f, 0.28f, 0.28f), matStrobeOn, false).GetComponent<Renderer>());
        lp.strobes.Add(Box("StrobeR", t, new Vector3(11.2f, 0.95f, -2.2f), new Vector3(0.28f, 0.28f, 0.28f), matStrobeOn, false).GetComponent<Renderer>());
        GameObject gearGo = new GameObject("Gear"); gearGo.transform.SetParent(t, false); lp.gear = gearGo.transform;
        Cyl("NoseStrut", lp.gear, new Vector3(0f, -1.35f, 7.2f), new Vector3(0.18f, 0.60f, 0.18f), belly, false);
        Cyl("NoseWheel", lp.gear, new Vector3(0f, -1.78f, 7.2f), new Vector3(0.45f, 0.18f, 0.45f), tire, false, new Vector3(0f, 0f, 90f));
        foreach (float gx in new float[] { -2.2f, 2.2f }) { Cyl("MainStrut", lp.gear, new Vector3(gx, -1.30f, -0.5f), new Vector3(0.22f, 0.62f, 0.22f), belly, false); Cyl("MainWheel", lp.gear, new Vector3(gx, -1.76f, -0.5f), new Vector3(0.58f, 0.26f, 0.58f), tire, false, new Vector3(0f, 0f, 90f)); }
        return lp;
    }
    private Vector3 EvalFlightPos(float u, out float gearOpen, out float extraPitch, out float bank)
    {
        float gY = RunwayY + GearH; gearOpen = 1f; extraPitch = 0f; bank = 0f;
        if (u < 0.12f) { float t = u / 0.12f; return Vector3.Lerp(new Vector3(-35f, gY, TaxiZ), new Vector3(-102f, gY, TaxiZ), t); }
        if (u < 0.18f) { float t = (u - 0.12f) / 0.06f; return Vector3.Lerp(new Vector3(-102f, gY, TaxiZ), new Vector3(-102f, gY, RunwayZ), t); }
        if (u < 0.33f) { float t = (u - 0.18f) / 0.15f; float x = Mathf.Lerp(-102f, 62f, t * t); float lift = Mathf.Clamp01((t - 0.68f) / 0.32f); extraPitch = -lift * 12f; return new Vector3(x, gY + lift * lift * 15f, RunwayZ); }
        if (u < 0.44f) { float t = (u - 0.33f) / 0.11f; gearOpen = Mathf.Clamp01(1f - t * 3f); return new Vector3(Mathf.Lerp(62f, 255f, t), Mathf.Lerp(gY + 15f, 68f, t), RunwayZ - Mathf.Sin(t * Mathf.PI * 0.5f) * 32f); }
        if (u < 0.72f) { float t = (u - 0.44f) / 0.28f; gearOpen = 0f; float ang = Mathf.Lerp(0f, Mathf.PI, t); bank = 22f; return new Vector3(Mathf.Cos(ang) * 260f, 68f + Mathf.Sin(ang) * 14f, -206f - Mathf.Sin(ang) * 145f); }
        if (u < 0.86f) { float t = (u - 0.72f) / 0.14f; gearOpen = Mathf.Clamp01(t * 2.5f); float y = Mathf.Lerp(68f, gY, t * t * (3f - 2f * t)); extraPitch = t > 0.78f ? -5.5f * Mathf.Sin(((t - 0.78f) / 0.22f) * Mathf.PI) : 0f; return new Vector3(Mathf.Lerp(-260f, -84f, t), y, Mathf.Lerp(-206f, RunwayZ, Mathf.SmoothStep(0f, 1f, t))); }
        if (u < 0.94f) { float t = (u - 0.86f) / 0.08f; float ease = 1f - (1f - t) * (1f - t); return new Vector3(Mathf.Lerp(-84f, 102f, ease), gY, RunwayZ); }
        float rt = (u - 0.94f) / 0.06f;
        return rt < 0.45f ? Vector3.Lerp(new Vector3(102f, gY, RunwayZ), new Vector3(102f, gY, TaxiZ), rt / 0.45f) : Vector3.Lerp(new Vector3(102f, gY, TaxiZ), new Vector3(-35f, gY, TaxiZ), (rt - 0.45f) / 0.55f);
    }
    private void Update()
    {
        if (radarDish != null) radarDish.Rotate(0f, 55f * Time.deltaTime, 0f);
        if (windsock != null) windsock.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 3.2f) * 14f, Mathf.Sin(Time.time * 5.5f) * 6f);
        bool strobeOn = (Time.time % 1.1f) < 0.10f;
        for (int i = 0; i < livePlanes.Count; i++)
        {
            LivePlane lp = livePlanes[i]; if (lp.root == null) continue;
            lp.phase = (lp.phase + Time.deltaTime / 64f) % 1f;
            Vector3 p0 = EvalFlightPos(lp.phase, out float gOpen, out float ePitch, out float bank);
            Vector3 p1 = EvalFlightPos((lp.phase + 0.0025f) % 1f, out _, out _, out _);
            lp.root.position = p0;
            Vector3 dir = p1 - p0;
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(ePitch, 0f, bank);
                lp.root.rotation = Quaternion.Slerp(lp.root.rotation, targetRot, 7f * Time.deltaTime);
            }
            if (lp.gear != null) lp.gear.localScale = Vector3.one * Mathf.Lerp(0.01f, 1f, gOpen);
            for (int s = 0; s < lp.strobes.Count; s++) if (lp.strobes[s] != null) lp.strobes[s].sharedMaterial = strobeOn ? matStrobeOn : matStrobeOff;
        }
    }
}

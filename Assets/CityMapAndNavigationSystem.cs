using UnityEngine;
using UnityEngine.InputSystem;
public class CityMapAndNavigationSystem : MonoBehaviour
{
    private bool mapOpen, hasPin;
    private Vector3 pinWorldPos;
    private string pinLabel = "";
    private GameObject beamObj, ringObj;
    private Transform playerT;
    private Texture2D mapTex;
    private GUIStyle titleSt, btnSt, lblSt, gpsSt;
    private readonly string[] placeNames = new string[] { "Hospital", "Police & Jail", "Ammu-Zone", "Airport", "Central Park", "School", "Fire Station", "Office Tower", "East Beach" };
    private readonly Vector3[] placeCoords = new Vector3[] { new Vector3(-115, 0, -22), new Vector3(-115, 0, 18), new Vector3(-75, 0, -62), new Vector3(-105, 0, -118), new Vector3(75, 0, 25), new Vector3(115, 0, 58), new Vector3(115, 0, -62), new Vector3(75, 0, 98), new Vector3(162, 0, 0) };
    private void Start() { BuildViceStyleMapTexture(); Build3DBeacon(); }
    private void BuildViceStyleMapTexture()
    {
        int s = 512; mapTex = new Texture2D(s, s);
        Color sea = new Color(0.55f, 0.72f, 0.90f), sand = new Color(0.96f, 0.93f, 0.72f), grass = new Color(0.18f, 0.68f, 0.14f), land = new Color(0.65f, 0.63f, 0.56f), road = new Color(0.06f, 0.06f, 0.07f), bldg = new Color(0.98f, 0.98f, 0.98f), edge = new Color(0.22f, 0.24f, 0.26f);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            float wx = Mathf.Lerp(-220f, 220f, (float)x / s), wz = Mathf.Lerp(-220f, 220f, (float)y / s);
            float wobble = Mathf.Sin(wz * 0.045f) * 6f + Mathf.Cos(wx * 0.05f) * 4f;
            Color c = sea;
            bool inWestBeach = wx > -176f + wobble && wx < -20f + wobble * 0.5f && wz > -178f && wz < 174f;
            bool inEastBeach = wx > 20f + wobble * 0.5f && wx < 180f + wobble && wz > -176f && wz < 174f;
            bool inMidIsland = (wx * wx + (wz - 25f) * (wz - 25f)) < 480f;
            if (inWestBeach || inEastBeach || inMidIsland) c = sand;
            bool inWestGreen = wx > -162f + wobble && wx < -26f + wobble * 0.5f && wz > -164f && wz < 160f;
            bool inEastGreen = wx > 26f + wobble * 0.5f && wx < 152f + wobble && wz > -162f && wz < 160f;
            bool inMidGreen = (wx * wx + (wz - 25f) * (wz - 25f)) < 260f;
            if (inWestGreen || inEastGreen || inMidGreen) c = grass;
            bool inWestCity = wx > -154f && wx < -30f && wz > -154f && wz < 152f;
            bool inEastCity = wx > 30f && wx < 148f && wz > -152f && wz < 152f;
            if (inWestCity || inEastCity) c = land;
            if (wx > 61f && wx < 89f && wz > 11f && wz < 39f) c = grass;
            if (inWestCity && wz > -85f && wz < 145f && ((Mathf.Abs(wx + 115f) < 12f || Mathf.Abs(wx + 75f) < 12f) && Mathf.Abs(Mathf.Repeat(wz + 15f, 40f) - 20f) < 11f)) c = bldg;
            if (inEastCity && wz > -115f && wz < 145f && ((Mathf.Abs(wx - 75f) < 12f || Mathf.Abs(wx - 115f) < 12f) && Mathf.Abs(Mathf.Repeat(wz + 15f, 40f) - 20f) < 11f) && !(wx > 61f && wx < 89f && wz > 11f && wz < 39f)) c = bldg;
            bool onWestRoad = inWestCity && ((Mathf.Abs(wx + 135f) < 3.2f || Mathf.Abs(wx + 95f) < 3.2f || Mathf.Abs(wx + 55f) < 3.2f) && wz > -95f && wz < 145f || (wz > -85f && Mathf.Abs(Mathf.Repeat(wz + 35f, 40f) - 20f) < 3.2f));
            bool onEastRoad = inEastCity && ((Mathf.Abs(wx - 55f) < 3.2f || Mathf.Abs(wx - 95f) < 3.2f || Mathf.Abs(wx - 135f) < 3.2f) && wz > -135f && wz < 145f || (Mathf.Abs(Mathf.Repeat(wz + 35f, 40f) - 20f) < 3.2f));
            bool onRunway = wx > -145f && wx < -42f && Mathf.Abs(wz + 138f) < 3.8f;
            bool onBridge = Mathf.Abs(wx) <= 34f && (Mathf.Abs(wz + 105f) < 3.6f || Mathf.Abs(wz + 25f) < 3.6f || Mathf.Abs(wz - 75f) < 3.6f);
            if (onWestRoad || onEastRoad || onRunway || onBridge) c = road;
            if (x < 4 || x > s - 5 || y < 4 || y > s - 5) c = edge;
            mapTex.SetPixel(x, y, c);
        }
        mapTex.Apply();
    }
    private void Build3DBeacon()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh); Color col = new Color(1f, 0.20f, 0.55f, 0.65f); m.color = col; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col); m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * 1.4f);
        beamObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(beamObj.GetComponent<Collider>()); beamObj.transform.localScale = new Vector3(1.4f, 90f, 1.4f); beamObj.GetComponent<MeshRenderer>().sharedMaterial = m; beamObj.SetActive(false);
        ringObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(ringObj.GetComponent<Collider>()); ringObj.transform.localScale = new Vector3(5.5f, 0.12f, 5.5f); ringObj.GetComponent<MeshRenderer>().sharedMaterial = m; ringObj.SetActive(false);
    }
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) mapOpen = !mapOpen;
        GameObject o = GameObject.Find("Oliver"); if (o != null && o.activeInHierarchy) playerT = o.transform; else if (Camera.main != null) playerT = Camera.main.transform;
        if (hasPin && beamObj != null) { beamObj.transform.position = pinWorldPos + Vector3.up * 90f; ringObj.transform.position = pinWorldPos + Vector3.up * 0.2f; if (playerT != null && Vector3.Distance(new Vector3(playerT.position.x, 0, playerT.position.z), pinWorldPos) < 6f) ClearPin(); }
    }
    private void SetPin(Vector3 worldPos, string label) { pinWorldPos = new Vector3(worldPos.x, 0f, worldPos.z); pinLabel = label; hasPin = true; beamObj.SetActive(true); ringObj.SetActive(true); CityAudioEngine.PlayPinMark(); }
    private void ClearPin() { hasPin = false; beamObj.SetActive(false); ringObj.SetActive(false); }
    private Vector2 WorldToRect(Vector3 wp, Rect r) { float u = Mathf.InverseLerp(-220f, 220f, wp.x), v = Mathf.InverseLerp(-220f, 220f, wp.z); return new Vector2(r.x + u * r.width, r.y + (1f - v) * r.height); }
    private Vector3 RectToWorld(Vector2 mp, Rect r) { float u = Mathf.Clamp01((mp.x - r.x) / r.width), v = Mathf.Clamp01(1f - (mp.y - r.y) / r.height); return new Vector3(Mathf.Lerp(-220f, 220f, u), 0f, Mathf.Lerp(-220f, 220f, v)); }
    private void OnGUI()
    {
        if (titleSt == null) { titleSt = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold }; titleSt.normal.textColor = Color.cyan; btnSt = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold }; btnSt.normal.textColor = Color.white; lblSt = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold }; lblSt.normal.textColor = new Color(0.1f, 0.1f, 0.12f); gpsSt = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold }; gpsSt.normal.textColor = new Color(1f, 0.85f, 0.2f); }
        Rect mini = new Rect(14, 14, 175, 175); GUI.DrawTexture(mini, mapTex);
        if (playerT != null) { Vector2 pp = WorldToRect(playerT.position, mini); GUI.color = Color.red; GUI.Box(new Rect(pp.x - 5, pp.y - 5, 10, 10), ""); GUI.color = Color.white; }
        if (hasPin) { Vector2 mp = WorldToRect(pinWorldPos, mini); GUI.color = Color.magenta; GUI.Box(new Rect(mp.x - 6, mp.y - 6, 12, 12), ""); GUI.color = Color.white; }
        if (GUI.Button(new Rect(14, 193, 175, 32), mapOpen ? "[M] CLOSE MAP" : "[M] CITY MAP", btnSt)) mapOpen = !mapOpen;
        if (hasPin && playerT != null) { Vector3 flat = pinWorldPos - new Vector3(playerT.position.x, 0, playerT.position.z); float dist = flat.magnitude; float ang = Vector3.SignedAngle(new Vector3(playerT.forward.x, 0, playerT.forward.z), flat.normalized, Vector3.up); string arrow = Mathf.Abs(ang) < 25f ? "^ AHEAD" : (ang > 0 ? "> RIGHT" : "< LEFT"); GUI.Box(new Rect(Screen.width * 0.5f - 180, 14, 360, 36), "GPS: " + pinLabel.ToUpper() + "  (" + Mathf.RoundToInt(dist) + "m)  " + arrow, gpsSt); }
        if (!mapOpen) return;
        Rect panel = new Rect(Screen.width * 0.5f - 370, Screen.height * 0.5f - 255, 740, 510);
        GUI.Box(panel, "OLIVER'S CITY ISLAND MAP  (CLICK ANYWHERE TO AUTO-MARK)", titleSt);
        Rect mr = new Rect(panel.x + 18, panel.y + 42, 450, 450); GUI.DrawTexture(mr, mapTex);
        for (int i = 0; i < placeNames.Length; i++) { Vector2 lp = WorldToRect(placeCoords[i], mr); GUI.Label(new Rect(lp.x - 28, lp.y - 9, 95, 20), "• " + placeNames[i], lblSt); }
        if (playerT != null) { Vector2 pp = WorldToRect(playerT.position, mr); GUI.color = Color.red; GUI.Box(new Rect(pp.x - 6, pp.y - 6, 12, 12), ""); GUI.color = Color.white; }
        if (hasPin) { Vector2 mp = WorldToRect(pinWorldPos, mr); GUI.color = Color.magenta; GUI.Box(new Rect(mp.x - 8, mp.y - 8, 16, 16), ""); GUI.color = Color.white; }
        if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && mr.Contains(Event.current.mousePosition)) { Vector3 wp = RectToWorld(Event.current.mousePosition, mr); SetPin(wp, "Marked Spot"); Event.current.Use(); }
        for (int i = 0; i < placeNames.Length; i++) if (GUI.Button(new Rect(panel.x + 484, panel.y + 42 + i * 36, 238, 30), placeNames[i], btnSt)) SetPin(placeCoords[i], placeNames[i]);
        if (hasPin && GUI.Button(new Rect(panel.x + 484, panel.y + 385, 238, 34), "FAST TRAVEL TO MARK", btnSt) && playerT != null) { CharacterController cc = playerT.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; playerT.position = pinWorldPos + Vector3.up * 1.5f; if (cc != null) cc.enabled = true; mapOpen = false; }
        if (hasPin && GUI.Button(new Rect(panel.x + 484, panel.y + 427, 238, 32), "CLEAR MARKER", btnSt)) ClearPin();
    }
}

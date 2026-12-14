using UnityEngine;
using UnityEngine.InputSystem;
public class CityMapAndNavigationSystem : MonoBehaviour
{
    public static bool IsMapOpen; private bool mapOpen, hasPin; private Vector3 pinWorldPos; private string pinLabel = "";
    private GameObject beamObj, ringObj; private Transform playerT;
    private Texture2D fullMapTex, roundMiniTex, dotTex, panelTex, btnTex, btnHoverTex, closeTex, gpsTex;
    private GUIStyle titleSt, btnSt, closeSt, lblSt, lblShadowSt, gpsSt, clockSt, cashSt, hpSt, starSt, wpnSt, northSt;
    private int health = 100, armor = 100, cash = 50000, wpnIdx = 0;
    private float gameMinutes = 14f * 60f + 30f, healCd;
    private readonly string[] wpns = new string[] { "FIST", "PISTOL", "CARBINE" };
    private readonly string[] placeNames = new string[] { "Central Plaza", "Football Stadium", "Cricket Ground", "Basketball/Tennis", "Flower Garden", "Ferris Wheel Park", "West Hospital", "East Hospital", "Central Police", "North Police", "Gas Station", "Super Shop", "Grand Hotel", "Airport Terminal" };
    private readonly Vector3[] placeCoords = new Vector3[] { new Vector3(0, 0, -58), new Vector3(-88, 0, -14), new Vector3(-88, 0, -146), new Vector3(132, 0, -58), new Vector3(-132, 0, -58), new Vector3(44, 0, 74), new Vector3(-88, 0, -102), new Vector3(88, 0, 30), new Vector3(-88, 0, 30), new Vector3(88, 0, -102), new Vector3(0, 0, -102), new Vector3(-44, 0, -58), new Vector3(0, 0, -14), new Vector3(0, 0, -106) };
    private void Start() { BuildTextures(); Build3DBeacon(); }
    private Texture2D MakeSolidTex(Color col) { Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false); for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) t.SetPixel(x, y, col); t.Apply(); return t; }
    private Texture2D MakeCircleTex(int sz) { Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false); float h = sz * 0.5f; for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(h, h)) / h; float a = d > 0.96f ? 0f : (d > 0.72f ? 1f : 1f); Color c = d > 0.96f ? new Color(0, 0, 0, 0) : (d > 0.74f ? new Color(1f, 1f, 1f, a) : new Color(1f, 1f, 1f, a)); t.SetPixel(x, y, c); } t.Apply(); return t; }
    private Color SampleMapColor(float wx, float wz)
    {
        Color deepSea = new Color(0.10f, 0.38f, 0.68f), midSea = new Color(0.16f, 0.54f, 0.80f), lagoon = new Color(0.32f, 0.80f, 0.92f), foam = new Color(0.84f, 0.96f, 0.99f), sand = new Color(0.96f, 0.89f, 0.68f), grass = new Color(0.28f, 0.74f, 0.42f), land = new Color(0.90f, 0.88f, 0.82f), road = new Color(0.64f, 0.68f, 0.74f), roadLine = new Color(0.94f, 0.92f, 0.84f), bldg = new Color(0.98f, 0.95f, 0.92f), bldgPink = new Color(0.97f, 0.86f, 0.90f), runway = new Color(0.56f, 0.60f, 0.67f);
        float dist = Mathf.Sqrt(wx * wx + wz * wz); float ang = Mathf.Atan2(wz, wx);
        float coastR = 204f + Mathf.Sin(ang * 3f) * 14f + Mathf.Cos(ang * 5f + 0.8f) * 9f;
        float seaT = Mathf.Clamp01((dist - coastR) / 95f);
        Color c = Color.Lerp(midSea, deepSea, seaT);
        if (dist < coastR + 34f) c = Color.Lerp(lagoon, midSea, Mathf.Clamp01((dist - coastR) / 34f));
        if (dist < coastR + 5f && dist > coastR - 1f) c = foam;
        if (dist < coastR) c = sand;
        if (dist < coastR - 18f) c = grass;
        if (dist < coastR - 28f && Mathf.Abs(wx) < 174f && Mathf.Abs(wz) < 174f) c = land;
        float rx = Mathf.Repeat(wx + 154f, 44f), rz = Mathf.Repeat(wz + 154f, 44f);
        bool onRoadX = Mathf.Abs(wx) < 160f && Mathf.Abs(wz) < 160f && (rx < 2.4f || rx > 41.6f);
        bool onRoadZ = Mathf.Abs(wx) < 160f && Mathf.Abs(wz) < 160f && (rz < 2.4f || rz > 41.6f);
        bool onRoad = onRoadX || onRoadZ;
        bool onCenter = (onRoadX && (rx < 0.55f || rx > 43.45f)) || (onRoadZ && (rz < 0.55f || rz > 43.45f));
        bool inPark = (Mathf.Abs(wx + 88f) < 15f && (Mathf.Abs(wz) < 15f || Mathf.Abs(wz + 132f) < 15f)) || (Mathf.Abs(wx + 132f) < 15f && (Mathf.Abs(wz + 44f) < 15f || Mathf.Abs(wz - 88f) < 15f)) || (Mathf.Abs(wx - 132f) < 15f && Mathf.Abs(wz + 44f) < 15f) || (Mathf.Abs(wx - 44f) < 15f && (Mathf.Abs(wz - 88f) < 15f || Mathf.Abs(wz) < 15f)) || (Mathf.Abs(wx) < 15f && (Mathf.Abs(wz + 44f) < 15f || Mathf.Abs(wz - 132f) < 15f));
        if (inPark) c = grass;
        bool inBldg = !inPark && !onRoad && Mathf.Abs(wx) < 146f && wz > -104f && wz < 146f && (Mathf.Abs(Mathf.Repeat(wx + 132f, 44f)) < 10f || Mathf.Abs(Mathf.Repeat(wx + 132f, 44f) - 44f) < 10f) && (Mathf.Abs(Mathf.Repeat(wz + 132f, 44f)) < 10f || Mathf.Abs(Mathf.Repeat(wz + 132f, 44f) - 44f) < 10f);
        if (inBldg) c = ((Mathf.FloorToInt(wx / 44f) + Mathf.FloorToInt(wz / 44f)) % 2 == 0) ? bldg : bldgPink;
        if (wz > -183f && wz < -165f && Mathf.Abs(wx) < 114f) { c = runway; if (Mathf.Abs(wz + 174f) < 1.1f && Mathf.Repeat(wx + 80f, 10f) < 5.5f) c = roadLine; }
        if (onRoad) c = onCenter ? roadLine : road;
        return c;
    }
    private void BuildTextures()
    {
        int s = 512; fullMapTex = new Texture2D(s, s, TextureFormat.RGBA32, false); roundMiniTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        Color pinkRing = new Color(1.0f, 0.36f, 0.80f, 1f), whiteRing = new Color(0.95f, 0.98f, 1f, 0.95f);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            float wx = Mathf.Lerp(-280f, 280f, (float)x / s), wz = Mathf.Lerp(-280f, 280f, (float)y / s);
            Color mc = SampleMapColor(wx, wz);
            if (x < 3 || x > s - 4 || y < 3 || y > s - 4) mc = whiteRing;
            fullMapTex.SetPixel(x, y, mc);
            float dx = (x - 256f) / 256f, dy = (y - 256f) / 256f; float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r > 0.99f) roundMiniTex.SetPixel(x, y, new Color(0, 0, 0, 0));
            else if (r > 0.92f) roundMiniTex.SetPixel(x, y, pinkRing);
            else if (r > 0.89f) roundMiniTex.SetPixel(x, y, whiteRing);
            else roundMiniTex.SetPixel(x, y, mc);
        }
        fullMapTex.Apply(); roundMiniTex.Apply();
        dotTex = MakeCircleTex(32);
        panelTex = MakeSolidTex(new Color(0.06f, 0.16f, 0.28f, 0.88f));
        btnTex = MakeSolidTex(new Color(0.11f, 0.30f, 0.46f, 0.94f));
        btnHoverTex = MakeSolidTex(new Color(0.18f, 0.50f, 0.70f, 0.98f));
        closeTex = MakeSolidTex(new Color(0.90f, 0.22f, 0.36f, 0.96f));
        gpsTex = MakeSolidTex(new Color(0.06f, 0.20f, 0.32f, 0.84f));
    }
    private void Build3DBeacon() { Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard"); Material m = new Material(sh); Color col = new Color(1f, 0.20f, 0.55f, 0.65f); m.color = col; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col); m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * 1.4f); beamObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(beamObj.GetComponent<Collider>()); beamObj.transform.localScale = new Vector3(1.4f, 90f, 1.4f); beamObj.GetComponent<MeshRenderer>().sharedMaterial = m; beamObj.SetActive(false); ringObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(ringObj.GetComponent<Collider>()); ringObj.transform.localScale = new Vector3(5.5f, 0.12f, 5.5f); ringObj.GetComponent<MeshRenderer>().sharedMaterial = m; ringObj.SetActive(false); }
    private void Update()
    {
        gameMinutes = (gameMinutes + Time.deltaTime * 2.5f) % 1440f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.mKey.wasPressedThisFrame) mapOpen = !mapOpen;
            if (mapOpen && Keyboard.current.escapeKey.wasPressedThisFrame) mapOpen = false; IsMapOpen = mapOpen;
            if (Keyboard.current.qKey.wasPressedThisFrame) wpnIdx = (wpnIdx + 1) % wpns.Length;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) wpnIdx = 0; if (Keyboard.current.digit2Key.wasPressedThisFrame) wpnIdx = 1; if (Keyboard.current.digit3Key.wasPressedThisFrame) wpnIdx = 2;
        }
        GameObject o = GameObject.Find("Oliver"); if (o != null && o.activeInHierarchy) playerT = o.transform; else { Camera mc = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>(); if (mc != null) playerT = mc.transform; }
        if (playerT != null && healCd <= 0f)
        {
            bool atHosp = (Vector2.Distance(new Vector2(playerT.position.x, playerT.position.z), new Vector2(-88f, -88f)) < 4f) || (Vector2.Distance(new Vector2(playerT.position.x, playerT.position.z), new Vector2(88f, 44f)) < 4f);
            if (atHosp && health < 100) { health = 100; armor = 100; healCd = 1.5f; CityAudioEngine.PlayPinMark(); }
        }
        if (healCd > 0f) healCd -= Time.deltaTime;
        if (hasPin && beamObj != null) { beamObj.transform.position = pinWorldPos + Vector3.up * 90f; ringObj.transform.position = pinWorldPos + Vector3.up * 0.2f; if (playerT != null && Vector3.Distance(new Vector3(playerT.position.x, 0, playerT.position.z), pinWorldPos) < 6f) { ClearPin(); cash += 250; } }
    }
    private void SetPin(Vector3 worldPos, string label) { pinWorldPos = new Vector3(worldPos.x, 0f, worldPos.z); pinLabel = label; hasPin = true; beamObj.SetActive(true); ringObj.SetActive(true); CityAudioEngine.PlayPinMark(); }
    private void ClearPin() { hasPin = false; beamObj.SetActive(false); ringObj.SetActive(false); }
    private Vector2 WorldToRect(Vector3 wp, Rect r) { float u = Mathf.InverseLerp(-280f, 280f, wp.x), v = Mathf.InverseLerp(-280f, 280f, wp.z); return new Vector2(r.x + u * r.width, r.y + (1f - v) * r.height); }
    private Vector3 RectToWorld(Vector2 mp, Rect r) { float u = Mathf.Clamp01((mp.x - r.x) / r.width), v = Mathf.Clamp01(1f - (mp.y - r.y) / r.height); return new Vector3(Mathf.Lerp(-280f, 280f, u), 0f, Mathf.Lerp(-280f, 280f, v)); }
    private void DrawDot(Vector2 p, float sz, Color fill) { GUI.color = Color.white; GUI.DrawTexture(new Rect(p.x - (sz + 4) * 0.5f, p.y - (sz + 4) * 0.5f, sz + 4, sz + 4), dotTex); GUI.color = fill; GUI.DrawTexture(new Rect(p.x - sz * 0.5f, p.y - sz * 0.5f, sz, sz), dotTex); GUI.color = Color.white; }
    private void OnGUI()
    {
        if (titleSt == null)
        {
            titleSt = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; titleSt.normal.textColor = new Color(0.75f, 0.96f, 1f);
            btnSt = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; btnSt.normal.background = btnTex; btnSt.hover.background = btnHoverTex; btnSt.active.background = btnHoverTex; btnSt.normal.textColor = Color.white; btnSt.hover.textColor = Color.white;
            closeSt = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; closeSt.normal.background = closeTex; closeSt.hover.background = closeTex; closeSt.normal.textColor = Color.white; closeSt.hover.textColor = Color.white;
            lblSt = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold }; lblSt.normal.textColor = new Color(0.10f, 0.14f, 0.22f);
            lblShadowSt = new GUIStyle(lblSt); lblShadowSt.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            gpsSt = new GUIStyle(GUI.skin.box) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; gpsSt.normal.background = gpsTex; gpsSt.normal.textColor = new Color(1f, 0.88f, 0.28f);
            clockSt = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; clockSt.normal.textColor = new Color(0.45f, 0.88f, 1.0f);
            cashSt = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; cashSt.normal.textColor = new Color(0.18f, 0.92f, 0.42f);
            hpSt = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; hpSt.normal.textColor = new Color(1.0f, 0.42f, 0.82f);
            starSt = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; starSt.normal.textColor = new Color(0.32f, 0.72f, 0.98f);
            wpnSt = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; wpnSt.normal.background = gpsTex; wpnSt.hover.background = btnHoverTex; wpnSt.normal.textColor = new Color(0.55f, 0.96f, 1.0f);
            northSt = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; northSt.normal.textColor = Color.white;
        }
        Rect mini = new Rect(18, Screen.height - 196, 178, 178); GUI.DrawTexture(mini, roundMiniTex);
        GUI.Label(new Rect(mini.x + 78, mini.y + 4, 22, 18), "N", northSt);
        if (playerT != null) DrawDot(WorldToRect(playerT.position, mini), 8f, new Color(1f, 0.22f, 0.28f));
        if (hasPin) DrawDot(WorldToRect(pinWorldPos, mini), 9f, new Color(1f, 0.28f, 0.86f));
        if (GUI.Button(new Rect(18, Screen.height - 228, 108, 26), mapOpen ? "CLOSE [ESC]" : "MAP [M]", btnSt)) mapOpen = !mapOpen;
        float rx = Screen.width - 315;
        int hr = Mathf.FloorToInt(gameMinutes / 60f), mn = Mathf.FloorToInt(gameMinutes % 60f);
        GUI.Label(new Rect(rx, 18, 205, 28), string.Format("{0:00}:{1:00}", hr, mn), clockSt);
        GUI.Label(new Rect(rx - 20, 44, 215, 30), "$" + cash.ToString("D8"), cashSt);
        GUI.Label(new Rect(rx - 20, 72, 215, 28), "HP: " + health + "   ARM: " + armor, hpSt);
        GUI.Label(new Rect(rx - 20, 98, 215, 26), "* * * * * *", starSt);
        if (GUI.Button(new Rect(Screen.width - 92, 14, 78, 78), wpns[wpnIdx] + "\n[Q]", wpnSt)) wpnIdx = (wpnIdx + 1) % wpns.Length;
        if (hasPin && playerT != null) { Vector3 flat = pinWorldPos - new Vector3(playerT.position.x, 0, playerT.position.z); float dist = flat.magnitude; float ang = Vector3.SignedAngle(new Vector3(playerT.forward.x, 0, playerT.forward.z), flat.normalized, Vector3.up); string arrow = Mathf.Abs(ang) < 25f ? "^ AHEAD" : (ang > 0 ? "> RIGHT" : "< LEFT"); GUI.Box(new Rect(Screen.width * 0.5f - 180, 14, 360, 34), "GPS: " + pinLabel.ToUpper() + "  (" + Mathf.RoundToInt(dist) + "m)  " + arrow, gpsSt); }
        IsMapOpen = mapOpen; if (!mapOpen) return;
        Rect panel = new Rect(Screen.width * 0.5f - 390, Screen.height * 0.5f - 275, 780, 550);
        GUI.DrawTexture(panel, panelTex);
        GUI.Label(new Rect(panel.x + 18, panel.y + 6, panel.width - 72, 30), "OLIVER'S VICE PARADISE MAP   (CLICK TO MARK  |  ESC OR X TO CLOSE)", titleSt);
        if (GUI.Button(new Rect(panel.x + panel.width - 42, panel.y + 6, 34, 30), "X", closeSt)) { mapOpen = false; return; }
        Rect mr = new Rect(panel.x + 18, panel.y + 44, 470, 470); GUI.DrawTexture(mr, fullMapTex);
        for (int i = 0; i < placeNames.Length; i++) { Vector2 lp = WorldToRect(placeCoords[i], mr); GUI.Label(new Rect(lp.x - 27, lp.y - 8, 108, 18), "- " + placeNames[i], lblShadowSt); GUI.Label(new Rect(lp.x - 28, lp.y - 9, 108, 18), "- " + placeNames[i], lblSt); }
        if (playerT != null) DrawDot(WorldToRect(playerT.position, mr), 10f, new Color(1f, 0.22f, 0.28f));
        if (hasPin) DrawDot(WorldToRect(pinWorldPos, mr), 12f, new Color(1f, 0.28f, 0.86f));
        if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && mr.Contains(Event.current.mousePosition)) { Vector3 wp = RectToWorld(Event.current.mousePosition, mr); SetPin(wp, "Marked Spot"); Event.current.Use(); }
        for (int i = 0; i < placeNames.Length; i++) if (GUI.Button(new Rect(panel.x + 504, panel.y + 42 + i * 31, 258, 27), placeNames[i], btnSt)) SetPin(placeCoords[i], placeNames[i]);
        if (hasPin && GUI.Button(new Rect(panel.x + 504, panel.y + 480, 258, 28), "FAST TRAVEL TO MARK", btnSt) && playerT != null) { CharacterController cc = playerT.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; playerT.position = pinWorldPos + Vector3.up * 1.5f; Physics.SyncTransforms(); if (cc != null) cc.enabled = true; mapOpen = false; }
        if (hasPin && GUI.Button(new Rect(panel.x + 504, panel.y + 511, 258, 26), "CLEAR MARKER", btnSt)) ClearPin();
    }
}

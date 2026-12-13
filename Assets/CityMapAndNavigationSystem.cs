using UnityEngine;
using UnityEngine.InputSystem;
public class CityMapAndNavigationSystem : MonoBehaviour
{
    private bool mapOpen, hasPin; private Vector3 pinWorldPos; private string pinLabel = "";
    private GameObject beamObj, ringObj; private Transform playerT;
    private Texture2D fullMapTex, roundMiniTex;
    private GUIStyle titleSt, btnSt, closeSt, lblSt, gpsSt, clockSt, cashSt, hpSt, starSt, wpnSt;
    private int health = 100, armor = 100, cash = 50000, wanted = 0, wpnIdx = 0;
    private float gameMinutes = 14f * 60f + 30f, healCd;
    private readonly string[] wpns = new string[] { "FIST", "PISTOL", "CARBINE" };
    private readonly string[] placeNames = new string[] { "Central Plaza", "Football Stadium", "Cricket Ground", "Basketball/Tennis", "Flower Garden", "Ferris Wheel Park", "West Hospital", "East Hospital", "Central Police", "North Police", "Gas Station", "Super Shop", "Grand Hotel", "Airport Terminal" };
    private readonly Vector3[] placeCoords = new Vector3[] { new Vector3(0, 0, -58), new Vector3(-88, 0, -14), new Vector3(-88, 0, -146), new Vector3(132, 0, -58), new Vector3(-132, 0, -58), new Vector3(44, 0, 74), new Vector3(-88, 0, -102), new Vector3(88, 0, 30), new Vector3(-88, 0, 30), new Vector3(88, 0, -102), new Vector3(0, 0, -102), new Vector3(-44, 0, -58), new Vector3(0, 0, -14), new Vector3(-16, 0, -108) };
    private void Start() { BuildTextures(); Build3DBeacon(); }
    private Color SampleMapColor(float wx, float wz)
    {
        Color deepSea = new Color(0.18f, 0.46f, 0.78f), lagoon = new Color(0.32f, 0.76f, 0.92f), sand = new Color(0.96f, 0.90f, 0.66f), grass = new Color(0.16f, 0.68f, 0.28f), land = new Color(0.76f, 0.74f, 0.70f), road = new Color(0.12f, 0.13f, 0.16f), bldg = new Color(0.98f, 0.98f, 0.99f);
        float dist = Mathf.Sqrt(wx * wx + wz * wz); float ang = Mathf.Atan2(wz, wx);
        float coastR = 204f + Mathf.Sin(ang * 3f) * 14f + Mathf.Cos(ang * 5f + 0.8f) * 9f;
        Color c = deepSea;
        if (dist < coastR + 34f) c = lagoon;
        if (dist < coastR) c = sand;
        if (dist < coastR - 18f) c = grass;
        if (dist < coastR - 26f && Mathf.Abs(wx) < 176f && Mathf.Abs(wz) < 176f) c = land;
        bool onRoad = Mathf.Abs(wx) < 162f && Mathf.Abs(wz) < 162f && (Mathf.Abs(Mathf.Repeat(wx + 154f, 44f)) < 3.4f || Mathf.Abs(Mathf.Repeat(wx + 154f, 44f) - 44f) < 3.4f || Mathf.Abs(Mathf.Repeat(wz + 154f, 44f)) < 3.4f || Mathf.Abs(Mathf.Repeat(wz + 154f, 44f) - 44f) < 3.4f);
        bool inPark = (Mathf.Abs(wx + 88f) < 15f && (Mathf.Abs(wz) < 15f || Mathf.Abs(wz + 132f) < 15f)) || (Mathf.Abs(wx + 132f) < 15f && (Mathf.Abs(wz + 44f) < 15f || Mathf.Abs(wz - 88f) < 15f)) || (Mathf.Abs(wx - 132f) < 15f && Mathf.Abs(wz + 44f) < 15f) || (Mathf.Abs(wx - 44f) < 15f && (Mathf.Abs(wz - 88f) < 15f || Mathf.Abs(wz) < 15f)) || (Mathf.Abs(wx) < 15f && (Mathf.Abs(wz + 44f) < 15f || Mathf.Abs(wz - 132f) < 15f));
        if (inPark) c = grass;
        bool inBldg = !inPark && !onRoad && Mathf.Abs(wx) < 148f && wz > -105f && wz < 148f && (Mathf.Abs(Mathf.Repeat(wx + 132f, 44f)) < 11f || Mathf.Abs(Mathf.Repeat(wx + 132f, 44f) - 44f) < 11f) && (Mathf.Abs(Mathf.Repeat(wz + 132f, 44f)) < 11f || Mathf.Abs(Mathf.Repeat(wz + 132f, 44f) - 44f) < 11f);
        if (inBldg) c = bldg;
        if (wz > -148f && wz < -116f && Mathf.Abs(wx) < 68f) c = road;
        if (onRoad) c = road;
        return c;
    }
    private void BuildTextures()
    {
        int s = 512; fullMapTex = new Texture2D(s, s); roundMiniTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        Color pinkRing = new Color(1.0f, 0.34f, 0.82f, 1f), darkRing = new Color(0.10f, 0.08f, 0.14f, 1f);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            float wx = Mathf.Lerp(-280f, 280f, (float)x / s), wz = Mathf.Lerp(-280f, 280f, (float)y / s);
            Color mc = SampleMapColor(wx, wz);
            if (x < 5 || x > s - 6 || y < 5 || y > s - 6) mc = pinkRing;
            fullMapTex.SetPixel(x, y, mc);
            float dx = (x - 256f) / 256f, dy = (y - 256f) / 256f; float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r > 0.99f) roundMiniTex.SetPixel(x, y, new Color(0, 0, 0, 0));
            else if (r > 0.91f) roundMiniTex.SetPixel(x, y, pinkRing);
            else if (r > 0.88f) roundMiniTex.SetPixel(x, y, darkRing);
            else roundMiniTex.SetPixel(x, y, mc);
        }
        fullMapTex.Apply(); roundMiniTex.Apply();
    }
    private void Build3DBeacon() { Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard"); Material m = new Material(sh); Color col = new Color(1f, 0.20f, 0.55f, 0.65f); m.color = col; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col); m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * 1.4f); beamObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(beamObj.GetComponent<Collider>()); beamObj.transform.localScale = new Vector3(1.4f, 90f, 1.4f); beamObj.GetComponent<MeshRenderer>().sharedMaterial = m; beamObj.SetActive(false); ringObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(ringObj.GetComponent<Collider>()); ringObj.transform.localScale = new Vector3(5.5f, 0.12f, 5.5f); ringObj.GetComponent<MeshRenderer>().sharedMaterial = m; ringObj.SetActive(false); }
    private void Update()
    {
        gameMinutes = (gameMinutes + Time.deltaTime * 2.5f) % 1440f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.mKey.wasPressedThisFrame) mapOpen = !mapOpen;
            if (mapOpen && Keyboard.current.escapeKey.wasPressedThisFrame) mapOpen = false;
            if (Keyboard.current.qKey.wasPressedThisFrame) wpnIdx = (wpnIdx + 1) % wpns.Length;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) wpnIdx = 0; if (Keyboard.current.digit2Key.wasPressedThisFrame) wpnIdx = 1; if (Keyboard.current.digit3Key.wasPressedThisFrame) wpnIdx = 2;
        }
        GameObject o = GameObject.Find("Oliver"); if (o != null && o.activeInHierarchy) playerT = o.transform; else if (Camera.main != null) playerT = Camera.main.transform;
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
    private void OnGUI()
    {
        if (titleSt == null) { titleSt = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold }; titleSt.normal.textColor = Color.cyan; btnSt = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold }; btnSt.normal.textColor = Color.white; closeSt = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold }; closeSt.normal.textColor = new Color(1f, 0.35f, 0.45f); lblSt = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold }; lblSt.normal.textColor = new Color(0.08f, 0.08f, 0.10f); gpsSt = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold }; gpsSt.normal.textColor = new Color(1f, 0.85f, 0.2f); clockSt = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; clockSt.normal.textColor = new Color(0.45f, 0.88f, 1.0f); cashSt = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; cashSt.normal.textColor = new Color(0.18f, 0.92f, 0.42f); hpSt = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; hpSt.normal.textColor = new Color(1.0f, 0.42f, 0.82f); starSt = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight }; starSt.normal.textColor = new Color(0.32f, 0.72f, 0.98f); wpnSt = new GUIStyle(GUI.skin.box) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; wpnSt.normal.textColor = new Color(0.45f, 0.95f, 1.0f); }
        Rect mini = new Rect(18, Screen.height - 196, 178, 178); GUI.DrawTexture(mini, roundMiniTex);
        GUI.Label(new Rect(mini.x + 81, mini.y + 2, 22, 20), "N", btnSt);
        if (playerT != null) { Vector2 pp = WorldToRect(playerT.position, mini); GUI.color = Color.red; GUI.Box(new Rect(pp.x - 5, pp.y - 5, 10, 10), ""); GUI.color = Color.white; }
        if (hasPin) { Vector2 mp = WorldToRect(pinWorldPos, mini); GUI.color = Color.magenta; GUI.Box(new Rect(mp.x - 6, mp.y - 6, 12, 12), ""); GUI.color = Color.white; }
        if (GUI.Button(new Rect(18, Screen.height - 228, 96, 26), mapOpen ? "CLOSE [ESC]" : "MAP [M]", btnSt)) mapOpen = !mapOpen;
        float rx = Screen.width - 285;
        int hr = Mathf.FloorToInt(gameMinutes / 60f), mn = Mathf.FloorToInt(gameMinutes % 60f);
        GUI.Label(new Rect(rx, 12, 185, 28), string.Format("{0:00}:{1:00}", hr, mn), clockSt);
        GUI.Label(new Rect(rx - 20, 38, 205, 30), "$" + cash.ToString("D8"), cashSt);
        GUI.Label(new Rect(rx - 20, 66, 205, 28), "♥ " + health + "   🛡 " + armor, hpSt);
        GUI.Label(new Rect(rx - 20, 92, 205, 26), "★ ★ ★ ★ ★ ★", starSt);
        if (GUI.Button(new Rect(Screen.width - 92, 14, 78, 78), wpns[wpnIdx] + "\n[Q]", wpnSt)) wpnIdx = (wpnIdx + 1) % wpns.Length;
        if (hasPin && playerT != null) { Vector3 flat = pinWorldPos - new Vector3(playerT.position.x, 0, playerT.position.z); float dist = flat.magnitude; float ang = Vector3.SignedAngle(new Vector3(playerT.forward.x, 0, playerT.forward.z), flat.normalized, Vector3.up); string arrow = Mathf.Abs(ang) < 25f ? "^ AHEAD" : (ang > 0 ? "> RIGHT" : "< LEFT"); GUI.Box(new Rect(Screen.width * 0.5f - 180, 14, 360, 36), "GPS: " + pinLabel.ToUpper() + "  (" + Mathf.RoundToInt(dist) + "m)  " + arrow, gpsSt); }
        if (!mapOpen) return;
        Rect panel = new Rect(Screen.width * 0.5f - 390, Screen.height * 0.5f - 275, 780, 550);
        GUI.Box(panel, "OLIVER'S VICE PARADISE MAP  (CLICK TO MARK  |  ESC OR ✕ TO CLOSE)", titleSt);
        if (GUI.Button(new Rect(panel.x + panel.width - 42, panel.y + 6, 36, 30), "✕", closeSt)) { mapOpen = false; return; }
        Rect mr = new Rect(panel.x + 18, panel.y + 44, 470, 470); GUI.DrawTexture(mr, fullMapTex);
        for (int i = 0; i < placeNames.Length; i++) { Vector2 lp = WorldToRect(placeCoords[i], mr); GUI.Label(new Rect(lp.x - 28, lp.y - 9, 100, 20), "• " + placeNames[i], lblSt); }
        if (playerT != null) { Vector2 pp = WorldToRect(playerT.position, mr); GUI.color = Color.red; GUI.Box(new Rect(pp.x - 6, pp.y - 6, 12, 12), ""); GUI.color = Color.white; }
        if (hasPin) { Vector2 mp = WorldToRect(pinWorldPos, mr); GUI.color = Color.magenta; GUI.Box(new Rect(mp.x - 8, mp.y - 8, 16, 16), ""); GUI.color = Color.white; }
        if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && mr.Contains(Event.current.mousePosition)) { Vector3 wp = RectToWorld(Event.current.mousePosition, mr); SetPin(wp, "Marked Spot"); Event.current.Use(); }
        for (int i = 0; i < placeNames.Length; i++) if (GUI.Button(new Rect(panel.x + 504, panel.y + 42 + i * 31, 258, 27), placeNames[i], btnSt)) SetPin(placeCoords[i], placeNames[i]);
        if (hasPin && GUI.Button(new Rect(panel.x + 504, panel.y + 480, 258, 28), "FAST TRAVEL TO MARK", btnSt) && playerT != null) { CharacterController cc = playerT.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; playerT.position = pinWorldPos + Vector3.up * 1.5f; if (cc != null) cc.enabled = true; mapOpen = false; }
        if (hasPin && GUI.Button(new Rect(panel.x + 504, panel.y + 511, 258, 26), "CLEAR MARKER", btnSt)) ClearPin();
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
public class CityTrafficAndCarStealSystem : MonoBehaviour
{
    private class Veh { public Transform root; public Rigidbody rb; public string name; public bool emerg, ai, siren; public float aiSpd, maxSpd, sirenT; public Vector3 dir, lastNode; public List<Transform> wheels = new List<Transform>(); }
    private List<Veh> cars = new List<Veh>();
    private GameObject oliver; private CharacterController oliverCC; private CityCameraFollow cam;
    private Veh driven, nearest; private float cd;
    private GUIStyle btnSt, boxSt;
    private void Start()
    {
        oliver = GameObject.Find("Oliver"); if (oliver != null) oliverCC = oliver.GetComponent<CharacterController>();
        if (Camera.main != null) cam = Camera.main.GetComponent<CityCameraFollow>();
        string[] pNames = new string[] { "ParkedAmbulance", "ParkedPoliceCar", "CityCar" };
        for (int i = 0; i < pNames.Length; i++) { GameObject g = GameObject.Find(pNames[i]); if (g != null) { MonoBehaviour old = g.GetComponent("CityCarController") as MonoBehaviour; if (old != null) old.enabled = false; cars.Add(SetupVeh(g, pNames[i].Replace("Parked", ""), pNames[i] != "CityCar", false, 0f, 28f)); } }
        GameObject tr = new GameObject("LiveTraffic"); tr.transform.SetParent(transform, false);
        string[] nms = new string[] { "Inferno Sports", "Stallion Muscle", "Oliver's City Taxi", "Admiral Sedan", "City Ambulance", "Police Cruiser" };
        Color[] cols = new Color[] { new Color(0.95f, 0.16f, 0.22f), new Color(0.14f, 0.52f, 0.92f), new Color(0.98f, 0.78f, 0.12f), new Color(0.88f, 0.90f, 0.92f), Color.white, new Color(0.10f, 0.22f, 0.54f) };
        Vector3[] dirs = new Vector3[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
        for (int i = 0; i < 20; i++) { int k = i % 6; float rc = ((i % 5) - 2) * 40f; Vector3 d = dirs[i % 4]; Vector3 rt = Vector3.Cross(Vector3.up, d); float al = -100f + (i * 19f) % 200f; Vector3 pos = Mathf.Abs(d.z) > 0.5f ? new Vector3(rc, 0.05f, al) + rt * 2.8f : new Vector3(al, 0.05f, rc) + rt * 2.8f; GameObject c = BuildCar(tr.transform, nms[k] + "_" + i, pos, Quaternion.LookRotation(d), cols[k], k >= 4); Veh v = SetupVeh(c, nms[k], k >= 4, true, 9.5f, 32f); v.dir = d; cars.Add(v); }
    }
    private GameObject BuildCar(Transform p, string n, Vector3 pos, Quaternion rot, Color col, bool em)
    {
        GameObject v = new GameObject(n); v.transform.SetParent(p, false); v.transform.position = pos; v.transform.rotation = rot;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
        Material bm = new Material(sh); bm.color = col; if (bm.HasProperty("_BaseColor")) bm.SetColor("_BaseColor", col);
        Material rm = new Material(sh); rm.color = em ? Color.red : new Color(0.15f, 0.17f, 0.2f); if (rm.HasProperty("_BaseColor")) rm.SetColor("_BaseColor", rm.color);
        Material tm = new Material(sh); tm.color = new Color(0.08f, 0.08f, 0.09f); if (tm.HasProperty("_BaseColor")) tm.SetColor("_BaseColor", tm.color);
        Part(PrimitiveType.Cube, "Body", v.transform, new Vector3(0, 0.62f, 0), new Vector3(2.08f, 0.72f, 4.45f), bm, true);
        Part(PrimitiveType.Cube, "Cab", v.transform, new Vector3(0, 1.24f, -0.2f), new Vector3(1.82f, 0.62f, 2.3f), rm, false);
        Vector3[] wp = new Vector3[] { new Vector3(-1.02f, 0.4f, 1.32f), new Vector3(1.02f, 0.4f, 1.32f), new Vector3(-1.02f, 0.4f, -1.32f), new Vector3(1.02f, 0.4f, -1.32f) };
        for (int w = 0; w < 4; w++) { GameObject wh = Part(PrimitiveType.Cylinder, "Wheel_" + w, v.transform, wp[w], new Vector3(0.8f, 0.14f, 0.8f), tm, false); wh.transform.localRotation = Quaternion.Euler(0, 0, 90); }
        return v;
    }
    private Veh SetupVeh(GameObject g, string nm, bool em, bool ai, float aspd, float mspd)
    {
        Rigidbody rb = g.GetComponent<Rigidbody>(); if (rb == null) rb = g.AddComponent<Rigidbody>();
        rb.mass = 1200f; rb.linearDamping = 0.45f; rb.angularDamping = 3.5f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        Veh v = new Veh { root = g.transform, rb = rb, name = nm, emerg = em, ai = ai, aiSpd = aspd, maxSpd = mspd };
        foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Wheel_")) v.wheels.Add(t);
        return v;
    }
    private void Update()
    {
        if (cd > 0f) cd -= Time.deltaTime;
        bool fKey = Keyboard.current != null && (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame);
        if (driven != null)
        {
            if (oliver != null) oliver.transform.position = driven.root.position;
            CityAudioEngine.SetEngineState(true, Mathf.Clamp01(driven.rb.linearVelocity.magnitude / driven.maxSpd));
            if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame) CityAudioEngine.PlayHorn();
            if (driven.emerg && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) driven.siren = !driven.siren;
            if (driven.siren) { driven.sirenT -= Time.deltaTime; if (driven.sirenT <= 0f) { driven.sirenT = 0.7f; CityAudioEngine.PlaySirenPulse(); } }
            if (fKey && cd <= 0f) ExitCar();
        }
        else if (oliver != null)
        {
            CityAudioEngine.SetEngineState(false, 0f);
            nearest = null; float best = 28f;
            for (int i = 0; i < cars.Count; i++) { float d = (cars[i].root.position - oliver.transform.position).sqrMagnitude; if (d < best) { best = d; nearest = cars[i]; } }
            if (nearest != null && fKey && cd <= 0f) Steal(nearest);
        }
    }
    private void FixedUpdate()
    {
        for (int i = 0; i < cars.Count; i++)
        {
            Veh v = cars[i];
            if (v == driven)
            {
                float th = 0f, st = 0f; bool br = false;
                if (Keyboard.current != null) { if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) th += 1f; if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) th -= 1f; if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) st -= 1f; if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) st += 1f; if (Keyboard.current.spaceKey.isPressed) br = true; }
                Vector3 fwd = v.root.forward; fwd.y = 0f; fwd.Normalize(); float fs = Vector3.Dot(v.rb.linearVelocity, fwd);
                if (br) v.rb.linearVelocity = Vector3.Lerp(v.rb.linearVelocity, new Vector3(0, v.rb.linearVelocity.y, 0), 7f * Time.fixedDeltaTime);
                else if (Mathf.Abs(th) > 0.01f && Mathf.Abs(fs) < v.maxSpd) v.rb.AddForce(fwd * (th * 24f), ForceMode.Acceleration);
                v.rb.AddForce(-v.root.right * Vector3.Dot(v.rb.linearVelocity, v.root.right) * 6f, ForceMode.Acceleration);
                if (Mathf.Abs(fs) > 0.4f) v.rb.MoveRotation(v.rb.rotation * Quaternion.Euler(0f, st * 120f * (fs >= 0 ? 1f : -1f) * Time.fixedDeltaTime, 0f));
                for (int w = 0; w < v.wheels.Count; w++) v.wheels[w].Rotate(Vector3.right, fs * 55f * Time.fixedDeltaTime, Space.Self);
            }
            else if (v.ai)
            {
                Vector3 pos = v.root.position; if (Mathf.Abs(pos.x) > 110f || Mathf.Abs(pos.z) > 110f) { v.dir = -v.dir; v.root.position = new Vector3(Mathf.Clamp(pos.x, -108f, 108f), pos.y, Mathf.Clamp(pos.z, -108f, 108f)); }
                float nx = Mathf.Round(pos.x / 40f) * 40f, nz = Mathf.Round(pos.z / 40f) * 40f;
                if (Mathf.Abs(pos.x - nx) < 3.5f && Mathf.Abs(pos.z - nz) < 3.5f && Vector3.Distance(new Vector3(nx, 0, nz), v.lastNode) > 10f) { v.lastNode = new Vector3(nx, 0, nz); int r = Random.Range(0, 4); if (r == 1) v.dir = Quaternion.Euler(0, 90, 0) * v.dir; else if (r == 2) v.dir = Quaternion.Euler(0, -90, 0) * v.dir; }
                v.rb.MoveRotation(Quaternion.Slerp(v.rb.rotation, Quaternion.LookRotation(v.dir), 6f * Time.fixedDeltaTime));
                v.rb.linearVelocity = new Vector3(v.root.forward.x * v.aiSpd, v.rb.linearVelocity.y, v.root.forward.z * v.aiSpd);
                for (int w = 0; w < v.wheels.Count; w++) v.wheels[w].Rotate(Vector3.right, v.aiSpd * 55f * Time.fixedDeltaTime, Space.Self);
            }
        }
    }
    private void Steal(Veh c) { cd = 0.35f; driven = c; c.ai = false; nearest = null; CityAudioEngine.PlayDoor(); if (oliverCC != null) oliverCC.enabled = false; if (oliver != null) oliver.SetActive(false); if (cam != null) cam.SetTarget(c.root, new Vector3(0f, 2.7f, -6.4f)); }
    private void ExitCar() { if (driven == null) return; cd = 0.35f; CityAudioEngine.PlayDoor(); Vector3 ep = driven.root.position - driven.root.right * 2.3f + Vector3.up * 0.4f; driven.rb.linearVelocity = Vector3.zero; driven = null; if (oliver != null) { oliver.transform.position = ep; oliver.SetActive(true); } if (oliverCC != null) oliverCC.enabled = true; if (cam != null && oliver != null) cam.SetTarget(oliver.transform, new Vector3(0f, 2.2f, -4.8f)); }
    private void OnGUI()
    {
        if (btnSt == null) { btnSt = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold }; btnSt.normal.textColor = Color.cyan; }
        if (boxSt == null) { boxSt = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold }; boxSt.normal.textColor = new Color(1f, 0.86f, 0.2f); }
        GUI.Box(new Rect(Screen.width - 255, 14, 240, 34), "OLIVER'S CITY  •  BEACH & ROAM", boxSt);
        if (driven != null) { string h = driven.emerg ? "[F] EXIT " + driven.name.ToUpper() + " | [G] HORN | [H] SIREN" : "[F] EXIT " + driven.name.ToUpper() + " | [G] HORN"; if (GUI.Button(new Rect(Screen.width * 0.5f - 250, Screen.height - 64, 500, 44), h, btnSt)) ExitCar(); }
        else if (nearest != null) { if (GUI.Button(new Rect(Screen.width * 0.5f - 190, Screen.height - 64, 380, 44), "[F] STEAL " + nearest.name.ToUpper(), btnSt)) Steal(nearest); }
    }
    private GameObject Part(PrimitiveType t, string n, Transform p, Vector3 lp, Vector3 sc, Material m, bool col) { GameObject g = GameObject.CreatePrimitive(t); g.name = n; if (!col) Destroy(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = sc; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
}

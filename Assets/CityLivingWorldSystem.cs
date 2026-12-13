using UnityEngine;
using System.Collections.Generic;
public class CityLivingWorldSystem : MonoBehaviour
{
    private class Person { public Transform root, armL, armR, legL, legR; public Vector3 dir; public float spd, phase; public bool walker; public string role, line; }
    private List<Person> people = new List<Person>();
    private Transform oliverT; private string activeTalk = ""; private GUIStyle talkSt;
    private void Start()
    {
        GameObject r = GameObject.Find("CityLivingPeople"); if (r == null) return;
        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("NPC_")) continue;
            bool w = t.name.Contains("Citizen");
            string rl = t.name.Contains("Doctor") ? "DOCTOR" : (t.name.Contains("Police") ? "POLICE OFFICER" : (t.name.Contains("Gas") ? "FUEL ATTENDANT" : (t.name.Contains("Shop") ? "SHOPKEEPER" : (t.name.Contains("Gun") ? "AMMU-ZONE DEALER" : "CITIZEN"))));
            string ln = t.name.Contains("Doctor") ? "Doctor: Stand on the green pad for instant 100 Health!" : (t.name.Contains("Police") ? "Officer: Welcome to Oliver's City! Drive safe." : (t.name.Contains("Gas") ? "Attendant: Park under the canopy to refuel & repair!" : (t.name.Contains("Shop") ? "Cashier: Welcome to Oliver's Super Shop!" : (t.name.Contains("Gun") ? "Dealer: Press [Q] anytime to switch your weapon!" : "Citizen: What a sunny day in Oliver's City!"))));
            people.Add(new Person { root = t, armL = t.Find("ArmL"), armR = t.Find("ArmR"), legL = t.Find("LegL"), legR = t.Find("LegR"), dir = (people.Count % 2 == 0) ? Vector3.forward : Vector3.back, spd = w ? 1.85f : 0f, phase = people.Count * 0.7f, walker = w, role = rl, line = ln });
        }
    }
    private void Update()
    {
        if (oliverT == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) oliverT = o.transform; }
        activeTalk = ""; float best = 24f; float tm = Time.time;
        for (int i = 0; i < people.Count; i++)
        {
            Person p = people[i]; if (p.root == null) continue;
            if (p.walker)
            {
                p.root.position += p.dir * (p.spd * Time.deltaTime);
                if (p.root.position.z > 145f) p.dir = Vector3.back; else if (p.root.position.z < -95f) p.dir = Vector3.forward;
                p.root.rotation = Quaternion.LookRotation(p.dir);
                float sw = Mathf.Sin(tm * 6.5f + p.phase) * 28f;
                if (p.legL != null) p.legL.localRotation = Quaternion.Euler(sw, 0f, 0f);
                if (p.legR != null) p.legR.localRotation = Quaternion.Euler(-sw, 0f, 0f);
                if (p.armL != null) p.armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0f, 0f);
                if (p.armR != null) p.armR.localRotation = Quaternion.Euler(sw * 0.8f, 0f, 0f);
            }
            else if (oliverT != null && (p.root.position - oliverT.position).sqrMagnitude < 100f)
            {
                Vector3 look = oliverT.position - p.root.position; look.y = 0f; if (look.sqrMagnitude > 0.01f) p.root.rotation = Quaternion.Slerp(p.root.rotation, Quaternion.LookRotation(look), 6f * Time.deltaTime);
            }
            if (oliverT != null) { float d = (p.root.position - oliverT.position).sqrMagnitude; if (d < best) { best = d; activeTalk = p.line; } }
        }
    }
    private void OnGUI()
    {
        if (string.IsNullOrEmpty(activeTalk)) return;
        if (talkSt == null) { talkSt = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold }; talkSt.normal.textColor = new Color(1f, 0.92f, 0.28f); }
        GUI.Box(new Rect(Screen.width * 0.5f - 260, Screen.height - 114, 520, 38), activeTalk, talkSt);
    }
}

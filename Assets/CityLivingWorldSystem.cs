using UnityEngine;
using System.Collections.Generic;
public class CityLivingWorldSystem : MonoBehaviour
{
    private class Person { public Transform root, armL, armR, legL, legR; public Vector3 homePos, dir; public float spd, phase, patrolRange; public string job, line; }
    private List<Person> people = new List<Person>();
    private Transform oliverT; private string activeTalk = ""; private GUIStyle talkSt;
    private void Start()
    {
        GameObject r = GameObject.Find("CityLivingPeople"); if (r == null) return;
        foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("NPC_")) continue;
            string n = t.name; string jb = "Citizen"; string ln = "Citizen: Oliver's City looks amazing today!"; float sp = 0f, rng = 0f; Vector3 d = Vector3.forward;
            if (n.Contains("PoliceTraffic")) { jb = "Traffic"; ln = "Traffic Officer: Slow down near the crosswalk, Oliver!"; }
            else if (n.Contains("PoliceWarden")) { jb = "Warden"; ln = "Jail Warden: All cells secure! Nobody gets in or out."; sp = 1.4f; rng = 3.2f; }
            else if (n.Contains("PolicePatrol")) { jb = "Patrol"; ln = "Patrol Officer: Keeping the precinct perimeter safe!"; sp = 1.8f; rng = 9.0f; d = Vector3.right; }
            else if (n.Contains("PoliceDesk")) { jb = "Desk"; ln = "Desk Sergeant: Checking live city dispatch logs..."; }
            else if (n.Contains("PoliceChief")) { jb = "Chief"; ln = "Police Chief: Need a cruiser or police bike? Take one!"; }
            else if (n.Contains("DoctorWard")) { jb = "Doctor"; ln = "Doctor: Monitoring patient vitals in the ward."; sp = 1.3f; rng = 2.6f; }
            else if (n.Contains("DoctorHeal")) { jb = "Healer"; ln = "Specialist: Step on the green pad for instant 100 HP!"; }
            else if (n.Contains("NurseDesk")) { jb = "Desk"; ln = "Head Nurse: Welcome to Oliver's City Hospital!"; }
            else if (n.Contains("Paramedic")) { jb = "Chief"; ln = "Paramedic: Ambulance unit ready for emergency dispatch!"; }
            else if (n.Contains("AirportCheckIn")) { jb = "Desk"; ln = "Airline Agent: Boarding open! Walk through security to the gate."; }
            else if (n.Contains("AirportSecurity")) { jb = "Traffic"; ln = "Airport Security: Welcome inside Oliver's International Airport!"; }
            else if (n.Contains("AirportPilot")) { jb = "Patrol"; ln = "Captain: Pre-flight inspection complete on the tarmac!"; sp = 1.6f; rng = 6.0f; }
            else if (n.Contains("AirportTraveler")) { jb = "Patrol"; ln = "Passenger: Exploring the new airport terminal!"; sp = 1.4f; rng = 4.5f; d = Vector3.right; }
            else if (n.Contains("GasAttendant") || n.Contains("Mechanic")) { jb = "Desk"; ln = "Fuel Crew: Park under the canopy to refuel and tune up!"; }
            else if (n.Contains("ShopCashier") || n.Contains("ShopStocker")) { jb = "Desk"; ln = "Super Shop Staff: Fresh stock in every aisle!"; }
            else if (n.Contains("GunDealer")) { jb = "Desk"; ln = "Ammu-Zone Dealer: Press [Q] anytime to switch weapons!"; }
            else if (n.Contains("Athlete")) { jb = "Athlete"; ln = "Player: Great match at Oliver's Stadium!"; sp = 2.6f; rng = 6.5f; d = (people.Count % 2 == 0) ? Vector3.forward : Vector3.right; }
            else if (n.Contains("Citizen")) { jb = "Citizen"; sp = 1.85f; d = (people.Count % 2 == 0) ? Vector3.forward : Vector3.back; }
            people.Add(new Person { root = t, armL = t.Find("ArmL"), armR = t.Find("ArmR"), legL = t.Find("LegL"), legR = t.Find("LegR"), homePos = t.position, dir = d, spd = sp, phase = people.Count * 0.75f, patrolRange = rng, job = jb, line = ln });
        }
    }
    private void Update()
    {
        if (oliverT == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) oliverT = o.transform; }
        activeTalk = ""; float best = 24f; float tm = Time.time;
        for (int i = 0; i < people.Count; i++)
        {
            Person p = people[i]; if (p.root == null) continue;
            if (p.job == "Citizen")
            {
                p.root.position += p.dir * (p.spd * Time.deltaTime);
                if (p.root.position.z > 145f) p.dir = Vector3.back; else if (p.root.position.z < -95f) p.dir = Vector3.forward;
                p.root.rotation = Quaternion.LookRotation(p.dir); AnimateWalk(p, tm, 6.5f, 28f);
            }
            else if (p.patrolRange > 0.1f)
            {
                p.root.position += p.dir * (p.spd * Time.deltaTime);
                if (Vector3.Distance(p.root.position, p.homePos) > p.patrolRange) p.dir = -p.dir;
                p.root.rotation = Quaternion.LookRotation(p.dir); AnimateWalk(p, tm, p.job == "Athlete" ? 8.5f : 5.5f, 26f);
            }
            else if (p.job == "Traffic")
            {
                if (p.armR != null) p.armR.localRotation = Quaternion.Euler(0f, 0f, 115f + Mathf.Sin(tm * 4.5f + p.phase) * 35f);
                if (p.armL != null) p.armL.localRotation = Quaternion.Euler(-45f + Mathf.Cos(tm * 3.0f) * 20f, 0f, -25f);
            }
            else if (p.job == "Desk")
            {
                if (p.armL != null) p.armL.localRotation = Quaternion.Euler(-55f + Mathf.Sin(tm * 7f + p.phase) * 14f, 12f, 0f);
                if (p.armR != null) p.armR.localRotation = Quaternion.Euler(-55f + Mathf.Cos(tm * 7f + p.phase) * 14f, -12f, 0f);
            }
            else if (oliverT != null && (p.root.position - oliverT.position).sqrMagnitude < 100f)
            {
                Vector3 look = oliverT.position - p.root.position; look.y = 0f; if (look.sqrMagnitude > 0.01f) p.root.rotation = Quaternion.Slerp(p.root.rotation, Quaternion.LookRotation(look), 6f * Time.deltaTime);
                if (p.armR != null) p.armR.localRotation = Quaternion.Euler(-35f + Mathf.Sin(tm * 4f) * 15f, 0f, 15f);
            }
            if (oliverT != null) { float d = (p.root.position - oliverT.position).sqrMagnitude; if (d < best) { best = d; activeTalk = p.line; } }
        }
    }
    private void AnimateWalk(Person p, float tm, float freq, float amp) { float sw = Mathf.Sin(tm * freq + p.phase) * amp; if (p.legL != null) p.legL.localRotation = Quaternion.Euler(sw, 0f, 0f); if (p.legR != null) p.legR.localRotation = Quaternion.Euler(-sw, 0f, 0f); if (p.armL != null) p.armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0f, 0f); if (p.armR != null) p.armR.localRotation = Quaternion.Euler(sw * 0.8f, 0f, 0f); }
    private void OnGUI() { if (string.IsNullOrEmpty(activeTalk)) return; if (talkSt == null) { talkSt = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold }; talkSt.normal.textColor = new Color(1f, 0.92f, 0.28f); } GUI.Box(new Rect(Screen.width * 0.5f - 275, Screen.height - 114, 550, 38), activeTalk, talkSt); }
}

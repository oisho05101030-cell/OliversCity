using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
public class RealisticDesiVehiclesAndRidersUpgrade : MonoBehaviour
{
    public static float NearestMovingCarDist = 999f, NearestMovingBikeDist = 999f, NearestMovingCngDist = 999f, NearestMovingRickDist = 999f, ActiveSirenDist = 999f;
    public static bool PlayerDrivingDesi = false;
    public static int PlayerDesiKind = 0, CrashEventCounter = 0, BellEventCounter = 0, HornEventCounter = 0;
    public static float PlayerDesiSpeed = 0f;
    private enum VehKind { Car, Taxi, SUV, Bike, Rickshaw, CNG }
    private enum RideMode { None, Passenger, Driver }
    private enum RescuePhase { None, Responding, OnScene, ToHospital, Delivered }
    private enum PedState { Walking, WaitingCrosswalk, CrossingRoad, LookingPhone, WatchingAccident, FilmingAccident, Fleeing, KnockedDown }
    private class TrackedVehicle { public Transform root, visualShell, riderRoot, sirenRed, sirenBlue; public List<Transform> wheels = new List<Transform>(); public List<Renderer> brakeRends = new List<Renderer>(); public bool isBike, hasSiren, isParked, damaged; public Vector3 lastPos, halfExtents; public float lastYaw, leanAngle, speed, crashCooldown, damageTimer; }
    private class RoadAgent { public VehKind kind; public Transform root, driverRoot, passengerSeat, driverSeat, lLeg, rLeg; public List<Transform> wheels = new List<Transform>(); public List<Renderer> brakeRends = new List<Renderer>(); public List<Renderer> hazardRends = new List<Renderer>(); public int axis, dir, roadIdx; public float speed, curSpeed, maxSpeed, phase, bellTimer, crashCooldown, damageTimer, impactSpin, laneOffset, targetLaneOffset, overtakeTimer, turnCooldown, statusTimer; public string aiStatus = ""; public Vector3 impactVel, halfExtents; public bool parked, playerControlled, damaged, yieldingSiren, overtaking; }
    private class PedestrianAgent { public Transform root, head, lLeg, rLeg, lArm, rArm, phoneObj; public int axis, dir, roadIdx, sideSign; public float walkSpeed, phase, hitCooldown, recoverTimer, stateTimer, bubbleTimer; public PedState state = PedState.Walking; public string bubbleText = ""; public Vector3 knockVel; public bool isSceneNative, isKnockedDown; }
    private class IntersectionNode { public Vector3 pos; public float cycleOffset; public List<Renderer> nsR = new List<Renderer>(), nsY = new List<Renderer>(), nsG = new List<Renderer>(), ewR = new List<Renderer>(), ewY = new List<Renderer>(), ewG = new List<Renderer>(); public int nsState, ewState; }
    private class FxParticle { public Transform tf; public Vector3 vel; public float age, life, gravity, grow; }
    private readonly List<TrackedVehicle> trackedVehicles = new List<TrackedVehicle>();
    private readonly List<RoadAgent> roadAgents = new List<RoadAgent>();
    private readonly List<PedestrianAgent> pedestrians = new List<PedestrianAgent>();
    private readonly List<IntersectionNode> intersections = new List<IntersectionNode>();
    private readonly List<float> nsRoads = new List<float>();
    private readonly List<float> ewRoads = new List<float>();
    private readonly HashSet<Transform> upgradedRoots = new HashSet<Transform>();
    private readonly HashSet<Transform> trackedPedRoots = new HashSet<Transform>();
    private readonly List<FxParticle> fxList = new List<FxParticle>();
    private readonly List<GameObject> rescueProps = new List<GameObject>();
    private Transform playerTf, camTf, playerHelmet, worldRoot;
    private Camera mainCam;
    private MonoBehaviour oliverCtrl, camFollowCtrl;
    private CharacterController playerCC;
    private RoadAgent activeDesi, crashedAgent;
    private TrackedVehicle crashedTracked;
    private PedestrianAgent crashedPed;
    private RideMode rideMode = RideMode.None;
    private RescuePhase rescuePhase = RescuePhase.None;
    private Transform policeCarTf, ambulanceTf, victimTf, stretcherTf, policeSirenR, policeSirenB, ambSirenR, ambSirenB;
    private Transform pursuitPoliceTf, pursuitSirenR, pursuitSirenB;
    private Vector3 hospitalPos, accidentPos, lastPlayerPos;
    private float driveSpeed, rescueTimer, smokeTimer, bannerTimer, playerSpeed, shakeTimer, shakeMag, wantedTimer, footHitCooldown, bustTimer, escapeTimer;
    private int wantedStars = 0, totalFines = 0;
    private bool showSmartTags = true;
    private string bannerText = "";
    private GUIStyle promptBoxStyle, promptTextStyle, alertBoxStyle, alertTextStyle, wantedStyle, tagBoxStyle, tagTextStyle;
    private Texture2D promptBgTex, alertBgTex, tagBgTex;
    private Material mCngGreen, mCngTop, mChrome, mRubber, mGlass, mBlack, mDarkMetal, mWhite, mRed, mYellow, mBlue, mHeadlight, mTaillight, mBrakeBright, mHazardOn, mSirenRed, mSirenBlue, mSkin, mSeatRed, mWood, mGamcha, mSmokeMat, mFireMat, mSparkMat, mDebrisMat, mSkidMat, mOrangeCone, mPoliceNavy, mMedTeal, mPhoneGlow;
    private Material mSigOff, mSigRedOn, mSigYelOn, mSigGrnOn, mPoleSteel, mCrosswalk;
    private Material[] mCarPaints, mHoodMats, mClothMats, mLungiMats;
    private static readonly string[] FilmLines = new string[] { "Bhai aste chalan!", "Video kor! Viral hobe!", "Ambulance dak taratari!", "Police ashche!", "Ki kando holo!" };
    private static readonly string[] FleeLines = new string[] { "Bhago! Accident!", "Bachao!", "Gari theke sore jao!" };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (FindAnyObjectByType<RealisticDesiVehiclesAndRidersUpgrade>() != null) return;
        GameObject go = new GameObject("DesiVehiclesAndRidersSystem");
        go.AddComponent<RealisticDesiVehiclesAndRidersUpgrade>();
    }
    private IEnumerator Start()
    {
        InitAssets();
        worldRoot = new GameObject("RealisticCityTrafficAndRescueWorld").transform;
        yield return new WaitForSeconds(0.35f);
        LocatePlayerAndCamera();
        UpgradeExistingVehicles();
        DiscoverCityRoadsAndIntersections();
        LocateOrBuildHospital();
        BuildTrafficLightIntersections();
        SpawnRoadTrafficAndDesiFleet();
        DiscoverAndSolidifyScenePedestrians();
        SpawnSidewalkPedestrians();
        yield return new WaitForSeconds(1.2f);
        UpgradeExistingVehicles();
        DiscoverAndSolidifyScenePedestrians();
    }
    private Material MakeMat(Color c, float metal, float smooth, Color? em = null)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh); m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (em.HasValue && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", em.Value); }
        m.enableInstancing = true; return m;
    }
    private void InitAssets()
    {
        mCngGreen = MakeMat(new Color(0.05f, 0.56f, 0.24f), 0.38f, 0.78f);
        mCngTop = MakeMat(new Color(0.90f, 0.80f, 0.24f), 0.05f, 0.28f);
        mChrome = MakeMat(new Color(0.88f, 0.91f, 0.94f), 0.92f, 0.92f);
        mRubber = MakeMat(new Color(0.07f, 0.07f, 0.08f), 0.05f, 0.20f);
        mGlass = MakeMat(new Color(0.05f, 0.11f, 0.18f), 0.28f, 0.96f);
        mBlack = MakeMat(new Color(0.09f, 0.09f, 0.11f), 0.30f, 0.65f);
        mDarkMetal = MakeMat(new Color(0.20f, 0.22f, 0.25f), 0.70f, 0.65f);
        mWhite = MakeMat(new Color(0.96f, 0.97f, 0.99f), 0.25f, 0.82f);
        mRed = MakeMat(new Color(0.86f, 0.09f, 0.11f), 0.58f, 0.90f);
        mYellow = MakeMat(new Color(0.96f, 0.76f, 0.10f), 0.38f, 0.82f);
        mBlue = MakeMat(new Color(0.08f, 0.34f, 0.86f), 0.58f, 0.90f);
        mHeadlight = MakeMat(new Color(1.0f, 0.97f, 0.84f), 0.1f, 0.95f, new Color(2.2f, 2.0f, 1.5f));
        mTaillight = MakeMat(new Color(0.75f, 0.05f, 0.05f), 0.1f, 0.85f, new Color(1.0f, 0.06f, 0.06f));
        mBrakeBright = MakeMat(new Color(1.0f, 0.10f, 0.08f), 0.1f, 0.95f, new Color(3.4f, 0.20f, 0.10f));
        mHazardOn = MakeMat(new Color(1.0f, 0.60f, 0.05f), 0.1f, 0.95f, new Color(3.0f, 1.5f, 0.08f));
        mSirenRed = MakeMat(new Color(1.0f, 0.08f, 0.08f), 0.1f, 0.95f, new Color(3.4f, 0.12f, 0.12f));
        mSirenBlue = MakeMat(new Color(0.08f, 0.45f, 1.0f), 0.1f, 0.95f, new Color(0.12f, 1.1f, 3.6f));
        mPhoneGlow = MakeMat(new Color(0.75f, 0.92f, 1.0f), 0.1f, 0.95f, new Color(1.6f, 2.2f, 2.8f));
        mSkin = MakeMat(new Color(0.74f, 0.53f, 0.37f), 0f, 0.24f);
        mSeatRed = MakeMat(new Color(0.74f, 0.09f, 0.12f), 0.05f, 0.45f);
        mWood = MakeMat(new Color(0.48f, 0.31f, 0.16f), 0f, 0.22f);
        mGamcha = MakeMat(new Color(0.88f, 0.16f, 0.14f), 0f, 0.18f);
        mSmokeMat = MakeMat(new Color(0.24f, 0.25f, 0.27f), 0f, 0.08f);
        mFireMat = MakeMat(new Color(1.0f, 0.38f, 0.04f), 0f, 0.8f, new Color(3.5f, 1.2f, 0.1f));
        mSparkMat = MakeMat(new Color(1.0f, 0.84f, 0.22f), 0f, 0.9f, new Color(3.4f, 2.3f, 0.4f));
        mDebrisMat = MakeMat(new Color(0.16f, 0.17f, 0.19f), 0.6f, 0.4f);
        mSkidMat = MakeMat(new Color(0.05f, 0.05f, 0.05f), 0f, 0.05f);
        mOrangeCone = MakeMat(new Color(0.98f, 0.40f, 0.04f), 0.05f, 0.55f, new Color(0.4f, 0.14f, 0.0f));
        mPoliceNavy = MakeMat(new Color(0.08f, 0.14f, 0.30f), 0.1f, 0.35f);
        mMedTeal = MakeMat(new Color(0.06f, 0.58f, 0.62f), 0.05f, 0.35f);
        mSigOff = MakeMat(new Color(0.12f, 0.12f, 0.13f), 0.1f, 0.45f);
        mSigRedOn = MakeMat(new Color(1.0f, 0.10f, 0.10f), 0.1f, 0.95f, new Color(3.5f, 0.15f, 0.15f));
        mSigYelOn = MakeMat(new Color(1.0f, 0.82f, 0.08f), 0.1f, 0.95f, new Color(3.2f, 2.2f, 0.10f));
        mSigGrnOn = MakeMat(new Color(0.08f, 0.96f, 0.24f), 0.1f, 0.95f, new Color(0.20f, 3.2f, 0.50f));
        mPoleSteel = MakeMat(new Color(0.26f, 0.29f, 0.33f), 0.78f, 0.70f);
        mCrosswalk = MakeMat(new Color(0.92f, 0.92f, 0.90f), 0.02f, 0.22f);
        mCarPaints = new Material[] { mRed, mBlue, MakeMat(new Color(0.08f, 0.62f, 0.56f), 0.58f, 0.90f), MakeMat(new Color(0.94f, 0.42f, 0.06f), 0.58f, 0.90f), MakeMat(new Color(0.80f, 0.82f, 0.87f), 0.74f, 0.92f), MakeMat(new Color(0.13f, 0.14f, 0.17f), 0.65f, 0.92f), MakeMat(new Color(0.55f, 0.12f, 0.66f), 0.58f, 0.90f) };
        mHoodMats = new Material[] { MakeMat(new Color(0.88f, 0.12f, 0.22f), 0.05f, 0.32f), MakeMat(new Color(0.06f, 0.52f, 0.80f), 0.05f, 0.32f), MakeMat(new Color(0.10f, 0.62f, 0.30f), 0.05f, 0.32f), MakeMat(new Color(0.88f, 0.50f, 0.08f), 0.05f, 0.32f) };
        mClothMats = new Material[] { MakeMat(new Color(0.90f, 0.92f, 0.94f), 0f, 0.18f), MakeMat(new Color(0.20f, 0.44f, 0.74f), 0f, 0.18f), MakeMat(new Color(0.18f, 0.58f, 0.38f), 0f, 0.18f), MakeMat(new Color(0.88f, 0.68f, 0.16f), 0f, 0.18f), MakeMat(new Color(0.76f, 0.20f, 0.44f), 0f, 0.18f) };
        mLungiMats = new Material[] { MakeMat(new Color(0.15f, 0.25f, 0.52f), 0f, 0.16f), MakeMat(new Color(0.48f, 0.15f, 0.24f), 0f, 0.16f), MakeMat(new Color(0.13f, 0.40f, 0.28f), 0f, 0.16f), MakeMat(new Color(0.16f, 0.17f, 0.20f), 0f, 0.16f) };
        promptBgTex = new Texture2D(1, 1); promptBgTex.SetPixel(0, 0, new Color(0.04f, 0.07f, 0.11f, 0.88f)); promptBgTex.Apply();
        alertBgTex = new Texture2D(1, 1); alertBgTex.SetPixel(0, 0, new Color(0.68f, 0.06f, 0.06f, 0.93f)); alertBgTex.Apply();
        tagBgTex = new Texture2D(1, 1); tagBgTex.SetPixel(0, 0, new Color(0.05f, 0.09f, 0.15f, 0.82f)); tagBgTex.Apply();
    }
    private void LocatePlayerAndCamera()
    {
        if (Camera.main != null) { mainCam = Camera.main; camTf = mainCam.transform; }
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb == null) continue;
            string tn = mb.GetType().Name;
            if (tn.Contains("OliverController")) { oliverCtrl = mb; playerTf = mb.transform; playerCC = mb.GetComponent<CharacterController>(); lastPlayerPos = playerTf.position; }
            else if (tn.Contains("CityCameraFollow")) { camFollowCtrl = mb; }
        }
        if (playerTf != null && playerHelmet == null)
        {
            GameObject h = new GameObject("OliverRacingHelmet"); h.transform.SetParent(playerTf, false); h.transform.localPosition = new Vector3(0f, 1.66f, 0.02f);
            MakePrim("Shell", h.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.30f, 0.29f, 0.33f), Quaternion.identity, mRed);
            MakePrim("Visor", h.transform, PrimitiveType.Cube, new Vector3(0f, -0.01f, 0.14f), new Vector3(0.22f, 0.09f, 0.08f), Quaternion.identity, mGlass);
            h.SetActive(false); playerHelmet = h.transform;
        }
    }
    private float SampleGroundY(Vector3 pos, float fallbackY)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(pos.x, 16f, pos.z), Vector3.down, 28f, ~0, QueryTriggerInteraction.Ignore);
        float best = fallbackY; bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i]; if (h.collider == null || h.normal.y < 0.85f) continue;
            Transform ht = h.collider.transform;
            if (worldRoot != null && ht.IsChildOf(worldRoot)) continue;
            if (playerTf != null && (ht == playerTf || ht.IsChildOf(playerTf))) continue;
            string cn = ht.name.ToLower();
            if (cn.Contains("water") || cn.Contains("ripple") || cn.Contains("car") || cn.Contains("bike") || cn.Contains("taxi") || cn.Contains("police") || cn.Contains("ambulance") || cn.Contains("parked") || cn.Contains("ped") || cn.Contains("npc") || cn.Contains("citizen")) continue;
            if (h.point.y >= -0.35f && h.point.y <= 1.2f && (!found || h.point.y > best)) { best = h.point.y; found = true; }
        }
        return best;
    }
    private bool IsBuildingOrWallAt(Vector3 pos, float radius)
    {
        Collider[] cols = Physics.OverlapSphere(new Vector3(pos.x, pos.y + 1.8f, pos.z), radius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < cols.Length; i++)
        {
            var c = cols[i]; if (c == null) continue;
            if (playerTf != null && (c.transform == playerTf || c.transform.IsChildOf(playerTf))) continue;
            if (worldRoot != null && c.transform.IsChildOf(worldRoot)) continue;
            string n = c.name.ToLower();
            string pn = c.transform.parent != null ? c.transform.parent.name.ToLower() : "";
            if (n.Contains("road") || n.Contains("asphalt") || n.Contains("ground") || n.Contains("floor") || n.Contains("sand") || n.Contains("water") || n.Contains("ocean") || n.Contains("sidewalk") || n.Contains("curb") || n.Contains("stripe") || n.Contains("dash")) continue;
            if (n.Contains("car") || n.Contains("bike") || n.Contains("taxi") || n.Contains("police") || n.Contains("ambulance") || n.Contains("parked") || pn.Contains("livetraffic") || n.Contains("inferno") || n.Contains("pedestrian") || n.Contains("citizen") || n.Contains("npc") || n.Contains("walker") || n.Contains("human")) continue;
            if (c.bounds.max.y > 0.75f && c.bounds.size.y > 0.65f) return true;
        }
        return false;
    }
    private void DiscoverCityRoadsAndIntersections()
    {
        nsRoads.Clear(); ewRoads.Clear();
        List<float> clearX = new List<float>();
        for (float x = -124f; x <= 124f; x += 2f) { int ok = 0; for (float z = -88f; z <= 88f; z += 16f) if (!IsBuildingOrWallAt(new Vector3(x, 0f, z), 3.1f)) ok++; if (ok >= 10) clearX.Add(x); }
        ClusterRoads(clearX, nsRoads, 18f);
        List<float> clearZ = new List<float>();
        for (float z = -124f; z <= 124f; z += 2f) { int ok = 0; for (float x = -88f; x <= 88f; x += 16f) if (!IsBuildingOrWallAt(new Vector3(x, 0f, z), 3.1f)) ok++; if (ok >= 10) clearZ.Add(z); }
        ClusterRoads(clearZ, ewRoads, 18f);
        if (nsRoads.Count == 0) nsRoads.Add(0f); if (ewRoads.Count == 0) ewRoads.Add(0f);
        nsRoads.Sort((a, b) => Mathf.Abs(a).CompareTo(Mathf.Abs(b))); ewRoads.Sort((a, b) => Mathf.Abs(a).CompareTo(Mathf.Abs(b)));
        if (nsRoads.Count > 5) nsRoads.RemoveRange(5, nsRoads.Count - 5); if (ewRoads.Count > 5) ewRoads.RemoveRange(5, ewRoads.Count - 5);
    }
    private void ClusterRoads(List<float> samples, List<float> output, float minGap)
    {
        if (samples.Count == 0) return;
        List<float> run = new List<float> { samples[0] };
        for (int i = 1; i <= samples.Count; i++)
        {
            if (i < samples.Count && Mathf.Abs(samples[i] - samples[i - 1]) <= 2.5f) run.Add(samples[i]);
            else { if (run.Count >= 3) { float center = 0.5f * (run[0] + run[run.Count - 1]); bool far = true; for (int k = 0; k < output.Count; k++) if (Mathf.Abs(output[k] - center) < minGap) { far = false; break; } if (far) output.Add(center); } run.Clear(); if (i < samples.Count) run.Add(samples[i]); }
        }
    }
    private void LocateOrBuildHospital()
    {
        bool found = false;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null) continue; string n = t.name.ToLower();
            if (n.Contains("hospital") || n.Contains("clinic") || n.Contains("medical")) { hospitalPos = new Vector3(t.position.x, SampleGroundY(t.position, 0f), t.position.z); found = true; break; }
        }
        if (!found)
        {
            float rx = nsRoads[0]; float rz = ewRoads.Count > 0 ? ewRoads[0] : 0f;
            hospitalPos = new Vector3(rx + 12f, 0f, Mathf.Clamp(rz + 64f, -100f, 100f)); hospitalPos.y = SampleGroundY(hospitalPos, 0f);
            GameObject h = new GameObject("CityGeneralHospital_ER"); h.transform.SetParent(worldRoot, false); h.transform.position = hospitalPos;
            MakePrim("HospMain", h.transform, PrimitiveType.Cube, new Vector3(0f, 4.2f, 0f), new Vector3(11f, 8.4f, 13f), Quaternion.identity, mWhite);
            MakePrim("HospCanopy", h.transform, PrimitiveType.Cube, new Vector3(-6.2f, 2.8f, 0f), new Vector3(3.2f, 0.35f, 5.4f), Quaternion.identity, mMedTeal);
            MakePrim("CrossV", h.transform, PrimitiveType.Cube, new Vector3(-5.6f, 6.4f, 0f), new Vector3(0.25f, 2.4f, 0.72f), Quaternion.identity, mSirenRed);
            MakePrim("CrossH", h.transform, PrimitiveType.Cube, new Vector3(-5.6f, 6.4f, 0f), new Vector3(0.25f, 0.72f, 2.4f), Quaternion.identity, mSirenRed);
            hospitalPos = new Vector3(rx + 2.8f, hospitalPos.y, hospitalPos.z);
        }
    }
    private void BuildTrafficLightIntersections()
    {
        intersections.Clear(); int count = 0;
        for (int ix = 0; ix < nsRoads.Count; ix++) for (int iz = 0; iz < ewRoads.Count; iz++)
        {
            if (count >= 9) break;
            Vector3 c = new Vector3(nsRoads[ix], SampleGroundY(new Vector3(nsRoads[ix], 0f, ewRoads[iz]), 0f), ewRoads[iz]);
            IntersectionNode node = new IntersectionNode { pos = c, cycleOffset = count * 4.2f };
            BuildCrosswalk(c + new Vector3(0f, 0.04f, 6.4f), true); BuildCrosswalk(c + new Vector3(0f, 0.04f, -6.4f), true);
            BuildCrosswalk(c + new Vector3(6.4f, 0.04f, 0f), false); BuildCrosswalk(c + new Vector3(-6.4f, 0.04f, 0f), false);
            BuildSignalPole(c + new Vector3(5.8f, 0f, 5.8f), 180f, node.nsR, node.nsY, node.nsG);
            BuildSignalPole(c + new Vector3(-5.8f, 0f, -5.8f), 0f, node.nsR, node.nsY, node.nsG);
            BuildSignalPole(c + new Vector3(5.8f, 0f, -5.8f), -90f, node.ewR, node.ewY, node.ewG);
            BuildSignalPole(c + new Vector3(-5.8f, 0f, 5.8f), 90f, node.ewR, node.ewY, node.ewG);
            intersections.Add(node); count++;
        }
    }
    private void BuildCrosswalk(Vector3 center, bool horiz)
    {
        GameObject cw = new GameObject("Crosswalk"); cw.transform.SetParent(worldRoot, false); cw.transform.position = center;
        for (int i = -3; i <= 3; i++) { Vector3 off = horiz ? new Vector3(i * 1.15f, 0f, 0f) : new Vector3(0f, 0f, i * 1.15f); Vector3 sc = horiz ? new Vector3(0.55f, 0.03f, 2.3f) : new Vector3(2.3f, 0.03f, 0.55f); MakePrim("Stripe", cw.transform, PrimitiveType.Cube, off, sc, Quaternion.identity, mCrosswalk); }
    }
    private void BuildSignalPole(Vector3 pos, float yaw, List<Renderer> rList, List<Renderer> yList, List<Renderer> gList)
    {
        GameObject p = new GameObject("TrafficSignalPole"); p.transform.SetParent(worldRoot, false); p.transform.position = pos; p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        MakePrim("Base", p.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.25f, 0.45f), Quaternion.identity, mDarkMetal);
        MakePrim("PoleV", p.transform, PrimitiveType.Cylinder, new Vector3(0f, 3.1f, 0f), new Vector3(0.18f, 3.1f, 0.18f), Quaternion.identity, mPoleSteel);
        MakePrim("ArmH", p.transform, PrimitiveType.Cylinder, new Vector3(-1.8f, 5.75f, 0f), new Vector3(0.13f, 1.85f, 0.13f), Quaternion.Euler(0f, 0f, 90f), mPoleSteel);
        MakePrim("Box", p.transform, PrimitiveType.Cube, new Vector3(-2.6f, 5.25f, 0f), new Vector3(0.46f, 1.24f, 0.36f), Quaternion.identity, mBlack);
        rList.Add(MakePrim("LampR", p.transform, PrimitiveType.Sphere, new Vector3(-2.6f, 5.62f, -0.18f), new Vector3(0.28f, 0.28f, 0.12f), Quaternion.identity, mSigOff).GetComponent<Renderer>());
        yList.Add(MakePrim("LampY", p.transform, PrimitiveType.Sphere, new Vector3(-2.6f, 5.25f, -0.18f), new Vector3(0.28f, 0.28f, 0.12f), Quaternion.identity, mSigOff).GetComponent<Renderer>());
        gList.Add(MakePrim("LampG", p.transform, PrimitiveType.Sphere, new Vector3(-2.6f, 4.88f, -0.18f), new Vector3(0.28f, 0.28f, 0.12f), Quaternion.identity, mSigOff).GetComponent<Renderer>());
    }
    private bool HasUpgradedOrWorldAncestor(Transform t) { Transform p = t.parent; while (p != null) { if (upgradedRoots.Contains(p) || p == worldRoot || p.name.StartsWith("SkyAirplaneRoot")) return true; p = p.parent; } return false; }
    private bool IsTargetVehicleRoot(Transform t)
    {
        string n = t.name;
        if (t.parent != null && t.parent.name == "LiveTraffic") return true;
        if (n.StartsWith("Parked") || n.StartsWith("GasStationSportBike") || n.StartsWith("HotelSportBike") || n.StartsWith("PlazaSportBike") || n.StartsWith("SuperShopCar")) return true;
        if (n == "Inferno GT" || n == "SportBike" || n == "City Taxi" || n == "Police Bike" || n == "Ambulance" || n == "Police Car") return true;
        if (t.GetComponent<Rigidbody>() != null && (t.Find("WheelHub_0") != null || t.Find("WheelSpin") != null)) return true;
        return false;
    }
    private Material ExtractPaintMat(Renderer[] rends, int idx)
    {
        float bestVol = -1f; Color bestCol = Color.clear; bool found = false;
        for (int i = 0; i < rends.Length; i++) { var r = rends[i]; if (r == null || r.sharedMaterial == null) continue; Vector3 sz = r.bounds.size; float vol = sz.x * sz.y * sz.z; Material sm = r.sharedMaterial; Color c = sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor") : (sm.HasProperty("_Color") ? sm.color : Color.gray); float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b)); if (sat > 0.16f && vol > bestVol) { bestVol = vol; bestCol = c; found = true; } }
        return found ? MakeMat(bestCol, 0.56f, 0.90f) : mCarPaints[idx % mCarPaints.Length];
    }
    private void UpgradeExistingVehicles()
    {
        int idx = trackedVehicles.Count;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null || upgradedRoots.Contains(t) || HasUpgradedOrWorldAncestor(t)) continue;
            if (!IsTargetVehicleRoot(t)) continue;
            Renderer[] rends = t.GetComponentsInChildren<Renderer>(true); if (rends.Length == 0) continue;
            Bounds b = rends[0].bounds; for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            upgradedRoots.Add(t); Material origPaint = ExtractPaintMat(rends, idx);
            Vector3 lMin = new Vector3(999f, 999f, 999f); Vector3 lMax = new Vector3(-999f, -999f, -999f);
            for (int i = 0; i < rends.Length; i++) { Bounds rb = rends[i].bounds; Vector3 p0 = t.InverseTransformPoint(rb.min); Vector3 p1 = t.InverseTransformPoint(rb.max); lMin = Vector3.Min(lMin, Vector3.Min(p0, p1)); lMax = Vector3.Max(lMax, Vector3.Max(p0, p1)); rends[i].enabled = false; }
            float minLocalY = Mathf.Clamp(lMin.y, -1.2f, 1.2f);
            float yawFix = ((lMax.x - lMin.x) > (lMax.z - lMin.z) * 1.25f) ? 90f : 0f;
            string n = t.name.ToLower();
            bool isBike = n.Contains("bike") || n.Contains("moto") || Mathf.Min(b.size.x, b.size.z) < 1.05f;
            bool isParked = t.parent == null || t.parent.name != "LiveTraffic";
            bool hasSolidCol = false;
            foreach (var col in t.GetComponentsInChildren<Collider>(true)) { if (col != null && col.enabled && !col.isTrigger && col.bounds.size.magnitude > 1.2f) { hasSolidCol = true; break; } }
            if (!hasSolidCol) { BoxCollider bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, minLocalY + 0.85f, 0f); bc.size = isBike ? new Vector3(0.85f, 1.35f, 2.05f) : new Vector3(1.96f, 1.55f, 4.45f); }
            TrackedVehicle tv = new TrackedVehicle { root = t, isBike = isBike, isParked = isParked, lastPos = t.position, lastYaw = t.eulerAngles.y, halfExtents = isBike ? new Vector3(0.46f, 0.7f, 1.05f) : new Vector3(1.02f, 0.85f, 2.25f) };
            if (isBike) BuildRealisticBikeShell(t, minLocalY, yawFix, origPaint, tv.wheels, tv.brakeRends, out tv.visualShell, out tv.riderRoot, !isParked);
            else BuildRealisticCarShell(t, minLocalY, yawFix, n.Contains("ambulance"), n.Contains("police"), n.Contains("taxi"), false, idx, origPaint, tv.wheels, tv.brakeRends, null, out tv.visualShell, out tv.sirenRed, out tv.sirenBlue, !isParked);
            tv.hasSiren = (tv.sirenRed != null); trackedVehicles.Add(tv); idx++;
        }
    }
    private void DiscoverAndSolidifyScenePedestrians()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null || trackedPedRoots.Contains(t) || HasUpgradedOrWorldAncestor(t)) continue;
            if (playerTf != null && (t == playerTf || t.IsChildOf(playerTf) || playerTf.IsChildOf(t))) continue;
            string nl = t.name.ToLower();
            bool nameMatch = nl.Contains("pedestrian") || nl.Contains("citizen") || nl.Contains("walker") || nl.Contains("bystander") || nl.Contains("villager") || nl.Contains("crowdperson") || nl.Contains("npc_");
            if (!nameMatch) continue;
            Renderer[] rends = t.GetComponentsInChildren<Renderer>(true); if (rends.Length == 0) continue;
            Bounds b = rends[0].bounds; for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            if (b.size.y < 0.9f || b.size.y > 2.6f || b.size.x > 2.0f) continue;
            trackedPedRoots.Add(t);
            bool hasCol = false;
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) { if (c != null && c.enabled && !c.isTrigger) { hasCol = true; break; } }
            if (!hasCol) { CapsuleCollider cc = t.gameObject.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0f, 0.92f, 0f); cc.radius = 0.36f; cc.height = 1.78f; }
            pedestrians.Add(new PedestrianAgent { root = t, isSceneNative = true, walkSpeed = 1.6f });
        }
    }
    private void SpawnSidewalkPedestrians()
    {
        int idx = 0;
        for (int r = 0; r < nsRoads.Count; r++)
        {
            for (int k = 0; k < 4; k++)
            {
                if (idx >= 24) return;
                int side = (k % 2 == 0) ? 1 : -1; int dir = (idx % 2 == 0) ? 1 : -1;
                Vector3 p = new Vector3(nsRoads[r] + side * 6.3f, 0f, -72f + k * 46f + (r % 2) * 10f);
                p.y = SampleGroundY(p, 0.08f); if (IsBuildingOrWallAt(p, 0.7f)) continue;
                SpawnPedestrian(0, r, dir, side, p, idx); idx++;
            }
        }
        for (int r = 0; r < ewRoads.Count; r++)
        {
            for (int k = 0; k < 3; k++)
            {
                if (idx >= 24) return;
                int side = (k % 2 == 0) ? 1 : -1; int dir = (idx % 2 == 0) ? 1 : -1;
                Vector3 p = new Vector3(-68f + k * 58f, 0f, ewRoads[r] + side * 6.3f);
                p.y = SampleGroundY(p, 0.08f); if (IsBuildingOrWallAt(p, 0.7f)) continue;
                SpawnPedestrian(1, r, dir, side, p, idx); idx++;
            }
        }
    }
    private void SpawnPedestrian(int axis, int roadIdx, int dir, int sideSign, Vector3 pos, int idx)
    {
        GameObject h = new GameObject("CityCitizen_" + idx); h.transform.SetParent(worldRoot, false); h.transform.position = pos;
        Vector3 fwd = (axis == 0) ? new Vector3(0f, 0f, dir) : new Vector3(dir, 0f, 0f);
        h.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        CapsuleCollider cc = h.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0f, 0.92f, 0f); cc.radius = 0.36f; cc.height = 1.78f;
        Rigidbody rb = h.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        Material shirt = mClothMats[idx % mClothMats.Length]; Material pants = mLungiMats[idx % mLungiMats.Length];
        Transform ll = MakePrim("LegL", h.transform, PrimitiveType.Capsule, new Vector3(-0.11f, 0.44f, 0f), new Vector3(0.16f, 0.42f, 0.16f), Quaternion.identity, pants).transform;
        Transform rl = MakePrim("LegR", h.transform, PrimitiveType.Capsule, new Vector3(0.11f, 0.44f, 0f), new Vector3(0.16f, 0.42f, 0.16f), Quaternion.identity, pants).transform;
        MakePrim("Torso", h.transform, PrimitiveType.Cube, new Vector3(0f, 1.08f, 0f), new Vector3(0.38f, 0.56f, 0.22f), Quaternion.identity, shirt);
        Transform la = MakePrim("ArmL", h.transform, PrimitiveType.Capsule, new Vector3(-0.26f, 1.06f, 0f), new Vector3(0.11f, 0.32f, 0.11f), Quaternion.identity, shirt).transform;
        Transform ra = MakePrim("ArmR", h.transform, PrimitiveType.Capsule, new Vector3(0.26f, 1.06f, 0f), new Vector3(0.11f, 0.32f, 0.11f), Quaternion.identity, shirt).transform;
        Transform ph = MakePrim("SmartPhone", ra, PrimitiveType.Cube, new Vector3(0f, -0.32f, 0.08f), new Vector3(0.08f, 0.14f, 0.02f), Quaternion.identity, mPhoneGlow).transform;
        ph.gameObject.SetActive(false);
        Transform hd = new GameObject("HeadRoot").transform; hd.SetParent(h.transform, false); hd.localPosition = new Vector3(0f, 1.52f, 0f);
        MakePrim("Head", hd, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.24f, 0.26f, 0.24f), Quaternion.identity, mSkin);
        MakePrim("Hair", hd, PrimitiveType.Sphere, new Vector3(0f, 0.06f, -0.02f), new Vector3(0.25f, 0.17f, 0.25f), Quaternion.identity, mBlack);
        trackedPedRoots.Add(h.transform);
        pedestrians.Add(new PedestrianAgent { root = h.transform, head = hd, lLeg = ll, rLeg = rl, lArm = la, rArm = ra, phoneObj = ph, axis = axis, roadIdx = roadIdx, dir = dir, sideSign = sideSign, walkSpeed = 1.48f + (idx % 4) * 0.22f, phase = idx * 1.3f, isSceneNative = false });
    }
    private void BuildRealisticCarShell(Transform parent, float yOff, float yawFix, bool isAmb, bool isPol, bool isTax, bool isSuv, int idx, Material origPaint, List<Transform> wheels, List<Renderer> brakeRends, List<Renderer> hazRends, out Transform shellOut, out Transform sirenR, out Transform sirenB, bool hasDriver)
    {
        GameObject sh = new GameObject("UpgradedCarShell"); sh.transform.SetParent(parent, false); sh.transform.localPosition = new Vector3(0f, yOff, 0f); sh.transform.localRotation = Quaternion.Euler(0f, yawFix, 0f);
        shellOut = sh.transform; sirenR = null; sirenB = null;
        Material paint = isAmb ? mWhite : (isPol ? mBlack : (isTax ? mYellow : origPaint));
        float len = isAmb ? 5.05f : (isSuv ? 4.65f : 4.42f); float wid = isAmb ? 2.08f : (isSuv ? 1.98f : 1.88f);
        MakePrim("UnderBody", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), new Vector3(wid * 0.94f, 0.18f, len * 0.92f), Quaternion.identity, mDarkMetal);
        MakePrim("MainBody", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.62f, 0f), new Vector3(wid, 0.44f, len * 0.94f), Quaternion.identity, paint);
        MakePrim("SideSkirtL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.50f, 0.34f, 0f), new Vector3(0.08f, 0.14f, len * 0.52f), Quaternion.identity, mBlack);
        MakePrim("SideSkirtR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.50f, 0.34f, 0f), new Vector3(0.08f, 0.14f, len * 0.52f), Quaternion.identity, mBlack);
        MakePrim("HoodSculpt", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.84f, len * 0.27f), new Vector3(wid * 0.90f, 0.18f, len * 0.36f), Quaternion.Euler(7f, 0f, 0f), paint);
        MakePrim("FrontBumper", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.38f, len * 0.49f), new Vector3(wid * 0.98f, 0.26f, 0.24f), Quaternion.identity, mBlack);
        MakePrim("RearBumper", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.38f, -len * 0.49f), new Vector3(wid * 0.98f, 0.26f, 0.24f), Quaternion.identity, mBlack);
        MakePrim("ChromeGrille", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.60f, len * 0.505f), new Vector3(wid * 0.50f, 0.22f, 0.06f), Quaternion.identity, mChrome);
        MakePrim("ExhaustL", sh.transform, PrimitiveType.Cylinder, new Vector3(-wid * 0.30f, 0.28f, -len * 0.50f), new Vector3(0.09f, 0.16f, 0.09f), Quaternion.Euler(90f, 0f, 0f), mChrome);
        MakePrim("ExhaustR", sh.transform, PrimitiveType.Cylinder, new Vector3(wid * 0.30f, 0.28f, -len * 0.50f), new Vector3(0.09f, 0.16f, 0.09f), Quaternion.Euler(90f, 0f, 0f), mChrome);
        MakePrim("PlateRear", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.50f, -len * 0.515f), new Vector3(0.46f, 0.14f, 0.04f), Quaternion.identity, mWhite);
        if (isAmb) { MakePrim("AmbBox", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.48f, -0.56f), new Vector3(wid * 0.98f, 1.38f, len * 0.62f), Quaternion.identity, mWhite); MakePrim("AmbStripe", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.24f, -0.56f), new Vector3(wid * 1.00f, 0.18f, len * 0.63f), Quaternion.identity, mRed); MakePrim("AmbCrossL1", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.50f, 1.66f, -0.56f), new Vector3(0.05f, 0.58f, 0.18f), Quaternion.identity, mRed); MakePrim("AmbCrossL2", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.50f, 1.66f, -0.56f), new Vector3(0.05f, 0.18f, 0.58f), Quaternion.identity, mRed); MakePrim("AmbCrossR1", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.50f, 1.66f, -0.56f), new Vector3(0.05f, 0.58f, 0.18f), Quaternion.identity, mRed); MakePrim("AmbCrossR2", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.50f, 1.66f, -0.56f), new Vector3(0.05f, 0.18f, 0.58f), Quaternion.identity, mRed); MakePrim("CabRoof", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.26f, 1.15f), new Vector3(wid * 0.88f, 0.78f, 1.15f), Quaternion.identity, mWhite); MakePrim("Windshield", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.22f, 1.68f), new Vector3(wid * 0.82f, 0.58f, 0.10f), Quaternion.Euler(-18f, 0f, 0f), mGlass); }
        else { float cabZ = isSuv ? -0.35f : -0.18f; float cabLen = isSuv ? len * 0.58f : len * 0.44f; float cabH = isSuv ? 0.74f : 0.58f; MakePrim("RoofTop", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.86f + cabH, cabZ), new Vector3(wid * 0.80f, 0.08f, cabLen * 0.90f), Quaternion.identity, isPol ? mWhite : paint); MakePrim("CabinGlassCore", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.84f + cabH * 0.48f, cabZ), new Vector3(wid * 0.82f, cabH * 0.88f, cabLen * 0.92f), Quaternion.identity, mGlass); MakePrim("Windshield", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.12f, cabZ + cabLen * 0.52f), new Vector3(wid * 0.78f, 0.54f, 0.10f), Quaternion.Euler(-30f, 0f, 0f), mGlass); MakePrim("RearGlass", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.12f, cabZ - cabLen * 0.52f), new Vector3(wid * 0.78f, 0.50f, 0.10f), Quaternion.Euler(28f, 0f, 0f), mGlass); MakePrim("PillarFL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.39f, 1.12f, cabZ + cabLen * 0.46f), new Vector3(0.07f, 0.56f, 0.08f), Quaternion.Euler(-30f, 0f, 0f), mBlack); MakePrim("PillarFR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.39f, 1.12f, cabZ + cabLen * 0.46f), new Vector3(0.07f, 0.56f, 0.08f), Quaternion.Euler(-30f, 0f, 0f), mBlack); MakePrim("PillarBL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.39f, 1.12f, cabZ - cabLen * 0.46f), new Vector3(0.07f, 0.56f, 0.08f), Quaternion.Euler(28f, 0f, 0f), mBlack); MakePrim("PillarBR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.39f, 1.12f, cabZ - cabLen * 0.46f), new Vector3(0.07f, 0.56f, 0.08f), Quaternion.Euler(28f, 0f, 0f), mBlack); if (!isSuv && !isTax && !isPol) MakePrim("RearSpoiler", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.94f, -len * 0.44f), new Vector3(wid * 0.88f, 0.06f, 0.22f), Quaternion.Euler(8f, 0f, 0f), mBlack); if (isPol) { MakePrim("PolDoorL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.505f, 0.62f, 0.05f), new Vector3(0.04f, 0.38f, 1.45f), Quaternion.identity, mWhite); MakePrim("PolDoorR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.505f, 0.62f, 0.05f), new Vector3(0.04f, 0.38f, 1.45f), Quaternion.identity, mWhite); } }
        MakePrim("MirrorL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.54f, 0.96f, 0.66f), new Vector3(0.18f, 0.10f, 0.12f), Quaternion.identity, mBlack);
        MakePrim("MirrorR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.54f, 0.96f, 0.66f), new Vector3(0.18f, 0.10f, 0.12f), Quaternion.identity, mBlack);
        MakePrim("HeadL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.36f, 0.64f, len * 0.505f), new Vector3(0.32f, 0.14f, 0.08f), Quaternion.identity, mHeadlight);
        MakePrim("HeadR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.36f, 0.64f, len * 0.505f), new Vector3(0.32f, 0.14f, 0.08f), Quaternion.identity, mHeadlight);
        var tl = MakePrim("TailL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.36f, 0.66f, -len * 0.505f), new Vector3(0.36f, 0.14f, 0.08f), Quaternion.identity, mTaillight).GetComponent<Renderer>();
        var tr = MakePrim("TailR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.36f, 0.66f, -len * 0.505f), new Vector3(0.36f, 0.14f, 0.08f), Quaternion.identity, mTaillight).GetComponent<Renderer>();
        if (brakeRends != null) { brakeRends.Add(tl); brakeRends.Add(tr); }
        var hz1 = MakePrim("HazFL", sh.transform, PrimitiveType.Cube, new Vector3(-wid * 0.45f, 0.62f, len * 0.495f), new Vector3(0.14f, 0.10f, 0.08f), Quaternion.identity, mSigOff).GetComponent<Renderer>();
        var hz2 = MakePrim("HazFR", sh.transform, PrimitiveType.Cube, new Vector3(wid * 0.45f, 0.62f, len * 0.495f), new Vector3(0.14f, 0.10f, 0.08f), Quaternion.identity, mSigOff).GetComponent<Renderer>();
        if (hazRends != null) { hazRends.Add(hz1); hazRends.Add(hz2); }
        if (hasDriver) { MakePrim("CarDriverHead", sh.transform, PrimitiveType.Sphere, new Vector3(-0.36f, 1.22f, 0.18f), new Vector3(0.22f, 0.24f, 0.22f), Quaternion.identity, mSkin); MakePrim("CarDriverTorso", sh.transform, PrimitiveType.Cube, new Vector3(-0.36f, 0.96f, 0.14f), new Vector3(0.34f, 0.36f, 0.22f), Quaternion.identity, isPol ? mPoliceNavy : mClothMats[idx % mClothMats.Length]); }
        if (isPol || isAmb) { float sy = isAmb ? 2.24f : 1.54f; float sz = isAmb ? 1.02f : -0.14f; sirenR = MakePrim("SirenR", sh.transform, PrimitiveType.Cube, new Vector3(-0.28f, sy, sz), new Vector3(0.42f, 0.16f, 0.24f), Quaternion.identity, mSirenRed).transform; sirenB = MakePrim("SirenB", sh.transform, PrimitiveType.Cube, new Vector3(0.28f, sy, sz), new Vector3(0.42f, 0.16f, 0.24f), Quaternion.identity, mSirenBlue).transform; }
        else if (isTax) MakePrim("TaxiSign", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.54f, -0.14f), new Vector3(0.46f, 0.14f, 0.18f), Quaternion.identity, mHeadlight);
        float[] wx = new float[] { -wid * 0.49f, wid * 0.49f }; float[] wz = new float[] { len * 0.31f, -len * 0.31f };
        for (int ix = 0; ix < 2; ix++) for (int iz = 0; iz < 2; iz++) { MakePrim("WheelArch", sh.transform, PrimitiveType.Cube, new Vector3(wx[ix], 0.48f, wz[iz]), new Vector3(0.28f, 0.42f, 0.84f), Quaternion.identity, mBlack); wheels.Add(BuildWheel(sh.transform, new Vector3(wx[ix], 0.38f, wz[iz]), 0.38f, 0.25f, false)); }
    }
    private void BuildRealisticBikeShell(Transform parent, float yOff, float yawFix, Material paint, List<Transform> wheels, List<Renderer> brakeRends, out Transform shellOut, out Transform riderOut, bool showRider)
    {
        GameObject sh = new GameObject("UpgradedBikeShell"); sh.transform.SetParent(parent, false); sh.transform.localPosition = new Vector3(0f, yOff, 0f); sh.transform.localRotation = Quaternion.Euler(0f, yawFix, 0f);
        shellOut = sh.transform;
        wheels.Add(BuildWheel(sh.transform, new Vector3(0f, 0.35f, 0.74f), 0.35f, 0.15f, true));
        wheels.Add(BuildWheel(sh.transform, new Vector3(0f, 0.35f, -0.70f), 0.35f, 0.19f, true));
        MakePrim("EngineBlock", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.50f, 0.04f), new Vector3(0.32f, 0.36f, 0.64f), Quaternion.identity, mDarkMetal);
        MakePrim("FuelTank", sh.transform, PrimitiveType.Sphere, new Vector3(0f, 0.84f, 0.24f), new Vector3(0.44f, 0.34f, 0.68f), Quaternion.identity, paint);
        MakePrim("FrontFairing", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.86f, 0.70f), new Vector3(0.46f, 0.48f, 0.50f), Quaternion.Euler(26f, 0f, 0f), paint);
        MakePrim("WindVisor", sh.transform, PrimitiveType.Cube, new Vector3(0f, 1.08f, 0.64f), new Vector3(0.34f, 0.24f, 0.06f), Quaternion.Euler(-38f, 0f, 0f), mGlass);
        MakePrim("ForkL", sh.transform, PrimitiveType.Cylinder, new Vector3(-0.11f, 0.66f, 0.64f), new Vector3(0.05f, 0.38f, 0.05f), Quaternion.Euler(-22f, 0f, 0f), mChrome);
        MakePrim("ForkR", sh.transform, PrimitiveType.Cylinder, new Vector3(0.11f, 0.66f, 0.64f), new Vector3(0.05f, 0.38f, 0.05f), Quaternion.Euler(-22f, 0f, 0f), mChrome);
        MakePrim("Handlebar", sh.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.99f, 0.48f), new Vector3(0.04f, 0.36f, 0.04f), Quaternion.Euler(0f, 0f, 90f), mChrome);
        MakePrim("Seat", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.79f, -0.26f), new Vector3(0.30f, 0.14f, 0.62f), Quaternion.Euler(-6f, 0f, 0f), mBlack);
        MakePrim("TailCowling", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.88f, -0.66f), new Vector3(0.30f, 0.18f, 0.46f), Quaternion.Euler(-16f, 0f, 0f), paint);
        MakePrim("Exhaust", sh.transform, PrimitiveType.Cylinder, new Vector3(0.22f, 0.42f, -0.46f), new Vector3(0.09f, 0.36f, 0.09f), Quaternion.Euler(78f, 0f, 0f), mChrome);
        MakePrim("BikeHeadlight", sh.transform, PrimitiveType.Sphere, new Vector3(0f, 0.88f, 0.94f), new Vector3(0.20f, 0.13f, 0.10f), Quaternion.identity, mHeadlight);
        var tl = MakePrim("BikeTaillight", sh.transform, PrimitiveType.Cube, new Vector3(0f, 0.90f, -0.88f), new Vector3(0.18f, 0.08f, 0.06f), Quaternion.identity, mTaillight).GetComponent<Renderer>();
        if (brakeRends != null) brakeRends.Add(tl);
        GameObject rider = new GameObject("BikeNPCRider"); rider.transform.SetParent(sh.transform, false); rider.transform.localPosition = new Vector3(0f, 0.85f, -0.20f);
        MakePrim("RiderTorso", rider.transform, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0.10f), new Vector3(0.36f, 0.50f, 0.24f), Quaternion.Euler(26f, 0f, 0f), mBlack);
        MakePrim("RiderHelmet", rider.transform, PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0.24f), new Vector3(0.27f, 0.26f, 0.30f), Quaternion.identity, paint);
        MakePrim("HelmetVisor", rider.transform, PrimitiveType.Cube, new Vector3(0f, 0.71f, 0.37f), new Vector3(0.20f, 0.08f, 0.07f), Quaternion.identity, mGlass);
        MakePrim("ArmL", rider.transform, PrimitiveType.Cylinder, new Vector3(-0.24f, 0.34f, 0.36f), new Vector3(0.09f, 0.28f, 0.09f), Quaternion.Euler(68f, 12f, 0f), mBlack);
        MakePrim("ArmR", rider.transform, PrimitiveType.Cylinder, new Vector3(0.24f, 0.34f, 0.36f), new Vector3(0.09f, 0.28f, 0.09f), Quaternion.Euler(68f, -12f, 0f), mBlack);
        MakePrim("LegL", rider.transform, PrimitiveType.Cylinder, new Vector3(-0.21f, -0.14f, 0.08f), new Vector3(0.11f, 0.28f, 0.11f), Quaternion.Euler(-22f, 0f, 0f), mBlue);
        MakePrim("LegR", rider.transform, PrimitiveType.Cylinder, new Vector3(0.21f, -0.14f, 0.08f), new Vector3(0.11f, 0.28f, 0.11f), Quaternion.Euler(-22f, 0f, 0f), mBlue);
        rider.SetActive(showRider); riderOut = rider.transform;
    }
    private Transform BuildWheel(Transform parent, Vector3 pos, float radius, float width, bool spoked)
    {
        GameObject w = new GameObject("SpinWheel"); w.transform.SetParent(parent, false); w.transform.localPosition = pos;
        MakePrim("Tire", w.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 2f, width * 0.5f, radius * 2f), Quaternion.Euler(0f, 0f, 90f), mRubber);
        MakePrim("Rim", w.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 1.28f, width * 0.54f, radius * 1.28f), Quaternion.Euler(0f, 0f, 90f), mChrome);
        MakePrim("HubCap", w.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 0.45f, width * 0.57f, radius * 0.45f), Quaternion.Euler(0f, 0f, 90f), mRed);
        if (spoked) { MakePrim("Spoke1", w.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(width * 0.35f, radius * 1.78f, 0.03f), Quaternion.identity, mChrome); MakePrim("Spoke2", w.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(width * 0.35f, 0.03f, radius * 1.78f), Quaternion.identity, mChrome); }
        return w.transform;
    }
    private void BuildSignBoard(Transform parent, Vector3 localPos, Vector3 size, Material fallbackMat, string resPath)
    {
        GameObject b = new GameObject("ViralQuoteBoard"); b.transform.SetParent(parent, false); b.transform.localPosition = localPos;
        MakePrim("BackPlate", b.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(size.x + 0.08f, size.y + 0.08f, 0.03f), Quaternion.identity, mBlack);
        Texture2D tex = Resources.Load<Texture2D>(resPath);
        if (tex == null) { MakePrim("FallbackPlate", b.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.015f), new Vector3(size.x, size.y, 0.03f), Quaternion.identity, fallbackMat); return; }
        tex.wrapMode = TextureWrapMode.Clamp;
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "BanglaArtPlate"; q.transform.SetParent(b.transform, false);
        q.transform.localPosition = new Vector3(0f, 0f, -0.022f); q.transform.localRotation = Quaternion.identity; q.transform.localScale = new Vector3(size.x + 0.06f, size.y + 0.06f, 1f);
        Collider col = q.GetComponent<Collider>(); if (col != null) Destroy(col);
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Texture"); if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
        Material pm = new Material(sh); pm.color = Color.white; pm.mainTexture = tex;
        if (pm.HasProperty("_BaseColor")) pm.SetColor("_BaseColor", Color.white); if (pm.HasProperty("_BaseMap")) pm.SetTexture("_BaseMap", tex);
        q.GetComponent<Renderer>().sharedMaterial = pm;
    }
    private Vector3 FindClearRoadSpotNear(Vector3 target)
    {
        float bestX = nsRoads[0]; float bestDx = 9999f;
        for (int i = 0; i < nsRoads.Count; i++) { float d = Mathf.Abs(nsRoads[i] - target.x); if (d < bestDx) { bestDx = d; bestX = nsRoads[i]; } }
        Vector3 cand = new Vector3(bestX + 2.8f, 0f, target.z); cand.y = SampleGroundY(cand, target.y);
        if (!IsBuildingOrWallAt(cand, 1.8f)) return cand;
        cand = new Vector3(bestX - 2.8f, 0f, target.z); cand.y = SampleGroundY(cand, target.y); return cand;
    }
    private void SpawnRoadTrafficAndDesiFleet()
    {
        Vector3 pBase = playerTf != null ? playerTf.position : Vector3.zero;
        SpawnRoadAgent(VehKind.Rickshaw, 0, 0, 1, FindClearRoadSpotNear(pBase + Vector3.forward * 9f), true, 0);
        SpawnRoadAgent(VehKind.CNG, 0, 0, 1, FindClearRoadSpotNear(pBase + Vector3.forward * 15f), true, 0);
        VehKind[] mix = new VehKind[] { VehKind.Car, VehKind.Rickshaw, VehKind.CNG, VehKind.Taxi, VehKind.Bike, VehKind.SUV, VehKind.Rickshaw, VehKind.Car, VehKind.CNG, VehKind.Bike };
        int idx = 1;
        for (int r = 0; r < nsRoads.Count; r++) for (int slot = 0; slot < 4; slot++) { int dir = (slot % 2 == 0) ? 1 : -1; float z = -82f + slot * 52f + (r % 2) * 14f; Vector3 sp = new Vector3(nsRoads[r] + dir * 2.6f, 0f, z); sp.y = SampleGroundY(sp, 0.05f); if (!IsBuildingOrWallAt(sp, 1.5f)) { SpawnRoadAgent(mix[idx % mix.Length], 0, r, dir, sp, false, idx); idx++; } }
        for (int r = 0; r < ewRoads.Count; r++) for (int slot = 0; slot < 4; slot++) { int dir = (slot % 2 == 0) ? 1 : -1; float x = -82f + slot * 52f + (r % 2) * 14f; Vector3 sp = new Vector3(x, 0f, ewRoads[r] - dir * 2.6f); sp.y = SampleGroundY(sp, 0.05f); if (!IsBuildingOrWallAt(sp, 1.5f)) { SpawnRoadAgent(mix[idx % mix.Length], 1, r, dir, sp, false, idx); idx++; } }
    }
    private void SpawnRoadAgent(VehKind kind, int axis, int roadIdx, int dir, Vector3 pos, bool parked, int idx)
    {
        GameObject go = new GameObject("Road_" + kind + "_" + idx); go.transform.SetParent(worldRoot, false); go.transform.position = pos;
        Vector3 fwd = (axis == 0) ? new Vector3(0f, 0f, dir) : new Vector3(dir, 0f, 0f);
        go.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        Vector3 ext;
        if (kind == VehKind.Bike) { bc.center = new Vector3(0f, 0.72f, 0.05f); bc.size = new Vector3(0.86f, 1.35f, 2.08f); ext = new Vector3(0.46f, 0.7f, 1.06f); }
        else if (kind == VehKind.Rickshaw) { bc.center = new Vector3(0f, 0.96f, 0f); bc.size = new Vector3(1.24f, 1.85f, 2.38f); ext = new Vector3(0.65f, 0.9f, 1.22f); }
        else if (kind == VehKind.CNG) { bc.center = new Vector3(0f, 0.95f, 0f); bc.size = new Vector3(1.44f, 1.78f, 2.62f); ext = new Vector3(0.75f, 0.9f, 1.34f); }
        else { bc.center = new Vector3(0f, 0.85f, 0f); bc.size = new Vector3(1.98f, 1.56f, 4.48f); ext = new Vector3(1.02f, 0.85f, 2.26f); }
        Rigidbody rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        float cruise = (kind == VehKind.Rickshaw) ? 4.6f : ((kind == VehKind.CNG) ? 9.0f : ((kind == VehKind.Bike) ? 12.4f : 10.8f));
        float maxS = (kind == VehKind.Rickshaw) ? 9.5f : ((kind == VehKind.CNG) ? 17.0f : 22f);
        RoadAgent a = new RoadAgent { kind = kind, root = go.transform, axis = axis, roadIdx = roadIdx, dir = dir, speed = parked ? 0f : cruise, curSpeed = parked ? 0f : cruise, maxSpeed = maxS, parked = parked, phase = idx * 1.1f, bellTimer = 4f + (idx % 5), turnCooldown = 4f + (idx % 4), halfExtents = ext };
        if (kind == VehKind.Rickshaw) BuildRickshawVisual(go.transform, a, idx);
        else if (kind == VehKind.CNG) BuildCngVisual(go.transform, a, idx);
        else if (kind == VehKind.Bike) { Transform sh, rd; BuildRealisticBikeShell(go.transform, 0f, 0f, mCarPaints[idx % mCarPaints.Length], a.wheels, a.brakeRends, out sh, out rd, true); a.driverRoot = rd; }
        else { Transform sh, sr, sb; BuildRealisticCarShell(go.transform, 0f, 0f, false, false, kind == VehKind.Taxi, kind == VehKind.SUV, idx, mCarPaints[idx % mCarPaints.Length], a.wheels, a.brakeRends, a.hazardRends, out sh, out sr, out sb, true); }
        roadAgents.Add(a);
    }
    private void BuildRickshawVisual(Transform go, RoadAgent a, int idx)
    {
        Material hood = mHoodMats[idx % mHoodMats.Length];
        a.wheels.Add(BuildWheel(go, new Vector3(0f, 0.42f, 1.05f), 0.42f, 0.08f, true));
        a.wheels.Add(BuildWheel(go, new Vector3(-0.62f, 0.44f, -0.68f), 0.44f, 0.09f, true));
        a.wheels.Add(BuildWheel(go, new Vector3(0.62f, 0.44f, -0.68f), 0.44f, 0.09f, true));
        MakePrim("FrameMain", go, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0.15f), new Vector3(0.10f, 0.10f, 1.55f), Quaternion.identity, mBlack);
        MakePrim("FrontFork", go, PrimitiveType.Cylinder, new Vector3(0f, 0.78f, 0.96f), new Vector3(0.06f, 0.42f, 0.06f), Quaternion.Euler(-16f, 0f, 0f), mChrome);
        MakePrim("Handlebar", go, PrimitiveType.Cylinder, new Vector3(0f, 1.18f, 0.84f), new Vector3(0.04f, 0.34f, 0.04f), Quaternion.Euler(0f, 0f, 90f), mChrome);
        MakePrim("Bell", go, PrimitiveType.Sphere, new Vector3(0.18f, 1.23f, 0.84f), new Vector3(0.09f, 0.07f, 0.09f), Quaternion.identity, mChrome);
        MakePrim("CabinFloor", go, PrimitiveType.Cube, new Vector3(0f, 0.52f, -0.42f), new Vector3(1.12f, 0.08f, 0.96f), Quaternion.identity, mWood);
        MakePrim("SeatBase", go, PrimitiveType.Cube, new Vector3(0f, 0.78f, -0.64f), new Vector3(1.06f, 0.16f, 0.54f), Quaternion.identity, mSeatRed);
        MakePrim("SeatBack", go, PrimitiveType.Cube, new Vector3(0f, 1.18f, -0.88f), new Vector3(1.08f, 0.68f, 0.12f), Quaternion.Euler(-8f, 0f, 0f), hood);
        MakePrim("SideL", go, PrimitiveType.Cube, new Vector3(-0.54f, 0.92f, -0.58f), new Vector3(0.08f, 0.42f, 0.68f), Quaternion.identity, mYellow);
        MakePrim("SideR", go, PrimitiveType.Cube, new Vector3(0.54f, 0.92f, -0.58f), new Vector3(0.08f, 0.42f, 0.68f), Quaternion.identity, mYellow);
        MakePrim("HoodTop", go, PrimitiveType.Cube, new Vector3(0f, 1.92f, -0.52f), new Vector3(1.16f, 0.10f, 0.96f), Quaternion.Euler(6f, 0f, 0f), hood);
        MakePrim("HoodBack", go, PrimitiveType.Cube, new Vector3(0f, 1.54f, -0.96f), new Vector3(1.14f, 0.72f, 0.08f), Quaternion.Euler(-8f, 0f, 0f), hood);
        MakePrim("HoodRibL", go, PrimitiveType.Cylinder, new Vector3(-0.56f, 1.50f, -0.42f), new Vector3(0.03f, 0.46f, 0.03f), Quaternion.Euler(22f, 0f, 0f), mChrome);
        MakePrim("HoodRibR", go, PrimitiveType.Cylinder, new Vector3(0.56f, 1.50f, -0.42f), new Vector3(0.03f, 0.46f, 0.03f), Quaternion.Euler(22f, 0f, 0f), mChrome);
        BuildSignBoard(go, new Vector3(0f, 1.10f, -1.00f), new Vector3(1.14f, 0.56f, 0.03f), mYellow, "DesiSigns/rickshaw_" + (idx % 6));
        GameObject dSeat = new GameObject("DriverSeat"); dSeat.transform.SetParent(go, false); dSeat.transform.localPosition = new Vector3(0f, 0.25f, 0.28f); a.driverSeat = dSeat.transform;
        GameObject pSeat = new GameObject("PassengerSeat"); pSeat.transform.SetParent(go, false); pSeat.transform.localPosition = new Vector3(0f, 0.34f, -0.58f); a.passengerSeat = pSeat.transform;
        GameObject drv = new GameObject("RickshawWala"); drv.transform.SetParent(go, false); drv.transform.localPosition = new Vector3(0f, 0.96f, 0.32f); a.driverRoot = drv.transform;
        MakePrim("Torso", drv.transform, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0.06f), new Vector3(0.36f, 0.48f, 0.22f), Quaternion.Euler(18f, 0f, 0f), mClothMats[idx % mClothMats.Length]);
        MakePrim("Gamcha", drv.transform, PrimitiveType.Cube, new Vector3(0.14f, 0.36f, 0.09f), new Vector3(0.11f, 0.38f, 0.25f), Quaternion.Euler(18f, 0f, 0f), mGamcha);
        MakePrim("Head", drv.transform, PrimitiveType.Sphere, new Vector3(0f, 0.62f, 0.16f), new Vector3(0.22f, 0.24f, 0.22f), Quaternion.identity, mSkin);
        MakePrim("ArmL", drv.transform, PrimitiveType.Cylinder, new Vector3(-0.22f, 0.30f, 0.30f), new Vector3(0.08f, 0.26f, 0.08f), Quaternion.Euler(68f, 0f, 0f), mSkin);
        MakePrim("ArmR", drv.transform, PrimitiveType.Cylinder, new Vector3(0.22f, 0.30f, 0.30f), new Vector3(0.08f, 0.26f, 0.08f), Quaternion.Euler(68f, 0f, 0f), mSkin);
        a.lLeg = MakePrim("LegL", drv.transform, PrimitiveType.Cylinder, new Vector3(-0.14f, -0.14f, 0.08f), new Vector3(0.11f, 0.26f, 0.11f), Quaternion.identity, mLungiMats[idx % mLungiMats.Length]).transform;
        a.rLeg = MakePrim("LegR", drv.transform, PrimitiveType.Cylinder, new Vector3(0.14f, -0.14f, 0.08f), new Vector3(0.11f, 0.26f, 0.11f), Quaternion.identity, mLungiMats[idx % mLungiMats.Length]).transform;
    }
    private void BuildCngVisual(Transform go, RoadAgent a, int idx)
    {
        a.wheels.Add(BuildWheel(go, new Vector3(0f, 0.28f, 1.05f), 0.28f, 0.14f, false));
        a.wheels.Add(BuildWheel(go, new Vector3(-0.66f, 0.28f, -0.82f), 0.28f, 0.16f, false));
        a.wheels.Add(BuildWheel(go, new Vector3(0.66f, 0.28f, -0.82f), 0.28f, 0.16f, false));
        MakePrim("LowerBody", go, PrimitiveType.Cube, new Vector3(0f, 0.56f, -0.10f), new Vector3(1.38f, 0.52f, 2.34f), Quaternion.identity, mCngGreen);
        MakePrim("FrontNose", go, PrimitiveType.Cube, new Vector3(0f, 0.72f, 1.08f), new Vector3(1.18f, 0.74f, 0.44f), Quaternion.Euler(10f, 0f, 0f), mCngGreen);
        MakePrim("FrontBumper", go, PrimitiveType.Cube, new Vector3(0f, 0.34f, 1.30f), new Vector3(1.24f, 0.14f, 0.12f), Quaternion.identity, mBlack);
        MakePrim("Headlight", go, PrimitiveType.Sphere, new Vector3(0f, 0.76f, 1.31f), new Vector3(0.24f, 0.20f, 0.10f), Quaternion.identity, mHeadlight);
        MakePrim("Windshield", go, PrimitiveType.Cube, new Vector3(0f, 1.32f, 0.98f), new Vector3(1.14f, 0.56f, 0.08f), Quaternion.Euler(-14f, 0f, 0f), mGlass);
        MakePrim("RoofCanopy", go, PrimitiveType.Cube, new Vector3(0f, 1.72f, -0.12f), new Vector3(1.36f, 0.16f, 2.20f), Quaternion.identity, mCngTop);
        MakePrim("RearPanel", go, PrimitiveType.Cube, new Vector3(0f, 1.16f, -1.24f), new Vector3(1.36f, 1.02f, 0.10f), Quaternion.identity, mCngGreen);
        MakePrim("CageBarL1", go, PrimitiveType.Cube, new Vector3(-0.69f, 1.06f, -0.26f), new Vector3(0.05f, 0.06f, 1.10f), Quaternion.identity, mYellow);
        MakePrim("CageBarL2", go, PrimitiveType.Cube, new Vector3(-0.69f, 1.28f, -0.26f), new Vector3(0.05f, 0.06f, 1.10f), Quaternion.identity, mYellow);
        MakePrim("CageBarR1", go, PrimitiveType.Cube, new Vector3(0.69f, 1.06f, -0.26f), new Vector3(0.05f, 0.06f, 1.10f), Quaternion.identity, mYellow);
        MakePrim("CageBarR2", go, PrimitiveType.Cube, new Vector3(0.69f, 1.28f, -0.26f), new Vector3(0.05f, 0.06f, 1.10f), Quaternion.identity, mYellow);
        MakePrim("PillarFL", go, PrimitiveType.Cube, new Vector3(-0.60f, 1.28f, 0.86f), new Vector3(0.08f, 0.86f, 0.08f), Quaternion.identity, mCngGreen);
        MakePrim("PillarFR", go, PrimitiveType.Cube, new Vector3(0.60f, 1.28f, 0.86f), new Vector3(0.08f, 0.86f, 0.08f), Quaternion.identity, mCngGreen);
        MakePrim("RearBench", go, PrimitiveType.Cube, new Vector3(0f, 0.72f, -0.78f), new Vector3(1.18f, 0.18f, 0.56f), Quaternion.identity, mSeatRed);
        a.brakeRends.Add(MakePrim("TailL", go, PrimitiveType.Cube, new Vector3(-0.48f, 0.62f, -1.30f), new Vector3(0.18f, 0.10f, 0.06f), Quaternion.identity, mTaillight).GetComponent<Renderer>());
        a.brakeRends.Add(MakePrim("TailR", go, PrimitiveType.Cube, new Vector3(0.48f, 0.62f, -1.30f), new Vector3(0.18f, 0.10f, 0.06f), Quaternion.identity, mTaillight).GetComponent<Renderer>());
        BuildSignBoard(go, new Vector3(0f, 1.20f, -1.32f), new Vector3(1.24f, 0.58f, 0.03f), mWhite, "DesiSigns/cng_" + (idx % 6));
        GameObject dSeat = new GameObject("DriverSeat"); dSeat.transform.SetParent(go, false); dSeat.transform.localPosition = new Vector3(0f, 0.24f, 0.48f); a.driverSeat = dSeat.transform;
        GameObject pSeat = new GameObject("PassengerSeat"); pSeat.transform.SetParent(go, false); pSeat.transform.localPosition = new Vector3(0f, 0.28f, -0.64f); a.passengerSeat = pSeat.transform;
        GameObject drv = new GameObject("CNGDriver"); drv.transform.SetParent(go, false); drv.transform.localPosition = new Vector3(0f, 0.90f, 0.52f); a.driverRoot = drv.transform;
        MakePrim("DTorso", drv.transform, PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), new Vector3(0.36f, 0.44f, 0.22f), Quaternion.identity, mClothMats[(idx + 1) % mClothMats.Length]);
        MakePrim("DHead", drv.transform, PrimitiveType.Sphere, new Vector3(0f, 0.56f, 0.04f), new Vector3(0.22f, 0.24f, 0.22f), Quaternion.identity, mSkin);
    }
    private GameObject MakePrim(string name, Transform parent, PrimitiveType pt, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(pt); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat; Collider c = g.GetComponent<Collider>(); if (c != null) Destroy(c); return g;
    }
    private GameObject SpawnHumanNPC(string nm, Vector3 pos, Material shirt, Material pants, bool cap, bool lying)
    {
        GameObject h = new GameObject(nm); h.transform.SetParent(worldRoot, false); h.transform.position = pos;
        if (lying) h.transform.rotation = Quaternion.Euler(82f, 25f, 0f);
        MakePrim("Legs", h.transform, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(0.30f, 0.80f, 0.20f), Quaternion.identity, pants);
        MakePrim("Torso", h.transform, PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f), new Vector3(0.38f, 0.54f, 0.22f), Quaternion.identity, shirt);
        MakePrim("Head", h.transform, PrimitiveType.Sphere, new Vector3(0f, 1.48f, 0f), new Vector3(0.24f, 0.26f, 0.24f), Quaternion.identity, mSkin);
        if (cap) MakePrim("Cap", h.transform, PrimitiveType.Cube, new Vector3(0f, 1.60f, 0.04f), new Vector3(0.25f, 0.08f, 0.28f), Quaternion.identity, mPoliceNavy);
        rescueProps.Add(h); return h;
    }
    private void GetVehicleCircles(Vector3 pos, Vector3 fwd, Vector3 ext, out Vector3 c1, out Vector3 c2, out float r)
    {
        Vector3 f = new Vector3(fwd.x, 0f, fwd.z); if (f.sqrMagnitude < 0.001f) f = Vector3.forward; else f.Normalize();
        if (ext.z > 1.35f) { float off = ext.z * 0.52f; c1 = pos + f * off; c2 = pos - f * off; r = Mathf.Max(ext.x, 0.72f); }
        else { c1 = pos; c2 = pos; r = Mathf.Max(ext.x, ext.z * 0.72f); }
    }
    private bool CheckCircles2D(Vector3 a1, Vector3 a2, float ra, Vector3 b1, Vector3 b2, float rb, out Vector3 pushA, out float maxPen)
    {
        maxPen = 0f; pushA = Vector3.right;
        float sumR = ra + rb; float sumRSqr = sumR * sumR;
        Vector3[] aPts = new Vector3[] { a1, a2 }; Vector3[] bPts = new Vector3[] { b1, b2 };
        for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
        {
            Vector3 d = aPts[i] - bPts[j]; d.y = 0f; float sq = d.sqrMagnitude;
            if (sq < sumRSqr) { float dist = Mathf.Sqrt(sq); float pen = sumR - dist; if (pen > maxPen) { maxPen = pen; pushA = (dist > 0.001f) ? (d / dist) : Vector3.right; } }
        }
        return maxPen > 0f;
    }
    private void SpawnCrashFx(Vector3 pos, bool severe)
    {
        CrashEventCounter++;
        shakeTimer = severe ? 0.42f : 0.22f; shakeMag = severe ? 0.30f : 0.14f;
        int spCount = severe ? 14 : 6;
        for (int i = 0; i < spCount; i++) { GameObject sp = MakePrim("Spark", worldRoot, PrimitiveType.Cube, pos + Vector3.up * 0.85f, Vector3.one * 0.12f, Quaternion.identity, mSparkMat); fxList.Add(new FxParticle { tf = sp.transform, vel = new Vector3(Random.Range(-5f, 5f), Random.Range(2.5f, 6.5f), Random.Range(-5f, 5f)), age = 0f, life = 0.65f, gravity = 12f, grow = -0.1f }); }
        if (severe)
        {
            for (int i = 0; i < 8; i++) { GameObject db = MakePrim("Debris", worldRoot, PrimitiveType.Cube, pos + Vector3.up * 0.8f, new Vector3(Random.Range(0.14f, 0.34f), 0.09f, Random.Range(0.14f, 0.34f)), Random.rotation, mDebrisMat); fxList.Add(new FxParticle { tf = db.transform, vel = new Vector3(Random.Range(-4.5f, 4.5f), Random.Range(2.2f, 5.2f), Random.Range(-4.5f, 4.5f)), age = 0f, life = 3.5f, gravity = 13f, grow = 0f }); }
            for (int i = 0; i < 5; i++) { GameObject fl = MakePrim("Flame", worldRoot, PrimitiveType.Sphere, pos + Vector3.up * 1.0f + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f)), Vector3.one * 0.42f, Quaternion.identity, mFireMat); fxList.Add(new FxParticle { tf = fl.transform, vel = new Vector3(Random.Range(-0.4f, 0.4f), 2.1f, Random.Range(-0.4f, 0.4f)), age = 0f, life = 0.85f, gravity = 0f, grow = 0.4f }); }
            Vector3 skPos = new Vector3(pos.x, SampleGroundY(pos, pos.y) + 0.04f, pos.z);
            GameObject sk = MakePrim("SkidMark", worldRoot, PrimitiveType.Cube, skPos, new Vector3(1.6f, 0.02f, 4.2f), Quaternion.Euler(0f, Random.Range(0f, 180f), 0f), mSkidMat);
            fxList.Add(new FxParticle { tf = sk.transform, vel = Vector3.zero, age = 0f, life = 14f, gravity = 0f, grow = 0f });
        }
    }
    private void TriggerAccidentAt(Vector3 pos, RoadAgent hitRoad, TrackedVehicle hitTracked, PedestrianAgent hitPed, string customMsg)
    {
        SpawnCrashFx(pos, true);
        wantedStars = Mathf.Clamp(wantedStars + 1, 1, 3); wantedTimer = 38f; escapeTimer = 0f;
        AlertNearbyPedestrians(pos, 32f);
        if (rescuePhase != RescuePhase.None) { ShowBanner(string.IsNullOrEmpty(customMsg) ? "MULTI-CAR CRASH! Emergency units already active!" : customMsg, 4.5f); return; }
        crashedAgent = hitRoad; crashedTracked = hitTracked; crashedPed = hitPed; accidentPos = pos;
        if (hitPed != null && hitPed.root != null)
        {
            victimTf = hitPed.root;
            GameObject mk = new GameObject("HelpCrossMarker"); mk.transform.SetParent(worldRoot, false); mk.transform.position = pos + Vector3.up * 2.2f;
            MakePrim("HelpCrossV", mk.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.18f, 0.68f, 0.18f), Quaternion.identity, mSirenRed);
            MakePrim("HelpCrossH", mk.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.68f, 0.18f, 0.18f), Quaternion.identity, mSirenRed);
            rescueProps.Add(mk);
        }
        else
        {
            GameObject vic = SpawnHumanNPC("InjuredVictim", accidentPos + Vector3.right * 2.0f + Vector3.up * 0.18f, mClothMats[0], mBlue, false, true);
            MakePrim("HelpCrossV", vic.transform, PrimitiveType.Cube, new Vector3(0f, 0.5f, -1.6f), new Vector3(0.18f, 0.65f, 0.18f), Quaternion.identity, mSirenRed);
            MakePrim("HelpCrossH", vic.transform, PrimitiveType.Cube, new Vector3(0f, 0.5f, -1.6f), new Vector3(0.65f, 0.18f, 0.18f), Quaternion.identity, mSirenRed);
            victimTf = vic.transform;
        }
        Vector3 polStart = accidentPos - Vector3.forward * 52f; polStart.y = SampleGroundY(polStart, accidentPos.y);
        Vector3 ambStart = accidentPos + Vector3.forward * 60f; ambStart.y = SampleGroundY(ambStart, accidentPos.y);
        GameObject polGo = new GameObject("EmergencyPoliceUnit"); polGo.transform.SetParent(worldRoot, false); polGo.transform.position = polStart; policeCarTf = polGo.transform;
        Transform shP; BuildRealisticCarShell(polGo.transform, 0f, 0f, false, true, false, true, 0, mBlack, new List<Transform>(), null, null, out shP, out policeSirenR, out policeSirenB, true);
        GameObject ambGo = new GameObject("EmergencyAmbulanceUnit"); ambGo.transform.SetParent(worldRoot, false); ambGo.transform.position = ambStart; ambulanceTf = ambGo.transform;
        Transform shA; BuildRealisticCarShell(ambGo.transform, 0f, 0f, true, false, false, false, 1, mWhite, new List<Transform>(), null, null, out shA, out ambSirenR, out ambSirenB, true);
        rescuePhase = RescuePhase.Responding; rescueTimer = 0f;
        ShowBanner(string.IsNullOrEmpty(customMsg) ? "MAJOR ACCIDENT! Police & Ambulance dispatched! Traffic yielding..." : customMsg, 6f);
    }
    private void UpdateRescueSystem(float dt, float t)
    {
        float minSiren = 999f;
        if (rescuePhase != RescuePhase.None)
        {
            bool fl = ((int)(t * 8f) % 2 == 0);
            if (policeSirenR != null) policeSirenR.gameObject.SetActive(fl); if (policeSirenB != null) policeSirenB.gameObject.SetActive(!fl);
            if (ambSirenR != null) ambSirenR.gameObject.SetActive(fl); if (ambSirenB != null) ambSirenB.gameObject.SetActive(!fl);
            if (playerTf != null) { float dp = policeCarTf != null ? Vector3.Distance(playerTf.position, policeCarTf.position) : 999f; float da = ambulanceTf != null ? Vector3.Distance(playerTf.position, ambulanceTf.position) : 999f; minSiren = Mathf.Min(dp, da); }
            if (rescuePhase == RescuePhase.Responding)
            {
                Vector3 targetPos = (crashedPed != null && crashedPed.root != null) ? crashedPed.root.position : accidentPos;
                bool polArr = MoveEmergencyVehicle(policeCarTf, targetPos + Vector3.left * 3.8f + Vector3.back * 4.5f, 17f, dt);
                bool ambArr = MoveEmergencyVehicle(ambulanceTf, targetPos + Vector3.right * 3.8f + Vector3.forward * 4.2f, 16.5f, dt);
                if (polArr && ambArr)
                {
                    rescuePhase = RescuePhase.OnScene; rescueTimer = 0f; accidentPos = targetPos;
                    ShowBanner("POLICE SECURING SCENE  |  PARAMEDICS LOADING PATIENT TO AMBULANCE...", 7f);
                    SpawnHumanNPC("PoliceOfficer1", policeCarTf.position + policeCarTf.right * 1.8f, mPoliceNavy, mPoliceNavy, true, false);
                    SpawnHumanNPC("PoliceOfficer2", accidentPos - Vector3.forward * 4.2f, mPoliceNavy, mPoliceNavy, true, false);
                    for (int c = 0; c < 4; c++) { float ang = c * Mathf.PI * 0.5f; Vector3 cp = accidentPos + new Vector3(Mathf.Cos(ang) * 4.4f, 0.35f, Mathf.Sin(ang) * 4.4f); rescueProps.Add(MakePrim("TrafficCone", worldRoot, PrimitiveType.Cylinder, cp, new Vector3(0.35f, 0.38f, 0.35f), Quaternion.identity, mOrangeCone)); }
                    SpawnHumanNPC("Paramedic1", ambulanceTf.position - ambulanceTf.right * 1.6f, mMedTeal, mWhite, false, false);
                    SpawnHumanNPC("Paramedic2", accidentPos + Vector3.right * 2.5f, mMedTeal, mWhite, false, false);
                    stretcherTf = MakePrim("MedicalStretcher", worldRoot, PrimitiveType.Cube, accidentPos + Vector3.right * 2.1f + Vector3.up * 0.55f, new Vector3(0.85f, 0.14f, 1.95f), Quaternion.identity, mWhite).transform;
                    rescueProps.Add(stretcherTf.gameObject);
                }
            }
            else if (rescuePhase == RescuePhase.OnScene)
            {
                rescueTimer += dt;
                if (rescueTimer > 3.2f && victimTf != null && ambulanceTf != null) { victimTf.position = Vector3.Lerp(victimTf.position, ambulanceTf.position + Vector3.up * 0.8f, dt * 3f); if (stretcherTf != null) stretcherTf.position = victimTf.position - Vector3.up * 0.2f; }
                if (rescueTimer >= 6.0f) { if (victimTf != null) victimTf.gameObject.SetActive(false); if (stretcherTf != null) stretcherTf.gameObject.SetActive(false); rescuePhase = RescuePhase.ToHospital; rescueTimer = 0f; ShowBanner("AMBULANCE RUSHING PATIENT TO CITY GENERAL HOSPITAL!", 8f); }
            }
            else if (rescuePhase == RescuePhase.ToHospital)
            {
                if (MoveEmergencyVehicle(ambulanceTf, hospitalPos, 18f, dt)) { rescuePhase = RescuePhase.Delivered; rescueTimer = 0f; ShowBanner("PATIENT DELIVERED SAFELY TO CITY HOSPITAL! Road clearing...", 5f); }
            }
            else if (rescuePhase == RescuePhase.Delivered)
            {
                rescueTimer += dt; if (rescueTimer >= 4.0f) ClearRescueScene();
            }
        }
        if (pursuitPoliceTf != null && playerTf != null) minSiren = Mathf.Min(minSiren, Vector3.Distance(playerTf.position, pursuitPoliceTf.position));
        ActiveSirenDist = minSiren;
    }
    private void UpdatePolicePursuit(float dt, float t, Vector3 pPos, float pSpd)
    {
        if (wantedStars <= 0) { if (pursuitPoliceTf != null) { Destroy(pursuitPoliceTf.gameObject); pursuitPoliceTf = null; } bustTimer = 0f; escapeTimer = 0f; return; }
        if (pursuitPoliceTf == null && (rescuePhase == RescuePhase.None || Vector3.Distance(pPos, accidentPos) > 16f || wantedStars >= 2))
        {
            Vector3 sp = FindClearRoadSpotNear(pPos - Vector3.forward * 44f);
            GameObject pg = new GameObject("SmartPolicePursuitUnit"); pg.transform.SetParent(worldRoot, false); pg.transform.position = sp; pursuitPoliceTf = pg.transform;
            Transform sh; BuildRealisticCarShell(pg.transform, 0f, 0f, false, true, false, true, 0, mBlack, new List<Transform>(), null, null, out sh, out pursuitSirenR, out pursuitSirenB, true);
            ShowBanner("POLICE PURSUIT ACTIVE! Stop to pay fine [P] or outrun them!", 5f);
        }
        if (pursuitPoliceTf == null) return;
        bool fl = ((int)(t * 9f) % 2 == 0);
        if (pursuitSirenR != null) pursuitSirenR.gameObject.SetActive(fl); if (pursuitSirenB != null) pursuitSirenB.gameObject.SetActive(!fl);
        float dist = Vector3.Distance(pursuitPoliceTf.position, pPos);
        if (dist > 6.2f) MoveEmergencyVehicle(pursuitPoliceTf, pPos, 14.5f + wantedStars * 1.8f, dt);
        if (dist < 8.5f && pSpd < 2.6f) { bustTimer += dt; if (bustTimer >= 2.2f) PayPoliceFine(); }
        else bustTimer = Mathf.Max(0f, bustTimer - dt * 0.5f);
        if (dist > 82f) { escapeTimer += dt; if (escapeTimer >= 7.5f) { wantedStars = 0; ShowBanner("ESCAPED POLICE! Wanted stars cleared!", 4.5f); } }
        else escapeTimer = 0f;
    }
    private void PayPoliceFine()
    {
        int fine = Mathf.Max(1, wantedStars) * 500; totalFines += fine; wantedStars = 0; bustTimer = 0f; escapeTimer = 0f;
        if (pursuitPoliceTf != null) { Destroy(pursuitPoliceTf.gameObject); pursuitPoliceTf = null; }
        ShowBanner("POLICE FINE PAID: Tk " + fine + "  |  Total Fines: Tk " + totalFines + "  |  Drive Safely!", 5.5f);
    }
    private bool MoveEmergencyVehicle(Transform tf, Vector3 target, float spd, float dt)
    {
        if (tf == null) return true;
        Vector3 flat = new Vector3(target.x - tf.position.x, 0f, target.z - tf.position.z);
        if (flat.magnitude < 3.4f) return true;
        Vector3 dir = flat.normalized; Vector3 next = tf.position + dir * (spd * dt);
        if (IsBuildingOrWallAt(next, 1.3f)) { Vector3 right = Vector3.Cross(Vector3.up, dir); Vector3 altR = tf.position + right * (spd * dt); Vector3 altL = tf.position - right * (spd * dt); next = !IsBuildingOrWallAt(altR, 1.2f) ? altR : altL; }
        next.y = SampleGroundY(next, tf.position.y); tf.position = next;
        Vector3 lookDir = (next - tf.position); lookDir.y = 0f;
        tf.rotation = Quaternion.Slerp(tf.rotation, Quaternion.LookRotation(lookDir.sqrMagnitude > 0.0001f ? lookDir.normalized : dir, Vector3.up), dt * 6f); return false;
    }
    private void ClearRescueScene()
    {
        for (int i = 0; i < rescueProps.Count; i++) if (rescueProps[i] != null) Destroy(rescueProps[i]); rescueProps.Clear();
        if (policeCarTf != null) Destroy(policeCarTf.gameObject);
        if (ambulanceTf != null) Destroy(ambulanceTf.gameObject);
        if (crashedPed != null && crashedPed.root != null) { crashedPed.root.gameObject.SetActive(true); crashedPed.isKnockedDown = false; crashedPed.state = PedState.Walking; crashedPed.root.rotation = Quaternion.identity; crashedPed.root.position = new Vector3(nsRoads[0] + 6.3f, SampleGroundY(new Vector3(nsRoads[0] + 6.3f, 0f, 0f), 0.08f), Random.Range(-30f, 30f)); crashedPed = null; }
        crashedAgent = null; crashedTracked = null; rescuePhase = RescuePhase.None;
    }
    private void ShowBanner(string msg, float dur) { bannerText = msg; bannerTimer = dur; }
    private RoadAgent FindNearestDesi(float maxDist)
    {
        if (playerTf == null) return null;
        RoadAgent best = null; float bestSqr = maxDist * maxDist;
        for (int i = 0; i < roadAgents.Count; i++) { var a = roadAgents[i]; if (a.root == null || a.damaged || (a.kind != VehKind.Rickshaw && a.kind != VehKind.CNG)) continue; float sq = (a.root.position - playerTf.position).sqrMagnitude; if (sq < bestSqr) { bestSqr = sq; best = a; } }
        return best;
    }
    private void EnterDesi(RoadAgent dv, RideMode mode)
    {
        if (playerTf == null || dv == null) return;
        activeDesi = dv; rideMode = mode; dv.playerControlled = (mode == RideMode.Driver);
        PlayerDrivingDesi = true; PlayerDesiKind = (dv.kind == VehKind.Rickshaw) ? 1 : 2;
        if (oliverCtrl != null) oliverCtrl.enabled = false; if (camFollowCtrl != null) camFollowCtrl.enabled = false; if (playerCC != null) playerCC.enabled = false;
        if (mode == RideMode.Driver) { if (dv.driverRoot != null) dv.driverRoot.gameObject.SetActive(false); driveSpeed = 0f; }
        else if (dv.parked) { dv.parked = false; dv.speed = (dv.kind == VehKind.Rickshaw) ? 5.0f : 9.2f; }
        if (dv.kind == VehKind.Rickshaw) BellEventCounter++; else HornEventCounter++;
    }
    private void ExitDesi()
    {
        if (activeDesi == null) return;
        RoadAgent dv = activeDesi; if (dv.driverRoot != null) dv.driverRoot.gameObject.SetActive(true);
        dv.playerControlled = false; PlayerDrivingDesi = false; PlayerDesiKind = 0; PlayerDesiSpeed = 0f;
        if (playerTf != null) { Vector3 exitPos = dv.root.position + dv.root.right * 1.85f; exitPos.y = SampleGroundY(exitPos, dv.root.position.y); playerTf.position = exitPos; }
        if (playerCC != null) playerCC.enabled = true; if (oliverCtrl != null) oliverCtrl.enabled = true; if (camFollowCtrl != null) camFollowCtrl.enabled = true;
        activeDesi = null; rideMode = RideMode.None;
    }
    private void UpdateIntersections(float t)
    {
        for (int i = 0; i < intersections.Count; i++)
        {
            var n = intersections[i]; float cyc = (t + n.cycleOffset) % 24f;
            if (cyc < 9.5f) { n.nsState = 2; n.ewState = 0; } else if (cyc < 12.0f) { n.nsState = 1; n.ewState = 0; } else if (cyc < 21.5f) { n.nsState = 0; n.ewState = 2; } else { n.nsState = 0; n.ewState = 1; }
            SetLampList(n.nsR, n.nsState == 0 ? mSigRedOn : mSigOff); SetLampList(n.nsY, n.nsState == 1 ? mSigYelOn : mSigOff); SetLampList(n.nsG, n.nsState == 2 ? mSigGrnOn : mSigOff);
            SetLampList(n.ewR, n.ewState == 0 ? mSigRedOn : mSigOff); SetLampList(n.ewY, n.ewState == 1 ? mSigYelOn : mSigOff); SetLampList(n.ewG, n.ewState == 2 ? mSigGrnOn : mSigOff);
        }
    }
    private void SetLampList(List<Renderer> list, Material m) { for (int i = 0; i < list.Count; i++) if (list[i] != null) list[i].sharedMaterial = m; }
    private bool ShouldStopForRedLight(RoadAgent a, Vector3 fwd)
    {
        for (int i = 0; i < intersections.Count; i++) { var n = intersections[i]; Vector3 toN = n.pos - a.root.position; toN.y = 0f; float ahead = Vector3.Dot(toN, fwd); float lat = Mathf.Abs(Vector3.Dot(toN, Vector3.Cross(Vector3.up, fwd))); if (lat < 5.5f && ahead > 5.0f && ahead < 13.5f && ((a.axis == 0) ? n.nsState : n.ewState) != 2) return true; }
        return false;
    }
    private bool IsSirenNear(Vector3 pos, float rad)
    {
        float r2 = rad * rad;
        if (ambulanceTf != null && (ambulanceTf.position - pos).sqrMagnitude < r2) return true;
        if (policeCarTf != null && (policeCarTf.position - pos).sqrMagnitude < r2) return true;
        if (pursuitPoliceTf != null && (pursuitPoliceTf.position - pos).sqrMagnitude < r2) return true;
        return false;
    }
    private bool IsOvertakeLaneClear(RoadAgent a, Vector3 fwd, Vector3 right)
    {
        Vector3 testPos = a.root.position - right * 2.1f + fwd * 4.5f;
        if (IsBuildingOrWallAt(testPos, 1.3f)) return false;
        for (int i = 0; i < roadAgents.Count; i++) { var o = roadAgents[i]; if (o == a || o.root == null) continue; Vector3 d = o.root.position - a.root.position; d.y = 0f; float ah = Vector3.Dot(d, fwd); float lt = Vector3.Dot(d, right); if (ah > -4f && ah < 18f && lt < -0.5f && lt > -4.2f) return false; }
        return true;
    }
    private void CheckSmartObstacleAhead(RoadAgent a, Vector3 fwd, out bool blocked, out bool canOvertake)
    {
        blocked = false; canOvertake = false;
        Vector3 p = a.root.position; Vector3 right = Vector3.Cross(Vector3.up, fwd);
        for (int i = 0; i < roadAgents.Count; i++)
        {
            var o = roadAgents[i]; if (o == a || o.root == null) continue;
            Vector3 d = o.root.position - p; d.y = 0f; float ah = Vector3.Dot(d, fwd); float lt = Mathf.Abs(Vector3.Dot(d, right));
            if (ah > 1.2f && ah < 9.2f && lt < 2.1f) { blocked = true; if (a.kind != VehKind.Rickshaw && (o.damaged || o.parked || o.curSpeed < a.speed - 2.2f)) canOvertake = true; return; }
        }
        for (int i = 0; i < trackedVehicles.Count; i++)
        {
            var tv = trackedVehicles[i]; if (tv.root == null) continue;
            Vector3 d = tv.root.position - p; d.y = 0f; float ah = Vector3.Dot(d, fwd); float lt = Mathf.Abs(Vector3.Dot(d, right));
            if (ah > 1.2f && ah < 8.8f && lt < 2.2f) { blocked = true; if (a.kind != VehKind.Rickshaw && tv.speed < a.speed - 2.5f) canOvertake = true; return; }
        }
        for (int i = 0; i < pedestrians.Count; i++)
        {
            var ped = pedestrians[i]; if (ped.root == null || !ped.root.gameObject.activeInHierarchy || ped.isKnockedDown) continue;
            Vector3 d = ped.root.position - p; d.y = 0f; float ah = Vector3.Dot(d, fwd); float lt = Mathf.Abs(Vector3.Dot(d, right));
            if (ah > 0.8f && ah < 8.2f && lt < 2.0f) { blocked = true; canOvertake = false; a.aiStatus = "Yielding to pedestrian"; a.statusTimer = 1.6f; return; }
        }
        if (playerTf != null && playerTf.gameObject.activeInHierarchy) { Vector3 d = playerTf.position - p; d.y = 0f; float ah = Vector3.Dot(d, fwd); float lt = Mathf.Abs(Vector3.Dot(d, right)); if (ah > 1.0f && ah < 7.5f && lt < 1.9f) { blocked = true; canOvertake = false; if (a.bellTimer <= 0f) { HornEventCounter++; a.bellTimer = 3.2f; a.aiStatus = "Hey! Clear the road!"; a.statusTimer = 2.0f; } return; } }
        if (rescuePhase != RescuePhase.None && (p - accidentPos).sqrMagnitude < 105f) { blocked = true; canOvertake = false; }
    }
    private void TrySmartIntersectionTurn(RoadAgent a)
    {
        if (a.turnCooldown > 0f || a.overtaking || a.yieldingSiren) return;
        if (a.axis == 0)
        {
            for (int iz = 0; iz < ewRoads.Count; iz++)
            {
                if (Mathf.Abs(a.root.position.z - ewRoads[iz]) < 1.6f)
                {
                    a.turnCooldown = 7.5f;
                    if (Random.value < 0.36f)
                    {
                        int nd = (Random.value < 0.5f) ? 1 : -1;
                        Vector3 check = new Vector3(a.root.position.x + nd * 8f, a.root.position.y, ewRoads[iz] - nd * 2.6f);
                        if (!IsBuildingOrWallAt(check, 1.4f)) { a.axis = 1; a.roadIdx = iz; a.dir = nd; a.laneOffset = 0f; a.targetLaneOffset = 0f; a.aiStatus = "Turning onto avenue"; a.statusTimer = 2.0f; }
                    }
                    return;
                }
            }
        }
        else
        {
            for (int ix = 0; ix < nsRoads.Count; ix++)
            {
                if (Mathf.Abs(a.root.position.x - nsRoads[ix]) < 1.6f)
                {
                    a.turnCooldown = 7.5f;
                    if (Random.value < 0.36f)
                    {
                        int nd = (Random.value < 0.5f) ? 1 : -1;
                        Vector3 check = new Vector3(nsRoads[ix] + nd * 2.6f, a.root.position.y, a.root.position.z + nd * 8f);
                        if (!IsBuildingOrWallAt(check, 1.4f)) { a.axis = 0; a.roadIdx = ix; a.dir = nd; a.laneOffset = 0f; a.targetLaneOffset = 0f; a.aiStatus = "Turning onto street"; a.statusTimer = 2.0f; }
                    }
                    return;
                }
            }
        }
    }
    private bool DetectPlayerVehicle(out Transform vehTf, out Vector3 vehExt, out float vehSpd, out TrackedVehicle playerTv)
    {
        vehTf = null; vehExt = Vector3.one; vehSpd = 0f; playerTv = null;
        if (activeDesi != null && activeDesi.root != null && activeDesi.playerControlled) { vehTf = activeDesi.root; vehExt = activeDesi.halfExtents; vehSpd = Mathf.Abs(driveSpeed); return true; }
        bool inNativeVeh = (playerTf != null && (!playerTf.gameObject.activeInHierarchy || (playerCC != null && !playerCC.enabled) || (oliverCtrl != null && !oliverCtrl.enabled)));
        if (!inNativeVeh) return false;
        Vector3 refP = (playerTf != null && playerTf.gameObject.activeInHierarchy) ? playerTf.position : (camTf != null ? camTf.position + camTf.forward * 7.5f : Vector3.zero);
        float bestSqr = 256f;
        for (int i = 0; i < trackedVehicles.Count; i++) { var tv = trackedVehicles[i]; if (tv.root == null) continue; float sq = (tv.root.position - refP).sqrMagnitude; if (sq < bestSqr) { bestSqr = sq; playerTv = tv; } }
        if (playerTv != null) { vehTf = playerTv.root; vehExt = playerTv.halfExtents; vehSpd = Mathf.Max(playerTv.speed, playerSpeed); return true; }
        return false;
    }
    private void ApplyVehicleBounce(Transform mover, Vector3 pushDir, float pen, bool isDesi)
    {
        mover.position += pushDir * (pen + 0.08f);
        if (isDesi) driveSpeed = -Mathf.Sign(driveSpeed) * Mathf.Min(Mathf.Abs(driveSpeed) * 0.35f, 3.0f);
        else { Rigidbody rb = mover.GetComponent<Rigidbody>(); if (rb != null && !rb.isKinematic) rb.AddForce(pushDir * 5.5f, ForceMode.VelocityChange); }
    }
    private void AlertNearbyPedestrians(Vector3 pos, float rad)
    {
        float r2 = rad * rad;
        for (int i = 0; i < pedestrians.Count; i++)
        {
            var p = pedestrians[i]; if (p.root == null || p.isKnockedDown || p.isSceneNative) continue;
            float sq = (p.root.position - pos).sqrMagnitude;
            if (sq < r2)
            {
                if (sq < 120f && (i % 3 == 0)) { p.state = PedState.Fleeing; p.stateTimer = 7.5f; p.bubbleText = FleeLines[i % FleeLines.Length]; p.bubbleTimer = 4.5f; }
                else { p.state = (i % 2 == 0) ? PedState.FilmingAccident : PedState.WatchingAccident; p.stateTimer = 14f; p.bubbleText = FilmLines[i % FilmLines.Length]; p.bubbleTimer = 6.5f; }
            }
        }
    }
    private void ResolveAllSolidCollisions(float dt)
    {
        Transform pVeh; Vector3 pExt; float pSpd; TrackedVehicle pTv;
        bool driving = DetectPlayerVehicle(out pVeh, out pExt, out pSpd, out pTv);
        if (driving && pVeh != null)
        {
            Vector3 pa1, pa2; float pr; GetVehicleCircles(pVeh.position, pVeh.forward, pExt, out pa1, out pa2, out pr);
            for (int i = 0; i < roadAgents.Count; i++)
            {
                var a = roadAgents[i]; if (a.root == null || a.root == pVeh) continue;
                Vector3 b1, b2; float br; GetVehicleCircles(a.root.position, a.root.forward, a.halfExtents, out b1, out b2, out br);
                Vector3 push; float pen;
                if (CheckCircles2D(pa1, pa2, pr, b1, b2, br, out push, out pen))
                {
                    ApplyVehicleBounce(pVeh, push, pen * 0.65f, activeDesi != null && activeDesi.root == pVeh);
                    a.root.position -= push * (pen * 0.45f);
                    float rel = Mathf.Max(pSpd, a.curSpeed);
                    if (a.crashCooldown <= 0f)
                    {
                        a.crashCooldown = 1.6f; a.impactVel = -push * Mathf.Clamp(rel * 0.72f, 3.5f, 11.5f); a.impactSpin = Random.Range(-150f, 150f);
                        if (rel >= 3.0f) { a.damaged = true; a.damageTimer = 18f; a.curSpeed = 0f; TriggerAccidentAt(a.root.position, a, null, null, "CAR ACCIDENT! Police & Ambulance dispatched!"); }
                        else { SpawnCrashFx(0.5f * (pVeh.position + a.root.position), false); HornEventCounter++; }
                    }
                }
            }
            for (int i = 0; i < trackedVehicles.Count; i++)
            {
                var tv = trackedVehicles[i]; if (tv.root == null || tv.root == pVeh) continue;
                Vector3 b1, b2; float br; GetVehicleCircles(tv.root.position, tv.root.forward, tv.halfExtents, out b1, out b2, out br);
                Vector3 push; float pen;
                if (CheckCircles2D(pa1, pa2, pr, b1, b2, br, out push, out pen))
                {
                    ApplyVehicleBounce(pVeh, push, pen * 0.85f, activeDesi != null && activeDesi.root == pVeh);
                    float rel = Mathf.Max(pSpd, tv.speed);
                    if (tv.crashCooldown <= 0f)
                    {
                        tv.crashCooldown = 1.8f;
                        if (rel >= 3.0f) { tv.damaged = true; tv.damageTimer = 18f; if (tv.visualShell != null) tv.visualShell.localRotation = Quaternion.Euler(4f, tv.visualShell.localEulerAngles.y, 11f); TriggerAccidentAt(tv.root.position, null, tv, null, "HIGH-SPEED CRASH! Police & Ambulance on the way!"); }
                        else { SpawnCrashFx(0.5f * (pVeh.position + tv.root.position), false); HornEventCounter++; }
                    }
                }
            }
            for (int i = 0; i < pedestrians.Count; i++)
            {
                var ped = pedestrians[i]; if (ped.root == null || !ped.root.gameObject.activeInHierarchy) continue;
                Vector3 push; float pen;
                if (CheckCircles2D(pa1, pa2, pr, ped.root.position, ped.root.position, 0.42f, out push, out pen))
                {
                    ped.root.position -= push * (pen + 0.12f);
                    if (ped.hitCooldown <= 0f && pSpd >= 1.8f)
                    {
                        ped.hitCooldown = 3.0f; ped.isKnockedDown = true; ped.state = PedState.KnockedDown; ped.recoverTimer = 15f;
                        ped.knockVel = -push * Mathf.Clamp(pSpd * 0.78f, 4.2f, 11.5f) + Vector3.up * Mathf.Clamp(pSpd * 0.34f, 2.2f, 5.2f);
                        HornEventCounter++; TriggerAccidentAt(ped.root.position, null, null, ped, "PEDESTRIAN HIT! Police & Ambulance racing to scene!");
                    }
                }
            }
        }
        else if (playerTf != null && playerTf.gameObject.activeInHierarchy && !PlayerDrivingDesi)
        {
            Vector3 pp = playerTf.position;
            for (int i = 0; i < roadAgents.Count; i++)
            {
                var a = roadAgents[i]; if (a.root == null) continue;
                Vector3 b1, b2; float br; GetVehicleCircles(a.root.position, a.root.forward, a.halfExtents, out b1, out b2, out br);
                Vector3 push; float pen;
                if (CheckCircles2D(pp, pp, 0.45f, b1, b2, br, out push, out pen))
                {
                    Vector3 move = push * (pen + 0.05f);
                    if (playerCC != null && playerCC.enabled) playerCC.Move(move); else playerTf.position += move;
                    if (a.curSpeed > 3.6f && footHitCooldown <= 0f) { footHitCooldown = 1.6f; a.curSpeed = 0f; HornEventCounter++; shakeTimer = 0.28f; shakeMag = 0.20f; ShowBanner("WATCH OUT! You got hit by a moving vehicle!", 3.2f); }
                }
            }
            for (int i = 0; i < trackedVehicles.Count; i++)
            {
                var tv = trackedVehicles[i]; if (tv.root == null) continue;
                Vector3 b1, b2; float br; GetVehicleCircles(tv.root.position, tv.root.forward, tv.halfExtents, out b1, out b2, out br);
                Vector3 push; float pen;
                if (CheckCircles2D(pp, pp, 0.45f, b1, b2, br, out push, out pen))
                {
                    Vector3 move = push * (pen + 0.05f);
                    if (playerCC != null && playerCC.enabled) playerCC.Move(move); else playerTf.position += move;
                    if (tv.speed > 3.6f && footHitCooldown <= 0f) { footHitCooldown = 1.6f; HornEventCounter++; shakeTimer = 0.28f; shakeMag = 0.20f; ShowBanner("CAREFUL! Traffic almost ran you over!", 3.2f); }
                }
            }
            for (int i = 0; i < pedestrians.Count; i++)
            {
                var ped = pedestrians[i]; if (ped.root == null || !ped.root.gameObject.activeInHierarchy || ped.isKnockedDown) continue;
                Vector3 push; float pen;
                if (CheckCircles2D(pp, pp, 0.42f, ped.root.position, ped.root.position, 0.38f, out push, out pen))
                {
                    Vector3 move = push * (pen * 0.55f + 0.02f);
                    if (playerCC != null && playerCC.enabled) playerCC.Move(move); else playerTf.position += move;
                    ped.root.position -= push * (pen * 0.50f);
                    if (ped.bubbleTimer <= 0f) { ped.bubbleText = "Excuse me bhai!"; ped.bubbleTimer = 2.0f; }
                }
            }
        }
    }
    private bool ShouldPedWaitAtCrosswalk(PedestrianAgent p, Vector3 fwd)
    {
        for (int i = 0; i < intersections.Count; i++)
        {
            var n = intersections[i]; Vector3 toN = n.pos - p.root.position; toN.y = 0f;
            float ahead = Vector3.Dot(toN, fwd); float lat = Mathf.Abs(Vector3.Dot(toN, Vector3.Cross(Vector3.up, fwd)));
            if (lat < 8.5f && ahead > 5.0f && ahead < 7.8f)
            {
                int crossRoadState = (p.axis == 0) ? n.ewState : n.nsState;
                if (crossRoadState != 0) return true;
            }
        }
        return false;
    }
    private void UpdatePedestrians(float dt, float t)
    {
        for (int i = 0; i < pedestrians.Count; i++)
        {
            var p = pedestrians[i]; if (p.root == null || !p.root.gameObject.activeInHierarchy) continue;
            if (p.hitCooldown > 0f) p.hitCooldown -= dt;
            if (p.bubbleTimer > 0f) p.bubbleTimer -= dt;
            if (p.isKnockedDown)
            {
                if (p.phoneObj != null) p.phoneObj.gameObject.SetActive(false);
                float gY = SampleGroundY(p.root.position, 0.08f);
                if (p.knockVel.sqrMagnitude > 0.04f || p.root.position.y > gY + 0.16f) { p.knockVel.y -= 14f * dt; Vector3 np = p.root.position + p.knockVel * dt; if (np.y <= gY + 0.14f) { np.y = gY + 0.14f; p.knockVel.y = 0f; p.knockVel.x *= 0.65f; p.knockVel.z *= 0.65f; } p.root.position = np; }
                p.root.rotation = Quaternion.Slerp(p.root.rotation, Quaternion.Euler(84f, p.root.eulerAngles.y, 12f), dt * 7f);
                if (crashedPed != p) { p.recoverTimer -= dt; if (p.recoverTimer <= 0f) { p.isKnockedDown = false; p.state = PedState.Walking; p.root.rotation = Quaternion.Euler(0f, p.root.eulerAngles.y, 0f); Vector3 up = p.root.position; up.y = gY; p.root.position = up; } }
                continue;
            }
            if (p.isSceneNative) continue;
            bool showPhone = false; float moveSpd = 0f; Vector3 fwd = (p.axis == 0) ? new Vector3(0f, 0f, p.dir) : new Vector3(p.dir, 0f, 0f);
            if (p.state == PedState.Fleeing)
            {
                p.stateTimer -= dt; if (p.stateTimer <= 0f) p.state = PedState.Walking;
                Vector3 away = p.root.position - accidentPos; away.y = 0f; if (away.sqrMagnitude > 0.2f) fwd = away.normalized; moveSpd = 4.6f;
            }
            else if (p.state == PedState.FilmingAccident || p.state == PedState.WatchingAccident)
            {
                p.stateTimer -= dt; if (p.stateTimer <= 0f || rescuePhase == RescuePhase.None) p.state = PedState.Walking;
                Vector3 toAcc = accidentPos - p.root.position; toAcc.y = 0f; float distAcc = toAcc.magnitude;
                if (distAcc > 8.6f) { fwd = toAcc.normalized; moveSpd = 2.4f; }
                else { if (distAcc > 0.2f) fwd = toAcc.normalized; moveSpd = 0f; if (p.state == PedState.FilmingAccident) showPhone = true; }
            }
            else if (p.state == PedState.LookingPhone)
            {
                p.stateTimer -= dt; showPhone = true; moveSpd = 0f; if (p.stateTimer <= 0f) p.state = PedState.Walking;
            }
            else
            {
                if (ShouldPedWaitAtCrosswalk(p, fwd)) { p.state = PedState.WaitingCrosswalk; moveSpd = 0f; if (p.bubbleTimer <= 0f) { p.bubbleText = "Waiting for signal"; p.bubbleTimer = 1.6f; } }
                else
                {
                    if (p.state == PedState.WaitingCrosswalk) { p.state = PedState.CrossingRoad; p.bubbleText = "Green walk! Crossing"; p.bubbleTimer = 2.4f; }
                    else if (p.state == PedState.CrossingRoad && Random.value < 0.01f) p.state = PedState.Walking;
                    else if (Random.value < 0.0008f) { p.state = PedState.LookingPhone; p.stateTimer = Random.Range(3f, 5.5f); p.bubbleText = "Checking phone..."; p.bubbleTimer = 3.2f; }
                    moveSpd = p.state == PedState.CrossingRoad ? p.walkSpeed * 1.32f : p.walkSpeed;
                }
            }
            if (moveSpd > 0.1f)
            {
                Vector3 next = p.root.position + fwd * (moveSpd * dt);
                if (IsBuildingOrWallAt(next, 0.55f) || Mathf.Abs(next.x) > 112f || Mathf.Abs(next.z) > 112f) { p.dir = -p.dir; }
                else { next.y = SampleGroundY(next, p.root.position.y); p.root.position = next; }
            }
            p.root.rotation = Quaternion.Slerp(p.root.rotation, Quaternion.LookRotation(fwd, Vector3.up), dt * 8f);
            if (p.phoneObj != null) p.phoneObj.gameObject.SetActive(showPhone);
            if (p.head != null) p.head.localRotation = (p.state == PedState.WaitingCrosswalk) ? Quaternion.Euler(0f, Mathf.Sin(t * 2.5f + p.phase) * 38f, 0f) : Quaternion.identity;
            float sw = (moveSpd > 0.1f) ? Mathf.Sin(t * (p.state == PedState.Fleeing ? 13f : 6.8f) + p.phase) * (p.state == PedState.Fleeing ? 42f : 26f) : 0f;
            if (p.lLeg != null) p.lLeg.localRotation = Quaternion.Euler(sw, 0f, 0f);
            if (p.rLeg != null) p.rLeg.localRotation = Quaternion.Euler(-sw, 0f, 0f);
            if (p.lArm != null) p.lArm.localRotation = Quaternion.Euler(-sw * 0.8f, 0f, 0f);
            if (p.rArm != null) p.rArm.localRotation = showPhone ? Quaternion.Euler(p.state == PedState.FilmingAccident ? -92f : -58f, -16f, 0f) : Quaternion.Euler(sw * 0.8f, 0f, 0f);
        }
    }
    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f); float t = Time.time;
        if (playerTf == null) LocatePlayerAndCamera();
        if (bannerTimer > 0f) bannerTimer -= dt;
        if (footHitCooldown > 0f) footHitCooldown -= dt;
        if (wantedTimer > 0f) { wantedTimer -= dt; if (wantedTimer <= 0f) wantedStars = 0; }
        UpdateIntersections(t); UpdateRescueSystem(dt, t); UpdatePedestrians(dt, t);
        for (int i = fxList.Count - 1; i >= 0; i--)
        {
            var fx = fxList[i]; fx.age += dt;
            if (fx.tf == null || fx.age >= fx.life) { if (fx.tf != null) Destroy(fx.tf.gameObject); fxList.RemoveAt(i); continue; }
            if (fx.gravity > 0f) { fx.vel.y -= fx.gravity * dt; if (fx.tf.position.y < 0.08f && fx.vel.y < 0f) { fx.vel.y *= -0.35f; fx.vel.x *= 0.6f; fx.vel.z *= 0.6f; } }
            fx.tf.position += fx.vel * dt;
            if (Mathf.Abs(fx.grow) > 0.01f) fx.tf.localScale = Vector3.Max(Vector3.one * 0.02f, fx.tf.localScale + Vector3.one * (fx.grow * dt));
        }
        Vector3 pPos = playerTf != null ? playerTf.position : Vector3.zero;
        if (playerTf != null) { playerSpeed = (pPos - lastPlayerPos).magnitude / Mathf.Max(dt, 0.001f); lastPlayerPos = pPos; }
        var kb = Keyboard.current;
        if (kb != null && kb.iKey.wasPressedThisFrame) { showSmartTags = !showSmartTags; ShowBanner("Smart AI Brain Overlay: " + (showSmartTags ? "ON" : "OFF"), 2.5f); }
        if (kb != null && kb.pKey.wasPressedThisFrame && wantedStars > 0) PayPoliceFine();
        if (kb != null && kb.kKey.wasPressedThisFrame)
        {
            RoadAgent best = null; float bestD = 999f;
            for (int i = 0; i < roadAgents.Count; i++) { var a = roadAgents[i]; if (a.root == null || a.playerControlled) continue; float d = Vector3.Distance(pPos, a.root.position); if (d < bestD) { bestD = d; best = a; } }
            if (best != null) { best.damaged = true; best.damageTimer = 18f; best.curSpeed = 0f; best.impactSpin = 110f; TriggerAccidentAt(best.root.position, best, null, null, "TEST ACCIDENT! Smart Crowd, Police & Ambulance active!"); }
        }
        UpdatePolicePursuit(dt, t, (activeDesi != null && activeDesi.root != null) ? activeDesi.root.position : pPos, PlayerDrivingDesi ? Mathf.Abs(driveSpeed) : playerSpeed);
        float minCar = 999f, minBike = 999f, minCng = 999f, minRick = 999f; bool playerOnBike = false;
        smokeTimer -= dt; bool emitSmokeNow = (smokeTimer <= 0f); if (emitSmokeNow) smokeTimer = 0.24f;
        for (int i = 0; i < trackedVehicles.Count; i++)
        {
            var tv = trackedVehicles[i]; if (tv.root == null) continue;
            if (tv.crashCooldown > 0f) tv.crashCooldown -= dt;
            if (tv.damaged) { tv.damageTimer -= dt; if (emitSmokeNow) { GameObject sm = MakePrim("Smoke", worldRoot, PrimitiveType.Sphere, tv.root.position + Vector3.up * 1.15f + tv.root.forward * 1.2f, Vector3.one * 0.45f, Quaternion.identity, mSmokeMat); fxList.Add(new FxParticle { tf = sm.transform, vel = new Vector3(Random.Range(-0.4f, 0.4f), 1.6f, Random.Range(-0.4f, 0.4f)), age = 0f, life = 1.9f, gravity = 0f, grow = 0.65f }); } if (tv.damageTimer <= 0f) { tv.damaged = false; if (tv.visualShell != null) tv.visualShell.localRotation = Quaternion.Euler(0f, tv.visualShell.localEulerAngles.y, 0f); } }
            Vector3 curPos = tv.root.position; float spd = (curPos - tv.lastPos).magnitude / Mathf.Max(dt, 0.001f);
            float yawDelta = Mathf.DeltaAngle(tv.lastYaw, tv.root.eulerAngles.y) / Mathf.Max(dt, 0.001f);
            tv.lastPos = curPos; tv.lastYaw = tv.root.eulerAngles.y; tv.speed = spd;
            for (int w = 0; w < tv.wheels.Count; w++) if (tv.wheels[w] != null) tv.wheels[w].Rotate(Vector3.right, spd * dt * 165f, Space.Self);
            Material tailM = spd < 0.8f ? mBrakeBright : mTaillight;
            for (int b = 0; b < tv.brakeRends.Count; b++) if (tv.brakeRends[b] != null) tv.brakeRends[b].sharedMaterial = tailM;
            if (tv.hasSiren) { bool f = ((int)(t * 7f) % 2 == 0); if (tv.sirenRed != null) tv.sirenRed.gameObject.SetActive(f); if (tv.sirenBlue != null) tv.sirenBlue.gameObject.SetActive(!f); }
            if (spd > 0.8f && playerTf != null) { float dist = Vector3.Distance(pPos, curPos); if (tv.isBike) { if (dist < minBike) minBike = dist; } else { if (dist < minCar) minCar = dist; } }
            if (tv.isBike && tv.visualShell != null) { float wantLean = Mathf.Clamp(-yawDelta * 0.22f, -16f, 16f); tv.leanAngle = Mathf.Lerp(tv.leanAngle, wantLean, dt * 8f); Vector3 e = tv.visualShell.localEulerAngles; tv.visualShell.localRotation = Quaternion.Euler(0f, e.y, tv.leanAngle); bool ridingThis = playerTf != null && playerTf.gameObject.activeInHierarchy && (pPos - curPos).sqrMagnitude < 2.25f && (spd > 1.2f || !tv.isParked); if (ridingThis) playerOnBike = true; if (tv.riderRoot != null) tv.riderRoot.gameObject.SetActive(!tv.isParked && !ridingThis); }
        }
        if (playerHelmet != null) playerHelmet.gameObject.SetActive(playerOnBike);
        if (kb != null)
        {
            if (rideMode != RideMode.None && activeDesi != null) { if ((rideMode == RideMode.Passenger && kb.gKey.wasPressedThisFrame) || (rideMode == RideMode.Driver && kb.fKey.wasPressedThisFrame)) ExitDesi(); else if (kb.hKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { if (activeDesi.kind == VehKind.Rickshaw) BellEventCounter++; else HornEventCounter++; } }
            else { RoadAgent near = FindNearestDesi(4.2f); if (near != null) { if (kb.gKey.wasPressedThisFrame) EnterDesi(near, RideMode.Passenger); else if (kb.fKey.wasPressedThisFrame) EnterDesi(near, RideMode.Driver); } }
        }
        bool hzBlink = ((int)(t * 3.5f) % 2 == 0);
        for (int i = 0; i < roadAgents.Count; i++)
        {
            var a = roadAgents[i]; if (a.root == null) continue;
            if (a.crashCooldown > 0f) a.crashCooldown -= dt;
            if (a.turnCooldown > 0f) a.turnCooldown -= dt;
            if (a.statusTimer > 0f) a.statusTimer -= dt;
            if (a.impactVel.sqrMagnitude > 0.05f) { Vector3 np = a.root.position + a.impactVel * dt; if (!IsBuildingOrWallAt(np, 1.1f)) { np.y = SampleGroundY(np, a.root.position.y); a.root.position = np; } a.impactVel = Vector3.MoveTowards(a.impactVel, Vector3.zero, dt * 16f); }
            if (Mathf.Abs(a.impactSpin) > 2f) { a.root.Rotate(0f, a.impactSpin * dt, 0f); a.impactSpin = Mathf.MoveTowards(a.impactSpin, 0f, dt * 260f); }
            if (a.damaged)
            {
                a.damageTimer -= dt;
                for (int h = 0; h < a.hazardRends.Count; h++) if (a.hazardRends[h] != null) a.hazardRends[h].sharedMaterial = hzBlink ? mHazardOn : mSigOff;
                if (emitSmokeNow) { GameObject sm = MakePrim("Smoke", worldRoot, PrimitiveType.Sphere, a.root.position + Vector3.up * 1.15f + a.root.forward * 1.2f, Vector3.one * 0.45f, Quaternion.identity, mSmokeMat); fxList.Add(new FxParticle { tf = sm.transform, vel = new Vector3(Random.Range(-0.4f, 0.4f), 1.6f, Random.Range(-0.4f, 0.4f)), age = 0f, life = 1.9f, gravity = 0f, grow = 0.65f }); }
                if (a.damageTimer <= 0f && crashedAgent != a) { a.damaged = false; a.speed = (a.kind == VehKind.Rickshaw) ? 4.6f : 10.6f; a.curSpeed = a.speed; for (int h = 0; h < a.hazardRends.Count; h++) if (a.hazardRends[h] != null) a.hazardRends[h].sharedMaterial = mSigOff; }
                continue;
            }
            float moveSpd = 0f;
            if (a.playerControlled)
            {
                float vIn = (kb != null && (kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f) - (kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f);
                float hIn = (kb != null && (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f) - (kb != null && (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f);
                float accel = a.kind == VehKind.CNG ? 14f : 8f;
                if (Mathf.Abs(vIn) > 0.05f) driveSpeed = Mathf.Clamp(driveSpeed + vIn * accel * dt, -3.5f, a.maxSpeed); else driveSpeed = Mathf.MoveTowards(driveSpeed, 0f, 9f * dt);
                if (kb != null && kb.spaceKey.isPressed) driveSpeed = Mathf.MoveTowards(driveSpeed, 0f, 20f * dt);
                if (Mathf.Abs(driveSpeed) > 0.2f) a.root.Rotate(0f, hIn * 82f * dt * Mathf.Sign(driveSpeed), 0f);
                Vector3 nextP = a.root.position + a.root.forward * (driveSpeed * dt);
                if (!IsBuildingOrWallAt(nextP, 1.0f)) { nextP.y = SampleGroundY(nextP, a.root.position.y); a.root.position = nextP; } else driveSpeed = 0f;
                moveSpd = driveSpeed; PlayerDesiSpeed = driveSpeed;
            }
            else if (!a.parked)
            {
                if (a.bellTimer > 0f) a.bellTimer -= dt;
                Vector3 fwd = (a.axis == 0) ? new Vector3(0f, 0f, a.dir) : new Vector3(a.dir, 0f, 0f);
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                a.yieldingSiren = IsSirenNear(a.root.position, 26f);
                bool redStop = ShouldStopForRedLight(a, fwd);
                bool obsBlocked, canOver; CheckSmartObstacleAhead(a, fwd, out obsBlocked, out canOver);
                if (a.yieldingSiren) { a.targetLaneOffset = 1.65f; a.overtaking = false; a.aiStatus = "Pulling over for Siren!"; a.statusTimer = 1.4f; }
                else if (a.overtaking) { a.overtakeTimer -= dt; if (a.overtakeTimer <= 0f) { a.overtaking = false; a.targetLaneOffset = 0f; } }
                else if (obsBlocked && canOver && !redStop && IsOvertakeLaneClear(a, fwd, right)) { a.overtaking = true; a.overtakeTimer = 2.8f; a.targetLaneOffset = -2.15f; obsBlocked = false; a.aiStatus = "Overtaking slow traffic"; a.statusTimer = 2.4f; }
                else a.targetLaneOffset = 0f;
                a.laneOffset = Mathf.MoveTowards(a.laneOffset, a.targetLaneOffset, dt * 3.2f);
                bool stop = redStop || (obsBlocked && !a.overtaking) || a.yieldingSiren;
                float wantSpd = stop ? 0f : (a.overtaking ? a.speed * 1.28f : a.speed);
                a.curSpeed = Mathf.MoveTowards(a.curSpeed, wantSpd, dt * (stop ? 16f : 7f));
                Vector3 nextP = a.root.position + fwd * (a.curSpeed * dt);
                if (a.axis == 0) nextP.x = Mathf.Lerp(nextP.x, nsRoads[a.roadIdx] + a.dir * (2.6f + a.laneOffset), dt * 5f);
                else nextP.z = Mathf.Lerp(nextP.z, ewRoads[a.roadIdx] - a.dir * (2.6f + a.laneOffset), dt * 5f);
                if (IsBuildingOrWallAt(nextP + fwd * 1.6f, 1.1f) || Mathf.Abs(nextP.x) > 118f || Mathf.Abs(nextP.z) > 118f) { a.dir = -a.dir; a.overtaking = false; a.laneOffset = 0f; if (a.axis == 0) a.root.position = new Vector3(nsRoads[a.roadIdx] + a.dir * 2.6f, a.root.position.y, Mathf.Clamp(a.root.position.z, -115f, 115f)); else a.root.position = new Vector3(Mathf.Clamp(a.root.position.x, -115f, 115f), a.root.position.y, ewRoads[a.roadIdx] - a.dir * 2.6f); }
                else { nextP.y = SampleGroundY(nextP, a.root.position.y); a.root.position = nextP; TrySmartIntersectionTurn(a); }
                Vector3 aimDir = (a.axis == 0) ? new Vector3(0f, 0f, a.dir) : new Vector3(a.dir, 0f, 0f);
                a.root.rotation = Quaternion.Slerp(a.root.rotation, Quaternion.LookRotation(aimDir, Vector3.up), dt * 7f);
                moveSpd = a.curSpeed;
                for (int b = 0; b < a.brakeRends.Count; b++) if (a.brakeRends[b] != null) a.brakeRends[b].sharedMaterial = stop ? mBrakeBright : mTaillight;
                if (a.hazardRends.Count >= 2) { a.hazardRends[0].sharedMaterial = ((a.overtaking || a.yieldingSiren) && hzBlink) ? mHazardOn : mSigOff; a.hazardRends[1].sharedMaterial = (a.yieldingSiren && hzBlink) ? mHazardOn : mSigOff; }
                if (a.kind == VehKind.Rickshaw && moveSpd > 1f && (a.root.position - pPos).sqrMagnitude < 49f && a.bellTimer <= 0f) { BellEventCounter++; a.bellTimer = 7f; }
            }
            for (int w = 0; w < a.wheels.Count; w++) if (a.wheels[w] != null) a.wheels[w].Rotate(Vector3.right, moveSpd * dt * 155f, Space.Self);
            if (a.kind == VehKind.Rickshaw && Mathf.Abs(moveSpd) > 0.2f && a.lLeg != null && a.rLeg != null) { float cyc = Mathf.Sin(t * 9.5f + a.phase) * 32f; a.lLeg.localRotation = Quaternion.Euler(cyc, 0f, 0f); a.rLeg.localRotation = Quaternion.Euler(-cyc, 0f, 0f); }
            if (Mathf.Abs(moveSpd) > 0.7f && playerTf != null) { float d = Vector3.Distance(pPos, a.root.position); if (a.kind == VehKind.CNG) { if (d < minCng) minCng = d; } else if (a.kind == VehKind.Rickshaw) { if (d < minRick) minRick = d; } else if (a.kind == VehKind.Bike) { if (d < minBike) minBike = d; } else { if (d < minCar) minCar = d; } }
        }
        ResolveAllSolidCollisions(dt);
        NearestMovingCarDist = minCar; NearestMovingBikeDist = minBike; NearestMovingCngDist = minCng; NearestMovingRickDist = minRick;
    }
    private void LateUpdate()
    {
        if (mainCam == null && Camera.main != null) { mainCam = Camera.main; camTf = mainCam.transform; }
        if (rideMode != RideMode.None && activeDesi != null && playerTf != null)
        {
            Transform seat = (rideMode == RideMode.Passenger) ? activeDesi.passengerSeat : activeDesi.driverSeat;
            if (seat != null) { playerTf.position = seat.position; playerTf.rotation = seat.rotation; }
            if (camTf != null) { Vector3 wantCam = activeDesi.root.position - activeDesi.root.forward * 5.8f + Vector3.up * 2.8f; camTf.position = Vector3.Lerp(camTf.position, wantCam, Time.deltaTime * 6f); camTf.LookAt(activeDesi.root.position + Vector3.up * 1.15f); }
        }
        if (shakeTimer > 0f && camTf != null) { shakeTimer -= Time.deltaTime; camTf.position += Random.insideUnitSphere * (shakeMag * Mathf.Clamp01(shakeTimer * 3f)); }
    }
    private void DrawSmartBubble(Vector3 worldPos, string text, ref int drawn)
    {
        if (drawn >= 5 || mainCam == null || string.IsNullOrEmpty(text)) return;
        Vector3 sp = mainCam.WorldToScreenPoint(worldPos);
        if (sp.z < 1.2f || sp.z > 22f) return;
        float x = sp.x; float y = Screen.height - sp.y;
        if (x < 60f || x > Screen.width - 60f || y < 55f || y > Screen.height - 80f) return;
        float bw = Mathf.Clamp(text.Length * 7.6f + 22f, 95f, 230f);
        Rect r = new Rect(x - bw * 0.5f, y - 24f, bw, 22f);
        GUI.Box(r, GUIContent.none, tagBoxStyle); GUI.Label(r, text, tagTextStyle); drawn++;
    }
    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
        if (promptBoxStyle == null) { int fs = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.021f), 12, 18); promptBoxStyle = new GUIStyle(GUI.skin.box) { normal = { background = promptBgTex } }; promptTextStyle = new GUIStyle(GUI.skin.label) { fontSize = fs, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.98f, 0.96f, 0.80f, 1f) } }; alertBoxStyle = new GUIStyle(GUI.skin.box) { normal = { background = alertBgTex } }; alertTextStyle = new GUIStyle(GUI.skin.label) { fontSize = fs, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } }; wantedStyle = new GUIStyle(GUI.skin.label) { fontSize = fs + 4, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1f, 0.82f, 0.12f, 1f) } }; tagBoxStyle = new GUIStyle(GUI.skin.box) { normal = { background = tagBgTex } }; tagTextStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(11, fs - 3), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.84f, 0.96f, 1.0f, 1f) } }; }
        if (showSmartTags && mainCam != null)
        {
            int drawn = 0;
            for (int i = 0; i < pedestrians.Count; i++) { var p = pedestrians[i]; if (p.root != null && p.bubbleTimer > 0f) DrawSmartBubble(p.root.position + Vector3.up * 2.05f, p.bubbleText, ref drawn); }
            for (int i = 0; i < roadAgents.Count; i++) { var a = roadAgents[i]; if (a.root != null && a.statusTimer > 0f) DrawSmartBubble(a.root.position + Vector3.up * 2.35f, a.aiStatus, ref drawn); }
        }
        if (wantedStars > 0) { string st = new string((char)9733, wantedStars) + " POLICE CHASE  [P] Pay Fine"; GUI.Label(new Rect(Screen.width - 330f, 16f, 310f, 34f), st, wantedStyle); }
        if (bannerTimer > 0f && !string.IsNullOrEmpty(bannerText)) { float bw = Mathf.Min(Screen.width * 0.78f, 700f); Rect br = new Rect((Screen.width - bw) * 0.5f, 16f, bw, 36f); GUI.Box(br, GUIContent.none, alertBoxStyle); GUI.Label(br, bannerText, alertTextStyle); }
        string msg = "";
        if (rideMode == RideMode.Passenger && activeDesi != null) msg = "[G] Exit " + activeDesi.kind + "   |   [H] Bell/Horn   |   [K] Crash Test   |   [I] AI Tags";
        else if (rideMode == RideMode.Driver && activeDesi != null) msg = "[F] Exit " + activeDesi.kind + "   |   WASD: Drive   |   [I] AI Tags   |   [P] Pay Police Fine";
        else { RoadAgent near = FindNearestDesi(4.2f); if (near != null) msg = "[G] Sit in " + near.kind + "   |   [F] Drive " + near.kind + "   |   [K] Live Accident   |   [I] AI Tags"; }
        if (string.IsNullOrEmpty(msg)) return;
        float w = Mathf.Min(Screen.width * 0.78f, 640f); float h = Mathf.Max(30f, Screen.height * 0.046f);
        Rect r = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 54f, w, h);
        GUI.Box(r, GUIContent.none, promptBoxStyle); GUI.Label(r, msg, promptTextStyle);
    }
    private void OnDestroy() { if (rideMode != RideMode.None) ExitDesi(); if (promptBgTex != null) Destroy(promptBgTex); if (alertBgTex != null) Destroy(alertBgTex); if (tagBgTex != null) Destroy(tagBgTex); }
}

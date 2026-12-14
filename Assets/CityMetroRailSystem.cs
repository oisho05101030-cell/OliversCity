using UnityEngine;
using UnityEngine.InputSystem;

public class CityMetroRailSystem : MonoBehaviour
{
    private Transform train;
    private Transform player;
    private CharacterController playerCC;
    private OliverController playerController;
    private CityCameraFollow cameraFollow;
    private AudioSource metroAudio;
    private AudioClip metroHum;
    private bool riding;
    private bool movingRight = true;
    private float trainX = -132f;
    private float stopTimer = 5f;
    private float soundPhase;
    private GUIStyle gui;

    private const float TrackZ = 0f;
    private const float TrackY = 8f;
    private const float TrainSpeed = 15f;

    private void Start()
    {
        if (GameObject.Find("MetroRailWorld") != null) return;
        BuildMetro();
        GameObject p = GameObject.Find("Oliver");
        if (p != null)
        {
            player = p.transform;
            playerCC = p.GetComponent<CharacterController>();
            playerController = p.GetComponent<OliverController>();
        }
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (cam != null) cameraFollow = cam.GetComponent<CityCameraFollow>();
        metroAudio = gameObject.AddComponent<AudioSource>();
        metroAudio.spatialBlend = 0f;
        metroAudio.loop = true;
        metroAudio.volume = 0f;
        metroHum = MakeMetroHum();
        metroAudio.clip = metroHum;
        metroAudio.Play();
    }

    private void BuildMetro()
    {
        GameObject world = new GameObject("MetroRailWorld");
        world.transform.SetParent(transform, false);
        Material concrete = Mat(new Color(0.48f, 0.52f, 0.57f));
        Material rail = Mat(new Color(0.16f, 0.18f, 0.21f), 0.8f);
        Material steel = Mat(new Color(0.72f, 0.77f, 0.82f), 0.85f);
        Material blue = Mat(new Color(0.04f, 0.28f, 0.62f), 0.65f);
        Material glass = Mat(new Color(0.12f, 0.65f, 0.86f), 0.9f);
        Material yellow = Mat(new Color(1f, 0.78f, 0.08f), 0.4f);
        Material dark = Mat(new Color(0.08f, 0.10f, 0.14f));
        Box(world.transform, "ElevatedMetroGuideway", new Vector3(0, 6.9f, TrackZ), new Vector3(310, 0.8f, 5.2f), concrete);
        for (int x = -150; x <= 150; x += 10)
        {
            Box(world.transform, "RailSleeper", new Vector3(x, 7.42f, TrackZ), new Vector3(0.55f, 0.18f, 3.4f), dark);
        }
        Box(world.transform, "RailLeft", new Vector3(0, 7.62f, -1.15f), new Vector3(310, 0.22f, 0.18f), rail);
        Box(world.transform, "RailRight", new Vector3(0, 7.62f, 1.15f), new Vector3(310, 0.22f, 0.18f), rail);

        for (int x = -140; x <= 140; x += 20)
        {
            Box(world.transform, "Pillar", new Vector3(x, 3.35f, TrackZ), new Vector3(1.15f, 6.7f, 1.15f), concrete);
            Box(world.transform, "PillarFoot", new Vector3(x, 0.18f, TrackZ), new Vector3(2.4f, 0.36f, 2.4f), steel);
        }

        BuildStation(world.transform, "WEST STATION", -132f, blue, glass, yellow, concrete);
        BuildStation(world.transform, "CENTRAL STATION", 0f, blue, glass, yellow, concrete);
        BuildStation(world.transform, "EAST STATION", 132f, blue, glass, yellow, concrete);
        BuildTrain(world.transform, blue, glass, steel, dark, yellow);
    }

    private void BuildStation(Transform p, string title, float x, Material blue, Material glass, Material yellow, Material concrete)
    {
        Box(p, title + "_Platform", new Vector3(x, 6.25f, 5.8f), new Vector3(38, 0.55f, 12f), concrete);
        Box(p, title + "_Roof", new Vector3(x, 11.1f, 5.8f), new Vector3(39, 0.45f, 12.8f), blue);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(p, title + "_GlassWall", new Vector3(x, 8.35f, 10.9f * side), new Vector3(36, 3.7f, 0.22f), glass);
            Box(p, title + "_Bench", new Vector3(x + side * 10f, 6.95f, 7.5f), new Vector3(5f, 0.45f, 1.1f), blue);
        }
        Box(p, title + "_SafetyLine", new Vector3(x, 6.56f, 1.5f), new Vector3(35, 0.04f, 0.22f), yellow);
        Box(p, title + "_Sign", new Vector3(x, 10.1f, 5.8f), new Vector3(13, 1.1f, 0.25f), yellow);
        for (int i = -1; i <= 1; i += 2)
        {
            Box(p, title + "_Stair", new Vector3(x + i * 15f, 3.2f, 7f), new Vector3(4f, 6.4f, 3f), concrete);
        }
    }

    private void BuildTrain(Transform p, Material blue, Material glass, Material steel, Material dark, Material yellow)
    {
        GameObject t = new GameObject("OliverCityMetroTrain");
        t.transform.SetParent(p, false);
        t.transform.position = new Vector3(trainX, TrackY + 1.45f, TrackZ);
        train = t.transform;
        for (int car = 0; car < 3; car++)
        {
            float cx = (car - 1) * 9.2f;
            Box(train, "CarBody", new Vector3(cx, 0, 0), new Vector3(8.8f, 2.8f, 3.4f), blue);
            Box(train, "CarRoof", new Vector3(cx, 1.48f, 0), new Vector3(8.5f, 0.18f, 3.2f), steel);
            Box(train, "WindowBand", new Vector3(cx, 0.55f, 1.73f), new Vector3(7.2f, 1.05f, 0.12f), glass);
            Box(train, "WindowBandBack", new Vector3(cx, 0.55f, -1.73f), new Vector3(7.2f, 1.05f, 0.12f), glass);
            Box(train, "Door", new Vector3(cx, -0.05f, 1.81f), new Vector3(1.25f, 2.25f, 0.08f), yellow);
            for (int w = -1; w <= 1; w += 2)
                Box(train, "Wheel", new Vector3(cx + w * 2.8f, -1.52f, 0), new Vector3(0.75f, 0.42f, 3.1f), dark);
        }
        Box(train, "FrontNose", new Vector3(14.1f, 0, 0), new Vector3(1.2f, 2.8f, 3.35f), steel);
        Box(train, "FrontLight", new Vector3(14.75f, -0.45f, 0), new Vector3(0.12f, 0.38f, 1.4f), yellow);
    }

    private void Update()
    {
        if (train == null) return;
        if (!riding)
        {
            if (stopTimer > 0f) stopTimer -= Time.deltaTime;
            else
            {
                trainX += (movingRight ? 1f : -1f) * TrainSpeed * Time.deltaTime;
                if (movingRight && trainX >= 0f) { trainX = 0f; stopTimer = 5f; }
                else if (!movingRight && trainX <= 0f) { trainX = 0f; stopTimer = 5f; }
                if (trainX >= 132f) { trainX = 132f; movingRight = false; stopTimer = 5f; }
                if (trainX <= -132f) { trainX = -132f; movingRight = true; stopTimer = 5f; }
            }
        }
        train.position = new Vector3(trainX, TrackY + 1.45f, TrackZ);
        metroAudio.volume = Mathf.Lerp(metroAudio.volume, riding || stopTimer <= 0f ? 0.28f : 0.08f, Time.deltaTime * 2f);

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (riding) ExitTrain();
            else TryBoard();
        }
        if (riding && player != null)
        {
            player.position = train.position + train.right * -1.8f + Vector3.up * 0.1f;
            player.rotation = train.rotation;
        }
    }

    private void TryBoard()
    {
        if (player == null || stopTimer <= 0f || Mathf.Abs(player.position.x - trainX) > 22f) return;
        if (Mathf.Abs(player.position.z - TrackZ) > 18f || Mathf.Abs(player.position.y - 6.5f) > 9f) return;
        riding = true;
        if (playerCC != null) playerCC.enabled = false;
        if (playerController != null) playerController.enabled = false;
        player.position = train.position + Vector3.left * 1.8f;
        if (cameraFollow != null) cameraFollow.SetTarget(train, new Vector3(0, 5f, -12f));
    }

    private void ExitTrain()
    {
        riding = false;
        player.position = new Vector3(trainX, 7.2f, 8f);
        if (playerController != null) playerController.enabled = true;
        if (playerCC != null) playerCC.enabled = true;
        Physics.SyncTransforms();
        if (cameraFollow != null) cameraFollow.SetTarget(player, new Vector3(0, 2.2f, -4.8f));
    }

    private void OnGUI()
    {
        if (gui == null) gui = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        if (riding) GUI.Box(new Rect(Screen.width / 2 - 160, Screen.height - 72, 320, 42), "METRO TRAIN  |  [E] EXIT", gui);
        else if (stopTimer > 0f && player != null && Mathf.Abs(player.position.x - trainX) < 22f && Mathf.Abs(player.position.z) < 18f)
            GUI.Box(new Rect(Screen.width / 2 - 190, Screen.height - 72, 380, 42), "METRO STOPPED  |  [E] BOARD TRAIN", gui);
    }

    private AudioClip MakeMetroHum()
    {
        int rate = 22050, count = rate * 2;
        float[] data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            data[i] = (Mathf.Sin(t * 2f * Mathf.PI * 72f) * 0.035f + Mathf.Sin(t * 2f * Mathf.PI * 144f) * 0.012f);
        }
        AudioClip clip = AudioClip.Create("MetroElectricMotor", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private GameObject Box(Transform p, string n, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    private Material Mat(Color c, float smooth = 0.35f)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s); m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        return m;
    }
}

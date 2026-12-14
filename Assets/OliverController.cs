using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(CharacterController))]
public class OliverController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 6.2f;
    [SerializeField] private float sprintSpeed = 11.8f;
    [SerializeField] private float swimSpeed = 3.0f;
    [SerializeField] private float fastSwimSpeed = 10.8f;
    [SerializeField] private float jumpHeight = 1.25f;
    [SerializeField] private float gravity = -28f;
    public static readonly Vector3 SafeSpawn = new Vector3(22f, 0.05f, 10f);
    private CharacterController controller;
    private OliverHumanCharacter humanVisual;
    private Animator realAnimator;
    private Transform camTransform;
    private float verticalVelocity, groundedGrace, splashTimer, animSpeed, animMotionRate = 1f, oxygen = 100f, divePitch;
    private Vector2 touchStart;
    private bool touchingMove, isSwimming, isDiving, isJumping;
    private GUIStyle hintSt, o2BgSt, o2FillSt;
    public bool IsSwimming => isSwimming;
    private void Awake() { gameObject.isStatic = false; transform.SetParent(null, true); transform.localScale = Vector3.one; controller = GetComponent<CharacterController>(); humanVisual = GetComponent<OliverHumanCharacter>(); ConfigureController(); DisableConflicts(); DetectRealModel(); }
    private void Start()
    {
        Time.timeScale = 1f; ConfigureController(); DisableConflicts(); DetectRealModel();
        controller.enabled = false; Physics.SyncTransforms(); float sy = 0.05f;
        if (Physics.Raycast(new Vector3(SafeSpawn.x, 30f, SafeSpawn.z), Vector3.down, out RaycastHit gh, 45f, ~0, QueryTriggerInteraction.Ignore)) sy = gh.point.y;
        SafeTeleport(new Vector3(SafeSpawn.x, sy, SafeSpawn.z)); RefreshCamera();
    }
    private void DetectRealModel()
    {
        realAnimator = GetComponentInChildren<Animator>(true);
        if (realAnimator != null) { realAnimator.applyRootMotion = false; Transform rig = transform.Find("HumanRig"); if (rig != null) rig.gameObject.SetActive(false); }
    }
    private void ConfigureController() { if (controller == null) return; controller.center = new Vector3(0f, 0.90f, 0f); controller.height = 1.80f; controller.radius = 0.32f; controller.stepOffset = 0.45f; controller.slopeLimit = 50f; controller.skinWidth = 0.08f; controller.minMoveDistance = 0f; }
    private void DisableConflicts()
    {
        foreach (var v in FindObjectsByType<VehicleEnterExit>(FindObjectsSortMode.None)) v.enabled = false;
        foreach (var mb in GetComponents<MonoBehaviour>()) { if (mb == null || mb == this || mb is OliverHumanCharacter) continue; mb.enabled = false; }
        var rb = GetComponent<Rigidbody>(); if (rb != null) { rb.isKinematic = true; Destroy(rb); }
        foreach (var col in GetComponentsInChildren<Collider>(true)) { if (col != controller) { col.enabled = false; Destroy(col); } }
    }
    private void RefreshCamera() { Camera mc = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>(); if (mc != null) { camTransform = mc.transform; CityCameraFollow cf = mc.GetComponent<CityCameraFollow>(); if (cf != null) cf.SetTarget(transform, new Vector3(0f, 2.2f, -4.8f)); } }
    public void SafeTeleport(Vector3 pos) { if (controller != null) controller.enabled = false; transform.position = pos; transform.rotation = Quaternion.identity; Physics.SyncTransforms(); if (controller != null) controller.enabled = true; verticalVelocity = 0f; isJumping = false; isDiving = false; }
    private void Update()
    {
        if (Time.timeScale == 0f) Time.timeScale = 1f;
        if (controller == null || !controller.enabled) return;
        if (realAnimator == null) DetectRealModel();
        if (camTransform == null) { Camera mc = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>(); if (mc != null) camTransform = mc.transform; }
        if (transform.position.y < -8f) { SafeTeleport(SafeSpawn); return; }
        float groundY = -2.2f;
        RaycastHit[] groundHits = Physics.RaycastAll(new Vector3(transform.position.x, transform.position.y + 2.5f, transform.position.z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(groundHits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in groundHits) { if (hit.collider == controller || hit.collider.name.StartsWith("WaterRipple")) continue; groundY = hit.point.y; break; }
        float waterY = RealisticOceanWaterUpgrade.GetWaterSurfaceY(transform.position);
        float waterDepth = waterY - groundY;
        bool wantSwim = isSwimming ? (waterDepth > 0.82f) : (waterDepth >= 1.05f && transform.position.y <= waterY - 0.55f);
        if (wantSwim != isSwimming)
        {
            isSwimming = wantSwim;
            if (!isSwimming) { isDiving = false; if (realAnimator != null) { realAnimator.speed = 1f; realAnimator.transform.localRotation = Quaternion.identity; } }
            verticalVelocity = 0f;
            if (humanVisual != null) humanVisual.SetSwimmingState(isSwimming);
            CityAudioEngine.PlaySplash();
        }
        if (controller.isGrounded && !isSwimming) { groundedGrace = 0.16f; if (verticalVelocity < 0f) { verticalVelocity = -2f; isJumping = false; } }
        else groundedGrace -= Time.deltaTime;
        Vector2 moveInput = Vector2.zero; bool sprint = false; bool jumpPressed = false; bool spaceHeld = false; bool diveHeld = false; bool diveJustPressed = false;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1f;
            if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed) sprint = true;
            if (Keyboard.current.spaceKey.wasPressedThisFrame) jumpPressed = true;
            if (Keyboard.current.spaceKey.isPressed) spaceHeld = true;
            if (Keyboard.current.eKey.isPressed || Keyboard.current.leftCtrlKey.isPressed) diveHeld = true;
            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.leftCtrlKey.wasPressedThisFrame) diveJustPressed = true;
        }
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.isPressed) diveHeld = true;
            if (Mouse.current.leftButton.wasPressedThisFrame) diveJustPressed = true;
        }
        if (Touchscreen.current != null)
        {
            foreach (var t in Touchscreen.current.touches) { if (!t.press.isPressed) continue; Vector2 p = t.position.ReadValue(); if (p.x < Screen.width * 0.45f) { if (t.press.wasPressedThisFrame) { touchStart = p; touchingMove = true; } if (touchingMove) moveInput += Vector2.ClampMagnitude((p - touchStart) / 85f, 1f); break; } }
            if (Touchscreen.current.touches.Count == 0) touchingMove = false;
        }
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        Vector3 fwd = Vector3.forward, right = Vector3.right;
        if (camTransform != null) { fwd = camTransform.forward; fwd.y = 0f; if (fwd.sqrMagnitude > 0.001f) fwd.Normalize(); else fwd = Vector3.forward; right = camTransform.right; right.y = 0f; if (right.sqrMagnitude > 0.001f) right.Normalize(); else right = Vector3.right; }
        Vector3 moveDir = fwd * moveInput.y + right * moveInput.x;
        if (moveDir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir, Vector3.up), 14f * Time.deltaTime);
        float curSpd = 0f; float targetMotion = 1f;
        if (isSwimming)
        {
            isJumping = false;
            bool fastSwim = spaceHeld || sprint;
            bool nextDiving = diveHeld && waterDepth > 1.25f;
            if (nextDiving && !isDiving && diveJustPressed) { verticalVelocity = -3.8f; CityAudioEngine.PlaySplash(); }
            isDiving = nextDiving;
            float surfaceY = waterY - 0.26f;
            if (isDiving)
            {
                oxygen = Mathf.Max(0f, oxygen - 9.5f * Time.deltaTime);
                float pitchSteer = (camTransform != null && moveInput.sqrMagnitude > 0.05f) ? camTransform.forward.y * 3.0f : 0f;
                float desiredVert = (transform.position.y > waterY - 1.15f) ? -3.2f : (-0.4f + pitchSteer);
                if (transform.position.y + desiredVert * Time.deltaTime < groundY + 0.35f) desiredVert = (groundY + 0.35f - transform.position.y) * 6f;
                if (transform.position.y > waterY - 0.95f && desiredVert > -1.4f) desiredVert = -2.2f;
                verticalVelocity = Mathf.Lerp(verticalVelocity, desiredVert, 10f * Time.deltaTime);
                divePitch = Mathf.Lerp(divePitch, 26f, 8f * Time.deltaTime);
            }
            else
            {
                oxygen = Mathf.Min(100f, oxygen + 25f * Time.deltaTime);
                float buoy = (surfaceY - transform.position.y) * 8.5f;
                verticalVelocity = Mathf.Lerp(verticalVelocity, buoy, 12f * Time.deltaTime);
                divePitch = Mathf.Lerp(divePitch, 0f, 10f * Time.deltaTime);
            }
            if (realAnimator != null) realAnimator.transform.localRotation = Quaternion.Euler(divePitch, 0f, 0f);
            float sSpd = fastSwim ? fastSwimSpeed : swimSpeed;
            if (isDiving && diveJustPressed && moveDir.sqrMagnitude < 0.05f) moveDir = transform.forward;
            curSpd = moveInput.magnitude * sSpd;
            targetMotion = moveInput.sqrMagnitude > 0.02f ? (fastSwim ? 1.72f : 0.78f) : 0.52f;
            controller.Move((moveDir * sSpd + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (moveDir.sqrMagnitude > 0.05f) { splashTimer -= Time.deltaTime; if (splashTimer <= 0f) { splashTimer = fastSwim ? 0.24f : 0.62f; if (!isDiving) CityAudioEngine.PlaySplash(); } }
        }
        else
        {
            isDiving = false; divePitch = 0f;
            oxygen = Mathf.Min(100f, oxygen + 30f * Time.deltaTime);
            float wadeFactor = waterDepth > 0.15f ? Mathf.Lerp(1f, 0.78f, Mathf.Clamp01(waterDepth / 1.05f)) : 1f;
            if (jumpPressed && groundedGrace > 0f) { verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); groundedGrace = 0f; isJumping = true; CityAudioEngine.PlayJump(); }
            verticalVelocity += gravity * Time.deltaTime;
            float spd = (sprint ? sprintSpeed : walkSpeed) * wadeFactor; curSpd = moveInput.magnitude * spd;
            controller.Move((moveDir * spd + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
        if (realAnimator != null && realAnimator.runtimeAnimatorController != null) { animSpeed = Mathf.Lerp(animSpeed, curSpd, 14f * Time.deltaTime); animMotionRate = Mathf.Lerp(animMotionRate, targetMotion, 10f * Time.deltaTime); realAnimator.speed = isSwimming ? animMotionRate : 1f; TrySetFloat("Speed", animSpeed); TrySetFloat("MotionSpeed", animMotionRate); TrySetBool("Grounded", controller.isGrounded || isSwimming); TrySetBool("Jump", isJumping && verticalVelocity > 0.2f); TrySetBool("Swimming", isSwimming); }
    }
    private void TrySetFloat(string n, float v) { foreach (var p in realAnimator.parameters) if (p.name == n && p.type == AnimatorControllerParameterType.Float) { realAnimator.SetFloat(n, v); return; } }
    private void TrySetBool(string n, bool v) { foreach (var p in realAnimator.parameters) if (p.name == n && p.type == AnimatorControllerParameterType.Bool) { realAnimator.SetBool(n, v); return; } }
    private void OnGUI()
    {
        if (CityMapAndNavigationSystem.IsMapOpen) return;
        if (hintSt == null) { hintSt = new GUIStyle(GUI.skin.box) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; hintSt.normal.textColor = new Color(0.92f, 0.96f, 1f); }
        GUI.Box(new Rect(Screen.width * 0.5f - 310, Screen.height - 34, 620, 24), "WASD: Move/Swim  |  Space+W: Fast Swim  |  L-Click (Water): Dive  |  F: Car  |  M: Map", hintSt);
        if (isDiving || oxygen < 99f)
        {
            if (o2BgSt == null) { o2BgSt = new GUIStyle(GUI.skin.box) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft }; o2BgSt.normal.textColor = Color.white; }
            if (o2FillSt == null) { o2FillSt = new GUIStyle(GUI.skin.box); }
            float bx = 22f; float by = Screen.height - 232f;
            GUI.Box(new Rect(bx, by, 172f, 20f), " O2 BREATH: " + Mathf.CeilToInt(oxygen) + "%", o2BgSt);
            Color prev = GUI.color; GUI.color = oxygen < 25f ? new Color(1f, 0.25f, 0.25f, 0.9f) : new Color(0.25f, 0.88f, 1f, 0.9f);
            GUI.Box(new Rect(bx + 2f, by + 16f, 168f * (oxygen / 100f), 3f), "", o2FillSt);
            GUI.color = prev;
        }
    }
}

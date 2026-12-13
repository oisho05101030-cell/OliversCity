using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(CharacterController))]
public class OliverController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 5.4f;
    [SerializeField] private float sprintSpeed = 10.8f;
    [SerializeField] private float swimSpeed = 4.8f;
    [SerializeField] private float fastSwimSpeed = 7.6f;
    [SerializeField] private float jumpHeight = 1.45f;
    [SerializeField] private float gravity = -22f;
    private CharacterController controller;
    private OliverHumanCharacter humanVisual;
    private Transform camTransform;
    private float verticalVelocity, groundedGrace, splashTimer;
    private Vector2 touchStart;
    private bool touchingMove, isSwimming;
    public bool IsSwimming => isSwimming;
    private void Awake() { controller = GetComponent<CharacterController>(); humanVisual = GetComponent<OliverHumanCharacter>(); }
    private void Start() { if (Camera.main != null) camTransform = Camera.main.transform; }
    private void Update()
    {
        if (controller == null || !controller.enabled) return;
        if (transform.position.y < -8f) { verticalVelocity = 0f; controller.enabled = false; transform.position = new Vector3(-75f, 1.5f, 0f); controller.enabled = true; return; }
        bool overDeepWater = false;
        if (Physics.Raycast(transform.position + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 8f)) overDeepWater = hit.point.y < -0.22f;
        bool wantSwim = overDeepWater && transform.position.y <= 0.65f;
        if (wantSwim != isSwimming) { isSwimming = wantSwim; if (humanVisual != null) humanVisual.SetSwimmingState(isSwimming); CityAudioEngine.PlaySplash(); }
        if (controller.isGrounded && !isSwimming) { groundedGrace = 0.14f; if (verticalVelocity < 0f) verticalVelocity = -2f; }
        else groundedGrace -= Time.deltaTime;
        Vector2 moveInput = Vector2.zero; bool sprint = false; bool jump = false;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1f;
            if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed) sprint = true;
            if (Keyboard.current.spaceKey.wasPressedThisFrame) jump = true;
        }
        if (Touchscreen.current != null)
        {
            foreach (var t in Touchscreen.current.touches) { if (!t.press.isPressed) continue; Vector2 p = t.position.ReadValue(); if (p.x < Screen.width * 0.45f) { if (t.press.wasPressedThisFrame) { touchStart = p; touchingMove = true; } if (touchingMove) moveInput += Vector2.ClampMagnitude((p - touchStart) / 85f, 1f); break; } }
            if (Touchscreen.current.touches.Count == 0) touchingMove = false;
        }
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        Vector3 fwd = Vector3.forward, right = Vector3.right;
        if (camTransform != null) { fwd = camTransform.forward; fwd.y = 0f; fwd.Normalize(); right = camTransform.right; right.y = 0f; right.Normalize(); }
        Vector3 moveDir = fwd * moveInput.y + right * moveInput.x;
        if (moveDir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir, Vector3.up), 14f * Time.deltaTime);
        if (isSwimming)
        {
            float targetY = 0.04f + Mathf.Sin(Time.time * 2.6f) * 0.04f;
            verticalVelocity = (targetY - transform.position.y) * 6f;
            if (jump) { verticalVelocity = 7.5f; isSwimming = false; if (humanVisual != null) humanVisual.SetSwimmingState(false); CityAudioEngine.PlaySplash(); }
            float spd = sprint ? fastSwimSpeed : swimSpeed;
            controller.Move((moveDir * spd + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (moveDir.sqrMagnitude > 0.05f) { splashTimer -= Time.deltaTime; if (splashTimer <= 0f) { splashTimer = sprint ? 0.38f : 0.55f; CityAudioEngine.PlaySplash(); } }
        }
        else
        {
            if (jump && groundedGrace > 0f) { verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); groundedGrace = 0f; CityAudioEngine.PlayJump(); }
            verticalVelocity += gravity * Time.deltaTime;
            float spd = sprint ? sprintSpeed : walkSpeed;
            controller.Move((moveDir * spd + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
    }
}

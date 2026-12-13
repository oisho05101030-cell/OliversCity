using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(CharacterController))]
public class OliverController : MonoBehaviour
{
    [Header("Movement & Swimming")]
    [SerializeField] private float walkSpeed = 5.4f;
    [SerializeField] private float sprintSpeed = 10.8f;
    [SerializeField] private float swimSpeed = 4.6f;
    [SerializeField] private float fastSwimSpeed = 7.4f;
    [SerializeField] private float jumpHeight = 1.45f;
    [SerializeField] private float gravity = -22f;
    [SerializeField] private float oceanStartX = 148f;
    [SerializeField] private float waterSurfaceY = 0.05f;
    private CharacterController controller;
    private OliverHumanCharacter humanVisual;
    private Transform camTransform;
    private float verticalVelocity, groundedGrace, stepTimer, splashTimer;
    private Vector2 touchStart;
    private bool touchingMove, isSwimming;
    public bool IsSwimming => isSwimming;
    public bool IsOnSand => transform.position.x > 134f && !isSwimming;
    private void Awake() { controller = GetComponent<CharacterController>(); humanVisual = GetComponent<OliverHumanCharacter>(); }
    private void Start() { if (Camera.main != null) camTransform = Camera.main.transform; }
    private void Update()
    {
        if (controller == null || !controller.enabled) return;
        if (transform.position.y < -8f) { verticalVelocity = 0f; controller.enabled = false; transform.position = new Vector3(0f, 1.5f, 0f); controller.enabled = true; return; }
        bool inWaterZone = transform.position.x > oceanStartX && transform.position.y <= waterSurfaceY + 0.55f;
        if (inWaterZone != isSwimming) { isSwimming = inWaterZone; if (humanVisual != null) humanVisual.SetSwimmingState(isSwimming); CityAudioEngine.PlaySplash(); }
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
            float targetY = waterSurfaceY + Mathf.Sin(Time.time * 2.8f) * 0.04f;
            verticalVelocity = (targetY - transform.position.y) * 6f;
            if (jump) { verticalVelocity = 7.5f; isSwimming = false; if (humanVisual != null) humanVisual.SetSwimmingState(false); CityAudioEngine.PlaySplash(); }
            float spd = sprint ? fastSwimSpeed : swimSpeed;
            controller.Move((moveDir * spd + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (moveDir.sqrMagnitude > 0.05f) { splashTimer -= Time.deltaTime; if (splashTimer <= 0f) { splashTimer = sprint ? 0.32f : 0.48f; CityAudioEngine.PlaySplash(); } }
        }
        else
        {
            if (jump && groundedGrace > 0f) { verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); groundedGrace = 0f; CityAudioEngine.PlayJump(); }
            verticalVelocity += gravity * Time.deltaTime;
            float spd = sprint ? sprintSpeed : walkSpeed;
            controller.Move((moveDir * spd + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (controller.isGrounded && moveDir.sqrMagnitude > 0.05f) { stepTimer -= Time.deltaTime; if (stepTimer <= 0f) { stepTimer = sprint ? 0.27f : 0.42f; CityAudioEngine.PlayFootstep(IsOnSand); } }
        }
    }
}

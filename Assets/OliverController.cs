using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(CharacterController))]
public class OliverController : MonoBehaviour
{
    [Header("Vice City Movement")]
    [SerializeField] private float walkSpeed = 5.2f;
    [SerializeField] private float sprintSpeed = 10.5f;
    [SerializeField] private float rotationSpeed = 14f;
    [SerializeField] private float jumpHeight = 1.45f;
    [SerializeField] private float gravity = -22f;
    [SerializeField] private float touchJoystickRadius = 85f;
    private CharacterController controller;
    private Transform camTransform;
    private float verticalVelocity;
    private float groundedGraceTimer;
    private Vector2 touchStartPos;
    private bool isTouchingMoveZone;
    private Vector3 spawnPosition;
    private void Awake() { controller = GetComponent<CharacterController>(); spawnPosition = new Vector3(transform.position.x, Mathf.Max(transform.position.y, 1.2f), transform.position.z); }
    private void Start() { if (Camera.main != null) camTransform = Camera.main.transform; }
    private void Update()
    {
        if (controller == null || !controller.enabled) return;
        if (transform.position.y < -5f) { verticalVelocity = 0f; controller.enabled = false; transform.position = spawnPosition; controller.enabled = true; return; }
        if (controller.isGrounded) { groundedGraceTimer = 0.14f; if (verticalVelocity < 0f) verticalVelocity = -2f; }
        else { groundedGraceTimer -= Time.deltaTime; }
        Vector2 moveInput = Vector2.zero; bool isSprinting = false; bool jumpPressed = false;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1f;
            if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed) isSprinting = true;
            if (Keyboard.current.spaceKey.wasPressedThisFrame) jumpPressed = true;
        }
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.press.isPressed) continue;
                Vector2 pos = touch.position.ReadValue();
                if (pos.x < Screen.width * 0.45f)
                {
                    if (touch.press.wasPressedThisFrame) { touchStartPos = pos; isTouchingMoveZone = true; }
                    if (isTouchingMoveZone) { Vector2 delta = pos - touchStartPos; moveInput += Vector2.ClampMagnitude(delta / touchJoystickRadius, 1f); }
                    break;
                }
            }
            if (Touchscreen.current.touches.Count == 0) isTouchingMoveZone = false;
        }
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        Vector3 forward = Vector3.forward; Vector3 right = Vector3.right;
        if (camTransform != null) { forward = camTransform.forward; forward.y = 0f; forward.Normalize(); right = camTransform.right; right.y = 0f; right.Normalize(); }
        Vector3 moveDir = forward * moveInput.y + right * moveInput.x;
        if (moveDir.sqrMagnitude > 0.001f) { Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up); transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime); }
        if (jumpPressed && groundedGraceTimer > 0f) { verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); groundedGraceTimer = 0f; }
        verticalVelocity += gravity * Time.deltaTime;
        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;
        controller.Move((moveDir * currentSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
    }
}

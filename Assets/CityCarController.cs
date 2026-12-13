using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(Rigidbody))]
public class CityCarController : MonoBehaviour
{
    [Header("Driving Settings")]
    [SerializeField] private float acceleration = 32f;
    [SerializeField] private float maxSpeed = 20f;
    [SerializeField] private float reverseSpeed = 10f;
    [SerializeField] private float turnSpeed = 120f;
    [SerializeField] private float brakeDeceleration = 40f;
    [Header("Mobile Touch Settings")]
    [SerializeField] private float touchJoystickRadius = 90f;
    private Rigidbody rb;
    private bool isDriven;
    private Vector2 moveInput;
    private bool isBraking;
    private Vector2 touchStartPos;
    private bool isTouchingDriveZone;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    public bool IsDriven => isDriven;
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearDamping = 0.2f;
        rb.angularDamping = 2f;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        spawnPosition = new Vector3(transform.position.x, Mathf.Max(transform.position.y, 1f), transform.position.z);
        spawnRotation = transform.rotation;
        Collider carCollider = GetComponent<Collider>();
        if (carCollider != null) { carCollider.material = new PhysicsMaterial("CarSlippery") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum }; }
    }
    public void SetDriverActive(bool active) { isDriven = active; if (!active) { moveInput = Vector2.zero; isBraking = true; } }
    private void Update() { if (!isDriven) return; ReadDrivingInput(); }
    private void FixedUpdate()
    {
        if (transform.position.y < -5f) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; transform.SetPositionAndRotation(spawnPosition, spawnRotation); return; }
        Vector3 currentHorizVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (!isDriven || isBraking) { Vector3 stoppedVel = Vector3.MoveTowards(currentHorizVel, Vector3.zero, brakeDeceleration * Time.fixedDeltaTime); rb.linearVelocity = new Vector3(stoppedVel.x, rb.linearVelocity.y, stoppedVel.z); return; }
        float targetSpeed = moveInput.y >= 0f ? moveInput.y * maxSpeed : moveInput.y * reverseSpeed;
        Vector3 desiredHorizVel = transform.forward * targetSpeed;
        float accelRate = Mathf.Abs(moveInput.y) > 0.05f ? acceleration : brakeDeceleration * 0.5f;
        Vector3 nextHorizVel = Vector3.MoveTowards(currentHorizVel, desiredHorizVel, accelRate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector3(nextHorizVel.x, rb.linearVelocity.y, nextHorizVel.z);
        if (nextHorizVel.magnitude > 0.4f && Mathf.Abs(moveInput.x) > 0.05f) { float directionSign = Vector3.Dot(nextHorizVel, transform.forward) >= 0f ? 1f : -1f; float turnAmount = moveInput.x * turnSpeed * directionSign * Time.fixedDeltaTime; rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turnAmount, 0f)); }
    }
    private void ReadDrivingInput()
    {
        Vector2 input = Vector2.zero; isBraking = false;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
            if (Keyboard.current.spaceKey.isPressed) isBraking = true;
        }
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.isPressed)
            {
                Vector2 touchPos = touch.position.ReadValue();
                if (touch.press.wasPressedThisFrame && touchPos.x < Screen.width * 0.5f) { touchStartPos = touchPos; isTouchingDriveZone = true; }
                if (isTouchingDriveZone) { Vector2 delta = touchPos - touchStartPos; input += Vector2.ClampMagnitude(delta / touchJoystickRadius, 1f); }
            }
            else { isTouchingDriveZone = false; }
        }
        moveInput = Vector2.ClampMagnitude(input, 1f);
    }
}

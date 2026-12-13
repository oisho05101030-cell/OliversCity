using UnityEngine;
using UnityEngine.InputSystem;
public class CityCameraFollow : MonoBehaviour
{
    [Header("Vice City Camera")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, -4.8f);
    [SerializeField] private float mouseSensitivity = 0.20f;
    [SerializeField] private float touchSensitivity = 0.28f;
    [SerializeField] private float minPitch = -15f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField] private float positionSmoothTime = 0.08f;
    private float yaw;
    private float pitch = 16f;
    private Vector3 currentVelocity;
    private bool initialized;
    private void Start() { if (target != null) { yaw = target.eulerAngles.y; initialized = true; } }
    private void LateUpdate()
    {
        if (target == null) return;
        if (!initialized) { yaw = target.eulerAngles.y; initialized = true; }
        HandleCursorLock();
        ReadLookInput();
        float distance = Mathf.Max(3.2f, Mathf.Abs(offset.z));
        float pivotHeight = Mathf.Clamp(offset.y * 0.55f, 1.2f, 2.8f);
        Quaternion camRot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivotPos = target.position + Vector3.up * pivotHeight;
        Vector3 desiredPos = pivotPos - (camRot * Vector3.forward * distance);
        if (desiredPos.y < 0.6f) desiredPos.y = 0.6f;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref currentVelocity, positionSmoothTime);
        transform.LookAt(pivotPos);
    }
    private void HandleCursorLock()
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) return;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
    private void ReadLookInput()
    {
        if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            Vector2 mPos = Mouse.current.position.ReadValue();
            bool insideGame = mPos.x >= 0f && mPos.x <= Screen.width && mPos.y >= 0f && mPos.y <= Screen.height;
            if (Cursor.lockState == CursorLockMode.Locked || insideGame) { yaw += delta.x * mouseSensitivity; pitch -= delta.y * mouseSensitivity; }
        }
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.press.isPressed) continue;
                Vector2 pos = touch.position.ReadValue();
                if (pos.x >= Screen.width * 0.45f) { Vector2 tDelta = touch.delta.ReadValue(); yaw += tDelta.x * touchSensitivity; pitch -= tDelta.y * touchSensitivity; break; }
            }
        }
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }
    public void SetTarget(Transform newTarget, Vector3 newOffset) { target = newTarget; offset = newOffset; if (target != null) yaw = target.eulerAngles.y; }
}

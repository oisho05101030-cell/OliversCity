using UnityEngine;
using UnityEngine.InputSystem;
public class CityCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, -4.8f);
    [SerializeField] private float mouseSensitivity = 0.28f;
    [SerializeField] private float smoothTime = 0.08f;
    private float yaw, pitch = 14f, zoomDist = 5.2f, targetHeight = 1.45f;
    private Vector3 smoothVel;
    private bool cursorLocked;
    public float CurrentYaw => yaw;
    private void Awake()
    {
        foreach (var mb in GetComponents<MonoBehaviour>())
        {
            if (mb == null || mb == this) continue;
            string ns = mb.GetType().Namespace;
            if (string.IsNullOrEmpty(ns) || (!ns.StartsWith("UnityEngine") && !ns.StartsWith("Unity."))) mb.enabled = false;
        }
    }
    private void Start() { if (target == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) target = o.transform; } SnapNow(); }
    public void SetTarget(Transform newTarget, Vector3 newOffset)
    {
        target = newTarget; offset = newOffset;
        zoomDist = Mathf.Clamp(new Vector2(newOffset.x, newOffset.z).magnitude, 3.2f, 10f);
        targetHeight = Mathf.Clamp(newOffset.y * 0.65f, 1.1f, 2.4f);
        if (target != null) yaw = target.eulerAngles.y;
        SnapNow();
    }
    public void SnapNow()
    {
        if (target == null) return;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * targetHeight;
        transform.position = focus - rot * Vector3.forward * zoomDist;
        transform.LookAt(focus); smoothVel = Vector3.zero;
    }
    private void SetCursorLock(bool locked) { cursorLocked = locked; Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !locked; }
    private void LateUpdate()
    {
        if (target == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) { target = o.transform; yaw = target.eulerAngles.y; SnapNow(); } return; }
        if (CityMapAndNavigationSystem.IsMapOpen)
        {
            if (cursorLocked || Cursor.lockState == CursorLockMode.Locked) SetCursorLock(false);
        }
        else
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) SetCursorLock(false);
            if (Mouse.current != null)
            {
                Vector2 mPos = Mouse.current.position.ReadValue();
                bool overHud = (mPos.x < 210f && mPos.y < 240f) || (mPos.x > Screen.width - 110f && mPos.y > Screen.height - 110f);
                if (!cursorLocked && !overHud && Mouse.current.leftButton.wasPressedThisFrame) SetCursorLock(true);
                bool allowRotate = cursorLocked || Cursor.lockState == CursorLockMode.Locked || Mouse.current.rightButton.isPressed || (Mouse.current.leftButton.isPressed && !overHud);
                if (allowRotate)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue();
                    yaw += delta.x * mouseSensitivity;
                    pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -12f, 65f);
                }
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) zoomDist = Mathf.Clamp(zoomDist - scroll * 0.004f, 3.0f, 11.0f);
            }
            if (Touchscreen.current != null)
            {
                foreach (var t in Touchscreen.current.touches) { if (!t.press.isPressed) continue; Vector2 p = t.position.ReadValue(); if (p.x >= Screen.width * 0.45f) { Vector2 d = t.delta.ReadValue(); yaw += d.x * 0.28f; pitch = Mathf.Clamp(pitch - d.y * 0.22f, -12f, 65f); break; } }
            }
        }
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * targetHeight;
        Vector3 desired = focus - rot * Vector3.forward * zoomDist;
        if (desired.y < 0.6f) desired.y = 0.6f;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref smoothVel, smoothTime);
        transform.LookAt(focus);
    }
}

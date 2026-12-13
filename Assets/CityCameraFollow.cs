using UnityEngine;
using UnityEngine.InputSystem;
public class CityCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, -4.8f);
    [SerializeField] private float smoothTime = 0.11f;
    private Vector3 velRef, lastTargetPos; private float orbitYaw, orbitPitch = 10f; private Camera cam;
    private void Start() { cam = GetComponent<Camera>(); if (target == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) target = o.transform; } if (target != null) lastTargetPos = target.position; }
    public void SetTarget(Transform newTarget, Vector3 newOffset) { target = newTarget; offset = newOffset; orbitYaw = 0f; if (target != null) lastTargetPos = target.position; }
    private void LateUpdate()
    {
        if (target == null) { GameObject o = GameObject.Find("Oliver"); if (o != null) target = o.transform; return; }
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 md = Mouse.current.delta.ReadValue();
            orbitYaw += md.x * 0.25f; orbitPitch = Mathf.Clamp(orbitPitch - md.y * 0.18f, -5f, 45f);
        }
        else { orbitYaw = Mathf.Lerp(orbitYaw, 0f, 3.2f * Time.deltaTime); orbitPitch = Mathf.Lerp(orbitPitch, 8f, 3.2f * Time.deltaTime); }
        Quaternion rot = Quaternion.Euler(orbitPitch, target.eulerAngles.y + orbitYaw, 0f);
        Vector3 desired = target.position + rot * offset;
        if (desired.y < 1.15f) desired.y = 1.15f;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velRef, smoothTime);
        Vector3 lookAt = target.position + Vector3.up * 1.25f;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAt - transform.position), 14f * Time.deltaTime);
        if (cam != null) { float spd = (target.position - lastTargetPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(60f, 74f, Mathf.InverseLerp(8f, 38f, spd)), 5f * Time.deltaTime); }
        lastTargetPos = target.position;
    }
}

using UnityEngine;
public class CityCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 6f, -8f);
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private float lookSmoothSpeed = 12f;
    private Vector3 currentVelocity;
    private Vector3 currentLookTarget;
    private bool hasInitializedLook;
    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);
        Vector3 desiredLook = target.position + Vector3.up * 1.2f;
        if (!hasInitializedLook) { currentLookTarget = desiredLook; hasInitializedLook = true; }
        else { float t = 1f - Mathf.Exp(-lookSmoothSpeed * Time.deltaTime); currentLookTarget = Vector3.Lerp(currentLookTarget, desiredLook, t); }
        transform.LookAt(currentLookTarget);
    }
    public void SetTarget(Transform newTarget, Vector3 newOffset) { target = newTarget; offset = newOffset; hasInitializedLook = false; }
}

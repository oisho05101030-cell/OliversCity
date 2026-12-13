using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(OliverController))]
[RequireComponent(typeof(CharacterController))]
public class VehicleEnterExit : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float enterRadius = 3.5f;
    [SerializeField] private CityCameraFollow cameraFollow;
    [SerializeField] private Button mobileActionButton;

    [Header("Camera Offsets")]
    [SerializeField] private Vector3 walkCameraOffset = new Vector3(0f, 6f, -8f);
    [SerializeField] private Vector3 driveCameraOffset = new Vector3(0f, 9f, -12f);

    private OliverController oliverController;
    private CharacterController characterController;
    private Renderer[] renderers;
    private CityCarController currentCar;

    private void Awake()
    {
        oliverController = GetComponent<OliverController>();
        characterController = GetComponent<CharacterController>();
        renderers = GetComponentsInChildren<Renderer>();

        if (mobileActionButton != null)
        {
            mobileActionButton.onClick.AddListener(ToggleVehicle);
        }
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
        {
            ToggleVehicle();
        }
    }

    public void ToggleVehicle()
    {
        if (currentCar == null)
        {
            TryEnterNearbyCar();
        }
        else
        {
            ExitCurrentCar();
        }
    }

    private void TryEnterNearbyCar()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, enterRadius);
        foreach (Collider hit in hits)
        {
            CityCarController car = hit.GetComponentInParent<CityCarController>();
            if (car != null && !car.IsDriven)
            {
                currentCar = car;
                oliverController.enabled = false;
                characterController.enabled = false;
                SetPlayerVisible(false);

                transform.SetParent(currentCar.transform);
                transform.localPosition = Vector3.zero;

                currentCar.SetDriverActive(true);
                if (cameraFollow != null)
                {
                    cameraFollow.SetTarget(currentCar.transform, driveCameraOffset);
                }
                break;
            }
        }
    }

    private void ExitCurrentCar()
    {
        if (currentCar == null) return;

        Vector3 exitPosition = currentCar.transform.position - currentCar.transform.right * 2.2f + Vector3.up * 0.5f;
        currentCar.SetDriverActive(false);

        transform.SetParent(null);
        transform.position = exitPosition;
        transform.rotation = Quaternion.Euler(0f, currentCar.transform.eulerAngles.y, 0f);

        SetPlayerVisible(true);
        characterController.enabled = true;
        oliverController.enabled = true;

        if (cameraFollow != null)
        {
            cameraFollow.SetTarget(transform, walkCameraOffset);
        }

        currentCar = null;
    }

    private void SetPlayerVisible(bool visible)
    {
        foreach (Renderer rend in renderers)
        {
            rend.enabled = visible;
        }
    }
}
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class OliverController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 9.5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -20f;

    [Header("Walk & Run Lean")]
    [SerializeField] private float walkLeanAngle = 6f;
    [SerializeField] private float runLeanAngle = 14f;

    [Header("Mobile Touch Settings")]
    [SerializeField] private float joystickRadius = 80f;

    private CharacterController controller;
    private float verticalVelocity;
    private Vector2 touchStartPos;
    private bool isTouchingMoveZone;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        Vector2 input = GetMovementInput();
        bool isRunning = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        Vector3 moveDirection = new Vector3(input.x, 0f, input.y);
        float targetLean = 0f;

        if (moveDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            float smoothY = Mathf.LerpAngle(transform.eulerAngles.y, targetRotation.eulerAngles.y, rotationSpeed * Time.deltaTime);
            targetLean = isRunning ? runLeanAngle : walkLeanAngle;
            float smoothX = Mathf.LerpAngle(transform.eulerAngles.x, targetLean, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(smoothX, smoothY, 0f);
        }
        else
        {
            float smoothX = Mathf.LerpAngle(transform.eulerAngles.x, 0f, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(smoothX, transform.eulerAngles.y, 0f);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        verticalVelocity += gravity * Time.deltaTime;

        float currentSpeed = isRunning ? runSpeed : walkSpeed;
        Vector3 finalVelocity = moveDirection * currentSpeed + Vector3.up * verticalVelocity;
        controller.Move(finalVelocity * Time.deltaTime);
    }

    private Vector2 GetMovementInput()
    {
        Vector2 move = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
        }

        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.isPressed)
            {
                Vector2 touchPos = touch.position.ReadValue();
                if (touch.press.wasPressedThisFrame && touchPos.x < Screen.width * 0.5f)
                {
                    touchStartPos = touchPos;
                    isTouchingMoveZone = true;
                }

                if (isTouchingMoveZone)
                {
                    Vector2 delta = touchPos - touchStartPos;
                    move += Vector2.ClampMagnitude(delta / joystickRadius, 1f);
                }
            }
            else
            {
                isTouchingMoveZone = false;
            }
        }

        return Vector2.ClampMagnitude(move, 1f);
    }
}
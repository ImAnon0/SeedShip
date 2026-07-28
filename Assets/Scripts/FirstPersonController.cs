using UnityEngine;
using UnityEngine.InputSystem;

public class FirstPersonController : MonoBehaviour
{

    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float gravity = -9.81f;

    private float verticalVelocity;

    private CharacterController characterController;
    private PlayerInput playerInput;
    private InputAction moveAction;
    private InputAction lookAction;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerInput = GetComponent<PlayerInput>();
        moveAction = playerInput.actions.FindAction("Move", true);
        lookAction = playerInput.actions.FindAction("Look", true);
    }

    // Update is called once per frame
    private void Update()
    {
        Vector2 movementInput = moveAction.ReadValue<Vector2>();

        Vector3 horizontalMovement =
            transform.right * movementInput.x +
            transform.forward * movementInput.y;

        horizontalMovement =
            Vector3.ClampMagnitude(horizontalMovement, 1f) * moveSpeed;

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 finalMovement =
            horizontalMovement + Vector3.up * verticalVelocity;

        characterController.Move(finalMovement * Time.deltaTime);
    }
}

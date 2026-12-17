using UnityEngine;
using UnityEngine.InputSystem;

public class WorkerMovement : MonoBehaviour
{
    public float moveSpeed = 0.8f;
    public float turnSpeed = 120f;
    public float gravity = -9.81f;

    private Animator animator;
    private CharacterController controller;

    void Start()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        float move = 0f;
        float turn = 0f;

        // Human controls
        if (Keyboard.current.upArrowKey.isPressed)
            move = 1f;

        if (Keyboard.current.downArrowKey.isPressed)
            move = -1f;

        if (Keyboard.current.leftArrowKey.isPressed)
            turn = -1f;

        if (Keyboard.current.rightArrowKey.isPressed)
            turn = 1f;

        // Rotate
        transform.Rotate(
            Vector3.up * turn * turnSpeed * Time.deltaTime
        );

        // Movement direction
        Vector3 movement =
            transform.forward * move * moveSpeed;

        // Gravity
        movement.y = gravity;

        // Move using Character Controller
        controller.Move(movement * Time.deltaTime);

        // Animation
        bool walking = Mathf.Abs(move) > 0.01f;

        if (animator != null)
            animator.SetBool("isWalking", walking);
    }
}
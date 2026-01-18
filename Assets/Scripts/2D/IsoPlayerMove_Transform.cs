using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float maxSpeed = 5f;        // Optional: Clamp top speed
    public float forceMultiplier = 10f;

    public Vector3 currentVelocity;

    private Rigidbody rb;
    private Vector3 moveDirection;

    private InputSystem_Actions input;
    private Transform cam;

    void Awake()
    {
        input = new InputSystem_Actions();
    }

    void OnEnable()
    {
        input.Player.Enable();
    }

    void OnDisable()
    {
        input.Player.Disable();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.linearDamping = 2f;
        cam = Camera.main.transform;
    }

    void Update()
    {
        // --- Read button actions ---
        float x = 0f;
        float z = 0f;

        if (input.Player.Left.IsPressed())
        {
            x -= 1f;
            Debug.Log("Input: Left");
        }

        if (input.Player.Right.IsPressed())
        {
            x += 1f;
            Debug.Log("Input: Right");
        }

        if (input.Player.TrueDown.IsPressed())
        {
            z -= 1f;
            Debug.Log("Input: TrueDown");
        }

        if (input.Player.TrueUp.IsPressed())
        {
            z += 1f;
            Debug.Log("Input: TrueUp");
        }

        Vector3 inputDir = new Vector3(x, 0f, z);

        if (inputDir.sqrMagnitude > 1f)
            inputDir.Normalize();

        // --- Isometric rotation (45 degrees) ---
        if (inputDir != Vector3.zero)
        {
            Quaternion rotation = Quaternion.Euler(0f, 45f, 0f);
            moveDirection = rotation * inputDir;

            Debug.Log($"MoveDir (iso): {moveDirection}");
        }
        else
        {
            moveDirection = Vector3.zero;
        }
    }

    void FixedUpdate()
    {
        if (moveDirection != Vector3.zero)
        {
            rb.AddForce(moveDirection * moveSpeed * forceMultiplier);

            if (rb.linearVelocity.magnitude > maxSpeed)
            {
                rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
            }
        }

        currentVelocity = rb.linearVelocity;

        //Debug.Log($"Velocity: {currentVelocity}");
    }
}

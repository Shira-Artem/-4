using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float gravity   = -15f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float maxLookAngle     = 80f;

    private CharacterController cc;
    private Camera playerCam;
    private float  vertVelocity;
    private float  pitch;

    public static bool InputLocked { get; set; } = false;

    void Awake()
    {
        cc        = GetComponent<CharacterController>();
        playerCam = GetComponentInChildren<Camera>();
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    void Update()
    {
        if (InputLocked) return;
        Move();
        Look();
    }

    void Move()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 dir = Vector3.ClampMagnitude(transform.right * h + transform.forward * v, 1f);

        if (cc.isGrounded && vertVelocity < 0) vertVelocity = -2f;
        vertVelocity += gravity * Time.deltaTime;

        dir.y = vertVelocity;
        cc.Move(dir * moveSpeed * Time.deltaTime);
    }

    void Look()
    {
        transform.Rotate(Vector3.up  * Input.GetAxis("Mouse X") * mouseSensitivity);
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch  = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
        playerCam.transform.localEulerAngles = Vector3.right * pitch;
    }
}

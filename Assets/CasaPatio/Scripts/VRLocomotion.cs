using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Locomoción VR simple para un objeto con CharacterController.
/// Joystick izquierdo: caminar (relativo a hacia dónde mira la cabeza).
/// Joystick derecho: giro por pasos (snap turn).
/// Ponlo en el mismo objeto "Visitante · Quest + PC".
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class VRLocomotion : MonoBehaviour
{
    [Header("Referencias")]
    public Transform head;                  // Arrastra "Main Camera"

    [Header("Movimiento")]
    public float moveSpeed = 1.8f;
    public float deadZone = 0.15f;
    public float gravity = -9.81f;

    [Header("Giro")]
    public float snapAngle = 30f;
    public float snapThreshold = 0.7f;

    CharacterController cc;
    float verticalVelocity;
    bool snapReady = true;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (head == null && Camera.main != null) head = Camera.main.transform;
    }

    void Update()
    {
        if (head == null) return;

        // --- Caminar con joystick izquierdo ---
        Vector2 move = GetStick(XRNode.LeftHand);
        if (move.magnitude < deadZone) move = Vector2.zero;

        // Dirección según la mirada, pero sólo en el plano horizontal
        Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;
        Vector3 horizontal = (fwd * move.y + right * move.x) * moveSpeed;

        // Gravedad
        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
        cc.Move(velocity * Time.deltaTime);

        // --- Giro con joystick derecho ---
        Vector2 turn = GetStick(XRNode.RightHand);
        if (snapReady && Mathf.Abs(turn.x) > snapThreshold)
        {
            float angle = Mathf.Sign(turn.x) * snapAngle;
            // Gira alrededor de la posición de la cabeza para no marear
            transform.RotateAround(head.position, Vector3.up, angle);
            snapReady = false;
        }
        else if (Mathf.Abs(turn.x) < 0.3f)
        {
            snapReady = true;
        }
    }

    static Vector2 GetStick(XRNode node)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid &&
            device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis))
            return axis;
        return Vector2.zero;
    }
}
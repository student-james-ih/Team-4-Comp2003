using UnityEngine;

[RequireComponent (typeof(Plane))]
public class PlaneController : MonoBehaviour
{
    [Header("Thurst")]
    public float Throttle;
    public float maxThrust;

    public Rigidbody rb { get; private set; }
    public Vector3 Velocity { get; private set; }
    public Vector3 GForce { get; private set; }
    public Vector3 LocalGForce {  get; private set; }
    public Vector3 LocalVelocity { get; private set; }
    public Vector3 LocalAngularVelocity { get; private set; }

    Vector3 lastVelocity;


    [Header("Angle of Attack")]
    public float AOAPitch;
    public float AOAYaw;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void CalculateState(float dt)
    {
        var invRotation = Quaternion.Inverse(rb.rotation);
        Velocity = rb.linearVelocity;
        LocalVelocity = invRotation * Velocity;
        LocalAngularVelocity = invRotation * rb.angularVelocity;
    }

    void CalculateAOA()
    {
        if (LocalVelocity.sqrMagnitude < 0.1f)
        {
            AOAPitch = 0;
            AOAYaw = 0;
            return;
        }

        AOAPitch = Mathf.Atan2(-LocalVelocity.x, LocalVelocity.z);
        AOAYaw = Mathf.Atan2(LocalVelocity.x, LocalVelocity.z);
    }

    void CalculateGForce(float dt)
    {
        var invRotation = Quaternion.Inverse(rb.rotation);
        var acceleration = (Velocity - lastVelocity) / dt;
        GForce = acceleration;
        LocalGForce = invRotation * acceleration;
        lastVelocity = Velocity;
    }

    void UpdateThrust()
    {
        rb.AddRelativeForce(Throttle * maxThrust * Vector3.forward);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        CalculateState(dt);
        CalculateAOA();
        CalculateGForce(dt);

        UpdateThrust();
    }
}

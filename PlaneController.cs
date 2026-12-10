using System;
using UnityEngine;

[RequireComponent (typeof(Plane))]
public class PlaneController : MonoBehaviour
{
                                            // working values
    [Header("Plane")]
    public double Speed;
    public double ScalarGForce;

    [Header("Thurst")]
    public float Throttle;                  // 5
    public float maxThrust;                 // 5000

    [Header("Angle of Attack")]
    public float AOAPitch;
    public float AOAYaw;

    [Header("Drag")]
    public AnimationCurve dragRight;
    public AnimationCurve dragLeft;
    public AnimationCurve dragTop;
    public AnimationCurve dragBottom;
    public AnimationCurve dragForward;
    public AnimationCurve dragBack;
    public float inducedDrag;               // 0.02

    [Header("Airbrake")]
    public bool airbrakeDeployed;           // 1
    public float airbrakeDrag;              

    [Header("Lift")]
    public float liftPower;                 // 0.05
    public AnimationCurve liftAOACurve;
    public float rudderPower;               // 0.01
    public AnimationCurve rudderAOACurve;

    [Header("Flaps")]
    public bool flapsDeployed;              // 1
    public float flapsDrag;
    public float flapsLiftPower;            // 5
    public float flapsAOABias;              // 5

    [Header("Steering")]
    public Vector3 controlInput;
    public Vector3 turnSpeed;               // 30 15 270
    public Vector3 turnAcceleration;        // 60 30 540
    public AnimationCurve steeringCurve;

    [Header("Flight Control Parameters")]
    public Vector3 inputAcceleration;       // 0.02 0.05 0.005
    public Vector3 inputLimits;             // 0.75 2 0.5
    public Vector3 correctionStrength;      // 0.25 0.5 0.1

    public Rigidbody rb { get; private set; }
    public Vector3 Velocity { get; private set; }
    public Vector3 GForce { get; private set; }
    public Vector3 LocalGForce {  get; private set; }
    public Vector3 LocalVelocity { get; private set; }
    public Vector3 LocalAngularVelocity { get; private set; }

    Vector3 lastVelocity;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void HandleInput()
    {
        if (Input.GetKey(KeyCode.W)) { controlInput.x = Mathf.Clamp(controlInput.x += inputAcceleration.x, -inputLimits.x, inputLimits.x); }
        else if (Input.GetKey(KeyCode.S)) { controlInput.x = Mathf.Clamp(controlInput.x -= inputAcceleration.x, -inputLimits.x, inputLimits.x); }
        else { controlInput.x = Mathf.MoveTowards(controlInput.x, 0f, correctionStrength.x * Time.deltaTime); }

        if (Input.GetKey(KeyCode.RightArrow)) { controlInput.y = Mathf.Clamp(controlInput.y += inputAcceleration.y, -inputLimits.y, inputLimits.y); }
        else if (Input.GetKey(KeyCode.LeftArrow)) { controlInput.y = Mathf.Clamp(controlInput.y -= inputAcceleration.y, -inputLimits.y, inputLimits.y); }
        else { controlInput.y = Mathf.MoveTowards(controlInput.y, 0f, correctionStrength.y * Time.deltaTime); }

        if (Input.GetKey(KeyCode.A)) { controlInput.z = Mathf.Clamp(controlInput.z += inputAcceleration.z, -inputLimits.z, inputLimits.z); }
        else if (Input.GetKey(KeyCode.D)) { controlInput.z = Mathf.Clamp(controlInput.z -= inputAcceleration.z, -inputLimits.z, inputLimits.z); }
        else { controlInput.z = Mathf.MoveTowards(controlInput.z, 0f, correctionStrength.z * Time.deltaTime); }

        if (Input.GetKeyDown(KeyCode.E)) { airbrakeDeployed = !airbrakeDeployed; }

        if (Input.GetKeyDown(KeyCode.F)) { flapsDeployed = !flapsDeployed; }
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

        AOAPitch = Mathf.Atan2(-LocalVelocity.y, LocalVelocity.z);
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

    public static Vector3 ScaleAll(Vector3 value, float posX, float negX, float posY, float negY, float posZ, float negZ)
    {
        Vector3 result = value;

        if (result.x > 0) { result.x *= posX; }
        else if (result.x < 0) { result.x *= negX; }

        if (result.y > 0) { result.y *= posY; }
        else if (result.y < 0) { result.y *= negY; }

        if (result.z > 0) { result.z *= posZ; }
        else if (result.z < 0) { result.z *= negZ; }

        return result;
    }

    Vector3 CalculateLift(float angleOfAttack, Vector3 rightAxis, float liftPower, AnimationCurve aoaCurve)
    {
        var liftVelocity = Vector3.ProjectOnPlane(LocalVelocity, rightAxis);
        var v2 = liftVelocity.sqrMagnitude;

        var liftCoefficient = aoaCurve.Evaluate(angleOfAttack * Mathf.Rad2Deg);
        var liftForce = v2 * liftCoefficient * liftPower;

        var liftDirection = Vector3.Cross(liftVelocity.normalized, rightAxis);
        var lift = liftDirection * liftForce;

        var dragForce = liftCoefficient * liftCoefficient * this.inducedDrag;
        var dragDirection = -liftVelocity.normalized;
        var inducedDragVector = dragDirection * v2 * dragForce;

        return lift + inducedDragVector;
    }

    float CalculateSteering(float dt, float angularVelocity, float targetVelocity, float acceleration)
    {
        var velocityDiff = targetVelocity - angularVelocity;
        var accel = acceleration * dt;
        return Mathf.Clamp(velocityDiff, -accel, accel);
    }

    void UpdateThrust()
    {
        rb.AddRelativeForce(Throttle * maxThrust * Vector3.forward);
    }

    void UpdateDrag()
    {
        var lv = LocalVelocity;
        var lv2 = lv.sqrMagnitude;

        // Implement airbrakeDrag and flapsDrag (extra drag applied to forward velocity)

        float airbrkaeDrag = airbrakeDeployed ? this.airbrakeDrag : 0;
        float flapsDrag = flapsDeployed ? this.flapsDrag : 0;

        var coefficient = ScaleAll(
            lv.normalized,
            dragRight.Evaluate(Mathf.Abs(lv.x)), dragLeft.Evaluate(Mathf.Abs(lv.x)),
            dragTop.Evaluate(Mathf.Abs(lv.y)), dragBottom.Evaluate(Mathf.Abs(lv.y)),
            dragForward.Evaluate(Mathf.Abs(lv.z)) + airbrkaeDrag + flapsDrag, dragBack.Evaluate(Mathf.Abs(lv.z))
            );

        var drag = coefficient.magnitude * lv2 * -lv.normalized;

        rb.AddRelativeForce(drag);
    }

    void UpdateLift()
    {
        if (LocalVelocity.sqrMagnitude < 1f) return;

        float flapsLiftPower = flapsDeployed ? this.flapsLiftPower : 0;
        float flapsAOABias = flapsDeployed ? this.flapsAOABias : 0;

        var liftForce = CalculateLift(
            AOAPitch + (flapsAOABias * Mathf.Deg2Rad),
            Vector3.right,
            liftPower + flapsLiftPower,
            liftAOACurve
            );

        var yawForce = CalculateLift(AOAYaw, Vector3.up, rudderPower, rudderAOACurve);

        rb.AddRelativeForce(liftForce);
        rb.AddRelativeForce(yawForce);
    }

    void UpdateSteering(float dt)
    {
        var speed = Mathf.Max(0, LocalVelocity.z);
        var steeringPower = steeringCurve.Evaluate(speed);

        var targetAV = Vector3.Scale(controlInput, turnSpeed * steeringPower);
        var av = LocalAngularVelocity * Mathf.Rad2Deg;

        var correction = new Vector3(
            CalculateSteering(dt, av.x, targetAV.x, turnAcceleration.x * steeringPower),
            CalculateSteering(dt, av.y, targetAV.y, turnAcceleration.y * steeringPower),
            CalculateSteering(dt, av.z, targetAV.z, turnAcceleration.z * steeringPower)
            );

        rb.AddRelativeTorque(correction * Mathf.Deg2Rad, ForceMode.VelocityChange);
    }

    void Update()
    {
        HandleInput();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        Speed = Math.Round(Velocity.magnitude, 4);
        ScalarGForce = Math.Round(GForce.magnitude, 2);

        CalculateState(dt);
        CalculateAOA();
        CalculateGForce(dt);

        UpdateThrust();
        UpdateDrag();
        UpdateLift();
        UpdateSteering(dt);

        // Implement G Force Limiter

    }
}

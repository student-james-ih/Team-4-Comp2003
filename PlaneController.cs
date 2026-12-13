// CHECK G FORCE LIMITER IMPLEMENTATION

using System;
using UnityEngine;
using UnityEditor;

[RequireComponent (typeof(Plane))]
public class PlaneController : MonoBehaviour
{
    // R/O = Read-only                      // working values
    [Header("Plane")]
    public double Speed;                    // R/O
    public double ScalarGForce;             // R/O
    public bool hasDied;                    // R/O

    [Header("Thurst")]
    public float Throttle;                  // 0
    public float maxThrust;                 // 10000

    [Header("Angle of Attack")]
    public float AOAPitch;                  // R/O
    public float AOAYaw;                    // R/O

    [Header("Drag")]
    public AnimationCurve dragRight;        // linear
    public AnimationCurve dragLeft;         // linear
    public AnimationCurve dragTop;          // linear
    public AnimationCurve dragBottom;       // linear
    public AnimationCurve dragForward;      // linear
    public AnimationCurve dragBack;         // linear
    public float inducedDrag;               // 0.02

    [Header("Airbrake")]
    public bool airbrakeDeployed;           // 0
    public float airbrakeDrag;              // 2

    [Header("Lift")]
    public float liftPower;                 // 0.05
    public AnimationCurve liftAOACurve;     // linear
    public float rudderPower;               // 0.01
    public AnimationCurve rudderAOACurve;   // linear

    [Header("Flaps")]
    public bool flapsDeployed;              // 0
    public float flapsDrag;                 // 0.15
    public float flapsLiftPower;            // 5
    public float flapsAOABias;              // 5

    [Header("Steering")]
    public Vector3 controlInput;            // R/O
    public Vector3 turnSpeed;               // 30 15 270
    public Vector3 turnAcceleration;        // 60 30 540
    public AnimationCurve steeringCurve;    // linnear

    [Header("GForce Limits")]
    public float gLimit;                    // 8?
    public float gLimitPitch;               // -4?

    [Header("Flight Control Parameters")]
    public float throttleAcceleration;      // 0.05
    public float throttleLimit;             // 10
    public Vector3 inputAcceleration;       // 0.05 0.05 0.005
    public Vector3 inputLimits;             // 1 1.5 0.5
    public Vector3 correctionStrength;      // 0.75 1.5 0.5
    public float deathSpeed;                // 100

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
        // Throttle input
        if (Input.GetKey(KeyCode.RightBracket)) { Throttle = Mathf.Clamp(Throttle += throttleAcceleration, 0, throttleLimit); }
        else if (Input.GetKey(KeyCode.LeftBracket)) { Throttle = Mathf.Clamp(Throttle -= throttleAcceleration, 0, throttleLimit); }

        // Direction input - Pitch, Yaw, Roll
        if (Input.GetKey(KeyCode.W)) { controlInput.x = Mathf.Clamp(controlInput.x += inputAcceleration.x, -inputLimits.x, inputLimits.x); }
        else if (Input.GetKey(KeyCode.S)) { controlInput.x = Mathf.Clamp(controlInput.x -= inputAcceleration.x, -inputLimits.x, inputLimits.x); }
        else { controlInput.x = Mathf.MoveTowards(controlInput.x, 0f, correctionStrength.x * Time.deltaTime); }

        if (Input.GetKey(KeyCode.RightArrow)) { controlInput.y = Mathf.Clamp(controlInput.y += inputAcceleration.y, -inputLimits.y, inputLimits.y); }
        else if (Input.GetKey(KeyCode.LeftArrow)) { controlInput.y = Mathf.Clamp(controlInput.y -= inputAcceleration.y, -inputLimits.y, inputLimits.y); }
        else { controlInput.y = Mathf.MoveTowards(controlInput.y, 0f, correctionStrength.y * Time.deltaTime); }

        if (Input.GetKey(KeyCode.A)) { controlInput.z = Mathf.Clamp(controlInput.z += inputAcceleration.z, -inputLimits.z, inputLimits.z); }
        else if (Input.GetKey(KeyCode.D)) { controlInput.z = Mathf.Clamp(controlInput.z -= inputAcceleration.z, -inputLimits.z, inputLimits.z); }
        else { controlInput.z = Mathf.MoveTowards(controlInput.z, 0f, correctionStrength.z * Time.deltaTime); }

        // Airbrake + Flaps input
        if (Input.GetKeyDown(KeyCode.E)) { airbrakeDeployed = !airbrakeDeployed; }

        if (Input.GetKeyDown(KeyCode.F)) { flapsDeployed = !flapsDeployed; }
    }

    // Similar to Vector3.scale but separates positive and negative values for each axis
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

    void CalculateState(float dt)
    {
        // Calculate velocity
        var invRotation = Quaternion.Inverse(rb.rotation);
        Velocity = rb.linearVelocity;
        LocalVelocity = invRotation * Velocity;
        LocalAngularVelocity = invRotation * rb.angularVelocity;
    }

    void CalculateAOA()
    {
        // Calculate Angle of Attack for Pitch and Yaw
        if (LocalVelocity.sqrMagnitude < 0.1f)
        {
            AOAPitch = 0;
            AOAYaw = 0;
            return;
        }

        AOAPitch = Mathf.Atan2(-LocalVelocity.y, LocalVelocity.z);
        AOAYaw = Mathf.Atan2(LocalVelocity.x, LocalVelocity.z);
    }

    Vector3 CalculateLift(float angleOfAttack, Vector3 rightAxis, float liftPower, AnimationCurve aoaCurve)
    {
        var liftVelocity = Vector3.ProjectOnPlane(LocalVelocity, rightAxis);
        var v2 = liftVelocity.sqrMagnitude;

        // Adjust lift coefficient based on AOA
        var liftCoefficient = aoaCurve.Evaluate(angleOfAttack * Mathf.Rad2Deg);
        var liftForce = v2 * liftCoefficient * liftPower;

        // Apply lift perpendicular to velocity
        var liftDirection = Vector3.Cross(liftVelocity.normalized, rightAxis);
        var lift = liftDirection * liftForce;

        // Apply induced drag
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

    void CalculateGForce(float dt)
    {
        // Calculate GForce from time
        var invRotation = Quaternion.Inverse(rb.rotation);
        var acceleration = (Velocity - lastVelocity) / dt;
        GForce = acceleration;
        LocalGForce = invRotation * acceleration;
        lastVelocity = Velocity;
    }

    Vector3 CalculateGForce(Vector3 angularVelocity, Vector3 velocity)
    {
        // Calculate GForce from velocity
        return Vector3.Cross(angularVelocity, velocity);
    }

    Vector3 CalculateGForceLimit(Vector3 input)
    {
        return ScaleAll(input, gLimit, gLimitPitch, gLimit, gLimit, gLimit, gLimit) * 9.81f;
    }

    float CalculateGLimiter(Vector3 controlInput, Vector3 maxAngularVelocity)
    {
        // G limit should be reached at 100% user input even when the velocity is limited to below 100%
        var maxInput = controlInput.normalized;
        var limit = CalculateGForceLimit(maxInput);
        var maxGForce = CalculateGForce(Vector3.Scale(maxInput, maxAngularVelocity), LocalVelocity);

        // Find the scale factor so that >100% player input isn't mapped to 100% velocity 
        if (maxGForce.magnitude > limit.magnitude)
        {
            return limit.magnitude / maxGForce.magnitude;
        }

        return 1;
    }

    void UpdateThrust()
    {
        rb.AddRelativeForce(Throttle * maxThrust * Vector3.forward);
    }

    void UpdateDrag()
    {
        // Apply force opposing thrust (drag) depending on direction of velocity
        var lv = LocalVelocity;
        var lv2 = lv.sqrMagnitude;

        // Additional drag applied when using airbrake and flaps
        float airbrakeDrag = airbrakeDeployed ? this.airbrakeDrag : 0;
        float flapsDrag = flapsDeployed ? this.flapsDrag : 0;

        var coefficient = ScaleAll(
            lv.normalized,
            dragRight.Evaluate(Mathf.Abs(lv.x)), dragLeft.Evaluate(Mathf.Abs(lv.x)),
            dragTop.Evaluate(Mathf.Abs(lv.y)), dragBottom.Evaluate(Mathf.Abs(lv.y)),
            dragForward.Evaluate(Mathf.Abs(lv.z)) + airbrakeDrag + flapsDrag, dragBack.Evaluate(Mathf.Abs(lv.z))
            );

        var drag = coefficient.magnitude * lv2 * -lv.normalized;

        rb.AddRelativeForce(drag);
    }

    void UpdateLift()
    {
        // Apply 'upwards' force (lift) at when flaps are deployed at the correct AOA 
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
        // Apply torque based on the player's input
        var speed = Mathf.Max(0, LocalVelocity.z);
        var steeringPower = steeringCurve.Evaluate(speed);

        // Limit the user inputs based on the GForce limits
        var gForceScaling = CalculateGLimiter(controlInput, turnSpeed * Mathf.Deg2Rad * steeringPower);

        var targetAV = Vector3.Scale(controlInput, turnSpeed * steeringPower * gForceScaling);
        var av = LocalAngularVelocity * Mathf.Rad2Deg;

        var correction = new Vector3(
            CalculateSteering(dt, av.x, targetAV.x, turnAcceleration.x * steeringPower),
            CalculateSteering(dt, av.y, targetAV.y, turnAcceleration.y * steeringPower),
            CalculateSteering(dt, av.z, targetAV.z, turnAcceleration.z * steeringPower)
            );

        rb.AddRelativeTorque(correction * Mathf.Deg2Rad, ForceMode.VelocityChange);
    }

    void OnCollisionEnter(Collision collision)
    {
        // Crude collision detection with the ground
        // Will need to be updated with better death detection
        if (Speed > deathSpeed)
        {
            hasDied = true;
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }

    void Update()
    {
        // Input should't be handled on physics updates
        HandleInput();
    }

    void FixedUpdate()
    {
        // Main loop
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
    }
}

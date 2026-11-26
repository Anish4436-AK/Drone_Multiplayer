using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class DroneMotor: NetworkBehaviour
{
    private Rigidbody rb;
    [SerializeField] GameObject PlayerDrone;
    //[SerializeField] float PlayerSpeed = 3f;

    [Header("Wings")]
    public GameObject Wing;
    public GameObject Wing2;
    public GameObject Wing3;
    public GameObject Wing4;
    [SerializeField] float Propeller_Speed = 1000f;

    [Header("Forces")]
    [SerializeField] private float thrustForce = 20f;
    [SerializeField] private float yawForce = 5f;
    [SerializeField] private float pitchForce = 8f;
    [SerializeField] private float rollForce = 20f;

    [Header("Rotation Stabilization")]
    [SerializeField] private float stabilizationStrength = 8f;
    [SerializeField] private float stabilizationDamping = 3f;
    [SerializeField] private float maxStabilizationTorque = 10f;

    [Header("Clamp")]
    [SerializeField] private float maxRoll = 0f;
    [SerializeField] private float maxPitch = 0f;

    [Header("Pitch & Roll Limits")]
    [SerializeField] private float maxPitchAngle = 25f;
    [SerializeField] private float maxRollAngle = 25f;
    [SerializeField] private float limitStrength = 12f;
    [SerializeField] private float limitDamping = 4f;

    [Header("Drone Motor Sound")]
    [SerializeField] private AudioSource motorAudio;

    private Joystick leftJoystick;
    private Joystick rightJoystick;

    [Header("bool")]
    //public bool isArmed = false;
    public NetworkVariable<bool> isArmed = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public bool canArm = false;

    public bool IsArmed => isArmed.Value;


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (IsOwner && (leftJoystick == null || rightJoystick == null))
        {
            FindMobileJoysticks();
        }
        
        propellers();

        //if (!IsOwner) return;

        if (canArm == true)
        {
            DroneArm();
        }
        //Debug.Log($"canArm = {canArm}");

        if (Input.GetKeyDown(KeyCode.T))
        {
            if (motorAudio != null)
            {
                motorAudio.Play();
                Debug.Log("Testing drone sound: " + motorAudio.clip.name);
            }
            else
            {
                Debug.LogError("Motor AudioSource is not assigned!");
            }
        }
    }
  
    private void FixedUpdate()
    {
        if (!IsOwner) return;

        if (isArmed.Value)
        {
         //   ClampRotation();    
            Dynamics();
            ClampPitchAndRoll();
        }

        //ClampRotation();
        
        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetDroneRotation();
        }
    }

    public void ToggleArmDisarm()
    {
        if (!IsOwner)
            return;

        isArmed.Value = !isArmed.Value;
    }

    private void FindMobileJoysticks()
    {
        if (MobileJoystickProvider.Instance == null)
            return;

        leftJoystick = MobileJoystickProvider.Instance.LeftJoystick;
        rightJoystick = MobileJoystickProvider.Instance.RightJoystick;
    }


    void DroneArm()
    {
        if (canArm && Input.GetKeyDown(KeyCode.Q))
        {
            isArmed.Value = true;
            UpdateMotorSound(true);
            //Debug.Log("Drone Armed");
        }

        if (canArm&&Input.GetKeyDown(KeyCode.E))
        {
            isArmed.Value = false;
            UpdateMotorSound(false);
            //Debug.Log("Drone Disarmed");
        }
    }

    void propellers()
    {

        if (isArmed.Value == true)
        {
            Wing.transform.Rotate(0, Propeller_Speed * Time.deltaTime, 0);
            Wing2.transform.Rotate(0, Propeller_Speed * Time.deltaTime, 0);
            Wing3.transform.Rotate(0, Propeller_Speed * Time.deltaTime, 0);
            Wing4.transform.Rotate(0, Propeller_Speed * Time.deltaTime, 0);
            
        }
    }

    private void UpdateMotorSound(bool armed)
    {
        if (motorAudio == null)
            return;

        if (armed)
        {
            if (!motorAudio.isPlaying)
                motorAudio.Play();

        }
        else
        {
            if (motorAudio.isPlaying)
                motorAudio.Stop();
        }
    }

    public override void OnNetworkSpawn()
    {
        isArmed.OnValueChanged += OnArmedChanged;

        // Handle the initial state for late-joining clients.
        UpdateMotorSound(isArmed.Value);
    }

    public override void OnNetworkDespawn()
    {
        isArmed.OnValueChanged -= OnArmedChanged;

        if (motorAudio != null)
            motorAudio.Stop();
    }

    private void OnArmedChanged(bool previousValue, bool newValue)
    {
        UpdateMotorSound(newValue);
    }


    /*void Dynamics()
   {
       // =====================================================
        // ALTITUDE
        // =====================================================

        float verticalInput = 0f;

        if (Input.GetKey(KeyCode.W))
            verticalInput = 1f;

        if (Input.GetKey(KeyCode.S))
            verticalInput = -1f;

        // Always counter gravity.
        // This prevents the drone from falling when tilted.
        rb.AddForce(
            Vector3.up * -Physics.gravity.y,
            ForceMode.Acceleration
        );

        // Additional vertical movement
        if (verticalInput != 0f)
        {
            rb.AddForce(
                Vector3.up * verticalInput * thrustForce,
                ForceMode.Acceleration
            );
        }


        // =====================================================
        // YAW
        // =====================================================

        if (Input.GetKey(KeyCode.A))
        {
            rb.AddRelativeTorque(
                Vector3.down * yawForce,
                ForceMode.Acceleration
            );
        }

        if (Input.GetKey(KeyCode.D))
        {
            rb.AddRelativeTorque(
                Vector3.up * yawForce,
                ForceMode.Acceleration
            );
        }


        // =====================================================
        // PITCH
        // =====================================================

        if (Input.GetKey(KeyCode.I))
        {
            rb.AddRelativeTorque(
                Vector3.left * pitchForce,
                ForceMode.Acceleration
            );
        }

        if (Input.GetKey(KeyCode.K))
        {
            rb.AddRelativeTorque(
                Vector3.right * pitchForce,
                ForceMode.Acceleration
            );
        }


        // =====================================================
        // ROLL
        // =====================================================

        if (Input.GetKey(KeyCode.J))
        {
            rb.AddRelativeTorque(
                Vector3.back * rollForce,
                ForceMode.Acceleration
            );
        }

        if (Input.GetKey(KeyCode.L))
        {
            rb.AddRelativeTorque(
                Vector3.forward * rollForce,
                ForceMode.Acceleration
            );
        }


        // =====================================================
        // HORIZONTAL MOVEMENT FROM TILT
        // =====================================================

        Vector3 horizontalTilt =
            new Vector3(
                transform.up.x,
                0f,
                transform.up.z
            );

        Vector3 horizontalMovement =
            -horizontalTilt * thrustForce;

        rb.AddForce(
            horizontalMovement,
            ForceMode.Acceleration
        );


        // =====================================================
        // ROTATION STABILIZATION
        // =====================================================

        StabilizeDrone();
    }*/


    void Dynamics()
    {
        float verticalInput = 0f;
        float yawInput = 0f;
        float pitchInput = 0f;
        float rollInput = 0f;

        //pitchInput = -pitchInput;
        //rollInput = -rollInput;

        bool useMobile =
            ControlModeManager.Instance != null &&
            ControlModeManager.Instance.SelectedMode
                == DroneControlMode.Mobile;

        if (useMobile)
        {
            if (leftJoystick != null)
            {
                verticalInput = leftJoystick.Vertical;
                yawInput = leftJoystick.Horizontal;
            }

            if (rightJoystick != null)
            {
                pitchInput = -rightJoystick.Vertical;
                rollInput = -rightJoystick.Horizontal;
            }
        }
        else
        {
            verticalInput =
                (Input.GetKey(KeyCode.W) ? 1f : 0f) -
                (Input.GetKey(KeyCode.S) ? 1f : 0f);

            yawInput =
                (Input.GetKey(KeyCode.D) ? 1f : 0f) -
                (Input.GetKey(KeyCode.A) ? 1f : 0f);

            pitchInput =
                (Input.GetKey(KeyCode.K) ? 1f : 0f) -
                (Input.GetKey(KeyCode.I) ? 1f : 0f);

            rollInput =
                (Input.GetKey(KeyCode.J) ? 1f : 0f) -
                (Input.GetKey(KeyCode.L) ? 1f : 0f);
        }

        // Continue with your existing physics below.
        // Use verticalInput for altitude.
        // Use yawInput for yaw torque.
        // Use pitchInput for pitch torque.
        // Use rollInput for roll torque.
        // Altitude
        rb.AddForce(
            Vector3.up * -Physics.gravity.y,
            ForceMode.Acceleration
        );

        if (Mathf.Abs(verticalInput) > 0.01f)
        {
            rb.AddForce(
                Vector3.up * verticalInput * thrustForce,
                ForceMode.Acceleration
            );
        }

        // Yaw
        rb.AddRelativeTorque(
            Vector3.up * yawInput * yawForce,
            ForceMode.Acceleration
        );

        // Pitch — preserves your current I/K direction
        rb.AddRelativeTorque(
            Vector3.left * pitchInput * pitchForce,
            ForceMode.Acceleration
        );

        // Roll — preserves your current J/L direction
        rb.AddRelativeTorque(
            Vector3.forward * rollInput * rollForce,
            ForceMode.Acceleration
        );

        // Horizontal movement from drone tilt
        Vector3 horizontalTilt = new Vector3(
            transform.up.x,
            0f,
            transform.up.z
        );

        Vector3 horizontalMovement = horizontalTilt * thrustForce;

        rb.AddForce(
            horizontalMovement,
            ForceMode.Acceleration
        );

        StabilizeDrone();

        Debug.Log(
        $"Vertical: {verticalInput:F2} | " +
        $"Yaw: {yawInput:F2} | " +
        $"Pitch: {pitchInput:F2} | " +
        $"Roll: {rollInput:F2}");
    }

    void StabilizeDrone()
    {
       // Direction needed to bring drone's UP
       // back toward world UP.
       Vector3 tiltError =
           Vector3.Cross(
               transform.up,
               Vector3.up
           );

       // Angular velocity in local drone space
       Vector3 localAngularVelocity =
           transform.InverseTransformDirection(
               rb.angularVelocity
           );

       // Do not stabilize yaw.
       localAngularVelocity.y = 0f;

       Vector3 worldAngularVelocity =
           transform.TransformDirection(
               localAngularVelocity
           );

       // PD stabilization
       Vector3 stabilizationTorque =
           (tiltError * stabilizationStrength)
           - (worldAngularVelocity * stabilizationDamping);

       stabilizationTorque =
           Vector3.ClampMagnitude(
               stabilizationTorque,
               maxStabilizationTorque
           );

       rb.AddTorque(
           stabilizationTorque,
           ForceMode.Acceleration
       );
    }

   void ClampRotation()
   {
       Vector3 rotation = rb.rotation.eulerAngles;

       float pitch = rotation.x;
       float yaw = rotation.y;
       float roll = rotation.z;

       if (pitch > 180f)
           pitch -= 360f;

       if (roll > 180f)
           roll -= 360f;

       pitch = Mathf.Clamp(pitch,-maxPitch,maxPitch);

       roll = Mathf.Clamp(roll,-maxRoll,maxRoll);

       rb.MoveRotation(Quaternion.Euler(pitch,yaw,roll));
   }

    /*void StabilizeDrone()
    {
        Vector3 rotation = rb.rotation.eulerAngles;

        float pitch = rotation.x;
        float roll = rotation.z;

        // Convert 0-360 to -180 to 180
        if (pitch > 180f)
            pitch -= 360f;

        if (roll > 180f)
            roll -= 360f;


        // Only stabilize pitch when I and K are released
        if (!Input.GetKey(KeyCode.I) &&
            !Input.GetKey(KeyCode.K))
        {
            rb.AddRelativeTorque(
                Vector3.right *
                (-pitch * rotationStabilizeSpeed),
                ForceMode.Acceleration
            );
        }


        // Only stabilize roll when J and L are released
        if (!Input.GetKey(KeyCode.J) &&
            !Input.GetKey(KeyCode.L))
        {
            rb.AddTorque(
                Vector3.forward *
                (-roll * rotationStabilizeSpeed),
                ForceMode.Acceleration
            );
        }


        // Reduce unwanted angular movement
        if (!Input.GetKey(KeyCode.I) &&
            !Input.GetKey(KeyCode.K) &&
            !Input.GetKey(KeyCode.J) &&
            !Input.GetKey(KeyCode.L))
        {
            rb.angularVelocity = Vector3.Lerp(
                rb.angularVelocity,
                Vector3.zero,
                rotationStabilizeSpeed * Time.fixedDeltaTime
            );
        }
    }*/


    private void ClampPitchAndRoll()
    {
        Vector3 localAngles = transform.localEulerAngles;

        float pitch = localAngles.x;
        float roll = localAngles.z;

        // Convert angles to -180 to 180
        if (pitch > 180f) pitch -= 360f;
        if (roll > 180f) roll -= 360f;

        Vector3 localAngularVelocity =
            transform.InverseTransformDirection(rb.angularVelocity);

        float pitchTorque = 0f;
        float rollTorque = 0f;

        // Begin soft correction before reaching maximum angle
        float pitchStart = maxPitchAngle * 0.65f;
        float rollStart = maxRollAngle * 0.65f;

        // Smooth pitch correction
        float pitchAmount = Mathf.InverseLerp(
            pitchStart,
            maxPitchAngle,
            Mathf.Abs(pitch)
        );

        pitchAmount = Mathf.SmoothStep(0f, 1f, pitchAmount);

        if (pitchAmount > 0f)
        {
            float excess = Mathf.Max(
                0f,
                Mathf.Abs(pitch) - pitchStart
            );

            pitchTorque =
                -Mathf.Sign(pitch) * excess * limitStrength
                - localAngularVelocity.x * limitDamping;

            pitchTorque *= pitchAmount;
        }

        // Smooth roll correction
        float rollAmount = Mathf.InverseLerp(
            rollStart,
            maxRollAngle,
            Mathf.Abs(roll)
        );

        rollAmount = Mathf.SmoothStep(0f, 1f, rollAmount);

        if (rollAmount > 0f)
        {
            float excess = Mathf.Max(
                0f,
                Mathf.Abs(roll) - rollStart
            );

            rollTorque =
                -Mathf.Sign(roll) * excess * limitStrength
                - localAngularVelocity.z * limitDamping;

            rollTorque *= rollAmount;
        }

        rb.AddRelativeTorque(
            new Vector3(pitchTorque, 0f, rollTorque),
            ForceMode.Acceleration
        );
    }

    void ResetDroneRotation()
    {
        PlayerDrone.transform.rotation = Quaternion.Euler(0, 0, 0);  
    }
}


using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class MobileJoystickProvider : MonoBehaviour
{
    public static MobileJoystickProvider Instance { get; private set; }

    [SerializeField] private Joystick leftJoystick;
    [SerializeField] private Joystick rightJoystick;

    public Joystick LeftJoystick => leftJoystick;
    public Joystick RightJoystick => rightJoystick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
}

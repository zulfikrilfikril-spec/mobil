using UnityEngine;
using UnityEngine.InputSystem;

namespace USR
{
    /// <summary>Input sentuh yang diisi oleh tombol UI / setir virtual.</summary>
    public static class TouchInput
    {
        public static bool Gas, Brake, Left, Right, Handbrake, Nitro;
        public static float Wheel;

        public static void Clear()
        {
            Gas = Brake = Left = Right = Handbrake = Nitro = false;
            Wheel = 0f;
        }
    }

    /// <summary>Menggabungkan keyboard, gamepad, tombol layar, setir virtual, dan tilt.</summary>
    [RequireComponent(typeof(CarController))]
    public class PlayerCarInput : MonoBehaviour
    {
        private CarController car;
        private float smoothSteer;

        private void Awake()
        {
            car = GetComponent<CarController>();
            TouchInput.Clear();
        }

        private void OnEnable()
        {
            if (Accelerometer.current != null) InputSystem.EnableDevice(Accelerometer.current);
        }

        private void Update()
        {
            GameSettings s = SaveSystem.Data.settings;
            float throttle = TouchInput.Gas ? 1f : 0f;
            float brake = TouchInput.Brake ? 1f : 0f;
            float steer = (TouchInput.Right ? 1f : 0f) - (TouchInput.Left ? 1f : 0f);
            bool handbrake = TouchInput.Handbrake;
            bool nitro = TouchInput.Nitro;
            bool analog = false;

            if (s.controlScheme == ControlScheme.SteeringWheel && Mathf.Abs(TouchInput.Wheel) > 0.01f)
            {
                steer = TouchInput.Wheel;
                analog = true;
            }
            else if (s.controlScheme == ControlScheme.Tilt && Accelerometer.current != null)
            {
                steer = Mathf.Clamp(Accelerometer.current.acceleration.ReadValue().x * 2.2f, -1f, 1f);
                analog = true;
            }

            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) throttle = 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) brake = 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) { steer = -1f; analog = false; }
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) { steer = 1f; analog = false; }
                handbrake |= k.spaceKey.isPressed;
                nitro |= k.leftShiftKey.isPressed || k.nKey.isPressed;
            }

            Gamepad g = Gamepad.current;
            if (g != null)
            {
                throttle = Mathf.Max(throttle, g.rightTrigger.ReadValue());
                brake = Mathf.Max(brake, g.leftTrigger.ReadValue());
                float x = g.leftStick.x.ReadValue();
                if (Mathf.Abs(x) > 0.12f) { steer = x; analog = true; }
                handbrake |= g.buttonSouth.isPressed;
                nitro |= g.buttonWest.isPressed;
            }

            steer = Mathf.Clamp(steer * s.steerSensitivity, -1f, 1f);
            smoothSteer = analog ? steer : Mathf.MoveTowards(smoothSteer, steer, (steer == 0f ? 6f : 3.5f) * s.steerSensitivity * Time.deltaTime);

            car.Command = new CarCommand
            {
                throttle = throttle, brake = brake, steer = smoothSteer, handbrake = handbrake, nitro = nitro
            };
        }

        private void OnDisable()
        {
            if (car != null) car.Command = new CarCommand();
        }
    }
}

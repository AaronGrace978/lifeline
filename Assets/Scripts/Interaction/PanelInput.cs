using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Devices = UnityEngine.XR.InputDevices;
using Features = UnityEngine.XR.CommonUsages;

namespace Lifeline
{
    public class PanelInput
    {
        private bool held;
        private bool pressed;

        public void Read(Transform head, out int step, out bool select)
        {
            var headset = Devices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (headset.TryGetFeatureValue(Features.devicePosition, out var position))
                head.localPosition = position;
            if (headset.TryGetFeatureValue(Features.deviceRotation, out var rotation))
                head.localRotation = rotation;

            var hand = Devices.GetDeviceAtXRNode(XRNode.RightHand);
            hand.TryGetFeatureValue(Features.primary2DAxis, out var stick);
            hand.TryGetFeatureValue(Features.triggerButton, out bool trigger);
            var pad = Gamepad.current;
            float axis = stick.y;
            if (pad != null)
            {
                if (Mathf.Abs(axis) < .5f) axis = pad.leftStick.y.ReadValue();
                trigger |= pad.buttonSouth.isPressed;
            }
            step = held || Mathf.Abs(axis) < .6f ? 0 : axis > 0 ? -1 : 1;
            held = Mathf.Abs(axis) > .4f;
            select = trigger && !pressed;
            pressed = trigger;

            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.upArrowKey.wasPressedThisFrame) step = -1;
            if (keys.downArrowKey.wasPressedThisFrame) step = 1;
            select |= keys.enterKey.wasPressedThisFrame;
        }
    }
}

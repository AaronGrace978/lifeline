using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Devices = UnityEngine.XR.InputDevices;
using Features = UnityEngine.XR.CommonUsages;

namespace Lifeline
{
    // All input paths produce the same ray + press/hold/release gesture.
    public sealed class PanelInput
    {
        private bool held;
        private bool tracked;
        private bool stickAim;
        private Quaternion parkedRotation;
        private Vector2 cursor = new Vector2(.5f, .5f);
        public Ray Aim { get; private set; }
        public bool Pressed { get; private set; }
        public bool Released { get; private set; }
        public bool Cancel { get; private set; }
        public bool Recenter { get; private set; }

        public void Read(Camera camera)
        {
            Transform head = camera.transform;

            var hand = Devices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!hand.isValid) hand = Devices.GetDeviceAtXRNode(XRNode.LeftHand);
            hand.TryGetFeatureValue(Features.triggerButton, out bool down);
            if (hand.TryGetFeatureValue(Features.trigger, out float pull))
                down |= pull > (held ? .35f : .65f);
            hand.TryGetFeatureValue(Features.secondaryButton, out bool back);
            hand.TryGetFeatureValue(Features.primaryButton, out bool center);
            Recenter = center;
            Cancel = back;

            bool wasTracked = tracked;
            tracked = hand.TryGetFeatureValue(Features.deviceRotation, out var rotation)
                && (!hand.TryGetFeatureValue(Features.isTracked, out bool valid) || valid);
            hand.TryGetFeatureValue(Features.primary2DAxis, out var axis);
            // Some emulator input profiles publish a valid but stationary controller pose.
            // A stick deflection takes the pointer, a deliberate wrist turn returns it.
            if (axis.sqrMagnitude > .08f)
            {
                stickAim = true;
                parkedRotation = rotation;
            }
            else if (tracked && stickAim && Quaternion.Angle(parkedRotation, rotation) > 12)
                stickAim = false;
            if (tracked && !stickAim)
            {
                Vector3 origin = hand.TryGetFeatureValue(Features.devicePosition, out var position)
                    ? head.parent.TransformPoint(position) : head.position;
                Aim = new Ray(origin, head.parent.rotation * rotation * Vector3.forward);
            }
            else
            {
                Cancel |= wasTracked && !tracked;
                var pad = Gamepad.current;
                if (pad != null)
                {
                    axis += pad.leftStick.ReadValue();
                    down |= pad.buttonSouth.isPressed;
                    Cancel |= pad.buttonEast.isPressed;
                }
                var keys = Keyboard.current;
                if (keys != null)
                {
                    if (keys.upArrowKey.isPressed) axis.y++;
                    if (keys.downArrowKey.isPressed) axis.y--;
                    if (keys.rightArrowKey.isPressed) axis.x++;
                    if (keys.leftArrowKey.isPressed) axis.x--;
                    down |= keys.enterKey.isPressed;
                    Cancel |= keys.escapeKey.isPressed;
                    Recenter |= keys.rKey.wasPressedThisFrame;
                }
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    if (mouse.delta.ReadValue().sqrMagnitude > 0 || mouse.leftButton.wasPressedThisFrame)
                        cursor = camera.ScreenToViewportPoint(mouse.position.ReadValue());
                    down |= mouse.leftButton.isPressed;
                    Cancel |= mouse.rightButton.isPressed;
                }
                if (axis.sqrMagnitude > .04f)
                    cursor += Vector2.ClampMagnitude(axis, 1) * (.55f * Time.unscaledDeltaTime);
                cursor = Vector2.Min(Vector2.one, Vector2.Max(Vector2.zero, cursor));
                Aim = camera.ViewportPointToRay(cursor);
            }
            Pressed = down && !held && !Cancel;
            Released = !down && held && !Cancel;
            held = down;
        }

        public void Pulse(float strength)
        {
            if (!tracked) return;
            var hand = Devices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!hand.isValid) hand = Devices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (hand.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                hand.SendHapticImpulse(0, strength, .05f);
        }
    }
}

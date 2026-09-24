using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
public static class FinalReviewInput
{
    public static bool Held(bool vr)
    {
        if (vr) return InputDevices.GetDeviceAtXRNode(XRNode.RightHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool pressed) && pressed;
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0);
#else
        return false;
#endif
    }
    public static bool HandPose(Transform origin, XRNode node, out Vector3 position)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        position = default;
        if (!device.isValid || !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) || !tracked ||
            !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 local)) return false;
        position = origin.TransformPoint(local);
        return true;
    }
}


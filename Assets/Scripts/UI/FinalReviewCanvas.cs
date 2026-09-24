using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

/// <summary>Adapta un HUD a la cámara seleccionada, sin búsquedas globales por frame.</summary>
[DefaultExecutionOrder(20000)]
[RequireComponent(typeof(Canvas))]
public sealed class FinalReviewCanvas : MonoBehaviour
{
    private Canvas canvas;
    private NeuroPhobiaControlModeSelector selector;
    private Camera boundCamera;
    private Button[] buttons;
    private bool previousPressed;
    private bool configured;
    private bool vr;
    private Vector3 panelForward;
    private Quaternion panelRotation;
    private IEnumerator Start()
    {
        canvas = GetComponent<Canvas>();
        selector = FindFirstObjectByType<NeuroPhobiaControlModeSelector>();
        yield return null; // Las fábricas de UI completan sus hijos en Start.
        buttons = GetComponentsInChildren<Button>(true);
    }
    private void LateUpdate()
    {
        if (canvas == null || selector == null || selector.ActiveGameplayCamera == null) return;
        Camera camera = selector.ActiveGameplayCamera;
        bool useVR = selector.CurrentMode == NeuroPhobiaControlModeSelector.ControlMode.VirtualReality;
        if (!configured || boundCamera != camera || vr != useVR)
        {
            configured = true; boundCamera = camera; vr = useVR;
            panelForward = camera.transform.forward; panelRotation = camera.transform.rotation;
            var rect = (RectTransform)transform;
            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = .5f;
                scaler.dynamicPixelsPerUnit = 2;
            }
            canvas.renderMode = vr ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = vr ? camera : null;
            rect.localScale = vr ? Vector3.one * .001f : Vector3.one;
            if (vr) { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f); rect.sizeDelta = new Vector2(1920,1080); }
        }
        if (!vr) return;
        // Mantener orientación mientras se mira un botón: seguir cada giro de cabeza
        // impediría apuntar a botones fuera del centro. Recentrar solo al salir del campo cómodo.
        if (Vector3.Angle(panelForward, boundCamera.transform.forward) > 65f)
        {
            panelForward = boundCamera.transform.forward;
            panelRotation = boundCamera.transform.rotation;
        }
        transform.SetPositionAndRotation(boundCamera.transform.position + panelForward * 2f, panelRotation);
        bool pressed = InputDevices.GetDeviceAtXRNode(XRNode.RightHand).TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger;
        if (pressed && !previousPressed && buttons != null)
        {
            var ray = new Ray(boundCamera.transform.position, boundCamera.transform.forward);
            // Mirar + gatillo permite usar el menú aun sin ray interactor configurado.
            foreach (var button in buttons)
            {
                if (!button || !button.isActiveAndEnabled || !button.IsInteractable()) continue;
                var r = (RectTransform)button.transform;
                var plane = new Plane(r.forward, r.position);
                if (plane.Raycast(ray, out float distance) && r.rect.Contains(r.InverseTransformPoint(ray.GetPoint(distance))))
                { button.onClick.Invoke(); break; }
            }
        }
        previousPressed = pressed;
    }
}


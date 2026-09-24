using UnityEngine;
using UnityEngine.XR;
using TMPro;

/// <summary>Observación, apertura explícita y contacto continuo; nunca persigue al usuario.</summary>
public sealed class FinalTerrariumSession : MonoBehaviour
{
    public Transform spider;
    public Transform lid;
    public Collider handle;
    public TMP_Text status;
    public MetricsCollector metrics;
    public float requiredSeconds = 10;
    public float contactRadius = .22f;
    public Vector3 handRestOffset = new Vector3(0, .08f, -.18f);
    public bool IsOpen { get; private set; }
    public float ContinuousContact { get; private set; }
    public bool Completed { get; private set; }
    private NeuroPhobiaControlModeSelector selector;
    private Transform trackingSpace;
    private Vector3 home;
    private Quaternion closed;
    private bool previousHeld, wasContact;
    private float nextHud;
    private int shownContact = -1;
    private bool shownOpen;

    private void Start()
    {
        selector = FindFirstObjectByType<NeuroPhobiaControlModeSelector>();
        home = spider.position;
        closed = lid.localRotation;
        foreach (var animator in spider.GetComponentsInChildren<Animator>(true))
        {
            animator.enabled = true;
            animator.speed = 0f;
        }
        if (selector && selector.xrOrigin)
            trackingSpace = selector.xrOrigin.GetComponentInChildren<Camera>(true)?.transform.parent;
    }

    private void Update()
    {
        if (Completed || selector == null || selector.ActiveGameplayCamera == null || Time.timeScale == 0) return;
        var camera = selector.ActiveGameplayCamera;
        bool vr = selector.CurrentMode == NeuroPhobiaControlModeSelector.ControlMode.VirtualReality;
        bool held = FinalReviewInput.Held(vr);
        bool lookingHandle = Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 3f) && hit.collider == handle;
        if (!IsOpen && held && !previousHeld && lookingHandle) IsOpen = true;
        previousHeld = held;
        lid.localRotation = Quaternion.RotateTowards(lid.localRotation, IsOpen ? closed * Quaternion.Euler(-85, 0, 0) : closed, 70 * Time.deltaTime);
        bool contact = false;
        Vector3 hand = home;
        if (IsOpen)
        {
            if (vr)
            {
                if (trackingSpace == null) return;
                bool right = FinalReviewInput.HandPose(trackingSpace, XRNode.RightHand, out hand);
                contact = right && Vector3.Distance(hand, home + handRestOffset) <= contactRadius;
                if (!contact)
                {
                    bool left = FinalReviewInput.HandPose(trackingSpace, XRNode.LeftHand, out hand);
                    contact = left && Vector3.Distance(hand, home + handRestOffset) <= contactRadius;
                }
            }
            else
            {
                contact = held && Vector3.Distance(camera.transform.position, home) < 2.5f && Vector3.Angle(camera.transform.forward, home - camera.transform.position) < 18;
                hand = home + handRestOffset;
            }
        }
        if (wasContact && !contact && metrics != null) metrics.RegisterHandWithdrawal();
        wasContact = contact;
        ContinuousContact = contact ? ContinuousContact + Time.deltaTime : 0f;
        if (contact && metrics != null) metrics.AddHandContactTime(Time.deltaTime);
        Vector3 target = contact ? hand + Vector3.up * .025f : home;
        target.y = Mathf.Max(home.y, target.y);
        spider.position = Vector3.MoveTowards(spider.position, target, .18f * Time.deltaTime);
        if (Time.unscaledTime >= nextHud)
        {
            nextHud = Time.unscaledTime + .1f;
            int tenths = Mathf.RoundToInt(ContinuousContact * 10);
            if (tenths != shownContact || IsOpen != shownOpen) status.text = !IsOpen ? "NIVEL 4 · INTERACCIÓN CONTROLADA\nObserva la araña dentro del terrario.\nPulsa clic o gatillo para abrir." :
                "NIVEL 4 · INTERACCIÓN CONTROLADA\nMantén el contacto con la araña.\nContacto: " + ContinuousContact.ToString("F1") + " / 10 s";
            shownContact = tenths; shownOpen = IsOpen;
        }
        if (ContinuousContact >= requiredSeconds)
        {
            Completed = true;
            status.text = "Nivel 4 completado. Continúa al apartamento.";
            var result = metrics != null ? metrics.BuildMetrics(true) : new LevelMetrics();
            result.level = 4; result.levelPassed = true;
            result.taskCompletions.Add("TERRARIUM_OPENED");
            result.taskCompletions.Add("HAND_CONTACT_TIMER_COMPLETED");
            if (SessionManager.Instance != null) SessionManager.Instance.AddLevelMetrics(result);
            Invoke(nameof(NextLevel), 3f);
        }
    }
    private void NextLevel() => LevelManager.Instance.LoadLevel(5);
}

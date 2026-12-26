using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Hands;

/// The player's eyes, hands and feet. Tracked hands are used whenever they can be seen. Without them the mouse swings the sword, and without a headset it also turns the view.
/// Mouse: move to look, hold the left button and drag to slash. W A S D to walk.
public class Player : MonoBehaviour
{
    public float walk = 3, look = .09f, swing = .0032f;
    public Sword sword; public Gauntlet right, left;
    public Vector2 Aim => aim;

    // shortcut: keeps you inside a circle, so you can walk through the slab and pillars; needs real walls once there is running
    const float Yard = 9.2f, Eyes = 1.65f;
    static readonly Vector2 Ready = new(.45f, .1f);

    Transform cam; TrackedPoseDriver driver; XRHandSubsystem hands; readonly List<XRHandSubsystem> found = new(); float yaw, pitch; Vector2 aim = Ready, flow; Vector3 edge; bool seen, help = true;

    void Start()
    {
        cam = Camera.main.transform; driver = cam.GetComponent<TrackedPoseDriver>(); yaw = transform.eulerAngles.y; edge = Vector3.down;
    }

    void Update()
    {
        float dt = Time.deltaTime; var mouse = Mouse.current; bool vr = InputSystem.GetDevice<XRHMD>() != null; if (driver) driver.enabled = vr;
        if (hands is not { running: true }) { SubsystemManager.GetSubsystems(found); hands = found.Find(h => h.running); }
        bool tracked = hands != null && hands.rightHand.isTracked, slash = !tracked && mouse != null && mouse.leftButton.isPressed; var drag = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;

        if (!vr)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
            if (!slash && Cursor.lockState == CursorLockMode.Locked) { yaw += drag.x * look; pitch = Mathf.Clamp(pitch - drag.y * look, -80, 80); }
            cam.SetPositionAndRotation(transform.position + Vector3.up * Eyes, Quaternion.Euler(pitch, yaw, 0));
        }
        Walk(dt);

        if (hands != null && hands.leftHand.isTracked) left.Track(hands.leftHand, cam.parent, out _);
        else { left.transform.SetPositionAndRotation(cam.TransformPoint(-.24f, -.34f, .34f), cam.rotation * Quaternion.Euler(-28, 14, 24)); left.Curl(.35f); }

        if (tracked && right.Track(hands.rightHand, cam.parent, out var wrist)) { sword.Hold(wrist.position + wrist.rotation * Gauntlet.Palm, Gauntlet.ToSword(wrist.rotation)); if (!seen) sword.Moved(); seen = true; }
        else { MouseHand(slash ? drag * swing : Vector2.zero, slash, dt); if (seen) sword.Moved(); seen = false; }
    }

    void Walk(float dt)
    {
        var k = Keyboard.current; if (k == null) return; Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, r = Vector3.Cross(Vector3.up, f);
        var go = f * (k.wKey.value - k.sKey.value) + r * (k.dKey.value - k.aKey.value); if (go.sqrMagnitude > .01f) help = false;
        var p = transform.position + Vector3.ClampMagnitude(go, 1) * walk * dt; var flat = Vector2.ClampMagnitude(new(p.x, p.z), Yard); transform.position = new(flat.x, p.y, flat.y);
        if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
    }

    // Dragging sweeps the hand and blade across an arc in front of you. The sharp edge turns to lead the swing, since a mouse can't roll a wrist.
    void MouseHand(Vector2 move, bool slash, float dt)
    {
        var was = aim; if (slash) aim += Vector2.ClampMagnitude(move, 13 * dt); else aim = Vector2.MoveTowards(aim, Ready, 1.4f * dt);
        aim = new(Mathf.Clamp(aim.x, -1, 1), Mathf.Clamp(aim.y, -1, 1)); flow = Vector2.Lerp(flow, (aim - was) / Mathf.Max(dt, .0001f), 1 - Mathf.Exp(-dt * 40));
        var blade = cam.rotation * Quaternion.Euler(-aim.y * 62 - 12, aim.x * 72, 0) * Vector3.forward; var way = cam.TransformDirection(flow); if (flow.magnitude < 1) way = edge;
        if (Vector3.Dot(way, edge) < 0) way = -way;                                  // both sides are sharp, so take the shorter turn
        edge = Vector3.Slerp(edge, way.normalized, 1 - Mathf.Exp(-dt * 30)); var flat = Vector3.ProjectOnPlane(edge, blade); if (flat.sqrMagnitude < .001f) flat = Vector3.ProjectOnPlane(cam.up, blade); flat.Normalize();
        var turn = Quaternion.LookRotation(Vector3.Cross(flat, blade), blade); var palm = cam.TransformPoint(.16f + .30f * aim.x, -.26f + .28f * aim.y, .46f);
        sword.Hold(palm, turn); var hand = Gauntlet.ForSword(turn); right.transform.SetPositionAndRotation(palm - hand * Gauntlet.Palm, hand); right.Curl(1);
    }

    void OnGUI() { if (help && Time.timeSinceLevelLoad > 1) GUI.Label(new Rect(0, Screen.height - 70, Screen.width, 40), "W A S D to walk     Mouse to look     Hold left button and drag to slash", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, normal = { textColor = Color.white } }); }
}

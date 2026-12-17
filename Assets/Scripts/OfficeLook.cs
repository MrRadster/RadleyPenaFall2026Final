using UnityEngine;
using UnityEngine.InputSystem;

internal sealed class OfficeLook
{
    private const float Sensitivity = 0.13f;
    private const float KeyboardPanSpeed = 95f;
    private const float KeyboardTiltSpeed = 75f;
    private const float TurnSpeed = 420f;
    private const float PanLimit = 80f;
    private const float PitchLimit = 55f;

    private readonly Camera view;
    private readonly Quaternion forward;
    private readonly OfficeDoorPanel[] panels;
    private float pan;
    private float pitch;
    private float heading;
    private bool lookingBehind;

    public bool CanRaiseMonitor => !lookingBehind && Mathf.Abs(Mathf.DeltaAngle(heading, 0f)) <= 83f;
    public bool FacingRear => lookingBehind && Mathf.Abs(Mathf.DeltaAngle(heading, 180f)) < 85f;

    public OfficeLook(Camera view, OfficeDoorPanel[] panels)
    {
        this.view = view;
        this.panels = panels;
        forward = view.transform.rotation;
    }

    public void Update(Keyboard keys, OfficeMarionette marionette, float deltaTime)
    {
        if (keys.sKey.wasPressedThisFrame) lookingBehind = !lookingBehind;

        // Keep the mask in view while the player uses the keypad.
        if (lookingBehind && marionette && marionette.Active)
        {
            TurnTo(180f, marionette.RearPitch, deltaTime);
            return;
        }

        var mouse = Mouse.current;
        if (!lookingBehind && mouse != null && mouse.leftButton.wasPressedThisFrame)
            PressTargetedButton();

        Vector2 motion = mouse?.delta.ReadValue() ?? Vector2.zero;
        float horizontal = 0f;
        if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) horizontal--;
        if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) horizontal++;

        float vertical = 0f;
        if (keys.downArrowKey.isPressed) vertical++;
        if (keys.upArrowKey.isPressed) vertical--;

        pitch = Mathf.Clamp(pitch - motion.y * Sensitivity + vertical * KeyboardTiltSpeed * deltaTime,
            -PitchLimit, PitchLimit);
        pan = Mathf.Clamp(pan + motion.x * Sensitivity + horizontal * KeyboardPanSpeed * deltaTime,
            -PanLimit, PanLimit);

        TurnTo((lookingBehind ? 180f : 0f) + pan, pitch, deltaTime);
    }

    private void TurnTo(float target, float tilt, float deltaTime)
    {
        heading = Mathf.MoveTowardsAngle(heading, target, TurnSpeed * deltaTime);
        view.transform.rotation = Quaternion.AngleAxis(heading, Vector3.up) * forward * Quaternion.Euler(tilt, 0, 0);
    }

    private void PressTargetedButton()
    {
        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        foreach (var panel in panels)
        {
            if (!panel.Hit(ray, out bool upper)) continue;

            panel.Press(upper);
            return;
        }
    }
}

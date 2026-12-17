using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class OfficeDoorPanel : MonoBehaviour
{
    private const float DoorSpeed = 6f;
    private const float PressRange = 4f;
    private const float ClosedTolerance = 0.04f;

    private Renderer panel;
    private Transform shutter;
    private Vector3 closed;
    private Vector3 open;
    private Light hallway;
    private bool closing;

    public bool IsClosed => closing && Vector3.Distance(shutter.position, closed) < ClosedTolerance;

    internal static OfficeDoorPanel[] InstallPair(GameObject map)
    {
        if (!map) return Array.Empty<OfficeDoorPanel>();

        Renderer[] parts = map.GetComponentsInChildren<Renderer>();
        var panels = new List<OfficeDoorPanel>(2);

        Bind("Cube.052", "Cube.053");
        Bind("Cube.060", "Cube.101");
        return panels.ToArray();

        void Bind(string panelName, string doorName)
        {
            Renderer plate = Array.Find(parts, part => part.name == panelName);
            Renderer door = Array.Find(parts, part => part.name == doorName);
            if (plate && door) panels.Add(Install(plate, door));
        }
    }

    public static OfficeDoorPanel Install(Renderer plate, Renderer door)
    {
        var control = plate.gameObject.AddComponent<OfficeDoorPanel>();
        control.panel = plate;
        control.shutter = door.transform;
        control.closed = door.transform.position;
        control.open = control.closed + Vector3.up * (door.bounds.size.y + 0.05f);
        control.shutter.position = control.open;
        control.hallway = CreateHallwayLight(plate.transform, door.bounds.center);
        return control;
    }

    private static Light CreateHallwayLight(Transform parent, Vector3 center)
    {
        var lamp = new GameObject("Hallway light");
        lamp.transform.SetParent(parent, true);
        lamp.transform.position = center + new Vector3(Mathf.Sign(center.x) * 1.3f, 1.25f, 0);

        Light light = lamp.AddComponent<Light>();
        light.color = new Color(1f, 0.89f, 0.68f);
        light.range = 6f;
        light.intensity = 4f;
        light.shadows = LightShadows.Soft;
        light.enabled = false;
        return light;
    }

    public bool Hit(Ray pointer, out bool upper)
    {
        Bounds bounds = panel.bounds;
        upper = false;
        if (!bounds.IntersectRay(pointer, out float distance) || distance > PressRange) return false;

        upper = pointer.GetPoint(distance).y >= bounds.center.y;
        return true;
    }

    public void Press(bool upper)
    {
        if (upper) closing = !closing;
        else hallway.enabled = !hallway.enabled;
    }

    private void Update()
    {
        Vector3 target = closing ? closed : open;
        shutter.position = Vector3.MoveTowards(shutter.position, target, DoorSpeed * Time.deltaTime);
    }
}

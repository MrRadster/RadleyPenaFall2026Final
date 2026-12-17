using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RoutePosePreview : MonoBehaviour
{
    private readonly List<Rig> rigs = new();

    private void Start()
    {
        if (!TryGetComponent(out SurveillanceMonitor monitor)) return;
        foreach (var intruder in monitor.Intruders)
        {
            var rig = new Rig(intruder);
            rigs.Add(rig);
            rig.Attach();
        }
    }

    private void OnEnable()
    {
        foreach (var rig in rigs) rig.Attach();
    }

    private void OnDisable()
    {
        foreach (var rig in rigs) rig.Detach();
    }

    private readonly struct Arm
    {
        public readonly float drop, swing, bend;

        public Arm(float drop, float swing, float bend)
        {
            this.drop = drop;
            this.swing = swing;
            this.bend = bend;
        }
    }

    private sealed class Rig
    {
        private readonly NightIntruder owner;
        private readonly Transform root, torso, head, jaw, left, right, leftElbow, rightElbow;
        private readonly Transform leftEar, rightEar, guitar;
        private readonly Transform leftHand, rightHand;
        private readonly Transform[] fingers = new Transform[6];
        private readonly Dictionary<Transform, Quaternion> rest = new();
        private readonly Vector3 guitarPosition;
        private readonly bool guitarVisible;
        private Vector3 position;
        private Quaternion rotation;

        public Rig(NightIntruder owner)
        {
            this.owner = owner;
            root = owner.Actor;
            var joints = root.GetComponentsInChildren<Transform>(true);
            Transform Joint(string name)
            {
                var joint = System.Array.Find(joints, t => t.name == name);
                if (joint) rest[joint] = joint.localRotation;
                return joint;
            }

            torso = Joint("spine.001");
            head = Joint(owner.Name == "Freddy" ? "Head" : "spine.006");
            jaw = Joint("spine.007");
            left = Joint("upper_arm.L");
            right = Joint("upper_arm.R");
            leftElbow = Joint("forearm.L");
            rightElbow = Joint("forearm.R");
            leftHand = Joint("hand.L");
            rightHand = Joint("hand.R");
            var grip = owner.Name == "Freddy" ? leftHand : rightHand;
            if (grip && owner.Name != "Chica")
            {
                for (int i = 0; i < fingers.Length; i++)
                    fingers[i] = Joint($"{grip.name}.00{i + 1}");
            }

            if (owner.Name != "Bonnie") return;
            leftEar = Joint("ear.l");
            rightEar = Joint("ear.r");
            guitar = Joint("Prop");
            if (!guitar) return;
            guitarPosition = guitar.localPosition;
            guitarVisible = guitar.gameObject.activeSelf;
        }

        public void Attach()
        {
            owner.Moved += Apply;
            Apply();
        }

        public void Detach()
        {
            owner.Moved -= Apply;
            if (!root) return;
            RestoreJoints();
            root.SetPositionAndRotation(position, rotation);
        }

        private void RestoreJoints()
        {
            foreach (var pair in rest)
                if (pair.Key) pair.Key.localRotation = pair.Value;
            if (!guitar) return;
            guitar.localPosition = guitarPosition;
            guitar.gameObject.SetActive(guitarVisible);
        }

        private void Turn(Transform joint, Vector3 angles)
        {
            if (!joint) return;
            var delta = root.rotation * Quaternion.Euler(angles) * Quaternion.Inverse(root.rotation);
            joint.rotation = delta * joint.rotation;
        }

        private void Pose(float facing, Vector3 lean, Vector3 gaze, float open, Arm leftArm, Arm rightArm)
        {
            if (torso && facing != 0) root.RotateAround(torso.position, Vector3.up, facing);
            Turn(left, new(-leftArm.swing, 0, leftArm.drop));
            Turn(right, new(-rightArm.swing, 0, -rightArm.drop));
            Turn(leftElbow, new(-leftArm.bend, 0, 0));
            Turn(rightElbow, new(-rightArm.bend, 0, 0));
            Turn(jaw, new(open, 0, 0));
            Turn(head, gaze);
            Turn(torso, lean);
        }

        private void Apply()
        {
            position = root.position;
            rotation = root.rotation;
            RestoreJoints();
            string stop = owner.Location;
            if (guitar) guitar.gameObject.SetActive(guitarVisible && stop == "Stage");
            switch (owner.Name)
            {
                case "Bonnie": PoseBonnie(stop); break;
                case "Chica": PoseChica(stop); break;
                case "Freddy": PoseFreddy(stop); break;
            }
        }

        private void PoseBonnie(string stop)
        {
            Turn(leftEar, new(0, 0, stop == "Stage" ? 8 : 24));
            Turn(rightEar, new(stop == "2B" ? 28 : 5, 0, -5));
            switch (stop)
            {
                case "Stage":
                    Pose(0, new(1, 0, 0), new(4, -9, 6), 3, new(90, 9, 82), new(79, 15, 119));
                    Turn(leftHand, new(0, 42, -8));
                    Turn(rightHand, new(0, 13, 1));
                    foreach (var finger in fingers) Turn(finger, new(-35, 0, 0));
                    if (guitar && torso)
                    {
                        Turn(guitar, new(0, 0, -55));
                        guitar.position = torso.position + root.rotation * new Vector3(-0.49f, -0.06f, 0.43f);
                    }
                    break;
                case "1B":
                    Pose(-19, new(8, 6, 6), new(-19, -20, -18), 8, new(80, -8, 18), new(65, 18, 79));
                    break;
                case "3":
                    root.position += new Vector3(-0.15f, 0, 0.53f); 
                    Pose(-40, new(11, 0, -13), new(-28, -5, 23), 4, new(53, 35, 67), new(83, -7, 14));
                    break;
                case "2A":
                    root.position += Vector3.left * 0.52f; 
                    Pose(162, new(14, 9, 6), new(-24, 14, -8), 13, new(79, 38, 34), new(75, -19, 7));
                    break;
                case "2B":
                    Pose(12, new(18, 0, 11), new(-35, -10, -27), 16, new(61, 4, 24), new(72, 58, 31));
                    break;
                case "Door":
                    Pose(0, new(20, 0, -9), new(-11, 4, 22), 20, new(69, 72, 22), new(54, 2, 9));
                    break;
            }
        }

        private void PoseChica(string stop)
        {
            switch (stop)
            {
                case "Stage":
                    Pose(0, new(0, 7, -3), new(2, 9, -5), 4, new(68, 0, 23), new(46, 8, 120));
                    Turn(rightElbow, new(-35, 0, 36));
                    Turn(rightHand, new(0, -80, 0));
                    break;
                case "1B":
                    Pose(12, new(10, -9, -7), new(-23, 19, 20), 12, new(66, 22, 101), new(83, -3, 16));
                    break;
                case "7":
                    Pose(30, new(5, 12, 12), new(-17, 6, -29), 19, new(82, -9, 18), new(31, 24, 75));
                    break;
                case "6":
                    Pose(-18, new(24, 4, 2), new(8, 25, 7), 11, new(74, 32, 17), new(76, 46, 21));
                    break;
                case "4A":
                    Pose(-156, new(13, -9, -9), new(-28, -17, 29), 22, new(51, 19, 29), new(75, 6, 68));
                    break;
                case "Door":
                    Pose(0, new(21, 0, 8), new(-19, 6, -22), 26, new(57, 15, 59), new(75, 68, 23));
                    break;
            }
        }

        private void PoseFreddy(string stop)
        {
            switch (stop)
            {
                case "Stage":
                    Pose(0, Vector3.zero, new(3, 11, 0), 3, new(76, 13, 88), new(79, 0, 16));
                    foreach (var finger in fingers) Turn(finger, new(0, 80, 0));
                    break;
                case "1B":
                    Pose(-25, new(6, 0, -2), new(-12, -26, 5), 0, new(80, 3, 12), new(74, -5, 26));
                    break;
                case "4A":
                    Pose(180, new(9, -10, 3), new(-18, 10, -7), 4, new(73, -12, 27), new(68, 9, 69));
                    break;
                case "4B":
                    Pose(-8, new(16, 0, -4), new(-36, 10, 11), 8, new(63, 45, 17), new(79, -8, 12));
                    break;
                case "Door":
                    Pose(0, new(14, 0, 0), new(-10, -4, 0), 12, new(80, 43, 41), new(74, 43, 41));
                    break;
            }
        }
    }
}

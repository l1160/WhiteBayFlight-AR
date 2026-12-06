using UnityEngine;

namespace WhiteBayAR
{
    public enum FlightPhase { Ready, Takeoff, Route, ReturnReady, Landing, Complete, Outside }

    public sealed class TableFlightModel
    {
        public static readonly Vector3 Start = new Vector3(-17f, 0f, -37f);
        public static readonly Vector3[] Gates =
        {
            new Vector3(-17f, 10.6f, 35f),
            new Vector3(34f, 12.0f, 30f),
            new Vector3(49f, 10.5f, -22f),
        };
        public const float GateHorizontalRadius = 15.25f;
        public const float GateVerticalRadius = 9.5f;
        private static readonly Vector3 ApproachStart = new Vector3(-17f, 6f, -53f);
        private static readonly Vector3 Touchdown = new Vector3(-17f, 0f, -6f);

        public Vector3 Position { get; private set; }
        public float Speed { get; private set; }
        public float Heading { get; private set; }
        public float Pitch { get; private set; }
        public float Bank { get; private set; }
        public float Elapsed { get; private set; }
        public int Passed { get; private set; }
        public FlightPhase Phase { get; private set; }

        private Vector3 returnOrigin;
        private Vector3 returnNose;
        private float returnTimer;

        public TableFlightModel() => Reset();

        public void Reset()
        {
            Position = Start;
            Speed = Heading = Pitch = Bank = Elapsed = returnTimer = 0f;
            Passed = 0;
            Phase = FlightPhase.Ready;
        }

        public void StartTakeoff()
        {
            if (Phase == FlightPhase.Ready) Phase = FlightPhase.Takeoff;
        }

        public void StartLanding()
        {
            if (Phase != FlightPhase.ReturnReady) return;
            returnOrigin = Position;
            returnNose = HeadingForward(Heading);
            returnTimer = 0f;
            Phase = FlightPhase.Landing;
        }

        public void Step(Vector2 axis, float throttle, float dt)
        {
            if (Phase == FlightPhase.Ready || Phase == FlightPhase.Complete || Phase == FlightPhase.Outside) return;
            Elapsed += dt;
            if (Phase == FlightPhase.Landing)
            {
                FlyApproach(dt);
                return;
            }

            Vector3 previous = Position;
            float desiredSpeed = Mathf.Lerp(9f, 22f, Mathf.Clamp01(throttle));
            Speed = Mathf.MoveTowards(Speed, desiredSpeed, 7f * dt);
            if (Phase == FlightPhase.Takeoff)
            {
                float climb = Speed > 11f ? 4.5f : 0f;
                Pitch = Mathf.MoveTowards(Pitch, climb > 0 ? 13f : 0f, 35f * dt);
                Position += (Vector3.forward * Speed + Vector3.up * climb) * dt;
                if (Position.y >= 7.4f) Phase = FlightPhase.Route;
                else if (Position.z > 48f) Phase = FlightPhase.Outside;
                return;
            }

            Bank = Mathf.MoveTowards(Bank, axis.x * 34f, dt * 95f);
            Heading = Mathf.Repeat(Heading + Bank * 2.5f * dt, 360);
            Pitch = Mathf.MoveTowards(Pitch, axis.y * 20f, dt * 52f);
            float height = Mathf.Clamp(Position.y + Pitch * 0.30f * dt, 3.2f, 24f);
            Vector3 next = Position + HeadingForward(Heading) * Speed * dt;
            Position = new Vector3(next.x, height, next.z);

            if (Phase == FlightPhase.Route && CrossedGate(Passed, previous, Position))
            {
                Passed++;
                if (Passed == Gates.Length) Phase = FlightPhase.ReturnReady;
            }

            if (Mathf.Abs(Position.x) > 91 || Mathf.Abs(Position.z) > 96) Phase = FlightPhase.Outside;
        }

        public static Vector3 GateNormal(int gate)
        {
            Vector3 previous = gate == 0 ? Start : Gates[gate - 1];
            return Vector3.ProjectOnPlane(Gates[gate] - previous, Vector3.up).normalized;
        }

        public static bool CrossedGate(int index, Vector3 from, Vector3 to)
        {
            Vector3 center = Gates[index];
            Vector3 normal = GateNormal(index);
            float before = Vector3.Dot(from - center, normal);
            float after = Vector3.Dot(to - center, normal);
            if (before >= 0f || after < 0f) return false;
            Vector3 crossing = Vector3.LerpUnclamped(from, to, -before / (after - before));
            Vector3 offset = crossing - center;
            Vector3 lateral = Vector3.Cross(Vector3.up, normal);
            float x = Vector3.Dot(offset, lateral) / GateHorizontalRadius;
            float y = offset.y / GateVerticalRadius;
            return x * x + y * y <= 1f;
        }

        private void FlyApproach(float dt)
        {
            returnTimer += dt;
            Vector3 previous = Position;
            if (returnTimer < 6f)
            {
                float t = Mathf.Clamp01(returnTimer / 6f);
                Vector3 a = returnOrigin;
                Vector3 b = returnOrigin + returnNose * 22f + Vector3.up * 3.5f;
                Vector3 c = ApproachStart + Vector3.back * 25f + Vector3.up * 4f;
                Vector3 d = ApproachStart;
                float opposite = 1f - t;
                Position = a * (opposite * opposite * opposite) + b * (3f * opposite * opposite * t)
                    + c * (3f * opposite * t * t) + d * (t * t * t);
            }
            else
            {
                float t = Mathf.Clamp01((returnTimer - 6f) / 5f);
                Position = Vector3.Lerp(ApproachStart, Touchdown, t);
                if (t >= 1f)
                {
                    Pitch = Bank = Speed = Heading = 0f;
                    Phase = FlightPhase.Complete;
                    return;
                }
            }

            Vector3 delta = Position - previous;
            Speed = delta.magnitude / Mathf.Max(dt, 0.001f);
            Heading = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            Pitch = Mathf.Clamp(delta.y * 24f, -12f, 10f);
            Bank = Mathf.MoveTowards(Bank, 0f, 95f * dt);
        }

        private static Vector3 HeadingForward(float heading)
        {
            return Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        }
    }
}

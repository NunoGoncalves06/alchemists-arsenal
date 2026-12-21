using UnityEngine;

namespace AlchemistsArsenal.PhysicsKit
{
    /// <summary>
    /// The lag and sway of something hanging: a damped pendulum pushed about by how hard its
    /// hook is moved. Used for what is carried or hung without being a body of its own.
    /// </summary>
    public struct Swing
    {
        /// <summary>Lean, in radians: positive swings the hanging end to the right.</summary>
        public float Angle;
        public float Speed;

        private const float Gravity = 9.81f, MaxPush = 34f, MaxAngle = 1.1f, Step = 1f / 120f;

        /// <summary>Steps the pendulum; <paramref name="hookAccel"/> is the sideways acceleration of the hook.</summary>
        public void Tick(float dt, float length, float damping, float hookAccel)
        {
            hookAccel = Mathf.Clamp(hookAccel, -MaxPush, MaxPush);
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= Step)
            {
                float h = Mathf.Min(left, Step);
                Speed += (-(Gravity * Mathf.Sin(Angle) + hookAccel * Mathf.Cos(Angle)) / length - damping * Speed) * h;
                Angle = Mathf.Clamp(Angle + Speed * h, -MaxAngle, MaxAngle);
            }
        }
    }
}

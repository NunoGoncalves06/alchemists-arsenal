using System;
using UnityEngine;

namespace AlchemistsArsenal.PhysicsKit
{
    /// <summary>One collision, measured.</summary>
    public readonly struct Impact
    {
        /// <summary>Closing speed along the contact normal (m/s). What a strike "feels" like.</summary>
        public readonly float Speed;
        /// <summary>Sum of the solver's normal impulses at the contacts (N·s).</summary>
        public readonly float Impulse;
        /// <summary>How fast this body was moving up or down when it touched (m/s, always positive): what a blow from above is measured by.</summary>
        public readonly float Vertical;
        public readonly Vector2 Point;
        public readonly Collider2D Other;

        public Impact(float speed, float impulse, Vector2 point, Collider2D other, float vertical = 0f)
        {
            Speed = speed; Impulse = impulse; Point = point; Other = other; Vertical = vertical;
        }
    }

    /// <summary>
    /// Raises <see cref="OnImpact"/> for every collision this body starts, with how
    /// hard it hit. The mortar reads pestle strikes from it; the flask reads the cork
    /// seating. Measuring the real contact (rather than a timing bar) is what makes
    /// "strike cleanly" a physical skill.
    /// </summary>
    [DisallowMultipleComponent]
    public class ImpactSensor2D : MonoBehaviour
    {
        [Tooltip("Collisions slower than this (m/s) are resting contact, not impacts.")]
        [SerializeField] private float minSpeed = 0.4f;
        [SerializeField] private int layerMask = ~0;

        private readonly ContactPoint2D[] _contacts = new ContactPoint2D[8];

        public event Action<ImpactSensor2D, Impact> OnImpact;

        // Thin loose things (a leaf) already brake a fast body in the step that reports their touch,
        // so the fall is also read from just before it.
        private Rigidbody2D _rb;
        private float _fall, _fallBefore;

        private void Awake() => _rb = GetComponent<Rigidbody2D>();

        private void FixedUpdate()
        {
            _fallBefore = _fall;
            _fall = _rb != null ? Mathf.Max(0f, -_rb.linearVelocity.y) : 0f;
        }

        public void Configure(int acceptLayers, float minimumSpeed)
        {
            layerMask = acceptLayers;
            minSpeed = minimumSpeed;
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (c.collider == null || ((1 << c.collider.gameObject.layer) & layerMask) == 0) return;

            int n = c.GetContacts(_contacts);
            float impulse = 0f, speed = 0f;
            Vector2 point = n > 0 ? _contacts[0].point : (Vector2)transform.position;
            for (int i = 0; i < n; i++)
            {
                impulse += _contacts[i].normalImpulse;
                speed = Mathf.Max(speed, Mathf.Abs(Vector2.Dot(c.relativeVelocity, _contacts[i].normal)));
            }
            if (n == 0) speed = c.relativeVelocity.magnitude;
            float vertical = Mathf.Max(Mathf.Abs(c.relativeVelocity.y), _fall, _fallBefore);
            if (Mathf.Max(speed, vertical) < minSpeed) return;   // a leaf has often taken the speed out of the contact already

            OnImpact?.Invoke(this, new Impact(speed, impulse, point, c.collider, vertical));
        }
    }
}

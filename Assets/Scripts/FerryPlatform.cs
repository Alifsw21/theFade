using UnityEngine;

// Set the deck velocity before Hue samples the ground in the same physics step.
[DefaultExecutionOrder(-60)]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class FerryPlatform : MonoBehaviour
{
    private Rigidbody2D body;
    [SerializeField] private float leftDock;
    [SerializeField] private float rightDock;
    private bool headingRight = true;
    private float holdTime = .95f;
    private const float Speed = 3.8f;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    private void FixedUpdate()
    {
        if (holdTime > 0f)
        {
            holdTime -= Time.fixedDeltaTime;
            body.linearVelocity = Vector2.zero;
            return;
        }

        float distance = (headingRight ? rightDock : leftDock) - body.position.x;
        if (Mathf.Abs(distance) < .001f)
        {
            body.linearVelocity = Vector2.zero;
            headingRight = !headingRight;
            holdTime = .95f;
            return;
        }

        body.linearVelocity = Vector2.right * Mathf.Clamp(distance / Time.fixedDeltaTime, -Speed, Speed);
    }
}

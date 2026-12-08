using UnityEngine;

// A Fade stone gives Hue time to jump again before losing its shape.
public sealed class FadeStone : MonoBehaviour
{
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private BoxCollider2D surface;
    [SerializeField] private PlayerMovement hue;
    [SerializeField] private float warningDuration;
    private float collapseAt = -1f;
    private float returnAt;

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collapseAt >= 0f || collision.rigidbody == null ||
            collision.rigidbody.gameObject != hue.gameObject)
            return;

        for (int i = 0; i < collision.contactCount; i++)
            if (collision.GetContact(i).normal.y < -.7f)
            {
                collapseAt = Time.time + warningDuration;
                break;
            }
    }

    private void FixedUpdate()
    {
        if (collapseAt < 0f) return;
        if (surface.enabled)
        {
            float remaining = collapseAt - Time.time;
            art.color = Color.Lerp(new Color(.56f, .36f, .65f), Color.white,
                Mathf.Clamp01(remaining / warningDuration));
            art.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 42f) * .038f, -.05f);
            if (remaining > 0f) return;
            art.enabled = surface.enabled = false;
            returnAt = Time.time + 1.6f;
        }
        else if (Time.time >= returnAt)
        {
            Vector2 offset = hue.transform.position - transform.position;
            if (Mathf.Abs(offset.x) < surface.size.x * .5f + .35f && Mathf.Abs(offset.y) < .65f) return;
            collapseAt = -1f;
            art.color = Color.white;
            art.transform.localPosition = Vector3.down * .05f;
            art.enabled = surface.enabled = true;
        }
    }
}

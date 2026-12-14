using UnityEngine;

[DefaultExecutionOrder(100)]
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class PanoramaBackdrop : MonoBehaviour
{
    [SerializeField] private float startX = 1.8f;
    [SerializeField] private float endX = 42.6f;
    private Camera sceneCamera;
    private SpriteRenderer backdrop;

    private void OnEnable()
    {
        sceneCamera = GetComponentInParent<Camera>();
        backdrop = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (!sceneCamera || !backdrop.sprite)
            return;

        float height = 2f * sceneCamera.orthographicSize;
        float width = height * sceneCamera.aspect;
        Vector2 size = backdrop.sprite.bounds.size;
        float scale = Mathf.Max(width / size.x, height / size.y);
        float travel = Mathf.InverseLerp(startX, endX, sceneCamera.transform.position.x);
        float offset = (.5f - travel) * (size.x * scale - width);
        transform.localScale = new Vector3(scale, scale, 1f);
        transform.localPosition = new Vector3(offset, 0f, 20f);
    }
}

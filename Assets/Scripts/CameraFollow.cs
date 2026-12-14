using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private float FollowSpeed = 2f;
    [SerializeField] private float yOffset = 1f;
    [SerializeField] private Transform target;

    private void LateUpdate()
    {
        Vector3 newPos = new Vector3(
            target.position.x,
            target.position.y + yOffset,
            -10f
        );

        transform.position = Vector3.Lerp(
            transform.position,
            newPos,
            1f - Mathf.Exp(-FollowSpeed * Time.deltaTime)
        );
    }
}

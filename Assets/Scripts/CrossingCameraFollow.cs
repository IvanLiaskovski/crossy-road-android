using UnityEngine;

public class CrossingCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float minFollowZ = 0f;
    [SerializeField] private float maxFollowZ = 10f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;

    private float startZ;
    private float velocity;

    private void Awake()
    {
        startZ = transform.position.z;
    }

    public void SetLastFollowRow(int row)
    {
        maxFollowZ = row;
    }

    private void LateUpdate()
    {
        if (player == null)
            return;

        float distance = Mathf.Clamp(player.position.z, minFollowZ, maxFollowZ) - minFollowZ;
        Vector3 position = transform.position;
        position.z = Mathf.SmoothDamp(position.z, startZ + distance, ref velocity, smoothTime);
        transform.position = position;
    }
}

using UnityEngine;

public class CrossingTrainLane : MonoBehaviour
{
    [SerializeField] private GridPlayerMovement player;
    [SerializeField] private GameObject trainPrefab;
    [SerializeField] private Renderer[] signalBars;
    [SerializeField] private Material clearMaterial;
    [SerializeField] private Material stopMaterial;
    [SerializeField, Min(0.1f)] private float speed = 20f;
    [SerializeField, Min(0.1f)] private float trainLength = 6f;
    [SerializeField, Min(0f)] private float clearSeconds = 4f;
    [SerializeField, Min(0.1f)] private float warningSeconds = 0.55f;
    [SerializeField, Min(0f)] private float phaseOffset;
    [SerializeField] private bool travelsLeft;

    private const float TrackEnd = 36f;
    private const float CrossingHalfWidth = 3.5f;
    private const float CollisionRowHalfWidth = 0.65f;
    private const float PlayerHalfWidth = 0.3f;

    private Transform train;
    private float elapsed;
    private bool stopSignal;
    private bool trainWasPassing;

    public void Configure(GridPlayerMovement target, float offset, bool moveLeft)
    {
        player = target;
        phaseOffset = offset;
        travelsLeft = moveLeft;
    }

    private void Start()
    {
        if (player == null || trainPrefab == null)
        {
            enabled = false;
            return;
        }

        train = Instantiate(trainPrefab, transform).transform;
        if (travelsLeft)
            train.localRotation = Quaternion.Euler(0f, 180f, 0f);

        train.gameObject.SetActive(false);
        elapsed = phaseOffset;
        SetStopSignal(false);
    }

    private void LateUpdate()
    {
        if (player.IsRunOver)
            return;

        float passSeconds = TrackEnd * 2f / speed;
        elapsed = Mathf.Repeat(elapsed + Time.deltaTime, clearSeconds + passSeconds);
        float travelTime = elapsed - clearSeconds;
        bool passing = travelTime >= 0f;
        float trainX = -TrackEnd + travelTime * speed;
        float crossingReach = CrossingHalfWidth + trainLength * 0.5f + PlayerHalfWidth;
        bool shouldStop = trainX >= -crossingReach - speed * warningSeconds &&
                          trainX <= crossingReach;
        if (shouldStop != stopSignal)
            SetStopSignal(shouldStop);

        if (passing)
        {
            float direction = travelsLeft ? -1f : 1f;
            float nextX = direction * trainX;
            float previousX = trainWasPassing ? train.localPosition.x : -direction * TrackEnd;
            train.localPosition = new Vector3(nextX, 0f, 0f);
            CheckForHit(previousX, nextX);
        }

        if (passing != trainWasPassing)
            train.gameObject.SetActive(passing);

        trainWasPassing = passing;
    }

    private void SetStopSignal(bool stop)
    {
        stopSignal = stop;
        Material material = stop ? stopMaterial : clearMaterial;
        foreach (Renderer signal in signalBars)
            signal.sharedMaterial = material;
    }

    private void CheckForHit(float previousX, float nextX)
    {
        Vector3 position = transform.InverseTransformPoint(player.transform.position);
        float padding = trainLength * 0.5f + PlayerHalfWidth;
        if (Mathf.Abs(position.z) < CollisionRowHalfWidth &&
            position.x > Mathf.Min(previousX, nextX) - padding &&
            position.x < Mathf.Max(previousX, nextX) + padding)
        {
            player.EndRun();
        }
    }
}

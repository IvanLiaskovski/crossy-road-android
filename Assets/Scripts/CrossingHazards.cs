using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class CrossingHazards : MonoBehaviour
{
    [SerializeField] private GridPlayerMovement player;
    [SerializeField] private GameObject carPrefab;
    [SerializeField, Min(0.1f)] private float carLength = 1.45f;
    [SerializeField] private GameObject truckPrefab;
    [SerializeField, Min(0.1f)] private float truckLength = 2.6f;
    [SerializeField] private GameObject logPrefab;
    [SerializeField, Min(0.1f)] private float logLength = 2.7f;
    [SerializeField] private GameObject lilyPrefab;
    [SerializeField, Min(0.1f)] private float lilyLength = 1.45f;
    [SerializeField] private float platformDeckHeight = 0.12f;
    [SerializeField, Min(0f)] private float logSinkDepth = 0.09f;
    [SerializeField, Min(0f)] private float lilySinkDepth = 0.055f;
    [FormerlySerializedAs("logSinkTime")]
    [SerializeField, Min(0.01f)] private float platformSinkTime = 0.09f;
    [FormerlySerializedAs("logRecoveryTime")]
    [SerializeField, Min(0.01f)] private float platformRecoveryTime = 0.2f;

    private const float TrafficPatternLength = 12f;
    private const int TrafficPatternRepeats = 6;
    private const float LoopLength = TrafficPatternLength * TrafficPatternRepeats;
    private const float LoopMin = -LoopLength * 0.5f;
    private const float RiverEdge = 3.5f;

    private sealed class Obstacle
    {
        public Transform Root;
        public Transform Section;
        public int Row;
        public float Speed;
        public float HalfLength;
        public bool IsPlatform;
        public float SinkDepth;
        public float VerticalVelocity;
        public float DeltaX;
        public bool Wrapped;
    }

    private readonly List<Obstacle> obstacles = new();
    private readonly HashSet<int> riverRows = new();
    private Obstacle riddenPlatform;
    private float groundHeight;

    private void Start()
    {
        if (player == null)
        {
            enabled = false;
            return;
        }

        groundHeight = player.transform.position.y;
        AddLane(2, 1.8f, -4f, 2, carPrefab, carLength);
        AddLane(4, -2.2f, 2f, 2, carPrefab, carLength, truckPrefab, truckLength);
        int firstLilyRow = Random.Range(5, 8);
        AddRiverLane(5, 1.25f, -1.5f, firstLilyRow);
        AddRiverLane(6, -1.35f, 0.9f, firstLilyRow);
        AddRiverLane(7, 1.05f, -0.3f, firstLilyRow);
        AddLane(8, 2f, -2f, 2, carPrefab, carLength);
        AddLane(10, -2.5f, 4f, 2, carPrefab, carLength, truckPrefab, truckLength);
        AddLane(11, 1.6f, -0.5f, 2, carPrefab, carLength);
        int secondLilyRow = Random.Range(12, 15);
        AddRiverLane(12, -1.15f, 1.2f, secondLilyRow);
        AddRiverLane(13, 1.4f, -2.2f, secondLilyRow);
        AddRiverLane(14, -1.1f, 0.3f, secondLilyRow);
    }

    public void AddGeneratedRoad(Transform section, int firstRow)
    {
        float direction = Random.Range(0, 2) == 0 ? -1f : 1f;
        AddLane(firstRow, direction * Random.Range(1.7f, 2.4f), Random.Range(-6f, 6f),
            2, carPrefab, carLength, section: section);
        AddLane(firstRow + 2, -direction * Random.Range(1.8f, 2.6f), Random.Range(-6f, 6f),
            2, carPrefab, carLength, truckPrefab, truckLength, section: section);
    }

    public void AddGeneratedRiver(Transform section, int firstRow)
    {
        int lilyRow = firstRow + Random.Range(0, 3);
        float direction = Random.Range(0, 2) == 0 ? -1f : 1f;
        for (int offset = 0; offset < 3; offset++)
        {
            float speed = (offset == 1 ? -direction : direction) * Random.Range(0.9f, 1.4f);
            AddRiverLane(firstRow + offset, speed, Random.Range(-2f, 2f), lilyRow, section);
        }
    }

    public void RemoveGeneratedSection(Transform section, int firstRow, int lastRow)
    {
        obstacles.RemoveAll(obstacle => obstacle.Section == section);
        for (int row = firstRow; row <= lastRow; row++)
            riverRows.Remove(row);
    }

    private void AddRiverLane(int row, float speed, float firstX, int lilyRow, Transform section = null)
    {
        riverRows.Add(row);
        if (row != lilyRow || lilyPrefab == null)
        {
            AddLane(row, speed, firstX, 3, logPrefab, logLength, isPlatform: true, sinkDepth: logSinkDepth, section: section);
            return;
        }

        int mainColumn = Random.Range(-1, 2);
        AddLily(row, mainColumn, section);
        if (Random.Range(0, 2) == 1)
        {
            int sideColumn = mainColumn == 0 ? (Random.Range(0, 2) == 0 ? -2 : 2) : -2 * mainColumn;
            AddLily(row, sideColumn, section);
        }
    }

    private void AddLily(int row, int column, Transform section)
    {
        AddLane(row, 0f, column, 1, lilyPrefab, lilyLength, isPlatform: true, sinkDepth: lilySinkDepth, section: section);
    }

    private void AddLane(int row, float speed, float firstX, int count,
        GameObject prefab, float length, GameObject alternatePrefab = null,
        float alternateLength = 0f, bool isPlatform = false, float sinkDepth = 0f, Transform section = null)
    {
        int spawnCount = speed == 0f ? count : count * TrafficPatternRepeats;
        for (int index = 0; index < spawnCount; index++)
        {
            bool useAlternate = alternatePrefab != null && index % count == count - 1;
            GameObject selectedPrefab = useAlternate ? alternatePrefab : prefab;
            if (selectedPrefab == null)
                continue;

            Transform root = Instantiate(selectedPrefab, section != null ? section : transform).transform;
            root.localPosition = new Vector3(
                WrapX(firstX + index * TrafficPatternLength / count), 0f, row);
            if (!isPlatform && speed < 0f)
                root.localRotation = Quaternion.Euler(0f, 180f, 0f);

            obstacles.Add(new Obstacle
            {
                Root = root,
                Section = section,
                Row = row,
                Speed = speed,
                HalfLength = (useAlternate ? alternateLength : length) * 0.5f,
                IsPlatform = isPlatform,
                SinkDepth = sinkDepth
            });
        }
    }


    private void LateUpdate()
    {
        if (player.IsRunOver)
            return;

        foreach (Obstacle obstacle in obstacles)
        {
            if (obstacle.Speed == 0f)
                continue;

            Vector3 position = obstacle.Root.localPosition;
            obstacle.DeltaX = obstacle.Speed * Time.deltaTime;
            float nextX = position.x + obstacle.DeltaX;
            position.x = WrapX(nextX);
            obstacle.Wrapped = nextX < LoopMin || nextX >= LoopMin + LoopLength;
            obstacle.Root.localPosition = position;
        }

        UpdatePlayerOnHazards();
        UpdatePlatformBuoyancy();

        if (riddenPlatform != null)
        {
            Vector3 position = player.transform.position;
            position.y = groundHeight + platformDeckHeight + riddenPlatform.Root.localPosition.y;
            player.transform.position = position;
        }
    }

    private void UpdatePlayerOnHazards()
    {
        Vector3 playerPosition = player.transform.position;
        foreach (Obstacle obstacle in obstacles)
        {
            if (!obstacle.IsPlatform &&
                Mathf.Abs(playerPosition.z - obstacle.Row) < 0.65f &&
                Mathf.Abs(playerPosition.x - obstacle.Root.position.x) < obstacle.HalfLength + 0.3f)
            {
                EndRun();
                return;
            }
        }

        if (player.IsJumping || !riverRows.Contains(Mathf.RoundToInt(playerPosition.z)))
        {
            riddenPlatform = null;
            return;
        }

        if (riddenPlatform != null)
        {
            playerPosition.x += riddenPlatform.DeltaX;
            if (riddenPlatform.Wrapped || Mathf.Abs(playerPosition.x) >= RiverEdge)
            {
                EndRun();
                return;
            }
        }
        else
        {
            foreach (Obstacle obstacle in obstacles)
            {
                if (obstacle.IsPlatform &&
                    Mathf.Abs(playerPosition.z - obstacle.Row) < 0.1f &&
                    Mathf.Abs(playerPosition.x - obstacle.Root.position.x) <= obstacle.HalfLength)
                {
                    riddenPlatform = obstacle;
                    break;
                }
            }

            if (riddenPlatform == null)
            {
                EndRun();
                return;
            }
        }

        player.transform.position = playerPosition;
    }

    private void UpdatePlatformBuoyancy()
    {
        foreach (Obstacle obstacle in obstacles)
        {
            if (obstacle.SinkDepth <= 0f)
                continue;

            bool isOccupied = obstacle == riddenPlatform;
            Vector3 position = obstacle.Root.localPosition;
            if (!isOccupied && position.y == 0f)
                continue;

            position.y = Mathf.SmoothDamp(position.y, isOccupied ? -obstacle.SinkDepth : 0f,
                ref obstacle.VerticalVelocity, isOccupied ? platformSinkTime : platformRecoveryTime);
            obstacle.Root.localPosition = position;
        }
    }

    private void EndRun()
    {
        riddenPlatform = null;
        player.EndRun();
    }

    private static float WrapX(float x)
    {
        return LoopMin + Mathf.Repeat(x - LoopMin, LoopLength);
    }
}

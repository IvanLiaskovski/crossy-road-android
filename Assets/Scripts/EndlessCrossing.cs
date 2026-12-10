using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class EndlessCrossing : MonoBehaviour
{
    [SerializeField] private GridPlayerMovement player;
    [SerializeField] private CrossingCameraFollow cameraFollow;
    [SerializeField] private CrossingHazards hazards;
    [SerializeField] private CrossingTrainLane railCrossingPrefab;
    [SerializeField] private Mesh cubeMesh;
    [SerializeField] private Material grass;
    [SerializeField] private Material asphalt;
    [SerializeField] private Material water;
    [SerializeField] private Material grid;
    [SerializeField] private Material roadMarking;
    [SerializeField] private int firstGeneratedRow = 30;

    private const int RowsPerSection = 5;
    private const int RowsAhead = 36;
    private const int RowsKeptBehind = 48;
    private const int RearViewBuffer = 30;
    private const float TerrainWidth = 60f;
    private const int BoardWidth = 7;

    private enum SectionType { Road, River, Rail }

    private readonly Queue<(GameObject Root, int FirstRow)> sections = new();
    private SectionType previousType;
    private int nextRow;
    private int furthestRow;
    private int firstPlayableRow;

    private void Start()
    {
        if (player == null || cameraFollow == null || hazards == null || railCrossingPrefab == null || cubeMesh == null)
        {
            enabled = false;
            return;
        }

        nextRow = firstGeneratedRow;
        previousType = (SectionType)Random.Range(0, 3);
        UpdateSections();
    }

    private void Update()
    {
        if (!player.IsRunOver)
            UpdateSections();
    }

    private void UpdateSections()
    {
        furthestRow = Mathf.Max(furthestRow, Mathf.FloorToInt(player.transform.position.z));
        while (nextRow <= furthestRow + RowsAhead)
        {
            SectionType type = (SectionType)(((int)previousType + Random.Range(1, 3)) % 3);
            BuildSection(nextRow, type);
            previousType = type;
            nextRow += RowsPerSection;
        }

        while (sections.Count > 0 && sections.Peek().FirstRow + RowsPerSection <= furthestRow - RowsKeptBehind)
        {
            var section = sections.Dequeue();
            int lastRow = section.FirstRow + RowsPerSection - 1;
            hazards.RemoveGeneratedSection(section.Root.transform, section.FirstRow, lastRow);
            Destroy(section.Root);
            firstPlayableRow = lastRow + 1 + RearViewBuffer;
        }

        player.SetRowBounds(firstPlayableRow, nextRow - 1);
        cameraFollow.SetLastFollowRow(nextRow - 1);
    }

    private void BuildSection(int firstRow, SectionType type)
    {
        GameObject section = new GameObject($"{type} rows {firstRow}–{firstRow + RowsPerSection - 1}");
        section.transform.SetParent(transform, false);
        Transform root = section.transform;
        int middleRow = firstRow + 2;
        if (type == SectionType.Rail)
        {
            AddSurface(root, "Grass", firstRow, RowsPerSection, grass);
            CrossingTrainLane rail = Instantiate(railCrossingPrefab, new Vector3(0f, 0f, middleRow),
                Quaternion.identity, root);
            rail.Configure(player, Random.Range(0f, 4f), Random.Range(0, 2) == 0);
        }
        else
        {
            AddSurface(root, "Near Verge", firstRow, 1, grass);
            AddSurface(root, "Far Verge", firstRow + 4, 1, grass);
            if (type == SectionType.River)
            {
                AddSurface(root, "Water", firstRow + 1, 3, water, -0.09f);
                hazards.AddGeneratedRiver(root, firstRow + 1);
            }
            else
            {
                AddSurface(root, "Asphalt", firstRow + 1, 3, asphalt);
                hazards.AddGeneratedRoad(root, firstRow + 1);
                for (int x = -28; x <= 28; x += 4)
                {
                    AddBlock(root, "Lane Marking", roadMarking, new Vector3(x, 0.012f, middleRow),
                        new Vector3(1.35f, 0.02f, 0.06f));
                }
            }
        }

        AddGrid(root, firstRow);
        sections.Enqueue((section, firstRow));
    }

    private void AddSurface(Transform root, string name, int firstRow, int rowCount, Material material,
        float surfaceHeight = 0f)
    {
        float center = firstRow + (rowCount - 1) * 0.5f;
        AddBlock(root, name, material, new Vector3(0f, surfaceHeight - 0.15f, center),
            new Vector3(TerrainWidth, 0.3f, rowCount));
    }

    private void AddGrid(Transform root, int firstRow)
    {
        for (int column = 0; column <= BoardWidth; column++)
        {
            AddBlock(root, "Column Boundary", grid,
                new Vector3(column - BoardWidth * 0.5f, 0.004f, firstRow + 2),
                new Vector3(0.024f, 0.008f, RowsPerSection));
        }

        for (int offset = 0; offset < RowsPerSection; offset++)
        {
            AddBlock(root, "Row Boundary", grid,
                new Vector3(0f, 0.005f, firstRow + offset + 0.5f),
                new Vector3(BoardWidth, 0.01f, 0.024f));
        }
    }

    private void AddBlock(Transform root, string name, Material material, Vector3 position, Vector3 scale)
    {
        GameObject block = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        block.transform.SetParent(root, false);
        block.transform.localPosition = position;
        block.transform.localScale = scale;
        block.GetComponent<MeshFilter>().sharedMesh = cubeMesh;
        MeshRenderer renderer = block.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}

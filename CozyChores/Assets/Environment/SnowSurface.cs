using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SnowSurface : MonoBehaviour
{
    [Header("Surface Size")]
    [Min(0.1f)] public float width = 10f;
    [Min(0.1f)] public float length = 10f;

    [Header("Mesh Resolution")]
    [Min(2)] public int resolutionX = 128;
    [Min(2)] public int resolutionZ = 128;

    [Min(0f)] public float snowDepth = 0.25f;
    [Min(0f)] public float maxSnowDepth = 2f;

    public float groundLevel = 0f;

    [Min(0.001f)] public float clearDepthOffset = 0.05f;

    public Material snowMaterial;

    [Header("Brush")] public float brushRadius = 0.35f;
    public float brushStrength = 1f;

    [Header("Camera")] public Camera mainCamera;

    private InputSystem_Actions _inputActions;

    private Mesh _mesh;
    private Vector3[] _vertices;
    private float[] _heights;

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        _inputActions.Player.Enable();
    }

    private void OnDisable()
    {
        _inputActions.Player.Disable();
    }

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        GenerateMesh();
    }

    private float GetVertexHeight(float depth)
    {
        if (depth <= 0.0001f)
            return groundLevel - clearDepthOffset;

        return groundLevel + depth;
    }

    public void GenerateMesh()
    {
        if (_mesh != null)
        {
            if (Application.isPlaying)
                Destroy(_mesh);
            else
                DestroyImmediate(_mesh);
        }

        _mesh = new Mesh();
        _mesh.name = "Dynamic Snow";
        _mesh.indexFormat = IndexFormat.UInt32;
        _mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = _mesh;
        GetComponent<MeshRenderer>().sharedMaterial = snowMaterial;

        int countX = resolutionX + 1;
        int countZ = resolutionZ + 1;

        _vertices = new Vector3[countX * countZ];
        _heights = new float[countX * countZ];

        Vector2[] uv = new Vector2[_vertices.Length];

        int[] triangles = new int[resolutionX * resolutionZ * 6];

        float stepX = width / resolutionX;
        float stepZ = length / resolutionZ;

        for (int z = 0; z < countZ; z++)
        {
            for (int x = 0; x < countX; x++)
            {
                int i = z * countX + x;

                _heights[i] = Mathf.Clamp(snowDepth, 0f, maxSnowDepth);

                _vertices[i] = new Vector3(
                    x * stepX - width / 2f,
                    GetVertexHeight(_heights[i]),
                    z * stepZ - length / 2f
                );

                uv[i] = new Vector2(
                    (float)x / resolutionX,
                    (float)z / resolutionZ
                );
            }
        }

        int t = 0;

        for (int z = 0; z < resolutionZ; z++)
        {
            for (int x = 0; x < resolutionX; x++)
            {
                int i = z * countX + x;

                triangles[t++] = i;
                triangles[t++] = i + countX;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + countX;
                triangles[t++] = i + countX + 1;
            }
        }

        _mesh.vertices = _vertices;
        _mesh.triangles = triangles;
        _mesh.uv = uv;

        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    public void ModifySnow(Vector3 worldPosition, float radius, float amount)
    {
        if (_mesh == null || radius <= 0f)
            return;

        Vector3 local = transform.InverseTransformPoint(worldPosition);

        bool changed = false;

        for (int i = 0; i < _vertices.Length; i++)
        {
            float dx = _vertices[i].x - local.x;
            float dz = _vertices[i].z - local.z;

            float distance = Mathf.Sqrt(dx * dx + dz * dz);

            if (distance > radius)
                continue;

            float falloff = Mathf.Clamp01((1f - distance / radius) * 3f);

            float newHeight = Mathf.Clamp(_heights[i] + amount * falloff, 0f, maxSnowDepth);

            if (_heights[i] == newHeight)
                continue;

            _heights[i] = newHeight;
            _vertices[i].y = GetVertexHeight(newHeight);

            changed = true;
        }

        if (!changed)
            return;

        _mesh.vertices = _vertices;
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    private void Update()
    {
        if (mainCamera == null || _mesh == null)
            return;

        Vector2 mousePosition = _inputActions.Player.Point.ReadValue<Vector2>();

        bool remove = _inputActions.Player.RemoveSnow.IsPressed();

        bool add = _inputActions.Player.AddSnow.IsPressed();

        if (!remove && !add)
            return;

        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        Vector3 groundPosition = transform.TransformPoint(new Vector3(0f, groundLevel, 0f));

        Plane groundPlane = new Plane(transform.up, groundPosition);

        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 point = ray.GetPoint(distance);

            float amount = brushStrength * Time.deltaTime;

            ModifySnow(point, brushRadius, remove ? -amount : amount);
        }
    }

    private void OnDestroy()
    {
        _inputActions?.Dispose();
        if (_mesh == null)
            return;

        if (Application.isPlaying)
            Destroy(_mesh);
        else
            DestroyImmediate(_mesh);
    }
}
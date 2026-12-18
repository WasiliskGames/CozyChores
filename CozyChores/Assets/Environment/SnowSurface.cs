using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SnowSurface : MonoBehaviour
{
    private const float BaseSize = 10f;

    [Header("Mesh Settings")]
    [Min(0.01f)]
    [SerializeField] private float cellSize = 0.05f;

    [Min(2)]
    [SerializeField] private int maxResolution = 512;

    [SerializeField] private Material snowMaterial;

    [Header("Snow Settings")]
    [Min(0f)]
    [SerializeField] private float snowDepth = 0.25f;

    [Min(0f)]
    [SerializeField] private float maxSnowDepth = 2f;

    [Min(0.001f)]
    [SerializeField] private float clearDepthOffset = 0.05f;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Snow Exclusion Settings")]
    [SerializeField, Min(0.001f)] private float compressedSnowDepth = 0.02f;
    [SerializeField, Min(0.01f)] private float exclusionBlendDistance = 0.3f;
    private float[] _exclusionWeights;
    [SerializeField] private LayerMask exclusionLayer;

    [SerializeField] private float raycastStartHeight = 50f;
    [SerializeField] private float raycastDistance = 100f;

    [Header("Debug Brush")]
    [SerializeField] private bool enableDebugBrush = true;

    [SerializeField] private float brushRadius = 0.4f;
    [SerializeField] private float brushStrength = 1f;
    [SerializeField] private Camera mainCamera;

    private Mesh _mesh;

    private Vector3[] _vertices;

    private float[] _groundHeights;
    private float[] _snowHeights;

    private bool[] _validVertices;

    private int _resolutionX;
    private int _resolutionZ;

    private float _stepX;
    private float _stepZ;

    private InputSystem_Actions _inputActions;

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
    
    public void GenerateMesh()
    {
        ReleaseMesh();
        Physics.SyncTransforms();

        float worldWidth = transform.TransformVector(Vector3.right * BaseSize).magnitude;
        float worldLength = transform.TransformVector(Vector3.forward * BaseSize).magnitude;

        _resolutionX = Mathf.Clamp(Mathf.CeilToInt(worldWidth / cellSize), 2, maxResolution);
        _resolutionZ = Mathf.Clamp(Mathf.CeilToInt(worldLength / cellSize), 2, maxResolution);

        _stepX = BaseSize / _resolutionX;
        _stepZ = BaseSize / _resolutionZ;

        int countX = _resolutionX + 1;
        int countZ = _resolutionZ + 1;

        int vertexCount = countX * countZ;

        _vertices = new Vector3[vertexCount];

        _groundHeights = new float[vertexCount];
        _snowHeights = new float[vertexCount];

        _validVertices = new bool[vertexCount];
        _exclusionWeights = new float[vertexCount];

        Vector2[] uv = new Vector2[vertexCount];

        int[] triangles =
            new int[_resolutionX * _resolutionZ * 6];

        for (int z = 0; z < countZ; z++)
        {
            for (int x = 0; x < countX; x++)
            {
                int i = z * countX + x;
                float localX = x * _stepX - BaseSize / 2f;
                float localZ = z * _stepZ - BaseSize / 2f;
                Vector3 localPosition = new Vector3(localX, 0f, localZ);
                Vector3 worldPosition = transform.TransformPoint(localPosition);
                
                bool hasGround = TryGetGroundHeight(worldPosition, out float groundY);
                _groundHeights[i] = groundY;
                Vector3 groundPoint = transform.TransformPoint(new Vector3(localX, groundY, localZ));
                
                _validVertices[i] = hasGround;
                _exclusionWeights[i] = hasGround ? GetExclusionWeight(groundPoint) : 0f;
                _snowHeights[i] = hasGround ? Mathf.Lerp(snowDepth, compressedSnowDepth, _exclusionWeights[i]) : 0f;
                _vertices[i] = new Vector3(localX, GetVertexHeight(i), localZ);
                
                uv[i] = new Vector2((float)x / _resolutionX, (float)z / _resolutionZ);
            }
        }

        int t = 0;

        for (int z = 0; z < _resolutionZ; z++)
        {
            for (int x = 0; x < _resolutionX; x++)
            {
                int a = z * countX + x;
                int b = a + 1;
                int c = a + countX;
                int d = c + 1;

                if (_validVertices[a] &&
                    _validVertices[c] &&
                    _validVertices[b])
                {
                    triangles[t++] = a;
                    triangles[t++] = c;
                    triangles[t++] = b;
                }

                if (_validVertices[b] &&
                    _validVertices[c] &&
                    _validVertices[d])
                {
                    triangles[t++] = b;
                    triangles[t++] = c;
                    triangles[t++] = d;
                }
            }
        }

        System.Array.Resize(ref triangles, t);

        _mesh = new Mesh
        {
            name = "Dynamic Snow",
            indexFormat = IndexFormat.UInt32
        };

        _mesh.MarkDynamic();

        _mesh.vertices = _vertices;
        _mesh.triangles = triangles;
        _mesh.uv = uv;

        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = _mesh;
        GetComponent<MeshRenderer>().sharedMaterial = snowMaterial;
    }

    private bool TryGetGroundHeight(Vector3 worldPosition, out float height)
    {
        Vector3 origin = worldPosition + Vector3.up * raycastStartHeight;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, raycastDistance, groundLayer, QueryTriggerInteraction.Ignore))
        {
            height = transform.InverseTransformPoint(hit.point).y;
            return true;
        }

        height = 0f;
        return false;
    }

    private float GetExclusionWeight(Vector3 worldPosition)
    {
        Vector3 bottom = worldPosition + Vector3.down * 50f;
        Vector3 top = worldPosition + Vector3.up * 50f;

        if (Physics.CheckCapsule(bottom, top, 0.01f, exclusionLayer, QueryTriggerInteraction.Collide))
        {
            return 1f;
        }

        const int steps = 8;

        for (int i = 1; i <= steps; i++)
        {
            float radius =
                exclusionBlendDistance * i / steps;

            if (Physics.CheckCapsule(
                    bottom,
                    top,
                    radius,
                    exclusionLayer,
                    QueryTriggerInteraction.Collide))
            {
                float t = (float)i / steps;

                return 1f - Mathf.SmoothStep(0f, 1f, t);
            }
        }

        return 0f;
    }

    private float GetVertexHeight(int index)
    {
        float ground = _groundHeights[index] + 0.03f;
        float snow = _snowHeights[index];

        float verticalScale = transform.TransformVector(Vector3.up).magnitude;

        verticalScale = Mathf.Max(verticalScale, 0.0001f);

        if (snow <= 0.0001f)
        {
            return ground - clearDepthOffset / verticalScale;
        }

        return ground + snow / verticalScale;
    }

    public void ModifySnow(Vector3 worldPosition, float radius, float amount)
    {
        if (_mesh == null || radius <= 0f)
            return;

        bool changed = false;

        for (int i = 0; i < _vertices.Length; i++)
        {
            if (!_validVertices[i] || _exclusionWeights[i] >= 0.999f)
                continue;

            Vector3 vertexWorld = transform.TransformPoint(_vertices[i]);

            float dx = vertexWorld.x - worldPosition.x;
            float dz = vertexWorld.z - worldPosition.z;

            float sqrDistance = dx * dx + dz * dz;

            if (sqrDistance > radius * radius)
                continue;

            float distance = Mathf.Sqrt(sqrDistance);

            float falloff = Mathf.Clamp01(
                (1f - distance / radius) * 3f
            );

            float influence = 1f - _exclusionWeights[i];

            float newDepth = Mathf.Clamp(_snowHeights[i] + amount * falloff * influence, 0f, maxSnowDepth);

            if (_snowHeights[i] == newDepth)
                continue;

            _snowHeights[i] = newDepth;

            _vertices[i].y = GetVertexHeight(i);

            changed = true;
        }

        if (changed)
            UpdateMesh();
    }

    private void UpdateMesh()
    {
        _mesh.vertices = _vertices;
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    private void Update()
    {
        if (!enableDebugBrush ||
            mainCamera == null ||
            _mesh == null)
        {
            return;
        }

        bool remove = _inputActions.Player.RemoveSnow.IsPressed();
        bool add = _inputActions.Player.AddSnow.IsPressed();

        if (!remove && !add)
            return;

        Vector2 mousePosition = _inputActions.Player.Point.ReadValue<Vector2>();

        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 1000f, groundLayer, QueryTriggerInteraction.Ignore))
        {
            float amount = brushStrength * Time.deltaTime;

            ModifySnow(hit.point, brushRadius, remove ? -amount : amount);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(BaseSize, 0.02f, BaseSize));
        Gizmos.matrix = previousMatrix;
    }

    private void ReleaseMesh()
    {
        if (_mesh == null)
            return;

        if (Application.isPlaying)
            Destroy(_mesh);
        else
            DestroyImmediate(_mesh);

        _mesh = null;
    }

    private void OnDestroy()
    {
        ReleaseMesh();
    }
}
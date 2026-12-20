using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SnowSurface : MonoBehaviour
{
    private const float BaseSize = 10f;

    [Header("References")]
    [SerializeField] private SnowYardZones yardZones;

    [Header("Snow Deposit")]
    [SerializeField, Min(0.1f)] private float depositRadius = 1.4f;
    [SerializeField, Min(0.01f)] private float depositRadiusStep = 0.2f;
    [SerializeField, Min(1)] private int depositAttempts = 5;

    [Header("Mesh Settings")] [Min(0.01f)] [SerializeField]
    private float cellSize = 0.05f;

    [Min(2)] [SerializeField] private int maxResolution = 512;

    [SerializeField] private Material snowMaterial;

    [Header("Snow Settings")] [Min(0f)] [SerializeField]
    private float snowDepth = 0.25f;

    [Min(0f)] [SerializeField] private float maxSnowDepth = 2f;
    private const float GroundClearance = 0.001f;

    [Header("Snow Clearing")]
    [Tooltip("Snow left after shoveling, in meters. Set to zero to expose the ground.")]
    [SerializeField, Min(0f)] private float remainingSnowDepth = 0.001f;

    [SerializeField, Range(0f, 0.95f)]
    private float clearCenterRatio = 0.5f;

    [Header("Ground Detection")] [SerializeField]
    private LayerMask groundLayer;

    [Header("Snow Exclusion Settings")]
    [SerializeField, Min(0.01f)] private float exclusionBlendDistance = 0.3f;
    [SerializeField] private LayerMask exclusionLayer;

    [SerializeField] private float raycastStartHeight = 50f;
    [SerializeField] private float raycastDistance = 100f;

    [Header("Debug Brush")] [SerializeField]
    private bool enableDebugBrush = true;

    [SerializeField] private float brushRadius = 0.4f;
    [SerializeField] private float brushStrength = 1f;
    [SerializeField] private Camera mainCamera;

    private Mesh _mesh;

    private Vector3[] _vertices;

    private float[] _groundHeights;
    private float[] _snowHeights;
    private float[] _buildHeights;
    private float[] _targetDepths;
    private Color32[] _vertexColors;

    private bool[] _validVertices;

    private int _resolutionX;
    private int _resolutionZ;

    private float _stepX;
    private float _stepZ;

    private InputSystem_Actions _inputActions;

    public event System.Action MeshGenerated;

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

    private Color32 GetVertexColor(int index)
    {
        if (!_validVertices[index])
            return new Color32(0, 0, 0, 255);
        
        float depth = _snowHeights[index] + _buildHeights[index];
        float cleared = 1f - Mathf.InverseLerp(0f, Mathf.Max(snowDepth, 0.0001f), depth);
        float drift = Mathf.InverseLerp(snowDepth, maxSnowDepth, depth);

        return new Color32((byte)Mathf.RoundToInt(cleared * 255f), 0, (byte)Mathf.RoundToInt(drift * 255f), 255);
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
        _buildHeights = new float[vertexCount];
        _targetDepths = new float[vertexCount];
        _vertexColors = new Color32[vertexCount];

        _validVertices = new bool[vertexCount];
        if (yardZones != null)
            yardZones.BeginSurvey(vertexCount, Mathf.Min(remainingSnowDepth, snowDepth), worldWidth * worldLength / (_resolutionX * _resolutionZ));

        Vector2[] uv = new Vector2[vertexCount];

        int[] triangles = new int[_resolutionX * _resolutionZ * 6];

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
                _snowHeights[i] = hasGround ? snowDepth * (1f - GetExclusionWeight(groundPoint)) : 0f;
                if (hasGround && yardZones != null)
                    yardZones.Survey(i, groundPoint, _snowHeights[i]);

                _vertices[i] = new Vector3(localX, GetVertexHeight(i), localZ);
                _vertexColors[i] = GetVertexColor(i);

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

                if (_validVertices[a] && _validVertices[c] && _validVertices[b])
                {
                    triangles[t++] = a;
                    triangles[t++] = c;
                    triangles[t++] = b;
                }

                if (_validVertices[b] && _validVertices[c] && _validVertices[d])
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
        _mesh.colors32 = _vertexColors;

        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = _mesh;
        GetComponent<MeshRenderer>().sharedMaterial = snowMaterial;
        if (yardZones != null)
            yardZones.EndSurvey();

        MeshGenerated?.Invoke();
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
            float radius = exclusionBlendDistance * i / steps;

            if (Physics.CheckCapsule(bottom, top, radius, exclusionLayer, QueryTriggerInteraction.Collide))
            {
                float t = (float)i / steps;

                return 1f - Mathf.SmoothStep(0f, 1f, t);
            }
        }

        return 0f;
    }

    private float GetVertexHeight(int index)
    {
        float ground = _groundHeights[index];
        float depth = _snowHeights[index] + _buildHeights[index];
        float snow = depth > 0f ? depth : -GroundClearance;
        float verticalScale = transform.TransformVector(Vector3.up).magnitude;
        verticalScale = Mathf.Max(verticalScale, 0.0001f);

        return ground + snow / verticalScale;
    }

    public void ModifySnow(Vector3 worldPosition, float radius, float amount)
    {
        if (_mesh == null || radius <= 0f)
            return;

        bool changed = false;

        for (int i = 0; i < _vertices.Length; i++)
        {
            if (!_validVertices[i])
                continue;

            Vector3 vertexWorld = transform.TransformPoint(_vertices[i]);

            float dx = vertexWorld.x - worldPosition.x;
            float dz = vertexWorld.z - worldPosition.z;

            float sqrDistance = dx * dx + dz * dz;

            if (sqrDistance > radius * radius)
                continue;

            float distance = Mathf.Sqrt(sqrDistance);

            float falloff = Mathf.Clamp01((1f - distance / radius) * 3f);

            float newDepth = Mathf.Clamp(_snowHeights[i] + amount * falloff, 0f, maxSnowDepth);

            if (_snowHeights[i] == newDepth)
                continue;

            SetDepth(i, newDepth);

            UpdateVertex(i);

            changed = true;
        }

        if (changed)
            UpdateMesh();
    }

    public float SweepSnow(Vector3 from, Vector3 to, float radius, float availableVolume)
    {
        if (_mesh == null || radius <= 0f || availableVolume <= 0f)
            return 0f;

        Vector3 localFrom = transform.InverseTransformPoint(from);
        Vector3 localTo = transform.InverseTransformPoint(to);

        float scaleX = transform.TransformVector(Vector3.right).magnitude;
        float scaleZ = transform.TransformVector(Vector3.forward).magnitude;

        if (scaleX < 0.0001f || scaleZ < 0.0001f)
            return 0f;

        float radiusX = radius / scaleX;
        float radiusZ = radius / scaleZ;

        int minX = GetGridX(Mathf.Min(localFrom.x, localTo.x) - radiusX);
        int maxX = GetGridX(Mathf.Max(localFrom.x, localTo.x) + radiusX);

        int minZ = GetGridZ(Mathf.Min(localFrom.z, localTo.z) - radiusZ);
        int maxZ = GetGridZ(Mathf.Max(localFrom.z, localTo.z) + radiusZ);

        Vector2 start = new Vector2(from.x, from.z);
        Vector2 end = new Vector2(to.x, to.z);

        int countX = _resolutionX + 1;

        float cellArea = _stepX * scaleX * _stepZ * scaleZ;
        float halfCellDiagonal = 0.5f * new Vector2(_stepX * scaleX, _stepZ * scaleZ).magnitude;
        float clearRadius = Mathf.Min(radius * 0.95f, radius * clearCenterRatio + halfCellDiagonal);
        float residualDepth = Mathf.Min(remainingSnowDepth, snowDepth);
        float potentialVolume = 0f;

        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int index = z * countX + x;
                float currentDepth = _snowHeights[index];
                _targetDepths[index] = currentDepth;

                if (!_validVertices[index])
                    continue;

                if (currentDepth <= 0f)
                    continue;

                Vector3 worldVertex = transform.TransformPoint(_vertices[index]);
                Vector2 point = new Vector2(worldVertex.x, worldVertex.z);
                float distance = GetDistanceToSegment(point, start, end);

                if (distance >= radius)
                    continue;

                float targetDepth = Mathf.SmoothStep(residualDepth, snowDepth, Mathf.InverseLerp(clearRadius, radius, distance));

                if (targetDepth >= currentDepth)
                    continue;

                _targetDepths[index] = targetDepth;

                potentialVolume += (currentDepth - targetDepth) * cellArea;
            }
        }

        if (potentialVolume <= 0f)
            return 0f;

        float ratio = Mathf.Min(1f, availableVolume / potentialVolume);

        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int index = z * countX + x;

                float currentDepth = _snowHeights[index];
                float targetDepth = _targetDepths[index];

                if (currentDepth == targetDepth)
                    continue;

                SetDepth(index, ratio >= 1f ? targetDepth : Mathf.Lerp(currentDepth, targetDepth, ratio));
                UpdateVertex(index);
            }
        }

        UpdateMesh();
        return Mathf.Min(potentialVolume, availableVolume);
    }
    
    public float GetSnowDepth(Vector3 worldPosition)
    {
        if (_mesh == null)
            return 0f;

        Vector3 local = transform.InverseTransformPoint(worldPosition);
        float halfSize = BaseSize * 0.5f;
        if (Mathf.Abs(local.x) > halfSize || Mathf.Abs(local.z) > halfSize)
            return 0f;

        float gridX = Mathf.Clamp((local.x + halfSize) / _stepX, 0f, _resolutionX);
        float gridZ = Mathf.Clamp((local.z + halfSize) / _stepZ, 0f, _resolutionZ);
        int x = Mathf.Min(Mathf.FloorToInt(gridX), _resolutionX - 1);
        int z = Mathf.Min(Mathf.FloorToInt(gridZ), _resolutionZ - 1);
        int a = z * (_resolutionX + 1) + x;
        int b = a + 1;
        int c = a + _resolutionX + 1;
        int d = c + 1;
        
        float u = gridX - x;
        float v = gridZ - z;
        if (!_validVertices[b] || !_validVertices[c])
            return 0f;

        if (u + v <= 1f && _validVertices[a])
            return _snowHeights[a] * (1f - u - v) + _snowHeights[b] * u + _snowHeights[c] * v;

        if (u + v >= 1f && _validVertices[d])
            return _snowHeights[d] * (u + v - 1f) + _snowHeights[b] * (1f - v) + _snowHeights[c] * (1f - u);

        return 0f;
    }

    public bool TryGetSurfacePoint(Vector3 worldPosition, out Vector3 surfacePoint)
    {
        surfacePoint = worldPosition;

        if (_mesh == null)
            return false;

        Vector3 local = transform.InverseTransformPoint(worldPosition);

        if (Mathf.Abs(local.x) > BaseSize * 0.5f || Mathf.Abs(local.z) > BaseSize * 0.5f)
            return false;

        int index = GetGridZ(local.z) * (_resolutionX + 1) + GetGridX(local.x);

        if (!_validVertices[index])
            return false;

        local.y = Mathf.Max(_groundHeights[index], _vertices[index].y);
        surfacePoint = transform.TransformPoint(local);
        return true;
    }

    public void AdjustBuildPile(Vector3 center, float radius, float heightDelta)
    {
        if (_mesh == null || radius <= 0f || heightDelta == 0f)
            return;

        Vector3 local = transform.InverseTransformPoint(center);
        float scaleX = transform.TransformVector(Vector3.right).magnitude;
        float scaleZ = transform.TransformVector(Vector3.forward).magnitude;
        if (scaleX < 0.0001f || scaleZ < 0.0001f)
            return;

        int minX = GetGridX(local.x - radius / scaleX);
        int maxX = GetGridX(local.x + radius / scaleX);
        int minZ = GetGridZ(local.z - radius / scaleZ);
        int maxZ = GetGridZ(local.z + radius / scaleZ);

        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int index = z * (_resolutionX + 1) + x;
                if (!_validVertices[index])
                    continue;

                float weight = GetPileWeight(index, center, radius);
                if (weight <= 0f)
                    continue;

                float height = _buildHeights[index] + heightDelta * weight;
                _buildHeights[index] = height < 0.00001f ? 0f : height;
                UpdateVertex(index);
            }
        }

        UpdateMesh();
    }

    private float GetPileWeight(int index, Vector3 center, float radius)
    {
        Vector3 offset = transform.TransformPoint(_vertices[index]) - center;
        float distanceSquared = offset.x * offset.x + offset.z * offset.z;
        float weight = Mathf.Clamp01(1f - distanceSquared / (radius * radius));
        return weight * weight;
    }

    public bool TryDepositSnow(Vector3 position, float volume)
    {
        if (volume <= 0f || !TryGetSurfacePoint(position, out _))
            return false;

        if (yardZones != null && yardZones.Accepts(position))
        {
            yardZones.Deposit(volume, _buildHeights, UpdateVertex);
            UpdateMesh();
            return true;
        }

        for (int i = 0; i < depositAttempts; i++)
        {
            if (TryDeposit(position, volume, depositRadius + i * depositRadiusStep))
                return true;
        }

        return false;
    }

    private bool TryDeposit(Vector3 position, float volume, float radius)
    {
        Vector3 local = transform.InverseTransformPoint(position);
        float scaleX = transform.TransformVector(Vector3.right).magnitude;
        float scaleZ = transform.TransformVector(Vector3.forward).magnitude;

        if (scaleX < 0.0001f || scaleZ < 0.0001f)
            return false;

        int minX = GetGridX(local.x - radius / scaleX);
        int maxX = GetGridX(local.x + radius / scaleX);
        int minZ = GetGridZ(local.z - radius / scaleZ);
        int maxZ = GetGridZ(local.z + radius / scaleZ);

        int countX = _resolutionX + 1;
        float cellArea = _stepX * scaleX * _stepZ * scaleZ;
        double availableVolume = 0d;

        // Only change the mesh if the entire load fits.
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int index = z * countX + x;
                _targetDepths[index] = 0f;

                if (!_validVertices[index])
                    continue;

                float weight = GetPileWeight(index, position, radius);
                float headroom = Mathf.Max(0f, maxSnowDepth - _snowHeights[index]);

                _targetDepths[index] = headroom * weight;
                availableVolume += _targetDepths[index] * cellArea;
            }
        }

        if (availableVolume < volume)
            return false;

        float ratio = (float)(volume / availableVolume);

        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int index = z * countX + x;

                if (_targetDepths[index] <= 0f)
                    continue;

                SetDepth(index, Mathf.Min(maxSnowDepth, _snowHeights[index] + _targetDepths[index] * ratio));
                UpdateVertex(index);
            }
        }

        UpdateMesh();
        return true;
    }

    private void SetDepth(int index, float depth)
    {
        if (yardZones != null)
            yardZones.TrackDepth(index, _snowHeights[index], depth);

        _snowHeights[index] = depth;
    }

    private void UpdateVertex(int index)
    {
        _vertices[index].y = GetVertexHeight(index);
        _vertexColors[index] = GetVertexColor(index);
    }

    private int GetGridX(float localX)
    {
        float normalizedX = (localX + BaseSize * 0.5f) / _stepX;
        return Mathf.Clamp(Mathf.RoundToInt(normalizedX), 0, _resolutionX);
    }

    private int GetGridZ(float localZ)
    {
        float normalizedZ = (localZ + BaseSize * 0.5f) / _stepZ;
        return Mathf.Clamp(Mathf.RoundToInt(normalizedZ), 0, _resolutionZ);
    }

    private static float GetDistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSquared = segment.sqrMagnitude;

        if (lengthSquared < 0.000001f)
            return Vector2.Distance(point, start);

        float projection = Vector2.Dot(point - start, segment) / lengthSquared;
        projection = Mathf.Clamp01(projection);
        Vector2 closestPoint = start + segment * projection;

        return Vector2.Distance(point, closestPoint);
    }

    private void UpdateMesh()
    {
        if (yardZones != null)
            yardZones.RefreshProgress();

        _mesh.vertices = _vertices;
        _mesh.colors32 = _vertexColors;

        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    private void Update()
    {
        if (!enableDebugBrush || mainCamera == null || _mesh == null)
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
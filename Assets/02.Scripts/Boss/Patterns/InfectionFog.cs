using UnityEngine;

// 2페이즈 기믹 감염 안개(독구름). 맵 가장자리 타원 고리에서 시작해 안쪽으로 퍼지고, 안개 안에 있으면 피해
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class InfectionFog : MonoBehaviour
{
    private const int Segments = 64;

    [Header("안개 범위 (타원)")]
    [SerializeField] private float radiusX = 30f;
    [SerializeField] private float radiusZ = 20f;

    [Header("퍼짐")]
    [SerializeField, Range(0f, 1f)] private float startInnerRatio = 0.9f; // 시작 안쪽 경계
    [SerializeField, Range(0f, 1f)] private float endInnerRatio = 0.7f;   // 다 퍼졌을 때 안쪽 경계
    [SerializeField] private float spreadTime = 10f;

    [Header("피해")]
    [SerializeField] private float damage = 5f;
    [SerializeField] private float tickInterval = 1f; // 피해 간격

    [Header("바닥 색")]
    [SerializeField] private Color fogColor = new Color(0.3f, 0.7f, 0.2f, 0.25f);

    [Header("독구름 연기")]
    [SerializeField] private GameObject smokePrefab;
    [SerializeField] private int smokeFillCount = 80;     // 안개 시작할 때 한 번에 깔 연기 수
    [SerializeField] private float smokePerSecond = 25f;
    [SerializeField] private float smokeHeight = 1f;

    private Mesh mesh;
    private MeshRenderer meshRenderer;
    private Vector3[] vertices;
    private Transform target;
    private IDamageable targetDamageable;
    private bool isActive;
    private float elapsed;
    private float stayTime;
    private ParticleSystem[] smokes;
    private float smokeTimer;
    private float currentInnerRatio;

    void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer.sharedMaterial == null)
        {
            Material material = new Material(Shader.Find("Sprites/Default"));
            material.color = fogColor;
            meshRenderer.sharedMaterial = material;
        }
        BuildMesh();
        meshRenderer.enabled = false;

        if (smokePrefab != null)
        {
            GameObject smokeObject = Instantiate(smokePrefab, transform);
            smokes = smokeObject.GetComponentsInChildren<ParticleSystem>();
        }
    }

    public void Begin(Transform newTarget)
    {
        if (isActive) return;

        if (!newTarget.TryGetComponent(out targetDamageable))
        {
            Debug.LogWarning("InfectionFog: 대상에 IDamageable이 없음", this);
            return;
        }
        target = newTarget;
        elapsed = 0f;
        stayTime = 0f;
        smokeTimer = 0f;
        isActive = true;
        currentInnerRatio = startInnerRatio;
        UpdateMesh(startInnerRatio);
        meshRenderer.enabled = true;
        //시작할때 개수 깔기
        for (int i = 0; i < smokeFillCount; i++) EmitSmoke();
    }
    public void End()
    {
        // 연기는 새로 안 만들고, 남은 연기는 자연스럽게 사라지게 둠
        isActive = false;
        target = null;
        targetDamageable = null;
        if (meshRenderer != null) meshRenderer.enabled = false;
    }
    void Update()
    {
        if (!isActive || target == null) return;

        // 안쪽 경계를 시간에 따라 줄임 (안개가 안쪽으로 퍼짐)
        elapsed += Time.deltaTime;
        float t = spreadTime > 0f ? Mathf.Clamp01(elapsed / spreadTime) : 1f;
        float innerRatio = Mathf.Lerp(startInnerRatio, endInnerRatio, t);
        if (t < 1f || stayTime == 0f) UpdateMesh(innerRatio);
        currentInnerRatio = innerRatio;

        SpawnSmoke();

        if (IsInFog(target.position, innerRatio))
        {
            stayTime += Time.deltaTime;
            if (stayTime >= tickInterval)
            {
                stayTime -= tickInterval;
                targetDamageable.TakeDamage(new DamageInfo { damage = damage });
            }
        }
        else
        {
            stayTime = 0f;
        }
    }

    // 초당 smokePerSecond개씩 안개 영역 안 랜덤 위치에 연기 (A/B/C 중 랜덤)
    void SpawnSmoke()
    {
        if (smokes == null || smokes.Length == 0 || smokePerSecond <= 0f) return;

        smokeTimer += Time.deltaTime;
        float interval = 1f / smokePerSecond;
        while (smokeTimer >= interval)
        {
            smokeTimer -= interval;
            EmitSmoke();
        }
    }
    void EmitSmoke()
    {
        if (smokes == null || smokes.Length == 0) return;

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        emit.position = RandomPointInFog(currentInnerRatio);
        emit.applyShapeToPosition = false;
        smokes[Random.Range(0, smokes.Length)].Emit(emit, 1);
    }
    Vector3 RandomPointInFog(float innerRatio)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        // 면적 기준으로 고르게 뿌리기 위해 제곱근 사용
        float r = Mathf.Sqrt(Random.Range(innerRatio * innerRatio, 1f));
        return transform.position + new Vector3(Mathf.Cos(angle) * radiusX * r, smokeHeight, Mathf.Sin(angle) * radiusZ * r);
    }

    bool IsInFog(Vector3 position, float innerRatio)
    {
        Vector3 offset = position - transform.position;
        float x = offset.x / radiusX;
        float z = offset.z / radiusZ;
        return x * x + z * z >= innerRatio * innerRatio;
    }
    // 고리 메시 (안쪽/바깥쪽 정점 한 쌍씩)
    void BuildMesh()
    {
        mesh = new Mesh { name = "InfectionFogRing" };
        vertices = new Vector3[(Segments + 1) * 2];
        int[] triangles = new int[Segments * 6];

        for (int i = 0; i < Segments; i++)
        {
            int inner = i * 2;
            int outer = inner + 1;
            int triangle = i * 6;
            triangles[triangle] = inner;
            triangles[triangle + 1] = inner + 2;
            triangles[triangle + 2] = outer;
            triangles[triangle + 3] = outer;
            triangles[triangle + 4] = inner + 2;
            triangles[triangle + 5] = outer + 2;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
    void UpdateMesh(float innerRatio)
    {
        for (int i = 0; i <= Segments; i++)
        {
            float angle = Mathf.PI * 2f * i / Segments;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            vertices[i * 2] = new Vector3(cos * radiusX * innerRatio, 0f, sin * radiusZ * innerRatio);
            vertices[i * 2 + 1] = new Vector3(cos * radiusX, 0f, sin * radiusZ);
        }
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }
    void OnDrawGizmosSelected()
    {
        DrawEllipse(1f, Color.white);
        DrawEllipse(startInnerRatio, Color.magenta);
        DrawEllipse(endInnerRatio, Color.red);
    }
    void DrawEllipse(float ratio, Color color)
    {
        Gizmos.color = color;
        Vector3 previous = transform.position + new Vector3(radiusX * ratio, 0f, 0f);
        for (int i = 1; i <= Segments; i++)
        {
            float angle = Mathf.PI * 2f * i / Segments;
            Vector3 next = transform.position + new Vector3(Mathf.Cos(angle) * radiusX * ratio, 0f, Mathf.Sin(angle) * radiusZ * ratio);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}

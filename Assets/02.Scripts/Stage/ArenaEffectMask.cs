using UnityEngine;
// 보스맵 벽 바깥으로 나간 이펙트를 가리는 투명 링
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ArenaEffectMask : MonoBehaviour
{
    [SerializeField] private float innerRadius = 37.6f;  // 벽 안쪽 (여기부터 가림)
    [SerializeField] private float outerRadius = 120f;
    [SerializeField] private int segments = 64;

    public static ArenaEffectMask Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        GetComponent<MeshFilter>().mesh = BuildRing();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 벽 안쪽인지 (보스맵이 아니면 항상 true)
    public static bool IsInside(Vector3 pos, float margin = 0f)
    {
        if (Instance == null) return true;
        Vector3 diff = pos - Instance.transform.position;
        diff.y = 0f;
        return diff.magnitude <= Instance.innerRadius - margin;
    }

    private Mesh BuildRing()
    {
        Vector3[] vertices = new Vector3[segments * 2];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            vertices[i * 2] = dir * innerRadius;
            vertices[i * 2 + 1] = dir * outerRadius;

            int next = (i + 1) % segments;
            int t = i * 6;
            triangles[t] = i * 2;
            triangles[t + 1] = next * 2;
            triangles[t + 2] = i * 2 + 1;
            triangles[t + 3] = next * 2;
            triangles[t + 4] = next * 2 + 1;
            triangles[t + 5] = i * 2 + 1;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    // 씬 뷰에서 가리는 범위 확인용
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            float b = (i + 1) * Mathf.PI * 2f / segments;
            Vector3 p1 = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * innerRadius;
            Vector3 p2 = transform.position + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * innerRadius;
            Gizmos.DrawLine(p1, p2);
        }
    }
}

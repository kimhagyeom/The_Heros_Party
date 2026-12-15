using UnityEngine;

public class Wall : MonoBehaviour
{
    [SerializeField] private float growSpeed;
    [SerializeField] private Transform[] pillars;      // 양 끝 빛기둥 (벽이 늘어나도 두께 유지)
    [SerializeField] private Renderer runeRenderer;    //글씨 띠
    [SerializeField] private float runeTileWidth = 12f; // 텍스처 한 장의 가로 길이

    private float speed;
    private float lifeTime;
    private Vector3 wall_Scale;

    public void Init(float speed, float distance)
    {
        this.speed = speed;
        lifeTime = speed > 0f ? distance / speed : 0f; // 이동거리만큼 가면 사라짐
        wall_Scale = transform.localScale;
    }

    void Update()
    {
        Move();
        wall_Scale.x += growSpeed * Time.deltaTime;
        transform.localScale = wall_Scale;
        UpdateVisual();
    }

    // 벽이 가로로 늘어나도 기둥 두께와 룬 글씨가 찌그러지지 않게 맞춤
    void UpdateVisual()
    {
        Vector3 keepScale = new Vector3(1f / wall_Scale.x, 1f / wall_Scale.y, 1f / wall_Scale.z);
        foreach (Transform pillar in pillars)
            pillar.localScale = keepScale;

        if (runeRenderer != null)
        {
            float tileCount = wall_Scale.x / runeTileWidth;
            runeRenderer.material.mainTextureScale = new Vector2(tileCount, 1f);
        }
    }
    void Move()
    {
        transform.position += transform.forward * speed * Time.deltaTime;

        lifeTime -= Time.deltaTime;
        if (lifeTime <= 0f)
            Destroy(gameObject);
    }
    // 파괴 불가 장벽: 겹친 플레이어를 벽 진행 방향으로 밀어냄
    void OnTriggerStay(Collider other)
    {
        if (other.TryGetComponent(out PlayerController player))
            player.Push(transform.forward * speed * Time.deltaTime);
    }
}

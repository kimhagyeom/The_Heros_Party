using UnityEngine;

public class BossArrow : MonoBehaviour
{
    [SerializeField] private BossController boss;
    [SerializeField] private RectTransform arrow;
    [SerializeField] private Vector2 margin = new Vector2(0.05f, 0.15f);// 가장자리 여백 (화면 비율)

    private Camera cam;
    private Collider bossCollider;

    void Start()
    {
        cam = Camera.main;
        if (boss != null) bossCollider = boss.GetComponent<Collider>();
        arrow.gameObject.SetActive(false);
    }
    void LateUpdate()
    {
        if (boss == null || !boss.IsInBattle)
        {
            arrow.gameObject.SetActive(false);
            return;
        }
        Vector3 bossPos = cam.WorldToViewportPoint(bossCollider.bounds.center);
        bool isOutside = bossPos.x < 0f || bossPos.x > 1f || bossPos.y < 0f || bossPos.y > 1f;

        arrow.gameObject.SetActive(isOutside);
        if (!isOutside) return;

        // 화면 안쪽으로 당겨서 가장자리에 붙이기
        Vector3 arrowPos = bossPos;
        arrowPos.x = Mathf.Clamp(bossPos.x, margin.x, 1f - margin.x);
        arrowPos.y = Mathf.Clamp(bossPos.y, margin.y, 1f - margin.y);

        Vector2 from = cam.ViewportToScreenPoint(arrowPos);
        Vector2 to = cam.ViewportToScreenPoint(bossPos);
        Vector2 dir = to - from;

        arrow.position = from;
        arrow.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }
}

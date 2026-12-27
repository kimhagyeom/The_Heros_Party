using UnityEngine;

// 한 줄 = "이 웨이브에, 이 범위 안에, 이 몬스터를 몇 마리"
[System.Serializable]
public class SpawnEntry
{
    public int wave;
    public Enemy enemyPrefab;
    public int count = 1;
   
    public Vector3 position; //스폰 범위의 중심 (방이나 구역 기준 좌표)
    public float radius; //스폰 범위의 반경 (0이면 정확히 중심에 스폰)

    public void DrawGizmo(Transform origin)
    {
        Gizmos.color = enemyPrefab != null ? Color.red : Color.gray;
        Gizmos.DrawWireSphere(origin.TransformPoint(position), Mathf.Max(0.5f, radius));
    }
}

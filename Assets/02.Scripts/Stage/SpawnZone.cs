using System;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class SpawnZone : MonoBehaviour
{
    [SerializeField] private SpawnEntry[] spawnEntries;

    public bool IsCleared { get; private set; }

    private BoxCollider area;
    private Action onCleared;

    void Awake()
    {
        area = GetComponent<BoxCollider>();
        area.isTrigger = true;
        area.enabled = false; // 방 전투가 시작되면 켜짐
    }

    // Room.StartCombat()에서 호출
    public void Activate(Action onCleared)
    {
        this.onCleared = onCleared;
        area.enabled = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        area.enabled = false;
        SpawnManager.Instance.StartSpawning(spawnEntries, transform, Clear);
    }

    private void Clear()
    {
        IsCleared = true;
        onCleared?.Invoke();
    }

    //플레이어 사망 리셋 시 호출
    public void ResetZone()
    {
        IsCleared = false;
        area.enabled = false;
    }

    // 컴포넌트를 처음 붙일 때 기본 크기
    private void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(30f, 10f, 30f);
    }

    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.matrix = Matrix4x4.identity;

        if (spawnEntries == null) return;

        foreach (SpawnEntry entry in spawnEntries)
            entry.DrawGizmo(transform);
    }
}

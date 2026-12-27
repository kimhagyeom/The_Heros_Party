using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SpawnManager : Singleton<SpawnManager>
{
    [Header("스폰 연출")]
    [SerializeField] private GameObject spawnEffect;
    [SerializeField] private float spawnEffectDelay = 0.8f;
    [SerializeField] private float spawnInterval = 0.3f; //적이 나오는 간격 초
    [SerializeField] private float startDelay = 1f; //들어간 뒤 첫 웨이브까지 쉬는 시간 초
    [SerializeField] private float waveDelay = 1.5f; //웨이브 끝나고 다음 웨이브까지 쉬는 시간 초

    public void StartSpawning(SpawnEntry[] spawnEntries, Transform origin, Action onTotalDead)
    {
        StartCoroutine(SpawnWaveRoutine(spawnEntries, origin, onTotalDead));
    }

    public void StopAll() //플레이어 사망시
    {
        StopAllCoroutines();
    }

    private IEnumerator SpawnWaveRoutine(SpawnEntry[] spawnEntries, Transform origin, Action onTotalDead)
    {
        int lastWave = 0;
        foreach (SpawnEntry entry in spawnEntries)
            lastWave = Mathf.Max(lastWave, entry.wave);

        for (int wave = 0; wave <= lastWave; wave++)
        {
            yield return new WaitForSeconds(wave == 0 ? startDelay : waveDelay);

            // 구역 여러 개가 동시에 진행돼도 안 섞이도록 웨이브마다 따로 관리
            List<Enemy> spawned = new List<Enemy>();
            int spawnCount = 0;

            foreach (SpawnEntry entry in spawnEntries)
            {
                if (entry.wave != wave) continue;

                Vector3 center = origin.TransformPoint(entry.position);
                int count = Mathf.Max(1, entry.count);

                for (int i = 0; i < count; i++)
                {
                    Vector3 spawnPos = GetSpawnPosition(center, entry.radius);
                    StartCoroutine(SpawnWithEffect(entry.enemyPrefab, spawnPos, spawned));
                    spawnCount++;
                    yield return new WaitForSeconds(spawnInterval);
                }
            }

            // 이번 웨이브가 다 스폰되고, 다 죽을 때까지 대기
            yield return new WaitUntil(() => spawned.Count == spawnCount);
            yield return new WaitUntil(() => spawned.TrueForAll(e => e == null || e.IsDead));
        }

        // 모든 웨이브 처치
        onTotalDead?.Invoke();
    }

    private IEnumerator SpawnWithEffect(Enemy enemyPrefab, Vector3 worldPos, List<Enemy> spawned)
    {
        if (spawnEffect != null)
            Instantiate(spawnEffect, worldPos, Quaternion.identity);

        yield return new WaitForSeconds(spawnEffectDelay);

        spawned.Add(Instantiate(enemyPrefab, worldPos, Quaternion.identity));
    }

    // 범위 안에서 NavMesh 위의 랜덤 위치를 찾음. 못 찾으면 중심에 스폰
    private Vector3 GetSpawnPosition(Vector3 center, float radius)
    {
        if (radius <= 0f) return center;

        for (int i = 0; i < 10; i++)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * radius;
            Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);

            // 중심이 바닥보다 높거나 낮아도 찾을 수 있게 10까지 탐색
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                return hit.position;
        }

        Debug.LogWarning($"스폰 범위 안에서 NavMesh를 못 찾아 중심에 스폰함: {center}", this);
        return center;
    }
}

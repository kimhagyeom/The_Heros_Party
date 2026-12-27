using System;
using UnityEngine;

[System.Serializable]
public class SpawnEntry
{
    public Enemy enemyPrefab;
    public Vector3 position;
    [Tooltip("이전 스폰 이후 이 적이 스폰되기까지 대기 시간(초)")]
    public float delay;
    [Tooltip("몇 번째 웨이브에 나올지 (0부터)")]
    public int wave;
}
public enum RoomType
{
    Enemies,
    Interact,
    Boss
}

public class Room : MonoBehaviour
{
    public int roomIndex;
    [Header("도착 위치")]
    [SerializeField] private Transform arrivalPoint;
    [SerializeField] private InteractableObject clearObj;
    [Header("클리어 조건")]
    [SerializeField] public RoomType roomType;

    [SerializeField] private SpawnEntry[] spawnEntries;
    [SerializeField] private RoomExit roomExit;
    [SerializeField] private RoomExit[] sideExits; //클리어하면 힐 맵 문도 같이 열림


    [SerializeField] private BossController boss;
    [SerializeField] private DialogueData bossDialogue;
    [SerializeField] private DialogueData bossOutroDialogue;


    public bool isCleared {get; private set;}
    public Vector3 ArrivalPosition => arrivalPoint != null ? arrivalPoint.position : transform.position;
    public event Action<Room> OnRoomCleared;

    void Start()
    {
        if (clearObj != null)
            clearObj.gameObject.SetActive(false);
    }
    
    public void StartCombat()
    {
        if (isCleared) return;
        if(roomExit == null) 
        {
            Debug.Log("RoomExit is null");
        }
        // else
        // {
        //     roomExit.gameObject.SetActive(false);
        // }
        switch (roomType)
        {
            case RoomType.Enemies : 
                if(spawnEntries == null || spawnEntries.Length == 0)
                {
                    Debug.LogWarning("SpawnEntry가 비어있음", this);
                    ClearRoom();
                    return;
                }
                SpawnManager.Instance.StartSpawning(spawnEntries, transform, ClearRoom);
                break;
            case RoomType.Interact: // 힐, 강화 방은 전투가 없어서 바로 클리어
                ClearRoom();
                break;
            //bossroom
            case RoomType.Boss:
                if (boss == null)
                {
                    Debug.LogWarning("Boss가 비어있음", this); return;
                }

                //보스 클리어 후 대화
                Health bossHealth = boss.GetComponent<Health>();
                bossHealth.OnDied -= OnBossDied;   
                bossHealth.OnDied += OnBossDied;

                if (bossDialogue != null)
                    DialogueManager.Instance.PlayBossIntro(bossDialogue, boss.StartBattle);
                else
                    boss.StartBattle();   // 대사가 없으면 바로 전투
                break;
        }
    }
    public void ClearRoom()
    {
        if(isCleared) return;
        Debug.Log("Cleared",this);
        isCleared = true;
        OnRoomCleared?.Invoke(this);

        // 보스방 클리어 = 던전 클리어
        if (roomType == RoomType.Boss)
        {
            GameManager.Instance.ClearStage();
            return;
        }

        //UpgradeSelector.Instance.ShowUpgradeOptions();
        foreach (RoomExit exit in sideExits)
            exit.DisableFog();

        if(clearObj != null) 
            clearObj.gameObject.SetActive(true);

        if(roomExit == null) 
        {
            Debug.Log("RoomExit is null" + "게임 클리어!");
        }
        else
        {
            roomExit.DisableFog();
        }
    }
    private void OnBossDied()
    {
        boss.GetComponent<Health>().OnDied -= OnBossDied;

        if (bossOutroDialogue != null)
            DialogueManager.Instance.PlayDialogue(bossOutroDialogue, ClearRoom);
        else
            ClearRoom();
    }
    //플레이어 사망 리셋 시 처음 상태 호출
    public void ResetRoom()
    {
        isCleared = false;
        if (roomExit != null) roomExit.EnableFog();
        foreach(RoomExit exit in sideExits)
            exit.EnableFog();
    }
    private void OnDrawGizmos()
    {
        if (spawnEntries == null) return;
 
        foreach (SpawnEntry entry in spawnEntries)
        {
            if (entry == null) continue;
            Gizmos.color = entry.enemyPrefab != null ? Color.red : Color.gray;
            Gizmos.DrawWireSphere(transform.TransformPoint(entry.position), 5f);
        }
    }
}

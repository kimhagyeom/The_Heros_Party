using UnityEngine;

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
    [SerializeField] private InteractableObject[] extraClearObjs; //구슬이 더 나오는 방 (강화 맵)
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

    private SpawnZone[] zones; // 방의 자식으로 둔 구역들

    void Awake()
    {
        zones = GetComponentsInChildren<SpawnZone>();
    }

    void Start()
    {
        if (clearObj != null)
            clearObj.gameObject.SetActive(false);

        foreach (InteractableObject obj in extraClearObjs)
            obj.gameObject.SetActive(false);
    }
    
    public void StartCombat()
    {
        if (isCleared) return;
        if(roomExit == null) 
        {
            Debug.Log("RoomExit is null");
        }
        switch (roomType)
        {
            case RoomType.Enemies : 
                // 구역이 있으면 플레이어가 구역에 들어갈 때 스폰
                if (zones.Length > 0)
                {
                    foreach (SpawnZone zone in zones)
                        zone.Activate(OnZoneCleared);
                    return;
                }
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
    // 모든 구역을 정리하면 방 클리어
    private void OnZoneCleared()
    {
        foreach (SpawnZone zone in zones)
            if (!zone.IsCleared) return;

        ClearRoom();
    }
    public void ClearRoom()
    {
        if(isCleared) return;
        Debug.Log("Cleared",this);
        isCleared = true;

        // 보스방 클리어 = 던전 클리어
        if (roomType == RoomType.Boss)
        {
            GameManager.Instance.ClearStage();
            return;
        }

        foreach (RoomExit exit in sideExits)
            exit.DisableFog();

        if(clearObj != null) 
            clearObj.gameObject.SetActive(true);

        foreach (InteractableObject obj in extraClearObjs)
            obj.gameObject.SetActive(true);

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
        foreach (SpawnZone zone in zones)
            zone.ResetZone();
        if (roomExit != null) roomExit.EnableFog();
        foreach(RoomExit exit in sideExits)
            exit.EnableFog();
    }
    private void OnDrawGizmos()
    {
        if (spawnEntries == null) return;

        foreach (SpawnEntry entry in spawnEntries)
            entry.DrawGizmo(transform);
    }
}

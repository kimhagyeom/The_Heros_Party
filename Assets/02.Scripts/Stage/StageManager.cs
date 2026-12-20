using System;
using System.Collections;
using UnityEngine;

// 방 전환 시퀀스 담당
// 순서: 입력 막기 → 페이드 아웃 → 텔레포트 → 페이드 인 → 입력 풀기 → room.StartCombat()
public class StageManager : Singleton<StageManager>
{
    [SerializeField] private Room startRoom;          // 게임 시작 시 첫 방
    [SerializeField] private PlayerController player; // 비워두면 자동으로 찾음
    [SerializeField] private float deathDelay = 1f; //사망 연출 시간
    [SerializeField] private Room[] rooms;
    public Room CurrentRoom { get; private set; }
    public int roomIndex;
    private bool isTransitioning; // 전환 중 중복 요청 방지
    

    // GameManager.StartGame()에서 호출
    public void BeginStage()
    {
        if (startRoom == null)
        {
            Debug.LogWarning("[StageManager] startRoom이 비어 있음", this);
            return;
        }
        if (roomIndex != 0 && roomIndex != startRoom.roomIndex)
        {
            Debug.Log($"[Stage] BeginStage roomIndex={roomIndex}");
            Room loadRoom = GetRoom(roomIndex);
            Debug.Log($"[Stage] GetRoom 결과: {(loadRoom != null ? loadRoom.name : "null")}");
            if (loadRoom == null) loadRoom = startRoom;
            StartCoroutine(EnterRoomRoutine(loadRoom, isFirstRoom: false));
        }
        else    
            StartCoroutine(EnterRoomRoutine(startRoom, isFirstRoom: true));
    }

    // RoomExit(출구)에서 호출. nextRoom이 null이면 던전 끝
    public void RequestMoveTo(Room nextRoom, Transform arrivalPoint = null)
    {
        if (isTransitioning) return;

        if (nextRoom == null)
        {
            Debug.Log("[StageManager] 다음 방 없음 → 던전 클리어 (의도한 게 아니면 출구의 도착 Room 연결 확인)");
            GameManager.Instance.ClearStage();
            return;
        }

        roomIndex = nextRoom.roomIndex;
        RunSaveManager.Instance.Save();   // 출구 지나서 저장

        StartCoroutine(EnterRoomRoutine(nextRoom, isFirstRoom: false, arrivalPoint));
    }

    // arrivalPoint가 있으면 그 위치로, 없으면 방의 기본 도착 위치로 이동
    private IEnumerator EnterRoomRoutine(Room nextRoom, bool isFirstRoom, Transform arrivalPoint = null)
    {
        isTransitioning = true;

        if (!TryGetPlayer())
        {
            isTransitioning = false;
            yield break;
        }

        SetPlayerInput(false);

        // 첫 방은 검은 화면에서 시작하므로 FadeOut 생략
        if (!isFirstRoom && ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeOut();

        CurrentRoom = nextRoom;
        Vector3 arrivePos = arrivalPoint != null ? arrivalPoint.position : nextRoom.ArrivalPosition;
        player.Teleport(arrivePos);
        yield return null; // 텔레포트 위치가 반영된 다음 프레임부터 진행

        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeIn();

        SetPlayerInput(true);
        isTransitioning = false;

        CurrentRoom.StartCombat();
        Debug.Log("StartCombat");
    }

    // GameManager.Start()에서 바로 호출될 수 있어서, Start 대신 필요할 때 찾음
    private bool TryGetPlayer()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (player == null)
            Debug.LogWarning("[StageManager] PlayerController를 찾을 수 없음", this);

        return player != null;
    }

    // 나중에 PlayerController에 SetInputEnabled(bool)를 만들면 그걸로 교체
    private void SetPlayerInput(bool enabled)
    {
        if (enabled) player.InputActions.Player.Enable();
        else player.InputActions.Player.Disable();
    }
    public void RestartStage()
    {
        StopAllCoroutines();
        StartCoroutine(RestartRoutine());
    }
    private IEnumerator RestartRoutine()
    {
        isTransitioning = true;

        if (!TryGetPlayer())
        {
            isTransitioning = false;
            yield break;
        }
        SetPlayerInput(false);

        yield return new WaitForSeconds(deathDelay);

        if (ScreenFader.Instance != null)
        {
            yield return ScreenFader.Instance.FadeOut();
        }
        SpawnManager.Instance.StopAll();
        EnemyRegistry.Instance.ClearAll();

        foreach (Projectile projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            Destroy(projectile.gameObject);

        foreach (Room room in FindObjectsByType<Room>(FindObjectsSortMode.None))
            room.ResetRoom();

        player.GetComponent<Player>().ResetPlayer();

        GameManager.Instance.CompleteRestart();

        yield return EnterRoomRoutine(startRoom, isFirstRoom: true); //페이드 아웃 후 처음 방 가기
    }

    Room GetRoom(int roomIndex)
    {
        foreach(Room r in rooms)
        {
            if(r.roomIndex == roomIndex)
                return r;
        }
        return null;
    }
}
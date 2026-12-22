using System.Collections;
using UnityEngine;

public class RockBarrier : MonoBehaviour
{
    [SerializeField] private Transform[] rocks;
    [SerializeField] private ParticleSystem dust; //흙먼지
    [SerializeField] private float shakeTime = 0.3f;   //떨리는 시간
    [SerializeField] private float shakePower = 0.1f;  //떨리는 정도
    [SerializeField] private float sinkInterval = 0.1f; //다음 바위가 내려가기까지 간격
    [SerializeField] private float sinkTime = 0.5f;    //바위 하나가 내려가는 시간
    [SerializeField] private float sinkDepth = 6f;     //내려가는 깊이

    private Vector3[] startPositions;

    //바위가 전부 내려가는 데 걸리는 시간
    public float OpenTime => shakeTime + sinkInterval * rocks.Length + sinkTime;

    private void Awake()
    {
        startPositions = new Vector3[rocks.Length];
        for (int i = 0; i < rocks.Length; i++)
            startPositions[i] = rocks[i].localPosition;
    }

    public void Open()
    {
        StartCoroutine(OpenRoutine());
    }

    public void Close()
    {
        StopAllCoroutines();
        for (int i = 0; i < rocks.Length; i++)
        {
            rocks[i].localPosition = startPositions[i];
            rocks[i].gameObject.SetActive(true);
        }
    }

    private IEnumerator OpenRoutine()
    {
        dust.Play();

        //떨림
        for (float time = 0f; time < shakeTime; time += Time.deltaTime)
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                float offset = Random.Range(-shakePower, shakePower);
                rocks[i].localPosition = startPositions[i] + Vector3.right * offset;
            }
            yield return null;
        }
        for (int i = 0; i < rocks.Length; i++)
        {
            StartCoroutine(SinkRoutine(i));
            yield return new WaitForSeconds(sinkInterval);
        }
    }

    private IEnumerator SinkRoutine(int index)
    {
        for (float time = 0f; time < sinkTime; time += Time.deltaTime)
        {
            float t = time / sinkTime;
            rocks[index].localPosition = startPositions[index] + Vector3.down * (sinkDepth * t * t);
            yield return null;
        }
        rocks[index].gameObject.SetActive(false);
    }
}

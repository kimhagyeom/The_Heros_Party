using System;
using System.Linq;
using UnityEngine;

namespace WitchGardenDemo
{
    // 2.5D 탑다운 시점을 위해 대상 위/뒤쪽에서 부드럽게 따라가는 카메라
    public class CameraFollow : Singleton<CameraFollow>
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 10f, -6f);
        public float followSpeed = 10f;
        [SerializeField] private float focusSmoothTime = 0.4f; // 대화 카메라 부드러움
        [SerializeField] private float amplitude = 0.5f;      // 흔들림 세기
        [SerializeField] private float shakeDuration = 0.2f;  // 지속시간 (amplitudeDuration 이름 변경)
        [SerializeField] private float frequency = 25f;       // 흔들림 빈도
        private float shakeTimer;
        private float shakePower;        // 흔들림 세기
        private float shakeLength;       //  흔들림 시간
        private Vector3 followPosition = Vector3.zero;
        private Transform focusTarget;
        private Vector3 focusVelocity;
        private float smoothTime;
        private bool isReturning;
        public bool IsReturning => isReturning;
        private Vector3 shakeOffset;
        private void Start()
        {
            followPosition = transform.position;
        }

        void LateUpdate()
        {
            Transform current = focusTarget != null ? focusTarget : target;   // 추가
            if (current == null) return;

            Vector3 desiredPosition = current.position + offset;

            if (focusTarget != null || isReturning)
                MoveSmooth(desiredPosition);
            else
                followPosition = Vector3.Lerp(followPosition, desiredPosition, followSpeed * Time.deltaTime);
            
            //transform.LookAt(target.position + Vector3.up);

            shakeOffset = Vector3.zero;

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;

                float ratio = Mathf.Clamp01(shakeTimer / shakeLength);

                float t = Time.time * frequency;
                float x = Mathf.PerlinNoise(t, 0f) * 2f - 1f;
                float y = Mathf.PerlinNoise(t, 100f) * 2f - 1f;

                shakeOffset = (transform.right * x + transform.up * y) * shakePower * ratio;
            }

            transform.position = followPosition + shakeOffset;
        }
        // 천천히 출발해서 천천히 멈추는 이동
        private void MoveSmooth(Vector3 desiredPosition)
        {
            if (isReturning)
            {
                // 돌아갈 때는 점점 빨라져서 평소 속도로 자연스럽게 이어짐
                smoothTime -= 0.3f * Time.deltaTime;
                if (smoothTime <= 0.1f)
                {
                    isReturning = false;
                    focusVelocity = Vector3.zero;
                    return;
                }
            }
            followPosition = Vector3.SmoothDamp(followPosition, desiredPosition, ref focusVelocity, smoothTime);
        }
        public void Follow(Transform t)
        {
            Follow(t, focusSmoothTime);
        }
        public void Follow(Transform t, float time)
        {   
            focusTarget = t;   
            smoothTime = time;
            isReturning = false;
        }
        public void ClearFocus()
        {
            if (focusTarget == null) return;

            focusTarget = null;
            isReturning = true;
        }
        // 기본 세기·시간으로 흔들기
        public void ShakeCamera()
        {
            ShakeCamera(amplitude, shakeDuration);
        }

        // 세기랑 시간을 정해서 흔들기
        public void ShakeCamera(float intensity, float duration)
        {
            shakePower = intensity;
            shakeLength = duration;
            shakeTimer = duration;
        }
    }
}

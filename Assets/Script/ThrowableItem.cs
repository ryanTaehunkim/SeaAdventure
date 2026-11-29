using UnityEngine;

/// <summary>
/// 던져진 아이템(유리병, 캔 등)에 붙이는 스크립트.
/// 처음 어딘가에 부딪히는 순간 소리를 내서, 범위 안의 경비가 그 위치를 조사하러 오게 합니다.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ThrowableItem : MonoBehaviour
{
    [Header("소음")]
    [Tooltip("소리가 들리는 반경. 이 안에 있는 경비가 소리 난 곳으로 이동합니다.")]
    [SerializeField] private float noiseRadius = 12f;

    [Header("정리")]
    [Tooltip("착지 후 이 시간이 지나면 아이템 오브젝트를 삭제합니다.")]
    [SerializeField] private float destroyDelay = 5f;

    [Header("디버그")]
    [SerializeField] private bool logNoise = true;

    /// <summary>소리가 들리는 반경 (ItemThrower가 조준 마커 크기를 맞출 때 사용)</summary>
    public float NoiseRadius => noiseRadius;

    private Rigidbody rb;
    private bool hasLanded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    /// <summary>ItemThrower가 계산한 초기 속도로 던집니다.</summary>
    public void Launch(Vector3 velocity)
    {
        rb.linearVelocity = velocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // 튕겨도 소리는 첫 충돌에서 한 번만 냅니다.
        if (hasLanded) return;
        hasLanded = true;

        Vector3 point = collision.GetContact(0).point;
        MakeNoise(point);

        Destroy(gameObject, destroyDelay);
    }

    private void MakeNoise(Vector3 point)
    {
        GuardAI[] guards = FindObjectsByType<GuardAI>(FindObjectsSortMode.None);
        int heard = 0;

        foreach (GuardAI guard in guards)
        {
            if (Vector3.Distance(guard.transform.position, point) > noiseRadius) continue;
            guard.HearNoise(point);
            heard++;
        }

        if (logNoise)
            Debug.Log($"[ThrowableItem] 소리 발생 (반경 {noiseRadius}m), 들은 경비 {heard}명", this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f);
        Gizmos.DrawWireSphere(transform.position, noiseRadius);
    }
}
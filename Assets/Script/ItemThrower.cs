using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// 플레이어(자라)에 붙이는 아이템 투척 스크립트.
/// 마우스 우클릭을 누르고 있으면 조준 지점(탄착점)에 마커가 표시되고,
/// 그 상태에서 좌클릭하면 그 지점으로 던집니다.
/// </summary>
public class ItemThrower : MonoBehaviour
{
    [Header("아이템")]
    [Tooltip("Rigidbody, Collider, ThrowableItem이 붙은 프리팹")]
    [SerializeField] private ThrowableItem itemPrefab;
    [Tooltip("시작할 때 지급되는 개수")]
    [SerializeField] private int startItemCount = 3;

    [Header("조준")]
    [Tooltip("비워두면 Main Camera를 자동으로 사용합니다.")]
    [SerializeField] private Transform cameraTransform;
    [Tooltip("조준 지점으로 지정할 수 있는 최대 거리 (플레이어 기준)")]
    [SerializeField] private float maxThrowDistance = 15f;
    [Tooltip("조준 Raycast가 맞출 레이어")]
    [SerializeField] private LayerMask aimMask = ~0;

    [Header("탄착점 마커")]
    [Tooltip("씬에 놓은 원판 오브젝트(납작한 Cylinder 등). 프로젝트 창의 프리팹이 아니라 Hierarchy의 오브젝트를 연결하세요. 콜라이더는 자동으로 꺼집니다.")]
    [SerializeField] private GameObject aimMarker;
    [SerializeField] private float markerHeightOffset = 0.05f;
    [Tooltip("체크하면 마커의 가로·세로 크기를 아이템의 소음 반경(지름)에 맞춥니다. 마커의 Y 크기는 그대로 유지됩니다.")]
    [SerializeField] private bool scaleMarkerToNoiseRadius = true;

    [Header("투척")]
    [Tooltip("아이템이 손에서 떠나는 높이 (플레이어 발 기준)")]
    [SerializeField] private float releaseHeight = 1.2f;
    [Tooltip("조준 지점 방향으로 이만큼 앞에서 생성 (플레이어 몸과 겹치지 않게)")]
    [SerializeField] private float releaseForwardOffset = 0.6f;
    [Tooltip("대략적인 비행 속도. 비행 시간 = 거리 / 이 값")]
    [SerializeField] private float throwSpeed = 12f;
    [SerializeField] private float minFlightTime = 0.4f;
    [SerializeField] private float maxFlightTime = 1.5f;

    [Header("이벤트")]
    [Tooltip("남은 아이템 개수가 바뀔 때 호출 (UI 연결용)")]
    public UnityEvent<int> onItemCountChanged;

    public int ItemCount { get; private set; }
    public bool IsAiming { get; private set; }

    private Vector3 markerBaseScale = Vector3.one;
    private bool loggedInvalidPoint;

    private void Start()
    {
        ItemCount = startItemCount;
        onItemCountChanged?.Invoke(ItemCount);

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        if (cameraTransform == null)
            Debug.LogError("[ItemThrower] 카메라를 찾지 못했습니다. Main Camera 태그를 확인하세요.", this);

        if (itemPrefab == null)
            Debug.LogWarning("[ItemThrower] 아이템 프리팹이 연결되지 않았습니다. 조준과 투척이 동작하지 않습니다.", this);

        if (aimMarker == null)
        {
            Debug.LogWarning("[ItemThrower] Aim Marker가 비어 있어 탄착점이 화면에 표시되지 않습니다.", this);
        }
        else
        {
            if (!aimMarker.scene.IsValid())
                Debug.LogWarning("[ItemThrower] Aim Marker가 씬 오브젝트가 아니라 프리팹 에셋입니다. Hierarchy의 오브젝트를 연결하세요.", this);

            markerBaseScale = aimMarker.transform.localScale;

            // 마커가 조준 Raycast·카메라 충돌을 방해하지 않도록 콜라이더를 끕니다.
            foreach (Collider col in aimMarker.GetComponentsInChildren<Collider>())
                col.enabled = false;
            aimMarker.SetActive(false);
        }
    }

    private void Update()
    {
        // 게임이 끝나 시간이 멈춘 뒤에는 던질 수 없습니다.
        if (Mathf.Approximately(Time.timeScale, 0f) || Mouse.current == null)
        {
            StopAiming();
            return;
        }

        bool wantsAim = Cursor.lockState == CursorLockMode.Locked &&
                        itemPrefab != null && ItemCount > 0 &&
                        Mouse.current.rightButton.isPressed;

        if (!wantsAim)
        {
            if (Mouse.current.rightButton.wasPressedThisFrame) LogWhyCannotAim();
            StopAiming();
            return;
        }

        IsAiming = true;

        if (!TryGetAimPoint(out Vector3 point, out Vector3 normal))
        {
            HideMarker();   // 닿지 않는 곳은 지정할 수 없음
            if (!loggedInvalidPoint)
            {
                loggedInvalidPoint = true;
                Debug.Log("[ItemThrower] 조준할 수 있는 지점이 없습니다. 바닥을 바라보고, 바닥에 Collider가 있는지, Aim Mask와 사거리를 확인하세요.", this);
            }
            return;
        }

        loggedInvalidPoint = false;
        ShowMarker(point + normal * markerHeightOffset, normal);

        if (Mouse.current.leftButton.wasPressedThisFrame)
            Throw(point);
    }

    // ───────────── 조준 ─────────────

    private bool TryGetAimPoint(out Vector3 point, out Vector3 normal)
    {
        point = Vector3.zero;
        normal = Vector3.up;
        if (cameraTransform == null) return false;

        // 카메라는 플레이어 뒤에 있으므로, 그 거리만큼 더 길게 쏩니다.
        float rayLength = maxThrowDistance +
                          Vector3.Distance(cameraTransform.position, transform.position) + 1f;

        RaycastHit[] hits = Physics.RaycastAll(cameraTransform.position, cameraTransform.forward,
            rayLength, aimMask, QueryTriggerInteraction.Ignore);

        // 플레이어 자신(업고 있는 토끼 포함)을 제외하고 가장 가까운 지점 선택
        float best = float.MaxValue;
        bool found = false;
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                point = hit.point;
                normal = hit.normal;
                found = true;
            }
        }

        if (!found) return false;
        return Vector3.Distance(transform.position, point) <= maxThrowDistance;
    }

    private void ShowMarker(Vector3 position, Vector3 normal)
    {
        if (aimMarker == null) return;
        if (!aimMarker.activeSelf) aimMarker.SetActive(true);

        Transform m = aimMarker.transform;
        m.position = position;
        m.rotation = Quaternion.FromToRotation(Vector3.up, normal);   // 바닥 면에 맞춰 눕힘

        if (scaleMarkerToNoiseRadius && itemPrefab != null)
        {
            float diameter = itemPrefab.NoiseRadius * 2f;
            m.localScale = new Vector3(diameter, markerBaseScale.y, diameter);
        }
    }

    private void HideMarker()
    {
        if (aimMarker != null && aimMarker.activeSelf) aimMarker.SetActive(false);
    }

    private void StopAiming()
    {
        IsAiming = false;
        loggedInvalidPoint = false;
        HideMarker();
    }

    /// <summary>우클릭을 눌렀는데 조준이 시작되지 않을 때 이유를 Console에 알려줍니다.</summary>
    private void LogWhyCannotAim()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            Debug.Log("[ItemThrower] 마우스가 잠겨 있지 않아 조준할 수 없습니다. 게임 화면을 한 번 클릭하세요.", this);
        else if (itemPrefab == null)
            Debug.Log("[ItemThrower] 아이템 프리팹이 연결되지 않았습니다.", this);
        else if (ItemCount <= 0)
            Debug.Log("[ItemThrower] 남은 아이템이 없습니다.", this);
    }

    // ───────────── 투척 ─────────────

    private void Throw(Vector3 target)
    {
        Vector3 start = transform.position + Vector3.up * releaseHeight;

        Vector3 flat = target - start;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.01f)
            start += flat.normalized * releaseForwardOffset;

        // 정해진 비행 시간 t 안에 목표 지점에 정확히 도달하는 초기 속도: v = (d - g·t²/2) / t
        Vector3 toTarget = target - start;
        float t = Mathf.Clamp(toTarget.magnitude / throwSpeed, minFlightTime, maxFlightTime);
        Vector3 velocity = (toTarget - 0.5f * Physics.gravity * t * t) / t;

        ThrowableItem item = Instantiate(itemPrefab, start, Quaternion.identity);
        IgnorePlayerCollision(item);
        item.Launch(velocity);

        ItemCount--;
        Debug.Log($"[ItemThrower] 아이템을 던졌습니다. 남은 개수: {ItemCount}", this);
        onItemCountChanged?.Invoke(ItemCount);
    }

    private void IgnorePlayerCollision(ThrowableItem item)
    {
        Collider[] itemCols = item.GetComponentsInChildren<Collider>();
        Collider[] playerCols = GetComponentsInChildren<Collider>();

        foreach (Collider pc in playerCols)
        {
            if (!pc.enabled || !pc.gameObject.activeInHierarchy) continue;
            foreach (Collider ic in itemCols)
                Physics.IgnoreCollision(ic, pc);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, maxThrowDistance);
    }
}
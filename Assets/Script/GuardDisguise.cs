using UnityEngine;

/// <summary>
/// 멀리서는 토끼 모습, 플레이어가 가까이 오면 경비 모습으로 바뀌는 특수 경비용 컴포넌트.
/// GuardAI는 수정하지 않고, GuardAI.CurrentState만 읽어서 사용합니다.
/// </summary>
[RequireComponent(typeof(GuardAI))]
public class GuardDisguise : MonoBehaviour
{
    [Tooltip("비워두면 Player 태그 오브젝트를 자동으로 찾습니다.")]
    [SerializeField] private Transform player;

    [Header("모델 (경비 오브젝트의 자식이어야 합니다)")]
    [Tooltip("경비의 원래 모습")]
    [SerializeField] private GameObject guardModel;
    [Tooltip("멀리서 보이는 가짜 토끼 모습")]
    [SerializeField] private GameObject rabbitModel;

    [Header("정체 공개")]
    [Tooltip("플레이어가 이 거리(수평) 안으로 들어오면 경비 모습으로 바뀝니다.")]
    [SerializeField] private float revealDistance = 7f;
    [Tooltip("체크하면 한 번 정체가 드러난 뒤 계속 경비 모습을 유지합니다.")]
    [SerializeField] private bool permanentReveal = true;
    [Tooltip("영구 공개를 끈 경우, 이 거리만큼 더 멀어져야 다시 토끼로 돌아갑니다 (깜빡임 방지).")]
    [SerializeField] private float restoreMargin = 2f;

    [Header("디버그")]
    [SerializeField] private bool logChange = true;

    public bool IsRevealed { get; private set; }

    private GuardAI guardAI;

    private void Awake()
    {
        guardAI = GetComponent<GuardAI>();
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            else Debug.LogWarning("[GuardDisguise] Player 태그 오브젝트를 찾지 못했습니다.", this);
        }

        if (guardModel == null || rabbitModel == null)
            Debug.LogWarning("[GuardDisguise] Guard Model / Rabbit Model이 연결되지 않았습니다.", this);

        // 시작은 토끼로 위장한 상태
        ApplyModel(false);
    }

    private void Update()
    {
        if (player == null) return;

        // 의심·추격 중인 경비가 토끼 모습이면 어색하므로, 이때는 항상 경비 모습
        bool aware = guardAI.CurrentState == GuardAI.GuardState.Suspicion ||
                     guardAI.CurrentState == GuardAI.GuardState.Chase;

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        float distance = flat.magnitude;

        if (!IsRevealed)
        {
            if (aware || distance <= revealDistance)
                SetRevealed(true);
        }
        else if (!permanentReveal && !aware && distance > revealDistance + restoreMargin)
        {
            SetRevealed(false);
        }
    }

    private void SetRevealed(bool revealed)
    {
        if (IsRevealed == revealed) return;
        ApplyModel(revealed);
        if (logChange)
            Debug.Log($"[GuardDisguise] {name}: {(revealed ? "경비 모습으로 전환" : "토끼 모습으로 복귀")}", this);
    }

    private void ApplyModel(bool revealed)
    {
        IsRevealed = revealed;
        if (guardModel != null) guardModel.SetActive(revealed);
        if (rabbitModel != null) rabbitModel.SetActive(!revealed);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, revealDistance);

        if (!permanentReveal)
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, revealDistance + restoreMargin);
        }
    }
}
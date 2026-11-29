using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 오징어 스크립트: 거북이가 오징어의 감지 범위 안에 들어오면 Ink 화면을 일정 시간 동안 보여준다.
/// 감지 방식은 GuardAI와 동일 (거리 → 시야각 → 장애물 가림 순으로 판정).
///
/// 사용법: 오징어 오브젝트에 이 스크립트를 붙인다.
///  - Ink 화면은 Inspector의 'Ink Duration'(초) 동안 유지된다.
///  - Ink Screen을 비워두면 전체 화면 UI가 자동으로 만들어진다. (Ink Sprite에 이미지를 넣으면 그 이미지 사용)
/// </summary>
public class SquidInkScreen : MonoBehaviour
{
    [Header("대상")]
    [Tooltip("비워두면 Player 태그 오브젝트 → 이름으로 순서대로 자동 검색합니다.")]
    [SerializeField] private Transform player;
    [SerializeField] private string playerObjectName = "colobus";

    [Header("감지 (GuardAI와 동일)")]
    [SerializeField] private float viewDistance = 10f;
    [Range(10f, 360f)]
    [SerializeField] private float viewAngle = 90f;
    [Tooltip("오징어의 눈 높이 (Raycast 시작점)")]
    [SerializeField] private float eyeHeight = 1f;
    [Tooltip("플레이어의 어느 높이를 조준할지")]
    [SerializeField] private float targetHeight = 0.5f;
    [Tooltip("오징어 모델의 앞이 transform.forward와 다를 때 보정 (예: 뒤를 보면 180)")]
    [Range(-180f, 180f)]
    [SerializeField] private float viewYawOffset = 0f;

    [Header("Ink 화면")]
    [Tooltip("Ink 화면이 완전히 보이는 시간(초). 페이드 인/아웃 시간은 제외입니다.")]
    [SerializeField] private float inkDuration = 3f;
    [Tooltip("Ink가 번지며 나타나는 시간(초)")]
    [SerializeField] private float fadeInTime = 0.2f;
    [Tooltip("Ink가 사라지는 시간(초)")]
    [SerializeField] private float fadeOutTime = 0.8f;
    [Range(0f, 1f)]
    [SerializeField] private float maxAlpha = 0.95f;
    [Tooltip("Ink가 끝난 뒤 다시 감지되어도 이 시간(초) 동안은 다시 나오지 않습니다.")]
    [SerializeField] private float cooldown = 5f;

    [Header("Ink UI (선택)")]
    [Tooltip("직접 만든 Ink UI의 CanvasGroup. 비워두면 전체 화면 UI를 자동 생성합니다.")]
    [SerializeField] private CanvasGroup inkScreen;
    [Tooltip("자동 생성할 때 사용할 Ink 이미지. 비워두면 단색으로 화면을 덮습니다.")]
    [SerializeField] private Sprite inkSprite;
    [SerializeField] private Color inkColor = new Color(0.03f, 0.02f, 0.08f, 1f);
    [Tooltip("자동 생성한 UI가 다른 UI 위에 보이도록 하는 순서")]
    [SerializeField] private int sortingOrder = 100;

    [Header("이벤트")]
    [Tooltip("Ink가 시작될 때 호출됩니다. (효과음 재생 등을 연결)")]
    public UnityEvent onInkStart;

    public bool IsInkShowing => inkRoutine != null;

    private Coroutine inkRoutine;
    private float nextAllowedTime;
    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    private void Start()
    {
        // 거북이 자동 검색
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) p = GameObject.Find(playerObjectName);

            if (p != null) player = p.transform;
            else Debug.LogWarning($"[SquidInkScreen] Player 태그 또는 '{playerObjectName}' 오브젝트를 찾지 못했습니다.", this);
        }

        // Ink UI 준비
        if (inkScreen == null) inkScreen = CreateInkScreen();
        inkScreen.alpha = 0f;
        inkScreen.blocksRaycasts = false;
        inkScreen.interactable = false;
    }

    private void Update()
    {
        if (player == null || inkScreen == null) return;
        if (inkRoutine != null) return;                 // 이미 Ink가 나오는 중
        if (Time.time < nextAllowedTime) return;        // 쿨다운 중

        if (CanSeePlayer())
            inkRoutine = StartCoroutine(ShowInk());
    }

    // ───────────── Ink 화면 연출 ─────────────

    private IEnumerator ShowInk()
    {
        onInkStart?.Invoke();

        yield return Fade(0f, maxAlpha, fadeInTime);
        yield return new WaitForSeconds(inkDuration);   // 거북이가 범위를 벗어나도 설정한 시간 동안 유지
        yield return Fade(maxAlpha, 0f, fadeOutTime);

        inkScreen.alpha = 0f;
        nextAllowedTime = Time.time + cooldown;
        inkRoutine = null;
    }

    private IEnumerator Fade(float from, float to, float time)
    {
        if (time <= 0f)
        {
            inkScreen.alpha = to;
            yield break;
        }

        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            inkScreen.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        inkScreen.alpha = to;
    }

    private CanvasGroup CreateInkScreen()
    {
        var canvasObj = new GameObject("InkScreenCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var group = canvasObj.AddComponent<CanvasGroup>();

        var imageObj = new GameObject("Ink");
        imageObj.transform.SetParent(canvasObj.transform, false);

        var image = imageObj.AddComponent<Image>();
        image.sprite = inkSprite;
        image.color = inkColor;
        image.raycastTarget = false;                    // 마우스 입력을 막지 않음

        RectTransform rt = image.rectTransform;         // 화면 전체를 덮음
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        return group;
    }

    // ───────────── 감지 (GuardAI와 동일한 방식) ─────────────

    private Vector3 ViewForward => Quaternion.Euler(0f, viewYawOffset, 0f) * transform.forward;

    private bool CanSeePlayer()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * targetHeight;
        Vector3 toTarget = target - eye;

        // 1) 거리
        if (toTarget.magnitude > viewDistance) return false;

        // 2) 시야각 (수평 기준)
        Vector3 flat = toTarget;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.0001f &&
            Vector3.Angle(ViewForward, flat) > viewAngle * 0.5f)
            return false;

        // 3) 장애물 가림 (오징어 자신을 제외하고 처음 맞은 것이 거북이여야 함)
        int count = Physics.RaycastNonAlloc(eye, toTarget.normalized, hitBuffer,
            viewDistance, ~0, QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        Transform nearestHit = null;
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hitBuffer[i];
            if (h.transform.IsChildOf(transform)) continue;   // 오징어 자신의 콜라이더는 무시
            if (h.distance < nearest)
            {
                nearest = h.distance;
                nearestHit = h.transform;
            }
        }

        return nearestHit != null && (nearestHit == player || nearestHit.IsChildOf(player));
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, viewDistance);

        Vector3 fwd = Quaternion.Euler(0f, viewYawOffset, 0f) * transform.forward;
        Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * fwd;
        Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * fwd;
        Gizmos.DrawLine(eye, eye + left * viewDistance);
        Gizmos.DrawLine(eye, eye + right * viewDistance);
    }
}

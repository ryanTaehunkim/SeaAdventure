using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("참조 (비워두면 씬에서 자동으로 찾습니다)")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private RabbitOxygenSystem oxygenSystem;
    [SerializeField] private ItemThrower itemThrower;
    [SerializeField] private PlayerController2 player;

    [Header("게이지")]
    [SerializeField] private Slider oxygenSlider;
    [Tooltip("토끼를 구출하기 전에는 숨길 산소 게이지 UI 전체(배경·아이콘 포함). 비워두면 Oxygen Slider 오브젝트만 숨깁니다. UIManager가 붙은 오브젝트는 지정하지 마세요.")]
    [SerializeField] private GameObject oxygenGaugeRoot;
    [SerializeField] private Slider timeSlider;

    [Header("텍스트")]
    [SerializeField] private TMP_Text timeText;
    [Tooltip("탈출구 안내 같은 짧은 메시지")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageDuration = 2.5f;

    [Header("던질 아이템")]
    [Tooltip("남은 던질 아이템 개수를 표시할 텍스트")]
    [SerializeField] private TMP_Text itemCountText;
    [Tooltip("{0} 자리에 남은 개수가 들어갑니다. 예) x {0}")]
    [SerializeField] private string itemCountFormat = "x {0}";

    [Header("결과 화면")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    [SerializeField] private TMP_Text loseReasonText;

    private float messageTimer;

    private void Start()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (oxygenSystem == null) oxygenSystem = FindFirstObjectByType<RabbitOxygenSystem>();
        if (itemThrower == null) itemThrower = FindFirstObjectByType<ItemThrower>();
        if (player == null) player = FindFirstObjectByType<PlayerController2>();

        if (gameManager == null)
        {
            Debug.LogWarning("[UIManager] GameManager를 찾지 못했습니다.", this);
        }
        else
        {
            gameManager.onGameWon.AddListener(ShowWin);
            gameManager.onGameLost.AddListener(ShowLose);
            gameManager.onMessage.AddListener(ShowMessage);
        }

        if (oxygenSystem == null)
            Debug.LogWarning("[UIManager] RabbitOxygenSystem을 찾지 못했습니다.", this);
        else
            oxygenSystem.onOxygenChanged.AddListener(OnOxygenChanged);

        if (itemThrower == null)
        {
            Debug.LogWarning("[UIManager] ItemThrower를 찾지 못했습니다.", this);
        }
        else
        {
            itemThrower.onItemCountChanged.AddListener(OnItemCountChanged);
            // ItemThrower가 먼저 시작해서 첫 이벤트를 놓쳤을 경우를 대비해 현재 값으로 한 번 갱신
            OnItemCountChanged(itemThrower.ItemCount);
        }

        if (player == null)
            Debug.LogWarning("[UIManager] PlayerController2를 찾지 못했습니다. 산소 게이지가 표시되지 않을 수 있습니다.", this);
        else
            player.onRabbitRescued.AddListener(ShowOxygenGauge);

        // 초기 상태
        if (oxygenSlider != null) oxygenSlider.value = 1f;
        SetOxygenGaugeVisible(false);   // 토끼를 구출하기 전에는 숨김
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.onGameWon.RemoveListener(ShowWin);
            gameManager.onGameLost.RemoveListener(ShowLose);
            gameManager.onMessage.RemoveListener(ShowMessage);
        }
        if (oxygenSystem != null)
            oxygenSystem.onOxygenChanged.RemoveListener(OnOxygenChanged);
        if (itemThrower != null)
            itemThrower.onItemCountChanged.RemoveListener(OnItemCountChanged);
        if (player != null)
            player.onRabbitRescued.RemoveListener(ShowOxygenGauge);
    }

    private void Update()
    {
        UpdateTime();
        UpdateMessage();
    }

    // ───────────── 갱신 ─────────────

    private void UpdateTime()
    {
        if (gameManager == null) return;

        if (timeSlider != null) timeSlider.value = gameManager.TimeNormalized;

        if (timeText != null)
        {
            int total = Mathf.CeilToInt(gameManager.RemainingTime);
            timeText.text = $"{total / 60:00}:{total % 60:00}";
        }
    }

    private void OnOxygenChanged(float normalized)
    {
        if (oxygenSlider != null) oxygenSlider.value = normalized;
    }

    private void ShowOxygenGauge() => SetOxygenGaugeVisible(true);

    private void SetOxygenGaugeVisible(bool visible)
    {
        GameObject target = oxygenGaugeRoot != null
            ? oxygenGaugeRoot
            : (oxygenSlider != null ? oxygenSlider.gameObject : null);

        if (target != null) target.SetActive(visible);
    }

    private void OnItemCountChanged(int count)
    {
        if (itemCountText != null)
            itemCountText.text = string.Format(itemCountFormat, count);
    }

    private void UpdateMessage()
    {
        if (messageText == null || !messageText.gameObject.activeSelf) return;

        messageTimer -= Time.unscaledDeltaTime;
        if (messageTimer <= 0f) messageText.gameObject.SetActive(false);
    }

    // ───────────── 이벤트 ─────────────

    private void ShowMessage(string message)
    {
        if (messageText == null) return;
        messageText.text = message;
        messageText.gameObject.SetActive(true);
        messageTimer = messageDuration;
    }

    private void ShowWin()
    {
        if (messageText != null) messageText.gameObject.SetActive(false);
        if (winPanel != null) winPanel.SetActive(true);
    }

    private void ShowLose(GameManager.LoseReason reason)
    {
        if (messageText != null) messageText.gameObject.SetActive(false);
        if (losePanel != null) losePanel.SetActive(true);

        if (loseReasonText != null)
        {
            switch (reason)
            {
                case GameManager.LoseReason.Caught:
                    loseReasonText.text = "경비에게 붙잡혔습니다!";
                    break;
                case GameManager.LoseReason.OxygenDepleted:
                    loseReasonText.text = "토끼의 산소가 모두 소진되었습니다.";
                    break;
                case GameManager.LoseReason.TimeUp:
                    loseReasonText.text = "제한 시간이 종료되었습니다.";
                    break;
            }
        }
    }
}
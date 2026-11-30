using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// 탈출구. 거북이가 토끼를 업고 도착하면 엔딩 화면(질문 + 선택지 2개)을 띄운다.
/// 토끼 없이 도착하면 기존처럼 안내 메시지를 보여준다.
///
/// 엔딩 화면이 떠 있는 동안에는 Inspector 값(문구, 글씨 크기, 폰트, 색, 위치)이 실시간으로 반영된다.
/// 'Preview UI'를 켜면 탈출구에 가지 않아도 엔딩 화면을 바로 볼 수 있다.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ExitGoal : MonoBehaviour
{
    public enum WinGameTiming
    {
        [Tooltip("GameManager.WinGame()을 호출하지 않습니다.")]
        Never,
        [Tooltip("엔딩 화면이 뜨는 순간 호출합니다.")]
        WhenEndingShown,
        [Tooltip("선택지를 누른 뒤에 호출합니다.")]
        AfterChoice
    }

    [Header("기존 설정")]
    [Tooltip("비워두면 씬에서 GameManager를 자동으로 찾습니다.")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private string needRabbitMessage = "토끼를 구출해야 탈출할 수 있어요!";

    [Header("엔딩 → GameManager 연동")]
    [Tooltip("GameManager.WinGame()을 언제 호출할지 정합니다. WinGame이 자체 승리 화면을 띄운다면 Never로 두세요.")]
    [SerializeField] private WinGameTiming callWinGame = WinGameTiming.AfterChoice;

    [Header("미리보기 (값 조정용)")]
    [Tooltip("게임 실행 중에 켜면 탈출구에 가지 않아도 엔딩 화면이 바로 나타납니다. 이 상태에서 아래 값을 바꾸면 화면에 바로 반영돼요. 끄면 사라집니다. (미리보기 중에는 게임이 멈추지 않고 버튼 이벤트도 실행되지 않습니다)")]
    [SerializeField] private bool previewUI = false;

    [Header("엔딩 문구")]
    [TextArea(1, 3)]
    [SerializeField] private string questionText = "토끼 구출에 성공했습니다. 토끼를 어떻게 하실 건가요?";
    [SerializeField] private string answerAText = "토끼를 풀어주며 우정을 쌓는다";
    [SerializeField] private string answerBText = "토끼의 간을 빼먹는다";

    [Header("글씨 크기 (기준 해상도 1920x1080)")]
    [SerializeField] private int questionFontSize = 56;
    [SerializeField] private int answerFontSize = 40;

    [Header("모양")]
    [Tooltip("비워두면 컴퓨터에 설치된 한글 폰트(맑은 고딕 등)를 자동으로 사용합니다.")]
    [SerializeField] private Font font;
    [SerializeField] private Color textColor = Color.white;
    [Tooltip("화면 전체를 덮는 배경 색(투명도로 어둡기 조절)")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.7f);
    [SerializeField] private Vector2 buttonSize = new Vector2(900f, 90f);

    [Header("선택지 A 버튼 색")]
    [Tooltip("평소 색 (투명도로 배경 비침 조절)")]
    [SerializeField] private Color answerANormalColor = new Color(1f, 1f, 1f, 0.15f);
    [Tooltip("마우스를 올렸을 때 / 눌렀을 때 색")]
    [SerializeField] private Color answerAHoverColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("선택지 B 버튼 색")]
    [Tooltip("평소 색 (투명도로 배경 비침 조절)")]
    [SerializeField] private Color answerBNormalColor = new Color(1f, 1f, 1f, 0.15f);
    [Tooltip("마우스를 올렸을 때 / 눌렀을 때 색")]
    [SerializeField] private Color answerBHoverColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("배치 (화면 정가운데 기준, 위쪽이 + / 아래쪽이 -)")]
    [Tooltip("질문 위치. 양수면 정가운데보다 위에 표시됩니다.")]
    [SerializeField] private float questionYOffset = 120f;
    [Tooltip("첫 번째 선택지 위치")]
    [SerializeField] private float answerYOffset = -60f;
    [Tooltip("선택지 사이 간격")]
    [SerializeField] private float answerSpacing = 110f;

    [Header("연출")]
    [Tooltip("엔딩 화면이 서서히 나타나는 시간(초)")]
    [SerializeField] private float fadeInTime = 0.6f;
    [Tooltip("켜면 엔딩 화면이 뜨는 동안 게임이 멈춥니다.")]
    [SerializeField] private bool pauseTimeOnEnding = true;
    [Tooltip("엔딩 때 추가로 꺼야 하는 스크립트가 있으면 넣으세요. (PlayerController2, CameraController는 자동으로 꺼집니다)")]
    [SerializeField] private Behaviour[] extraDisableOnEnding;

    [Header("이벤트")]
    public UnityEvent onEndingShown;
    [Tooltip("'토끼를 풀어주며 우정을 쌓는다'를 눌렀을 때 호출")]
    public UnityEvent onFriendshipChosen;
    [Tooltip("'토끼의 간을 빼먹는다'를 눌렀을 때 호출")]
    public UnityEvent onLiverChosen;

    // 생성된 UI 요소 (Inspector 값을 실시간 반영하기 위해 보관)
    private GameObject canvasObj;
    private CanvasGroup canvasGroup;
    private Image backgroundImage;
    private Text questionLabel;
    private Button buttonA;
    private Button buttonB;
    private Image buttonAImage;
    private Image buttonBImage;
    private Text answerALabel;
    private Text answerBLabel;

    private Font cachedOSFont;
    private bool hasShown;
    private bool isPreview;
    private bool pausedTime;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Start()
    {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();
        if (gameManager == null)
            Debug.LogWarning("[ExitGoal] GameManager를 찾지 못했습니다. 엔딩 화면은 나오지만 WinGame 호출과 안내 메시지는 동작하지 않습니다.", this);
    }

    private void Update()
    {
        // 미리보기: 체크박스를 켜면 엔딩 화면을 바로 보여주고, 끄면 지움
        if (previewUI && canvasObj == null && !hasShown)
        {
            BuildUI();
            canvasGroup.alpha = 1f;
            isPreview = true;
        }
        else if (!previewUI && isPreview)
        {
            DestroyUI();
        }

        // 엔딩 화면이 떠 있는 동안 Inspector 값을 매 프레임 반영 (게임이 멈춰 있어도 동작)
        if (canvasObj != null)
            ApplyUISettings();
    }

    private void OnDestroy()
    {
        // 씬을 다시 불러올 때 멈춰 있던 시간을 되돌림
        if (pausedTime) Time.timeScale = 1f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasShown || !other.CompareTag("Player")) return;

        PlayerController2 pc = other.GetComponentInParent<PlayerController2>();
        if (pc == null) return;

        if (pc.HasRabbit)
        {
            ShowEnding(pc);
        }
        else if (gameManager != null)
        {
            gameManager.ShowMessage(needRabbitMessage);
        }
    }

    // 탈출구 안에 서 있는 채로 토끼를 업은 경우에도 엔딩이 나오도록 유지
    private void OnTriggerStay(Collider other)
    {
        if (hasShown || !other.CompareTag("Player")) return;

        PlayerController2 pc = other.GetComponentInParent<PlayerController2>();
        if (pc != null && pc.HasRabbit)
            ShowEnding(pc);
    }

    // ───────────── 엔딩 화면 ─────────────

    private void ShowEnding(PlayerController2 pc)
    {
        hasShown = true;

        DisableControls(pc);

        // 마우스 커서 풀기 (버튼을 누를 수 있도록)
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (canvasObj == null)
        {
            BuildUI();
            StartCoroutine(FadeIn());
        }
        else
        {
            // 미리보기 화면이 이미 떠 있으면 그대로 실제 엔딩으로 전환
            isPreview = false;
            canvasGroup.alpha = 1f;
        }

        if (pauseTimeOnEnding)
        {
            Time.timeScale = 0f;
            pausedTime = true;
        }

        if (callWinGame == WinGameTiming.WhenEndingShown && gameManager != null)
            gameManager.WinGame();

        onEndingShown?.Invoke();
    }

    private IEnumerator FadeIn()
    {
        canvasGroup.alpha = 0f;
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.unscaledDeltaTime;               // 게임이 멈춰 있어도 진행
            canvasGroup.alpha = Mathf.Clamp01(t / fadeInTime);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    /// <summary>엔딩 중에 거북이가 움직이거나 마우스 커서가 다시 잠기지 않도록 조작 스크립트를 끈다.</summary>
    private void DisableControls(PlayerController2 pc)
    {
        pc.enabled = false;

        if (Camera.main != null)
        {
            foreach (MonoBehaviour mb in Camera.main.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.StartsWith("CameraController"))
                    mb.enabled = false;
            }
        }

        if (extraDisableOnEnding != null)
        {
            foreach (Behaviour b in extraDisableOnEnding)
                if (b != null) b.enabled = false;
        }
    }

    private void OnChoose(int index)
    {
        string chosen = index == 0 ? answerAText : answerBText;

        // 미리보기 중에는 이벤트나 WinGame을 실행하지 않음
        if (isPreview)
        {
            Debug.Log("[ExitGoal] (미리보기) 선택: " + chosen, this);
            return;
        }

        // 중복 클릭 방지
        buttonA.interactable = false;
        buttonB.interactable = false;

        Debug.Log("[ExitGoal] 선택: " + chosen, this);

        if (index == 0) onFriendshipChosen?.Invoke();
        else onLiverChosen?.Invoke();

        if (callWinGame == WinGameTiming.AfterChoice && gameManager != null)
            gameManager.WinGame();
    }

    // ───────────── UI 생성 / 실시간 반영 ─────────────

    private void BuildUI()
    {
        EnsureEventSystem();

        canvasObj = new GameObject("EndingCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        canvasGroup = canvasObj.AddComponent<CanvasGroup>();

        // 배경 (화면 전체를 덮고 뒤쪽 클릭을 막음)
        backgroundImage = CreateImage("Background", canvasObj.transform);
        Stretch(backgroundImage.rectTransform);

        // 질문
        questionLabel = CreateText("Question", canvasObj.transform);

        // 선택지 두 개
        buttonA = CreateButton("AnswerA", canvasObj.transform, () => OnChoose(0), out buttonAImage, out answerALabel);
        buttonB = CreateButton("AnswerB", canvasObj.transform, () => OnChoose(1), out buttonBImage, out answerBLabel);

        // 현재 Inspector 값으로 모양/위치/문구 설정
        ApplyUISettings();
    }

    private void DestroyUI()
    {
        if (canvasObj != null) Destroy(canvasObj);
        canvasObj = null;
        isPreview = false;
    }

    /// <summary>Inspector의 문구, 크기, 폰트, 색, 위치를 UI에 반영한다. (매 프레임 호출되며 값이 같으면 변화 없음)</summary>
    private void ApplyUISettings()
    {
        backgroundImage.color = backgroundColor;

        StyleText(questionLabel, questionText, questionFontSize);
        Place(questionLabel.rectTransform, new Vector2(0f, questionYOffset), new Vector2(1600f, 260f));

        StyleButton(buttonA, buttonAImage, answerALabel, answerAText,
            new Vector2(0f, answerYOffset), answerANormalColor, answerAHoverColor);
        StyleButton(buttonB, buttonBImage, answerBLabel, answerBText,
            new Vector2(0f, answerYOffset - answerSpacing), answerBNormalColor, answerBHoverColor);
    }

    private void StyleButton(Button button, Image image, Text label, string content, Vector2 position,
                             Color normalColor, Color hoverColor)
    {
        Place(image.rectTransform, position, buttonSize);

        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = hoverColor;
        colors.pressedColor = hoverColor;
        colors.selectedColor = normalColor;
        colors.disabledColor = new Color(normalColor.r, normalColor.g, normalColor.b, normalColor.a * 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        StyleText(label, content, answerFontSize);
    }

    private void StyleText(Text text, string content, int size)
    {
        text.text = content;
        text.font = ResolveFont();
        text.fontSize = size;
        text.color = textColor;
    }

    private Button CreateButton(string objName, Transform parent, UnityAction onClick, out Image image, out Text label)
    {
        image = CreateImage(objName, parent);
        image.color = Color.white;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        label = CreateText("Label", image.transform);
        Stretch(label.rectTransform);

        return button;
    }

    private Image CreateImage(string objName, Transform parent)
    {
        var obj = new GameObject(objName);
        obj.transform.SetParent(parent, false);
        return obj.AddComponent<Image>();
    }

    private Text CreateText(string objName, Transform parent)
    {
        var obj = new GameObject(objName);
        obj.transform.SetParent(parent, false);

        var text = obj.AddComponent<Text>();
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private Font ResolveFont()
    {
        if (font != null) return font;

        // OS 폰트는 한 번만 만들어 재사용 (매 프레임 새로 만들지 않도록)
        if (cachedOSFont == null)
        {
            cachedOSFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "NanumGothic", "Arial" }, 32);
        }
        return cachedOSFont;
    }

    private static void Place(RectTransform rt, Vector2 anchoredPosition, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>버튼을 누르려면 씬에 EventSystem이 있어야 하므로, 없으면 자동으로 만든다.</summary>
    private void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        var module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }
}

using UnityEngine;

/// <summary>
/// 토끼를 구출하면(PlayerController2.onRabbitRescued) 지정한 위치들에 공기 방울을 생성합니다.
/// 구출 전에는 맵에 공기 방울이 존재하지 않습니다.
/// </summary>
public class OxygenBubbleSpawner : MonoBehaviour
{
    [Tooltip("비워두면 씬에서 PlayerController2를 자동으로 찾습니다.")]
    [SerializeField] private PlayerController2 player;

    [Header("스폰 설정")]
    [Tooltip("OxygenBubble 스크립트가 붙은 프리팹")]
    [SerializeField] private GameObject bubblePrefab;
    [Tooltip("공기 방울이 생성될 위치들 (빈 오브젝트를 배치해서 연결)")]
    [SerializeField] private Transform[] spawnPoints;

    private bool hasSpawned;

    private void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController2>();

        if (player == null)
        {
            Debug.LogWarning("[OxygenBubbleSpawner] PlayerController2를 찾지 못했습니다.", this);
        }
        else
        {
            player.onRabbitRescued.AddListener(SpawnBubbles);
        }

        if (bubblePrefab == null)
            Debug.LogWarning("[OxygenBubbleSpawner] 공기 방울 프리팹이 연결되지 않았습니다.", this);
        else if (bubblePrefab.GetComponent<OxygenBubble>() == null)
            Debug.LogWarning("[OxygenBubbleSpawner] 프리팹에 OxygenBubble 스크립트가 없습니다.", this);

        if (spawnPoints == null || spawnPoints.Length == 0)
            Debug.LogWarning("[OxygenBubbleSpawner] 스폰 위치가 없습니다.", this);
    }

    private void OnDestroy()
    {
        if (player != null)
            player.onRabbitRescued.RemoveListener(SpawnBubbles);
    }

    /// <summary>토끼 구출 시 한 번만 호출됩니다.</summary>
    public void SpawnBubbles()
    {
        if (hasSpawned || bubblePrefab == null || spawnPoints == null) return;
        hasSpawned = true;

        int count = 0;
        foreach (Transform point in spawnPoints)
        {
            if (point == null) continue;
            Instantiate(bubblePrefab, point.position, point.rotation);
            count++;
        }

        Debug.Log($"[OxygenBubbleSpawner] 공기 방울 {count}개를 생성했습니다.", this);
    }

    private void OnDrawGizmos()
    {
        if (spawnPoints == null) return;

        Gizmos.color = Color.cyan;
        foreach (Transform point in spawnPoints)
        {
            if (point != null) Gizmos.DrawWireSphere(point.position, 0.4f);
        }
    }
}
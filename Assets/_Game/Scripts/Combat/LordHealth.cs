using UnityEngine;

/// <summary>
/// 사장 체력 · 체포. 급습이 시작될 때(재도전 포함) 최대로 채우고, 경찰에게 맞으면 줄어든다.
/// 급습 중 판매점 주변 반경 안에서는 초당 회복한다. 사장 체력 또는 판매점 체력이 0이면 체포: 이동 · 발사를 멈추고 '체포!'를 띄운다.
/// 판정(2-4)은 아직 없다. 임시로 영업에 돌아가면 체포를 풀고 체력을 채운다. 체력바는 급습 중에만 보인다.
/// </summary>
public class LordHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 50;

    [Header("회복")]
    [Tooltip("판매점 중심에서 이 반경 안이면 회복")]
    [SerializeField] private float regenRadius = 6f;
    [SerializeField] private float regenPerSecond = 3f;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private SalesShop salesShop;
    [Tooltip("체포되면 끌 이동 컴포넌트")]
    [SerializeField] private LordMovement movement;

    [Header("표시")]
    [SerializeField] private float healthBarHeight = 2.6f;
    [SerializeField] private Vector2 healthBarSize = new Vector2(60f, 8f);
    [SerializeField] private Color healthBarColor = new Color(0.3f, 0.9f, 0.35f);
    [SerializeField] private int arrestFontSize = 56;

    public int MaxHealth => maxHealth;
    public int Health => Mathf.CeilToInt(health);
    public bool IsArrested { get; private set; }

    private float health;
    private GUIStyle arrestStyle;

    void Start()
    {
        if (salesShop == null) salesShop = FindFirstObjectByType<SalesShop>();
        if (movement == null) movement = GetComponent<LordMovement>();
        health = maxHealth;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        // 급습 시작: 최대로. 영업 복귀(임시): 체포 해제 + 최대로
        if (next == GameState.Night || (next == GameState.Day && IsArrested)) ResetHealth();
    }

    /// <summary>체력을 최대로 채우고 체포를 푼다.</summary>
    public void ResetHealth()
    {
        health = maxHealth;
        if (!IsArrested) return;

        IsArrested = false;
        if (movement != null) movement.enabled = true;
    }

    static bool IsNight => GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Night;

    void Update()
    {
        if (!IsNight || IsArrested || salesShop == null) return;

        // 판매점 체력 0(압수)도 임시로 같은 체포 연출
        if (salesShop.Health <= 0)
        {
            health = 0f;
            Arrest("판매점 체력 0");
            return;
        }

        if (health >= maxHealth) return;

        Vector3 d = transform.position - salesShop.transform.position;
        d.y = 0f;
        if (d.magnitude <= regenRadius) health = Mathf.Min(maxHealth, health + regenPerSecond * Time.deltaTime);
    }

    public void TakeDamage(int damage)
    {
        if (!IsNight || IsArrested || damage <= 0) return;

        health = Mathf.Max(0f, health - damage);
        if (health <= 0f) Arrest("사장 체력 0");
    }

    void Arrest(string reason)
    {
        IsArrested = true;
        if (movement != null) movement.enabled = false;
        Debug.Log($"[사장] 체포! ({reason}. 패배 판정은 2-4에서 구현)");
    }

    void OnGUI()
    {
        if (!IsNight) return;

        if (DebugWorldGui.WorldToGui(transform.position + Vector3.up * healthBarHeight, out Vector2 p))
            DebugWorldGui.Bar(p, healthBarSize, health / maxHealth, healthBarColor);

        if (!IsArrested) return;

        arrestStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        arrestStyle.fontSize = arrestFontSize;
        arrestStyle.normal.textColor = new Color(1f, 0.25f, 0.2f);
        GUI.Label(new Rect(0f, Screen.height * 0.62f, Screen.width, arrestFontSize + 20f), "체포!", arrestStyle);
    }
}

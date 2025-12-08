using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HealthBar: hiển thị thanh máu, luôn visible mặc định, chỉ ẩn khi owner chết (nếu chọn).
/// - Tự tìm Image fill và HealthComponent (owner) nếu có trong parent/children.
/// - Không gây lỗi nặng nếu không tìm thấy; log warning để debug.
/// </summary>
public class HealthBar : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Kéo thả HP_Fill vào đây (tùy chọn). Nếu để trống, script sẽ cố gắng tự tìm khi Awake/Start).")]
    [SerializeField] private Image fillImage;

    [Tooltip("Nếu đặt, HealthBar sẽ tự subscribe OnHealthChanged/OnDied cho component này.\nThường không cần gán nếu HealthBar nằm trong child của object có HealthComponent.")]
    [SerializeField] private HealthComponent ownerHealthComponent;

    private CanvasGroup canvasGroup;

    [Header("Fill animation")]
    [SerializeField] private float smoothSpeed = 8f;

    [Header("Hide on death (optional)")]
    [Tooltip("Nếu bật, khi Owner chết thanh máu sẽ fade out. Nếu tắt, thanh sẽ vẫn hiển thị (bạn có thể xoá/disable bằng code khác).")]
    [SerializeField] private bool hideWhenOwnerDies = true;
    [SerializeField] private float deathFadeDuration = 0.6f;

    private float targetFill = 1f;
    private float currentFill = 1f;
    private Coroutine fadeRoutine;

    private bool subscribedToOwner = false;

    private void Awake()
    {
        // ensure CanvasGroup exists
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f; // visible by default

        // try find fill image now
        TryFindFillImage(true);

        // try find owner HealthComponent if not assigned
        TryFindOwnerHealthComponent();
    }

    private void Start()
    {
        // double-check and initialize fill
        if (fillImage != null)
        {
            currentFill = targetFill = Mathf.Clamp01(currentFill);
            fillImage.fillAmount = currentFill;
            //Debug.Log($"HealthBar: Found fillImage '{fillImage.name}' on '{gameObject.name}'.");
        }
        else
        {
            Debug.LogWarning($"HealthBar: Không tìm thấy Image fill cho '{gameObject.name}'. Hãy gán HP_Fill vào field 'fillImage' trong Inspector.");
        }

        // subscribe to owner events if found
        TrySubscribeToOwner();
    }

    private void Update()
    {
        if (fillImage == null) return;
        currentFill = Mathf.Lerp(currentFill, targetFill, Time.deltaTime * smoothSpeed);
        fillImage.fillAmount = currentFill;
    }

    /// <summary>
    /// Public API để spawner/controller gán Image nếu muốn.
    /// </summary>
    public void Initialize(Image fill)
    {
        if (fill == null) return;
        fillImage = fill;
        fillImage.fillAmount = currentFill;
    }

    /// <summary>
    /// Cập nhật thanh máu. Không ẩn tự động — HealthBar mặc định luôn visible.
    /// </summary>
    public void SetHealth(float current, float max)
    {
        if (fillImage == null)
        {
            TryFindFillImage(true);
            if (fillImage == null)
            {
                // bỏ qua nếu không tìm được image (đã warn ở Start)
                return;
            }
        }

        float normalized = (max > 0f) ? Mathf.Clamp01(current / max) : 0f;
        targetFill = normalized;
        // luôn show khi cập nhật
        ShowImmediate();
    }

    /// <summary>
    /// Hiện thanh ngay lập tức (reset alpha và dừng fade out nếu đang chạy).
    /// </summary>
    public void ShowImmediate()
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        if (canvasGroup != null) canvasGroup.alpha = 1f;
    }

    /// <summary>
    /// Ẩn thanh (không phải fade) - có thể gọi khi thực sự muốn remove.
    /// </summary>
    public void HideImmediate()
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    /// <summary>
    /// Fade out trong thời gian duration.
    /// </summary>
    private IEnumerator FadeOutRoutine(float duration)
    {
        if (canvasGroup == null) yield break;
        float t = 0f;
        float start = canvasGroup.alpha;
        while (t < duration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, 0f, t / duration);
            yield return null;
        }
        canvasGroup.alpha = 0f;
    }

    /// <summary>
    /// Tìm HealthComponent gần nhất (parent, root, children) nếu owner không gán.
    /// </summary>
    private void TryFindOwnerHealthComponent()
    {
        if (ownerHealthComponent != null) return;

        // 1) tìm ở parent (thường HealthBar là child của Player/Enemy)
        ownerHealthComponent = GetComponentInParent<HealthComponent>(true);
        if (ownerHealthComponent != null) return;

        // 2) tìm ở root GameObject (nếu canvas nằm tách rời)
        var root = transform.root;
        if (root != null)
        {
            ownerHealthComponent = root.GetComponentInChildren<HealthComponent>(true);
            if (ownerHealthComponent != null) return;
        }

        // 3) fallback: tìm bất kỳ HealthComponent trong scene (không ưu tiên, chỉ để thử)
        // (Không bắt buộc; comment nếu không muốn)
        // ownerHealthComponent = FindObjectOfType<HealthComponent>();
    }

    private void TrySubscribeToOwner()
    {
        if (ownerHealthComponent == null || subscribedToOwner) return;

        ownerHealthComponent.OnHealthChanged += SetHealth;
        if (hideWhenOwnerDies)
            ownerHealthComponent.OnDied += OnOwnerDied;

        subscribedToOwner = true;
    }

    private void OnOwnerDied()
    {
        // khi owner chết, nếu bật hideWhenOwnerDies thì fade out
        if (!hideWhenOwnerDies) return;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeOutRoutine(deathFadeDuration));
    }

    private void OnDestroy()
    {
        // unsubscribe an toàn
        if (ownerHealthComponent != null && subscribedToOwner)
        {
            ownerHealthComponent.OnHealthChanged -= SetHealth;
            if (hideWhenOwnerDies)
                ownerHealthComponent.OnDied -= OnOwnerDied;
        }
    }

    /// <summary>
    /// Tìm Image con theo tên/type.
    /// </summary>
    private void TryFindFillImage(bool deepSearch)
    {
        if (fillImage != null) return;

        if (!deepSearch)
        {
            fillImage = GetComponentInChildren<Image>(true);
            return;
        }

        // tìm theo tên phổ biến
        var t = transform.Find("HP_Fill") ?? transform.Find("Fill") ?? transform.Find("HP_Fill(Clone)");
        if (t != null)
        {
            var img = t.GetComponent<Image>();
            if (img != null) { fillImage = img; return; }
        }

        // tìm con có Image.Type = Filled
        var imgs = GetComponentsInChildren<Image>(true);
        foreach (var img in imgs)
        {
            if (img != null && img.type == Image.Type.Filled)
            {
                fillImage = img;
                return;
            }
        }

        // fallback: first image child
        if (imgs.Length > 0) fillImage = imgs[0];
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    private Image fillImage; // HP_Fill
    private CanvasGroup canvasGroup;

    [Header("Animation")]
    [SerializeField] private float smoothSpeed = 8f;
    [SerializeField] private float hideDelay = 1f;

    private float targetFill = 1f;
    private float currentFill = 1f;
    private Coroutine hideRoutine;

    private void Awake()
    {
        fillImage = GetComponentInChildren<Image>(true);
        if (fillImage == null)
        {
            Debug.LogError("HealthBar: Không tìm thấy Image con nào để hiển thị thanh máu!");
        }
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 1f;
    }

    private void Update()
    {
        if (fillImage == null) return;

        currentFill = Mathf.Lerp(currentFill, targetFill, Time.deltaTime * smoothSpeed);
        fillImage.fillAmount = currentFill;
    }

    public void SetHealth(float current, float max)
    {
        if (fillImage == null) return;
        float normalized = (float)current / max;
        targetFill = normalized;

        ShowBar();
    }

    private void ShowBar()
    {
        if (hideRoutine != null) StopCoroutine(hideRoutine);
        canvasGroup.alpha = 1f;
    }

    private IEnumerator HideAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.5f);
            yield return null;
        }
        canvasGroup.alpha = 0f;
    }
}

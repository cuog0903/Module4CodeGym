using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(HealthComponent))]
public class Stone : UnitBase
{
    [ConfigReference(typeof(TargetConfig))]
    private string targetID = "target_stone";

    public TargetConfig targetConfig => ConfigManager.GetConfig<TargetConfig>(targetID);
    private HealthComponent healthComponent;
    [Header("UI")]
    [SerializeField] private HealthBarStone healthBarPrefab;
    private HealthBarStone healthBarInstance;
    [SerializeField] private GameObject explosionPrefab;


    protected override void Awake()
    {
        base.Awake();
        if (targetConfig == null)
        {
            Debug.LogError($"Stone Awake: TargetConfig with ID '{targetID}' not found!");
        }

        healthComponent = GetHealthComponent();
        // healthBar = GetComponentInChildren<HealthBar>(true);
        healthComponent.SetHealth(targetConfig != null ? targetConfig.baseHealth : 1500f);
        healthComponent.OnDied += HandleHealthDied;
        this.teamID = targetConfig != null ? targetConfig.teamID : "neutral";
        Debug.Log($"Stone Awake: Assigned to team '{teamID}'");
        Debug.Log($"Stone Awake: Set health to {healthComponent.Current}/{healthComponent.MaxHealth}");
        // Spawn UI health bar cố định trên Canvas
        CreateHealthBarUI();

    }
    private void CreateHealthBarUI()
    {
        Canvas mainCanvas = GameObject.Find("Canvas_UI")?.GetComponent<Canvas>();
        if (mainCanvas == null)
        {
            Debug.LogError("Stone: Không tìm thấy Canvas_UI trong Scene");
            return;
        }
        healthBarInstance = Instantiate(healthBarPrefab, mainCanvas.transform);
        //Cài đặt vị trí xuất hiện của HealthBar của Stone
        RectTransform rectTransform = healthBarInstance.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 1f);//TOp center
        rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);
        rectTransform.anchoredPosition = new Vector2(0f, -20f);
        rectTransform.SetAsLastSibling();

        healthBarInstance.Hide(); //Lúc đầu ẩn thanh máu đi đã
        healthBarInstance.Bind(healthComponent);
    }
    protected override void Die()
    {
        base.Die();
        Debug.Log("Stone died!");
        if (healthBarInstance != null)
            healthBarInstance.Hide(); // Ẩn thanh máu
        // playerMovementController.DisableAllInput();

        StartCoroutine(PlayDeathAndDestroy());
        //Time.timeScale = 0.0f;
    }
    private void HandleHealthDied()
    {
        if (isDead) return; // Tránh gọi nhiều lần
        isDead = true;
        Die();                
       
    }
    private IEnumerator PlayDeathAndDestroy()
    {
        DeathCameraEffect cam = null;
        if (Camera.main != null)
        {
            cam = Camera.main.GetComponent<DeathCameraEffect>();
            if (cam == null)
            {
                cam = Camera.main.gameObject.AddComponent<DeathCameraEffect>();
            }
        }
        if (cam != null)
        {
            
            float zoomTime = 5f;
            yield return StartCoroutine(cam.PlayDeathEffect(this.transform, null, null, zoomTime, 0.5f, 0.15f, null, null));
        }
        else
        {
            yield return new WaitForSeconds(5f);

        }
        yield return new WaitForSecondsRealtime(0.5f);
        //Time.timeScale = 1f;
        // === HIỆU ỨNG NỔ ===
        if (explosionPrefab != null)
        {
            GameObject fx = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 5f); // hoặc tự xóa nếu particle tự hủy
        }
        // thêm 0.2s delay real-time cho hiệu ứng nổ nhìn đẹp hơn
        yield return new WaitForSecondsRealtime(4f);
        Destroy(this.gameObject);
        Time.timeScale = 0f;
        Time.fixedDeltaTime = 0f;
        Debug.Log("GAME PAUSED AFTER DEATH EFFECT");
    }


}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.Windows;

public class Player : UnitBase
{
    private static Player instance;
    public static Player Instance => instance;
    [ConfigReference(typeof(ClassConfig))]
    private string classID = "magic_01";
    public ClassConfig classConfig => ConfigManager.GetConfig<ClassConfig>(classID);
    //public HealthBar HealthBar;
    private Animator animator;
    private CharacterController controller;
    private HealthComponent healthComponent;
    private HealthBar healthBar;
    public float overrideMaxHealth = 0f;
    private PlayerMovementController playerMovementController;
    protected override void Awake()
    {
        base.Awake();
        healthBar = GetComponentInChildren<HealthBar>(true);
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();
        if(classConfig == null)
        {
            Debug.LogError($"ClassConfig with ID {classID} not found for Player.");
        }
        healthComponent = GetHealthComponent();
        healthComponent.SetHealth(classConfig != null ? classConfig.maxHP : 100f);
        Debug.Log($"Player Awake: Set health to {healthComponent.Current}/{healthComponent.MaxHealth}");
        this.teamID = classConfig != null ? classConfig.teamID : "neutral";
        Debug.Log($"Player Awake: Assigned to team '{teamID}'");
    }
    private void Start()
    {
       
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        // thiết lập max health từ class config
        

    }
    protected override void Die()
    {
        base.Die();
        Debug.Log("Player died!");
        animator.SetTrigger("isDeath");
        // đợi 1 frame trước khi tắt collider
        Time.timeScale = 0.0f;
        playerMovementController.DisableAllInput();
        StartCoroutine(DisableControllerAfterFrame());
        StartCoroutine(WaitForDeathAnimation());   
    }
    private IEnumerator DisableControllerAfterFrame()
    {
        yield return null; // đợi 1 frame
        if (controller != null)
        {
            controller.enabled = false;
            Debug.Log("CharacterController disabled after 1 frame");
        }
    }
    private IEnumerator WaitForDeathAnimation()
    {
        // Lấy thời lượng clip Death
        AnimatorClipInfo[] clipInfo = animator.GetCurrentAnimatorClipInfo(0);
        float duration = clipInfo.Length > 0 ? clipInfo[0].clip.length : 4f; // dự phòng 2s

        yield return new WaitForSeconds(duration);

       
    }
    private void OnEnable()
    {
        // đảm bảo đăng ký event & khởi tạo máu khi object active
        if (healthComponent != null)
        {
            // thiết lập max health nếu override được chỉ định
            if (overrideMaxHealth > 0f)
            {
                healthComponent.SetHealth(overrideMaxHealth);
            }
            else
            {
                // ensure current health được phát đi để UI sync (gọi với current = current, max = MaxHealth)
                // HealthComponent không có method để "push" hiện tại trực tiếp, nhưng OnHealthChanged được fired trong SetHealth/UpdateHealth.
                // Gọi SetHealth(Max) sẽ reset current -> nếu bạn không muốn reset, ta trigger bằng UpdateHealth(current)
                healthComponent.UpdateHealth(healthComponent.Current);
            }

            // subscribe các event an toàn
            healthComponent.OnHealthChanged += HandleHealthChanged;
            healthComponent.OnDied += HandleDied;

            // nếu có healthBar, subscribe trực tiếp để UI update
            if (healthBar != null)
            {
                healthComponent.OnHealthChanged += healthBar.SetHealth;
            }
            else
            {
                Debug.LogWarning($"{name}: HealthBar not found as child. Health UI won't update automatically.");
            }
        }
        else
        {
            Debug.LogWarning($"{name}: HealthComponent not found on Player.");
        }
    }
    private void OnDisable()
    {
        // unsubscribe để tránh leak
        if (healthComponent != null)
        {
            healthComponent.OnHealthChanged -= HandleHealthChanged;
            healthComponent.OnDied -= HandleDied;

            if (healthBar != null)
            {
                healthComponent.OnHealthChanged -= healthBar.SetHealth;
            }
        }
    }
    private void HandleHealthChanged(float current, float max)
    {
        //có thể thêm âm thanh / hiệu ứng khi mất máu ở đây
         Debug.Log($"Player HP: {current}/{max}");
    }
    private void HandleDied()
    {
        // đảm bảo UI ẩn khi chết (nếu healthBar có)
        if (healthBar != null)
        {
           
            healthBar.HideImmediate();
        }
        Die();
    }


}
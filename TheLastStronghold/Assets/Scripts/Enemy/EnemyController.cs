using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(HealthComponent))]
[RequireComponent(typeof(PoolMember))]
public class EnemyController : UnitBase, IDeathNotifier
{
    //private static EnemyController instance;
    //public static EnemyController Instance;

    [ConfigReference(typeof(EnemyConfig))]
    public string enemyID;
    public EnemyConfig enemyConfig => ConfigManager.GetConfig<EnemyConfig>(enemyID);
    public event Action onDeath;

    private HealthComponent healthComponent;
    private Collider[] colliders;
    private Animator animator;
    private Rigidbody[] rigidbodies;
    private HealthBar healthBar;
    private int finalDamage = 10;
    private NavMeshAgent agent;



    [Header("Enemy Settings")]
    [Tooltip("If >0 will override classConfig.stats.maxHealth when preparing spawn")]
    public float overrideMaxHealth = 0f; // Ghi đè máu tối đa

    [Header("Death handling")]
    [Tooltip("If true, enemy will automatically disable itself after deathDelay seconds. If using centralized pooling, keep false and let spawner/pool handle Return.")]
    // public bool autoDisableOnDeath = false; // Tự động vô hiệu hóa khi chết
    // public float deathDisableDelay = 10f; // Thời gian chờ trước khi vô hiệu hóa

    [Header("Auto align settings")]
    [SerializeField] private Transform visualRootOverride = null; // <-- gán prefab child chứa model vào đây

    private void Awake()
    {
        //if (instance != null && instance != this)
        //{
        //    Destroy(gameObject);
        //    return;
        //}
        //instance = this;
        //DontDestroyOnLoad(gameObject);
        base.Awake();
        healthComponent = GetComponent<HealthComponent>();
        rigidbodies = GetComponentsInChildren<Rigidbody>(true);
        animator = GetComponentInChildren<Animator>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        healthBar = GetComponentInChildren<HealthBar>(true);
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }
        if (enemyConfig == null)
        {
            Debug.LogError($"{name}: EnemyConfig with ID '{enemyID}' not found in ConfigManager!");
        }
        healthComponent.SetHealth(enemyConfig != null ? enemyConfig.maxHP : 100f);
        Debug.Log($"Enemy Awake: Set health to {healthComponent.Current}/{healthComponent.MaxHealth}");
        this.teamID = enemyConfig != null ? enemyConfig.teamID : "neutral";
        Debug.Log($"Enemy Awake: Assigned to team '{teamID}'");
    }
    protected virtual void OnEnable()
    {
        isDead = false; // Reset trạng thái chết
        if (healthComponent != null)
        {
            float initHp = 100f;
            if (overrideMaxHealth > 0f)
            {
                initHp = overrideMaxHealth;
            }
            else if (enemyConfig != null)
            {
                initHp = enemyConfig.maxHP;
            }
            healthComponent.SetHealth(initHp); // Thiết lập máu ban đầu
            healthComponent.OnDied += HandleHealthDied; // Đăng ký sự kiện chết
            healthComponent.OnHealthChanged += HandleHealthChanged; // Đăng ký sự kiện thay đổi máu
            if (healthBar != null)
            {
                healthComponent.OnHealthChanged += healthBar.SetHealth;
            }
            else
            {
                Debug.LogWarning($"{name}: HealthBar not found as child. Health UI won't update. Make sure prefab has HealthBar as child.");
            }
        }
        SetPhysicsEnabled(true);
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }
    protected virtual void OnDisable()
    {
        // health.OnHealthChanged -= healthBar.SetHealth;
        if (healthComponent != null)
        {
            healthComponent.OnDied -= HandleHealthDied; // Hủy đăng ký sự kiện chết
            healthComponent.OnHealthChanged -= HandleHealthChanged; // Hủy đăng ký sự kiện thay đổi máu
            if (healthBar != null)
                healthComponent.OnHealthChanged -= healthBar.SetHealth;
        }
        StopAllCoroutines();
    }
    private void HandleHealthChanged(float curentHp, float maxHp)
    {
        NotifyHealthChanged(curentHp, maxHp);
    }
    private void HandleHealthDied()
    {
        Debug.Log("Enemy die");
        if (isDead) return; // Tránh gọi nhiều lần
        isDead = true;
        Die(); // Gọi hàm chết
               // PHÁT ANIMATION CHẾT
       // agent.enabled = false;
        if (animator != null)
        {
            animator.SetTrigger("Dead");
            
        }

        // Tắt AI nhưng KHÔNG tắt model
        SetPhysicsEnabled(false); // tắt collider để không bị đẩy va chạm
        // Chờ n giây → disable object
        StartCoroutine(DeathSequence());

    }
  
    private IEnumerator DeathSequence()
    {
        // Đợi animation phát xong (hoặc ít nhất n giây)
        yield return new WaitForSeconds(10f);
        SetPhysicsEnabled(false);
        // Disable để trả về pool
        gameObject.SetActive(false);
    }
    protected override void Die()
    {
        base.Die();
    }
    public void PrepareForSpawn(float? maxHealthOverride = null, bool alignToNavAndGround = true, LayerMask groundMask = default)
    {
        isDead = false;
        if (maxHealthOverride.HasValue && healthComponent != null)
            healthComponent.SetHealth(maxHealthOverride.Value);
        else if (overrideMaxHealth > 0f && healthComponent != null)
            healthComponent.SetHealth(overrideMaxHealth);
        else if (enemyConfig != null && healthComponent != null)
            healthComponent.SetHealth(enemyConfig.maxHP);

        // enable physics & animator
        SetPhysicsEnabled(true);
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        // re-subscribe to health events (safety)
        if (healthComponent != null)
        {
            healthComponent.OnDied -= HandleHealthDied;
            healthComponent.OnDied += HandleHealthDied;
            healthComponent.OnHealthChanged -= HandleHealthChanged;
            healthComponent.OnHealthChanged += HandleHealthChanged;
        }

    }
    private void SetPhysicsEnabled(bool enabled)
    {
        if (colliders != null)
        {
            foreach (var c in colliders)
            {
                if (c != null) c.enabled = enabled;
            }
        }

        if (rigidbodies != null)
        {
            foreach (var r in rigidbodies)
            {
                if (r != null)
                {
                    r.isKinematic = !enabled;
                   

                }
            }
        }
    }
    public override void Attack(UnitBase target)
    {
        Debug.Log($"EnemyController.Attack called. Attacker: {name} team:{this.teamID} - Target: {(target == null ? "NULL" : target.name)} team:{(target == null ? "N/A" : target.teamID.ToString())}");

        if (target == null || target.IsDead) return;

        // tránh đánh cùng team
        if (target.teamID == this.teamID)
        {
            Debug.Log($"{name}: target {target.name} is same team ({teamID}) -> skip attack.");
            return;
        }

        // kiểm tra HealthComponent 
        var hc = target.GetComponent<HealthComponent>();
        if (hc == null)
        {
            Debug.LogWarning($"{name}: target {target.name} missing HealthComponent -> skip attack");
            return;
        }

        try
        {
            target.TakeDamage(finalDamage, this);
            Debug.Log($"{name} tấn công {target.name} gây {finalDamage} damage!");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Exception in Attack: {ex}");
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(HealthComponent))]
[RequireComponent(typeof(PoolMember))]
public class EnemyController : UnitBase, IDeathNotifier
{
    public event Action onDeath;

    private HealthComponent healthComponent;
    private Collider[] colliders;
    private Animator animator;
    private Rigidbody[] rigidbodies;

    [Header("Enemy Settings")]
    [Tooltip("If >0 will override classConfig.stats.maxHealth when preparing spawn")]
    public float overrideMaxHealth = 0f;

    [Header("Death handling")]
    [Tooltip("If true, enemy will automatically disable itself after deathDelay seconds. If using centralized pooling, keep false and let spawner/pool handle Return.")]
    public bool autoDisableOnDeath = false; // Tự động vô hiệu hóa khi chết
    public float deathDisableDelay = 2f; // Thời gian chờ trước khi vô hiệu hóa

    [Header("Auto align settings")]
    [SerializeField] private Transform visualRootOverride = null; // <-- gán prefab child chứa model vào đây


    private void Awake()
    {
        base.Awake();
        healthComponent = GetComponent<HealthComponent>();
        rigidbodies = GetComponentsInChildren<Rigidbody>(true);
        animator = GetComponentInChildren<Animator>(true);
        colliders = GetComponentsInChildren<Collider>(true);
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
            else if (classConfig != null && classConfig.stats != null)
            {
                initHp = classConfig.stats.maxHealth;
            }
            healthComponent.SetHealth(initHp); // Thiết lập máu ban đầu
            healthComponent.OnDied += HandleHealthDied; // Đăng ký sự kiện chết
            healthComponent.OnHealthChanged += HandleHealthChanged; // Đăng ký sự kiện thay đổi máu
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
        if (healthComponent != null)
        {
            healthComponent.OnDied -= HandleHealthDied; // Hủy đăng ký sự kiện chết
            healthComponent.OnHealthChanged -= HandleHealthChanged; // Hủy đăng ký sự kiện thay đổi máu
        }
        StopAllCoroutines();
    }
    private void HandleHealthChanged(float curentHp, float maxHp)
    {
        NotifyHealthChanged(curentHp, maxHp);
    }
    private void HandleHealthDied()
    {
        if (isDead) return; // Tránh gọi nhiều lần
        Die(); // Gọi hàm chết
        try
        {
            onDeath?.Invoke(); // Gọi sự kiện chết
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error invoking onDeath event: {ex}");
        }
        if (autoDisableOnDeath)
        {
            StartCoroutine(DisableAfterDelayCoroutine(deathDisableDelay)); // Bắt đầu coroutine vô hiệu hóa sau delay
        }
        else
        {
            SetPhysicsEnabled(false);// Vô hiệu hóa vật lý ngay lập tức
            if (animator != null)
            {
                animator.SetTrigger("isDeath");
            }
        }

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
        else if (classConfig != null && classConfig.stats != null && healthComponent != null)
            healthComponent.SetHealth(classConfig.stats.maxHealth);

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
    private IEnumerator DisableAfterDelayCoroutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        gameObject.SetActive(false);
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


    //private IEnumerator SmoothLocalAdjustCoroutine(Transform visualRoot, Vector3 targetLocalPos, float duration)
    //{
    //    if (visualRoot == null) yield break;

    //    Vector3 start = visualRoot.localPosition;
    //    if (duration <= 0f)
    //    {
    //        visualRoot.localPosition = targetLocalPos;
    //        yield break;
    //    }

    //    float t = 0f;
    //    while (t < duration)
    //    {
    //        t += Time.deltaTime;
    //        visualRoot.localPosition = Vector3.Lerp(start, targetLocalPos, Mathf.SmoothStep(0f, 1f, t / duration));
    //        yield return null;
    //    }

    //    visualRoot.localPosition = targetLocalPos;
    //}
    //private void AlignToNavMeshAndGround_Pro(
    //NavMeshAgent agent,
    //Transform actorRoot,
    //Transform visualRootParam,
    //float sampleMaxDistance = 3f,
    //float groundRaycastDistance = 6f,
    //LayerMask groundMask = default,
    //float smoothSeconds = 0.06f)
    //{
    //    if (actorRoot == null) actorRoot = this.transform;

    //    // 1) choose visualRoot: priority (serialized override) -> visualRootParam -> child "Model" -> renderer.transform -> actorRoot
    //    Transform visualRoot = null;
    //    // visualRootOverride is expected to be a serialized field in the class (optional)
    //    if (this.GetType().GetField("visualRootOverride", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public) != null)
    //    {
    //        // try to get value safely via reflection to avoid compile error if field absent in some versions
    //        var fld = this.GetType().GetField("visualRootOverride", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
    //        var val = fld?.GetValue(this) as Transform;
    //        if (val != null) visualRoot = val;
    //    }

    //    if (visualRoot == null && visualRootParam != null) visualRoot = visualRootParam;
    //    if (visualRoot == null) visualRoot = actorRoot.Find("Model");
    //    if (visualRoot == null)
    //    {
    //        var r = GetComponentInChildren<Renderer>(true);
    //        visualRoot = (r != null) ? r.transform : actorRoot;
    //    }

    //    // 2) Sample NavMesh near actorRoot
    //    NavMeshHit navHit;
    //    Vector3 sampleOrigin = actorRoot.position + Vector3.up * 1f;
    //    bool foundNav = NavMesh.SamplePosition(sampleOrigin, out navHit, sampleMaxDistance, NavMesh.AllAreas);

    //    if (!foundNav)
    //    {
    //        Debug.LogWarning($"[EnemyController] Align: No NavMesh near {sampleOrigin}. Will fallback to actorRoot position.");
    //    }

    //    // 3) Desired agent/world position (use navHit if found)
    //    Vector3 desiredAgentPos = foundNav ? navHit.position : actorRoot.position;

    //    // 4) Warp agent safely if exists
    //    if (agent != null && foundNav)
    //    {
    //        bool prevUpdPos = agent.updatePosition;
    //        bool prevUpdRot = agent.updateRotation;
    //        agent.updatePosition = false;
    //        agent.updateRotation = false;

    //        // warp to navHit.position (do NOT add baseOffset here)
    //        agent.Warp(desiredAgentPos);
    //        // sync root to agent transform (agent.transform.position includes internal offset handling)
    //        actorRoot.position = agent.transform.position;

    //        agent.updatePosition = prevUpdPos;
    //        agent.updateRotation = prevUpdRot;
    //    }
    //    else if (foundNav)
    //    {
    //        actorRoot.position = desiredAgentPos;
    //    }

    //    // 5) Temporarily disable animator.applyRootMotion and child rigidbodies to avoid overrides
    //    Animator anim = visualRoot.GetComponentInChildren<Animator>(true);
    //    bool animWasEnabled = false;
    //    bool prevApplyRootMotion = false;
    //    if (anim != null)
    //    {
    //        animWasEnabled = anim.enabled;
    //        prevApplyRootMotion = anim.applyRootMotion;
    //        // disable applyRootMotion & animator to avoid it pushing transforms during align
    //        anim.applyRootMotion = false;
    //        anim.enabled = false;
    //    }

    //    Rigidbody[] childRigidbodies = visualRoot.GetComponentsInChildren<Rigidbody>(true);
    //    List<bool> prevKinematic = new List<bool>(childRigidbodies.Length);
    //    for (int i = 0; i < childRigidbodies.Length; i++)
    //    {
    //        prevKinematic.Add(childRigidbodies[i].isKinematic);
    //        childRigidbodies[i].isKinematic = true;
    //    }

    //    // 6) Raycast down (optional) to get physical ground location
    //    RaycastHit rh;
    //    Vector3 rayOrigin = actorRoot.position + Vector3.up * groundRaycastDistance;
    //    float rayLen = groundRaycastDistance * 2f;
    //    bool hitGround = (groundMask == default) ? Physics.Raycast(rayOrigin, Vector3.down, out rh, rayLen) : Physics.Raycast(rayOrigin, Vector3.down, out rh, rayLen, groundMask);
    //    float rayGroundY = hitGround ? rh.point.y : float.NaN;

    //    // 7) Decide referenceY — prefer nav/agent y, fallback to raycast ground y
    //    float referenceY;
    //    if (foundNav)
    //    {
    //        referenceY = (agent != null) ? agent.transform.position.y : navHit.position.y;
    //    }
    //    else if (hitGround)
    //    {
    //        referenceY = rh.point.y;
    //    }
    //    else
    //    {
    //        referenceY = actorRoot.position.y;
    //    }

    //    // 8) Compute visual bottom in WORLD SPACE (robust for SkinnedMeshRenderer)
    //    Renderer[] rends = visualRoot.GetComponentsInChildren<Renderer>(true);
    //    float visualBottomWorldY = float.PositiveInfinity;

    //    if (rends != null && rends.Length > 0)
    //    {
    //        foreach (var r in rends)
    //        {
    //            if (!r.enabled) continue;
    //            if (r is SkinnedMeshRenderer smr)
    //            {
    //                Mesh baked = new Mesh();
    //                smr.BakeMesh(baked);
    //                Bounds b = baked.bounds; // local to smr
    //                Vector3 worldMin = smr.transform.TransformPoint(b.min);
    //                visualBottomWorldY = Mathf.Min(visualBottomWorldY, worldMin.y);
    //                UnityEngine.Object.DestroyImmediate(baked);
    //            }
    //            else
    //            {
    //                visualBottomWorldY = Mathf.Min(visualBottomWorldY, r.bounds.min.y);
    //            }
    //        }
    //    }

    //    if (float.IsInfinity(visualBottomWorldY))
    //    {
    //        visualBottomWorldY = actorRoot.position.y;
    //    }

    //    // 9) Compute delta relative to referenceY (use nav/agent as authoritative)
    //    float deltaWorld = referenceY - visualBottomWorldY;
    //    if (Mathf.Abs(deltaWorld) < 0.001f) deltaWorld = 0f; // avoid noise
    //    // Convert world delta to visualRoot local delta
    //    Vector3 localDelta = visualRoot.InverseTransformVector(new Vector3(0f, deltaWorld, 0f));
    //    Vector3 targetLocalPos = visualRoot.localPosition + localDelta;

    //    // 10) Debug log helpful info
    //    Debug.Log($"[ALIGN DBG] actorY={actorRoot.position.y:F3} navY={(foundNav ? navHit.position.y : float.NaN):F3} referenceY={referenceY:F3} rayGroundY={(hitGround ? rayGroundY : float.NaN):F3} visualBottomWorldY={visualBottomWorldY:F3} deltaWorld={deltaWorld:F3} visualLocalBefore={visualRoot.localPosition.y:F3} targetLocalY={targetLocalPos.y:F3}");

    //    // 11) Apply smoothing to visual local position
    //    // ensure MonoBehaviour context (this) can StartCoroutine
    //    this.StartCoroutine(SmoothLocalAdjustCoroutine(visualRoot, targetLocalPos, smoothSeconds));

    //    // 12) Restore rigidbodies & animator state after starting coroutine (coroutine runs independently)
    //    for (int i = 0; i < childRigidbodies.Length; i++)
    //    {
    //        childRigidbodies[i].isKinematic = prevKinematic[i];
    //    }

    //    if (anim != null)
    //    {
    //        anim.enabled = animWasEnabled;
    //        anim.applyRootMotion = prevApplyRootMotion;
    //    }

    //    // NOTE: Do NOT re-warp agent here. Agent remains at nav position (authoritative).
    //}


    #region Optional overrides / hooks for gameplay
    public override void TakeDamage(float amount, UnitBase attacker)
    {
        if (isDead) return;
        base.TakeDamage(amount, attacker);
        if (animator != null)
        {
            animator.SetTrigger("isEnemyAttack");
        }
    }

    #endregion
}

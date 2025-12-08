using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.VisualScripting;
using UnityEngine.AI;
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(HealthComponent))]
public class BotControllerV2 : MonoBehaviour
{
    public enum State
    {
        Idle,
        MoveToTarget,
        Attack,
        Stagger,
        Dead
    }
    [Header("Targets")]
    [Tooltip("Primary objective (Stone)")]
    public Transform stoneTarget;
    [Tooltip("Optional: Current player target")]
    public Transform playerTarget;
    [Header("References")]
    public NavMeshAgent agent;
    public Animator animator;
    public HealthComponent healthComponent;
    //WaveManager waveManager;

    [Header("Movement speeds")]
    public float runSpeed = 4.5f;
    public float walkSpeed = 2f;

    [Tooltip("How fast the agent rotates when turning to face target during attack/idle")]
    public float rotationSpeed = 10f;//Tốc độ quay về phia target

    [Header("Distance thresholds (units)")]
    public float runDistance = 8f;
    public float walkDistance = 3.5f;
    public float attackRange = 2f;

    [Header("Aggro / target switching")]
    public float aggroResetDistance = 20f;
    public float aggroDuration = 6f;
    [Header("Combat Reaction")]
    public float staggerDuration = 0.25f; //Có thể cấu hình theo effect được không nhỉ
    public float staggerThreshold = 0.1f; // để tránh spam stagger

    [Header("Debug / tuning")]
    public bool debugLogs = false;

    // internal
    private State state = State.Idle;
    private Transform currentTarget;
    private Transform lastAttacker;
    private float lastAggroTime = -999f;
    private float lastHealthValue;
    private bool isAttacking = false;
    private Coroutine attackCoroutine;
    private EnemyController enemyController;
    private Rigidbody rb;
    private AttackSlotManager.Slot mySlot;
    public float attackSlotRadius = 3f;
    public int slotsAroundTarget = 6;
    private float slotDebugTimer = 0f;
    private Coroutine staggerCoroutine;
    private int hashHit; // animator param
    private float lastStaggerTime = -999f;
    private const float slotApproachDistance = 3f;
    // slot retry
    private float slotRequestTimer = 0f;
    private const float slotRequestInterval = 0.25f; //0.25s thì Request slot 1 lần
    public float slotArriveThreshold = 3f;
    private bool lockSlot = false;


    // Animator hashes
    private int hashMoveSpeed;
    private int hashAttackTrigger;
    private int hashDead;
    private string paramAttackIndex = "AttackIndex";
    private float nextAttackTime = 0f;

    private void Awake()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }
        if (healthComponent == null)
        {
            healthComponent = GetComponent<HealthComponent>();
        }
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();
        if (stoneTarget == null)
        {
            GameObject stoneObj = GameObject.FindWithTag("Stone");
            if (stoneObj != null) stoneTarget = stoneObj.transform;
        }
        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTarget = playerObj.transform;
        }

        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        attackRange = enemyController.enemyConfig.attackRange;
        Debug.Log($"attackRange: {attackRange}");
        //Animator param
        hashMoveSpeed = Animator.StringToHash("MoveSpeed");
        hashAttackTrigger = Animator.StringToHash("Attack");
        hashDead = Animator.StringToHash("Dead");
        hashHit = Animator.StringToHash("Hit");

        //agent config
        if (agent != null)
        {
            agent.updateRotation = true;
            agent.updatePosition = true;
            // agent.stoppingDistance = attackRange * 0.1f;
            agent.stoppingDistance = 0f;
        }

        //Đăng ký các sự kiện
        if (healthComponent != null)
        {
            healthComponent.OnHealthChanged += OnHealthChanged_Internal;
            healthComponent.OnDied += OnDied_Internal;
            lastHealthValue = healthComponent.Current;
        }

        currentTarget = stoneTarget;//Bắt đầu thì coi stone là target
                                    // attackSlotRadius = Mathf.Min(attackSlotRadius, attackRange * 0.95f);//// buffer 5%
                                    //slotRadius = enemyController.enemyConfig.attackRange * 0.9f;
        Debug.Log($"attackSlotRadius: {attackSlotRadius}");
        slotArriveThreshold = agent.radius * 2f;
        AttackSlotManager.RegisterTarget(currentTarget, slotsAroundTarget, attackSlotRadius);
        Debug.Log($"[{name}] slotsAroundTarget = {slotsAroundTarget} radius={attackSlotRadius}");
        slotDebugTimer -= Time.deltaTime;
        if (slotDebugTimer <= 0f)
        {
            AttackSlotManager.DebugPrintSlots(currentTarget);
            slotDebugTimer = 3f;
        }
    }

    void Start()
    {
        state = State.MoveToTarget;
        UpdateAgentSpeed();
    }

    void Update()
    {
        if (state == State.Dead) return;

        // guard agent
        if (agent == null)
            return;

        if (lastAttacker != null)
        {
            float distance = Vector3.Distance(transform.position, lastAttacker.position);
            if (distance > aggroResetDistance && Time.time - lastAggroTime > aggroDuration)
            {
                lastAttacker = null;
                currentTarget = stoneTarget;
                if (debugLogs) Debug.Log($"{name} - Aggro reset, back to stone");
            }
        }

        switch (state)
        {
            case State.MoveToTarget:
                TickMoveToTarget();
                break;
            case State.Attack:
                TickAttack();
                break;
            case State.Idle:
                TickIdle();
                break;
            case State.Stagger:// phản ứng khi Enemy nhận sát thương (choáng/ biij  ngắt tấn công...effect)-> ngắt hành vi hiện tại
                return;// không gọi TickMoveToTarget / TickAttack / TickIdle
        }

        // Update animator MoveSpeed (percent)
        if (animator != null && agent != null)
        {
            float speedPercent = 0f;
            if (agent.speed > 0f)
                speedPercent = agent.velocity.magnitude / agent.speed;
            float speed = speedPercent < 0.1f ? 0f : speedPercent;
            animator.SetFloat(hashMoveSpeed, speed, 0.1f, Time.deltaTime);
        }
    }

    #region FSM - MOVEMENT / ATTACK
    private void TickMoveToTarget()
    {

        // Kiểm tra Khoảng cách đến mục tiêu để xem dùng speed gì 
        if (currentTarget == null || currentTarget.Equals(null))
            return;

        Vector3 ctPos = currentTarget.position; // AN TOÀN
        float distToTarget = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(ctPos.x, ctPos.z)
        );

        if (float.IsInfinity(distToTarget) || distToTarget <= 0f)
        {
            distToTarget = Vector3.Distance(transform.position, currentTarget.position);
        }

        if (distToTarget > runDistance)
        {
            agent.speed = runSpeed;
        }
        else
        {
            agent.speed = walkSpeed;
        }

        //Giải phóng slot và chuyển Enemy về Idle
        if (currentTarget == null || currentTarget.Equals(null))
        {
            AttackSlotManager.ReleaseAllSlotsForBot(this);
            mySlot = null;
            state = State.Idle;
            if (agent != null) agent.isStopped = true;
            return;
        }

        //1.  Nếu chưa có vị trí thì phải yêu cầu
        if (!lockSlot)
        {
            slotRequestTimer -= Time.deltaTime;
            //Chưa có slot và thời gian request slot đã hết 
            if (mySlot == null && slotRequestTimer <= 0f)
            {
                Debug.Log($"[{name}] REQUESTING SLOT for {currentTarget.name}");
                mySlot = AttackSlotManager.AcquireSlot(currentTarget, this);

                if (mySlot != null)
                    Debug.Log($"[{name}] ACQUIRED SLOT offset = {mySlot.offset}");
                else
                    Debug.Log($"[{name}] NO SLOT AVAILABLE");
                slotRequestTimer = slotRequestInterval; //Reset lại thời gian yêu cầu
            }
        }

        Vector3 desiredPos = transform.position;
        if (!lockSlot)
        {
            desiredPos = AttackSlotManager.GetWorldPos(currentTarget, mySlot);

            float distToSlot = Vector3.Distance(transform.position, desiredPos);

            if (distToSlot > slotArriveThreshold)
            {
                agent.isStopped = false;
                agent.SetDestination(desiredPos);
                return;
            }

            // LẦN ĐẦU VÀO SLOT → Lock lại
            lockSlot = true;
        }

        if (distToTarget > attackRange)
        {

            agent.isStopped = false;
            agent.SetDestination(currentTarget.position);  // di chuyển thẳng vào target
            return;
        }
        agent.isStopped = true;
        if (Time.time >= nextAttackTime)
        {
            StartAttack();
        }
        else
        {
            state = State.Idle;

        }
        // transform.position = Vector3.MoveTowards(transform.position, desiredPos, Time.deltaTime * speedToDesiredPosition);//Buộc di chuyển đến desiredPos
        //float preciseDist = Vector3.Distance(transform.position, desiredPos);//Khoảng cách chính xác
        //  if (debugLogs)

        // Điều kiện để atack: đến được vị trí (slot đã đăng ký có tính đến dung sai slotArriveThreshold + hết cooldown
        //if (preciseDist <= slotArriveThreshold && Time.time >= nextAttackTime)
        //{
        // }
        //else
        //{
        //    // vẫn chưa tới vị trí hoặc còn cooldown -> giữ Idle
        //    state = State.Idle;
        //}
        //return;



    }
    // Khi Enemy đang ở trạng thái Attack
    private void TickAttack()
    {
        // Target mất -> kết thúc attack
        if (currentTarget == null)
        {
            StopAttackAndReturn();
            return;
        }
        // Trong lúc tấn công phải giữ mặt hướng target
        FaceTarget(currentTarget.position);
        // Nếu target chạy quá xa (ngoài phạm vi đánh)
        // -> dừng tấn công -> đuổi theo target
        float dist = Vector3.Distance(transform.position, currentTarget.position);
        if (dist > attackRange + 0.5f)
        {
            StopAttackAndChase();
            return;
        }
    }

    private void TickIdle()
    {
        if (agent != null)
            agent.isStopped = true;


        // If target moved away and we need to chase again -> MoveToTarget
        if (currentTarget != null && !IsTargetDead(currentTarget))
        {
            float dist = Vector3.Distance(transform.position, currentTarget.position);
            if (dist > attackRange)
            {
                state = State.MoveToTarget;
            }
        }
    }

    private void StartAttack()
    {
        if (isAttacking || state == State.Dead)
            return;
        //Vector3 desiredPos = AttackSlotManager.GetWorldPos(currentTarget, mySlot);
        //float distToSlot = Vector3.Distance(transform.position, desiredPos);
        //if (mySlot == null || distToSlot > slotArriveThreshold + 0.05f) // thêm một chút margin
        //{
        //    // chưa thực sự ở slot -> không attack
        //    if (debugLogs) Debug.Log($"{name} StartAttack blocked: no slot or not arrived (distToSlot={distToSlot})");
        //    state = State.MoveToTarget;
        //    return;
        //}
        state = State.Attack;
        isAttacking = true;
        //if (agent != null) agent.isStopped = true;
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);
        attackCoroutine = StartCoroutine(AttackRoutine());
    }


    private IEnumerator AttackRoutine()
    {
        while (state == State.Attack && currentTarget != null && !IsTargetDead(currentTarget))
        {
            yield return StartCoroutine(RotateTowards(currentTarget.position, enemyController != null ? enemyController.enemyConfig.attackRotationSpeed : 6f));//Enemy cần quay về pháu target mới được đánh
            bool triggered = false;
            if (animator != null)
            {
                AnimatorStateInfo si = animator.GetCurrentAnimatorStateInfo(0);
                if (si.IsName("Attack") || animator.IsInTransition(0))
                {
                    while ((animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") || animator.IsInTransition(0)) && state == State.Attack)
                    {
                        yield return null;
                    }
                }

                int indexAttackType = UnityEngine.Random.Range(0, 2);
                animator.SetInteger(paramAttackIndex, indexAttackType);
                animator.SetTrigger(hashAttackTrigger);
                triggered = true;
                nextAttackTime = Time.time + (enemyController != null ? enemyController.enemyConfig.attackCooldown : 1f);
            }

            float waitTime = enemyController != null ? enemyController.enemyConfig.attackCooldown : 1f;
            yield return new WaitForSeconds(waitTime);

            if (IsTargetDead(currentTarget))
                break;
        }

        isAttacking = false;

        // after attack finished decide what to do
        if (currentTarget != null && !IsTargetDead(currentTarget))
        {
            float d = Vector3.Distance(transform.position, currentTarget.position);
            if (d > attackRange * 1.2f)
            {
                if (agent != null) agent.isStopped = false;
                state = State.MoveToTarget;
            }
            else
            {
                state = State.Attack;
            }
        }
        else
        {
            // release slot when target gone / dead
            AttackSlotManager.ReleaseSlot(currentTarget, this);
            mySlot = null;

            currentTarget = stoneTarget;
            if (agent != null) agent.isStopped = false;
            state = State.MoveToTarget;
        }
    }

    private void StopAttackAndChase()
    {
        if (attackCoroutine != null) StopCoroutine(attackCoroutine);
        isAttacking = false;
        if (agent != null) agent.isStopped = false;

        // keep slot reserved? Release slot if we are leaving too far
        AttackSlotManager.ReleaseSlot(currentTarget, this);
        mySlot = null;

        state = State.MoveToTarget;
    }

    private void StopAttackAndReturn()
    {
        AttackSlotManager.ReleaseSlot(currentTarget, this);
        mySlot = null;
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);
        isAttacking = false;
        if (agent != null)
            agent.isStopped = false;
        currentTarget = stoneTarget;
        state = State.MoveToTarget;
    }

    #endregion

    #region Helpers
    private void UpdateAgentSpeed()
    {
        float dist = currentTarget != null ? Vector3.Distance(transform.position, currentTarget.position) : float.MaxValue;
        if (dist > runDistance) agent.speed = runSpeed;
        else agent.speed = walkSpeed;
    }

    private bool IsTargetDead(Transform transform)
    {
        if (transform == null)
            return true;
        HealthComponent healthComponent = transform.GetComponent<HealthComponent>();
        if (healthComponent == null)
            return false;
        return healthComponent.IsDead;
    }

    private void FaceTarget(Vector3 targetPos)
    {
        Vector3 dir = (targetPos - transform.position);
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f)
            return;
        Quaternion look = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * rotationSpeed);
    }

    private IEnumerator RotateTowards(Vector3 targetPos, float speed)
    {
        Vector3 dir = (targetPos - transform.position);
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f)
            yield break;
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
        while (Quaternion.Angle(transform.rotation, targetRot) > 1f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * speed);
            yield return null;
        }
        yield break;
    }

    #endregion

    #region Damage & Aggro API
    public void OnTakeDamage(Transform attacker)
    {
        if (state == State.Dead) return;
        if (state == State.Attack)
        {
            EnterStagger();
            return;
        }
        lastAttacker = attacker;
        lastAggroTime = Time.time;

        // release previous slot when switching to a moving attacker
        AttackSlotManager.ReleaseSlot(currentTarget, this);
        mySlot = null;
        currentTarget = attacker;
        state = State.MoveToTarget;
        if (debugLogs) Debug.Log($"{name} - OnTakeDamage: switching target to attacker {attacker?.name}");
    }
    private void EnterStagger()
    {
        if (state == State.Dead)
            return;
        if (Time.time - lastStaggerTime < staggerThreshold)//tránh stagger nhiều quá
            return;
        lastStaggerTime = Time.time;
        //Ngắt attack
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);
        isAttacking = false;
        //Ngứng di chuyển
        if (agent != null)
            agent.isStopped = true;
        //Chuyển sang trạng thái Stagger
        state = State.Stagger;
        //Diễn anim
        if (animator != null)
            animator.SetTrigger(hashHit);
        //Bắt đầu recovery
        if (staggerCoroutine != null)
            StopCoroutine(staggerCoroutine);
        staggerCoroutine = StartCoroutine(StaggerRoutine());
    }
    private IEnumerator StaggerRoutine()
    {
        // Đứng yên trong staggerDuration
        yield return new WaitForSeconds(staggerDuration);
        //Sau khi stagger thì có thể quay lại hành vi bình thường
        if (currentTarget != null && !IsTargetDead(currentTarget))
        {
            // Nếu vẫn trong tầm đánh → quay lại Attack
            float dist = Vector3.Distance(transform.position, currentTarget.position);
            if (dist <= attackRange)
            {
                state = State.Attack;
            }
            else
            {
                state = State.MoveToTarget;
                if (agent != null) agent.isStopped = false;
            }
        }
        else
        {
            state = State.Idle;
        }

        staggerCoroutine = null;
    }
    private void OnHealthChanged_Internal(float current, float max)
    {
        if (state == State.Dead) return;

        if (current < lastHealthValue - 0.001f)
        {
            lastAggroTime = Time.time;

            if (playerTarget != null)
            {
                lastAttacker = playerTarget;

                // release previous slot when switching target
                AttackSlotManager.ReleaseSlot(currentTarget, this);
                mySlot = null;

                currentTarget = playerTarget;
                state = State.MoveToTarget;
                if (debugLogs)
                    Debug.Log($"{name} - Health drop detected -> aggro on playerTarget");
            }
            else
            {
                if (debugLogs)
                    Debug.Log($"{name} - Health drop detected but no playerTarget assigned");
            }
        }
        lastHealthValue = current;
    }

    private void OnDied_Internal()
    {
        // release any slot owned by this bot
        AttackSlotManager.ReleaseAllSlotsForBot(this);
        mySlot = null;

        state = State.Dead;
        if (agent != null) agent.isStopped = true;
        // do not disable agent immediately if other systems rely on it; but we stopped it
    }
    #endregion

    #region Animation Events (hooks)
    public void OnAttackHit()
    {
        if (currentTarget == null) return;
        HealthComponent hc = currentTarget.GetComponent<HealthComponent>();
        if (hc != null)
        {
            hc.TakeDamage(enemyController != null ? enemyController.enemyConfig.attack : 1);
            if (debugLogs) Debug.Log($"{name} hit {currentTarget.name} for {(enemyController != null ? enemyController.enemyConfig.attack : 1)}");
        }
    }
    #endregion

    #region Public API to set targets
    public void SetPlayerTarget(Transform player)
    {
        playerTarget = player;
    }

    public void SetStoneTarget(Transform stone)
    {
        // release old slot if target changes
        AttackSlotManager.ReleaseSlot(currentTarget, this);
        mySlot = null;

        stoneTarget = stone;
        if (lastAttacker == null)
            currentTarget = stoneTarget;

        AttackSlotManager.RegisterTarget(currentTarget, slotsAroundTarget, attackSlotRadius);
    }
    #endregion

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, walkDistance);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, runDistance);

    }
    private void OnDrawGizmos()
    {
        if (mySlot != null && currentTarget != null)
        {
            Vector3 slotPos = AttackSlotManager.GetWorldPos(currentTarget, mySlot);
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(slotPos, 0.2f);
        }
    }
}

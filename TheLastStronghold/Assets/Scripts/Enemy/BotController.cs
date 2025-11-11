using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class BotController : MonoBehaviour
{
    public enum Mode
    {
        ApproachingStone,
        Normal
    }

    [Header("Speeds")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;

    [Header("Distances")]
    [Tooltip("Khi đạt đến khoảng cách này Bot chuyển từ chạy sang đi bộ (vẫn tiến về phía Stone)")]
    public float stoneApproachDistance = 3.0f;
    [Tooltip("Khoảng cách tới mục tiêu để dừng và tấn công")]
    public float stoppingDistance = 1.5f;
    [Tooltip("Khoảng cách phát hiện và đuổi theo mục tiêu")]
    public float chaseRadius = 8f;

    [Header("Timing")]
    public float thinkInterval = 0.4f;
    public float attackCooldown = 1.0f;

    [Header("Attack / Motion tuning")]
    [Tooltip("Thời gian tạm dừng movement trong khi chiếu animation attack (s)")]
    public float attackPauseDuration = 0.9f; // nên >= animation length hoặc dùng attackCooldown

    [Header("Targets references")]
    public Transform stoneTransform;
    public string stoneTag = "Stone";
    public string playerTag = "Player";

    [Header("Animator params (exact names)")]
    public string paramIsWalking = "isWalking";
    public string paramIsRunning = "isRunning";
    public string paramAttackTrigger = "isEnemyAttack";
    public string paramAttackIndex = "AttackIndex";

    [Header("Animation tuning")]
    public float runThreshold = 3.2f;        // velocity threshold to consider running
    public float moveEpsilon = 0.12f;        // small jitter threshold

    // Optional: name of the attack state in animator to wait for (if you want to wait until animation finishes)
    [Header("Optional (wait for named attack state)")]
    public string attackStateName = ""; // e.g. "Attack_0" or leave empty to not use

    // internals
    private NavMeshAgent agent;
    private Animator animator;
    private Transform playerTransform;
    private Mode mode = Mode.ApproachingStone;
    private float nextThinkTime = 0f;
    private float lastAttackTime = -999f;
    private Coroutine attackPauseCoroutine = null;
    private bool isAttacking = false; // true trong lúc đang attack / pause

    private float nextAllowedAttackTime = 0f; // thời điểm lần tấn công tiếp theo được phép
    [Tooltip("Small extra buffer after attack finishes before allowing next attack (s)")]
    public float attackEndGrace = 0.18f; // 0.1-0.3s tránh nhảy liền
    private Transform currentAttackTarget = null;

    // last animation bools (cache)
    private bool lastWalking = false;
    private bool lastRunning = false;

    // forced animation flags (so UpdateAnimation doesn't overwrite them)
    private bool forceRunAnim = false;
    private bool forceWalkAnim = false;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
    }

    void Start()
    {
        // find player if not assigned
        GameObject p = GameObject.FindGameObjectWithTag(playerTag);
        if (p != null) playerTransform = p.transform;
        else Debug.LogWarning($"BotController: No GameObject found with tag '{playerTag}'.");

        // find stone if not assigned
        if (stoneTransform == null && !string.IsNullOrEmpty(stoneTag))
        {
            GameObject s = GameObject.FindGameObjectWithTag(stoneTag);
            if (s != null) stoneTransform = s.transform;
            else Debug.LogWarning($"BotController: No Stone found with tag '{stoneTag}'.");
        }

        agent.stoppingDistance = stoppingDistance;
        agent.autoBraking = true;

        // start by approaching stone (if available)
        if (stoneTransform != null)
        {
            mode = Mode.ApproachingStone;
            currentAttackTarget = stoneTransform;
            agent.isStopped = false;
            agent.speed = runSpeed;
            SetDestinationIfNeeded(currentAttackTarget.position);

            // force run anim until movement begins (avoid being overridden by velocity==0)
            forceRunAnim = true;
            forceWalkAnim = false;
            animator.SetBool(paramIsRunning, true);
            animator.SetBool(paramIsWalking, false);
        }
        else
        {
            mode = Mode.Normal;
            agent.isStopped = true;
            agent.speed = walkSpeed;
        }

        nextThinkTime = Time.time + Random.Range(0f, thinkInterval);
    }

    void Update()
    {
        // ApproachingStone: enforce run until within approach distance, then switch to Normal & walk
        if (mode == Mode.ApproachingStone && stoneTransform != null)
        {
            float distToStone = Vector3.Distance(transform.position, stoneTransform.position);
            if (distToStone <= stoneApproachDistance)
            {
                // switch to walking speed, keep approaching but mark normal logic active
                agent.speed = walkSpeed;

                // force walking animation for a moment to avoid velocity lag override
                forceWalkAnim = true;
                forceRunAnim = false;
                animator.SetBool(paramIsWalking, true);
                animator.SetBool(paramIsRunning, false);

                mode = Mode.Normal; // now also run normal decision logic (still will keep destination to stone)
            }
            else
            {
                // still approaching far: ensure running speed & forced run anim
                agent.speed = runSpeed;
                forceRunAnim = true;
                forceWalkAnim = false;
                animator.SetBool(paramIsRunning, true);
                animator.SetBool(paramIsWalking, false);

                SetDestinationIfNeeded(stoneTransform.position);
                agent.isStopped = false;
            }
        }

        // Think periodically to choose target
        if (Time.time >= nextThinkTime)
        {
            nextThinkTime = Time.time + thinkInterval;
            ThinkChooseTarget();
        }

        // Update animation + attack (respect forced flags)
        UpdateAnimationAndAttacks();
    }

    void ThinkChooseTarget()
    {
        // compute distances to player and stone
        float distToPlayer = float.MaxValue;
        float distToStone = float.MaxValue;
        Vector3 pos = transform.position;

        if (playerTransform != null) distToPlayer = Vector3.Distance(pos, playerTransform.position);
        if (stoneTransform != null) distToStone = Vector3.Distance(pos, stoneTransform.position);

        // choose nearest
        Transform nearest = null;
        float nearestDist = float.MaxValue;
        if (playerTransform != null)
        {
            nearest = playerTransform; nearestDist = distToPlayer;
        }
        if (stoneTransform != null && distToStone < nearestDist)
        {
            nearest = stoneTransform; nearestDist = distToStone;
        }

        if (nearest == null)
        {
            currentAttackTarget = null;
            agent.isStopped = true;
            return;
        }

        // if nearest is player and within chaseRadius => pursue player (run)
        if (nearest == playerTransform && distToPlayer <= chaseRadius)
        {
            currentAttackTarget = playerTransform;
            agent.isStopped = false;
            agent.speed = runSpeed;
            SetDestinationIfNeeded(currentAttackTarget.position);

            // running state should be handled by UpdateAnimation (velocity or forced)
            return;
        }

        // else: continue approaching stone (if exists)
        if (stoneTransform != null)
        {
            currentAttackTarget = stoneTransform;
            agent.isStopped = false;
            // preserve speed: if we already switched to walk when close, keep walkSpeed
            // If further away, ensure we have at least runSpeed earlier set in Start/Approaching flow
            SetDestinationIfNeeded(currentAttackTarget.position);
            return;
        }

        // fallback: if no stone, chase player when in radius
        if (playerTransform != null && distToPlayer <= chaseRadius)
        {
            currentAttackTarget = playerTransform;
            agent.isStopped = false;
            agent.speed = runSpeed;
            SetDestinationIfNeeded(currentAttackTarget.position);
            return;
        }

        currentAttackTarget = null;
        agent.isStopped = true;
    }

    void UpdateAnimationAndAttacks()
    {
        if (animator == null || agent == null) return;

        // Determine movement flags: either forced (ApproachingStone) or computed from velocity
        bool walking = false;
        bool running = false;

        if (forceRunAnim)
        {
            running = true; walking = false;
        }
        else if (forceWalkAnim)
        {
            walking = true; running = false;
        }
        else
        {
            float speed = agent.velocity.magnitude;
            bool moving = speed > moveEpsilon;
            running = speed >= runThreshold;
            walking = moving && !running;
        }

        // If attack pause in progress, zero movement flags
        if (attackPauseCoroutine != null)
        {
            walking = false;
            running = false;
        }

        // Determine attack condition
        bool inAttackRange = false;
        if (currentAttackTarget != null)
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                inAttackRange = true;
        }

        if (inAttackRange)
        {
            walking = false;
            running = false;

            // strong guard: must not be currently attacking and must be after nextAllowedAttackTime
            if (!isAttacking && Time.time >= nextAllowedAttackTime)
            {
                // begin attack
                isAttacking = true;
                lastAttackTime = Time.time;

                int idx = Random.Range(0, 2);
                animator.SetInteger(paramAttackIndex, idx);
                animator.SetTrigger(paramAttackTrigger);
                Debug.Log($"[ATTACK START] {gameObject.name} trigger attack idx={idx} time={Time.time:F2}");

                // start coroutine to wait for animator or timeout
                if (attackPauseCoroutine != null) StopCoroutine(attackPauseCoroutine);
                attackPauseCoroutine = StartCoroutine(WaitForAttackToFinishAndResume());
            }

            // apply animation booleans only when changed
            if (walking != lastWalking)
            {
                animator.SetBool(paramIsWalking, walking);
                lastWalking = walking;
            }
            if (running != lastRunning)
            {
                animator.SetBool(paramIsRunning, running);
                lastRunning = running;
            }

            // clear forced flags when not needed: if we forced run/walk but agent now has velocity that matches, we can clear them
            // we only clear force flags if agent velocity indicates movement type consistent or after a few frames; keep simple:
            if (forceRunAnim)
            {
                // if agent actually moves now above threshold, we can clear forced run so velocity drives anim further
                if (agent.velocity.magnitude > moveEpsilon)
                    forceRunAnim = false;
            }
            if (forceWalkAnim)
            {
                if (agent.velocity.magnitude > moveEpsilon)
                    forceWalkAnim = false;
            }
        }
    }
    private IEnumerator WaitForAttackToFinishAndResume()
    {
        // immediate stop movement
        bool prevStopped = agent.isStopped;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        float timeout = Mathf.Max(attackPauseDuration, attackCooldown) + 0.05f; // cap timeout
        float startT = Time.time;
        bool enteredAttackState = false;

        // If caller provided attackStateName, try to wait until animator enters that state
        if (!string.IsNullOrEmpty(attackStateName))
        {
            // wait a bit for animator to transition in
            float t0 = Time.time;
            float waitToEnterMax = 0.25f; // give some frames for transition to happen
            while (Time.time - t0 < waitToEnterMax)
            {
                var si = animator.GetCurrentAnimatorStateInfo(0);
                if (si.IsName(attackStateName))
                {
                    enteredAttackState = true;
                    Debug.Log($"[ATTACK] {gameObject.name} animator entered attack state '{attackStateName}' time={Time.time:F2}");
                    break;
                }
                yield return null;
            }
        }

        if (enteredAttackState)
        {
            // Now wait until attack state exits or timeout
            while (Time.time - startT < timeout)
            {
                var si = animator.GetCurrentAnimatorStateInfo(0);
                if (!si.IsName(attackStateName))
                {
                    // attack state finished
                    Debug.Log($"[ATTACK] {gameObject.name} animator exited attack state '{attackStateName}' time={Time.time:F2}");
                    break;
                }
                yield return null;
            }
        }
        else
        {
            // fallback: animator didn't enter named attack state (name mismatch or not provided)
            // wait full timeout to ensure animation/cooldown elapses
            Debug.Log($"[ATTACK] {gameObject.name} animator did NOT enter named state '{attackStateName}', fallback wait {timeout:F2}s");
            yield return new WaitForSeconds(timeout);
        }

        // small grace after finishing so we don't immediately retrigger
        yield return new WaitForSeconds(attackEndGrace);

        // resume
        agent.isStopped = prevStopped;
        attackPauseCoroutine = null;
        isAttacking = false;
        nextAllowedAttackTime = Time.time + attackCooldown; // enforce cooldown after finishing
        Debug.Log($"[ATTACK END] {gameObject.name} time={Time.time:F2} nextAllowedAttackAt={nextAllowedAttackTime:F2}");

        if (currentAttackTarget != null && !agent.isStopped)
            SetDestinationIfNeeded(currentAttackTarget.position);
    }
    //private IEnumerator WaitForAttackEndAndResume()
    //{
    //    // Immediately stop agent movement
    //    bool prevStopped = agent.isStopped;
    //    agent.isStopped = true;
    //    agent.velocity = Vector3.zero;

    //    float timeout = Mathf.Max(attackPauseDuration, attackCooldown);
    //    float t0 = Time.time;

    //    if (!string.IsNullOrEmpty(attackStateName))
    //    {
    //        // Wait until animator enters the attack state
    //        // then wait until it leaves (or timeout)
    //        bool entered = false;
    //        while (Time.time - t0 < timeout)
    //        {
    //            var info = animator.GetCurrentAnimatorStateInfo(0);
    //            if (info.IsName(attackStateName))
    //            {
    //                entered = true;
    //                break;
    //            }
    //            yield return null;
    //        }

    //        if (entered)
    //        {
    //            // now wait until it exits attackStateName or timeout
    //            while (Time.time - t0 < timeout && animator.GetCurrentAnimatorStateInfo(0).IsName(attackStateName))
    //                yield return null;
    //        }
    //        else
    //        {
    //            // fallback: wait full timeout
    //            yield return new WaitForSeconds(timeout);
    //        }
    //    }
    //    else
    //    {
    //        // no state name provided: just wait timeout
    //        yield return new WaitForSeconds(timeout);
    //    }

    //    // resume movement
    //    agent.isStopped = prevStopped;
    //    attackPauseCoroutine = null;
    //    isAttacking = false;
    //    Debug.Log($"[ATTACK END] {gameObject.name} time={Time.time:F2}");

    //    // reissue destination if still have target
    //    if (currentAttackTarget != null && !agent.isStopped)
    //        SetDestinationIfNeeded(currentAttackTarget.position);
    //}

    //IEnumerator AttackPauseRoutine(float seconds)
    //{
    //    // Immediately stop agent
    //    bool prevStopped = agent.isStopped;
    //    agent.isStopped = true;

    //    // zero velocity properly
    //    agent.velocity = Vector3.zero;

    //    // Optional: if you want to wait for animator attack state to finish,
    //    // you can wait until animator no longer in state name attackStateName (if provided).
    //    float start = Time.time;
    //    if (!string.IsNullOrEmpty(attackStateName))
    //    {
    //        // wait until animator enters attack state then exits, but with cap by seconds
    //        float timeout = seconds;
    //        float t0 = Time.time;
    //        // wait a tiny bit for animator to switch
    //        yield return null;
    //        // wait until in attack state or time exceeded
    //        while (Time.time - t0 < timeout)
    //        {
    //            var st = animator.GetCurrentAnimatorStateInfo(0);
    //            if (st.IsName(attackStateName))
    //            {
    //                // now wait until it exits or timeout
    //                while (Time.time - t0 < timeout && animator.GetCurrentAnimatorStateInfo(0).IsName(attackStateName))
    //                    yield return null;
    //                break;
    //            }
    //            yield return null;
    //        }
    //    }
    //    else
    //    {
    //        // just wait given seconds
    //        yield return new WaitForSeconds(seconds);
    //    }

    //    // resume movement
    //    agent.isStopped = prevStopped;
    //    attackPauseCoroutine = null;

    //    // re-set destination if still have target
    //    if (currentAttackTarget != null && !agent.isStopped)
    //    {
    //        SetDestinationIfNeeded(currentAttackTarget.position);
    //    }
    //}

    void SetDestinationIfNeeded(Vector3 worldPos)
    {
        if (!agent.hasPath)
        {
            agent.SetDestination(worldPos);
            return;
        }
        if ((agent.destination - worldPos).sqrMagnitude > 0.25f)
        {
            agent.SetDestination(worldPos);
        }
    }

    // Public setter for stone
    public void SetStone(Transform stone)
    {
        stoneTransform = stone;
        if (stoneTransform != null)
        {
            mode = Mode.ApproachingStone;
            currentAttackTarget = stoneTransform;
            agent.isStopped = false;
            agent.speed = runSpeed;
            SetDestinationIfNeeded(stoneTransform.position);
            forceRunAnim = true;
            forceWalkAnim = false;
            animator.SetBool(paramIsRunning, true);
            animator.SetBool(paramIsWalking, false);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRadius);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, stoneApproachDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stoppingDistance);
    }
}

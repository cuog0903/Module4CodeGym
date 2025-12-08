using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(CharacterController))]
public class BotController : MonoBehaviour
{
    EnemyController enemyController;
    public enum Mode { ApproachingStone, Normal }

    [Header("Speeds")]
    public float walkSpeed = 1f;
    public float runSpeed = 3f;

    [Header("Distances")]
    public float stoneApproachDistance = 3.0f;
    public float stoppingDistance = 1.5f;
    public float chaseRadius = 8f;

    [Header("Timing")]
    public float thinkInterval = 0.4f;
    public float attackCooldown = 1.0f;

    [Header("Movement Setting")]
    public float gravity = -9.81f;
    public float moveSpeed = 5f;
    public float rotationSpeed = 10f;

    [Header("Attack / Motion tuning")]
    public float attackPauseDuration = 0.9f;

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
    public float runThreshold = 3.2f;
    public float moveEpsilon = 0.12f;

    [Header("Optional (wait for named attack state)")]
    public string attackStateName = "";

    private NavMeshAgent agent;
    private Animator animator;
    private Transform playerTransform;
    private CharacterController controller;
    private Mode mode = Mode.ApproachingStone;
    private float nextThinkTime = 0f;
    private float lastAttackTime = -999f;
    private Coroutine attackPauseCoroutine = null;
    private bool isAttacking = false;
    

    private Vector3 velocity;
    private Vector3 moveDirection;

    private float nextAllowedAttackTime = 0f;
    public float attackEndGrace = 0.18f;
    private Transform currentAttackTarget = null;

    private bool lastWalking = false;
    private bool lastRunning = false;

    private bool forceRunAnim = false;
    private bool forceWalkAnim = false;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();
        enemyController = GetComponent<EnemyController>();
    }

    void Start()
    {
        // disable automatic updates on agent - we sync manually
        agent.updatePosition = false;
        agent.updateRotation = false;

        // ensure agent internal position aligns with transform to avoid initial drift
        agent.Warp(transform.position);            // important to avoid agent thinking it's elsewhere
        agent.nextPosition = transform.position;   // keep nextPosition synced

        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null) playerTransform = player.transform;
        else Debug.LogWarning($"BotController: No GameObject found with tag '{playerTag}'.");

        if (stoneTransform == null && !string.IsNullOrEmpty(stoneTag))
        {
            GameObject stone = GameObject.FindGameObjectWithTag(stoneTag);
            if (stone != null) stoneTransform = stone.transform;
            else Debug.LogWarning($"BotController: No Stone found with tag '{stoneTag}'.");
        }

        agent.stoppingDistance = stoppingDistance;
        agent.autoBraking = true;

        if (stoneTransform != null)
        {
            mode = Mode.ApproachingStone;
            currentAttackTarget = stoneTransform;
            agent.isStopped = false;
            agent.speed = runSpeed;
            SetDestinationIfNeeded(currentAttackTarget.position);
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
        // NOTE: Remove direct CharacterController.Move here.
        // Only keep state/speed/destination decisions in Update.
        if (mode == Mode.ApproachingStone && stoneTransform != null)
        {
            // Use this block only to manage mode/animation flags and set destination.
            float distToStone = Vector3.Distance(transform.position, stoneTransform.position);
            if (distToStone <= stoneApproachDistance)
            {
                agent.speed = walkSpeed;
                forceWalkAnim = true;
                forceRunAnim = false;
                animator.SetBool(paramIsWalking, true);
                animator.SetBool(paramIsRunning, false);
                mode = Mode.Normal;
            }
            else
            {
                agent.speed = runSpeed;
                forceRunAnim = true;
                forceWalkAnim = false;
                animator.SetBool(paramIsRunning, true);
                animator.SetBool(paramIsWalking, false);

                SetDestinationIfNeeded(stoneTransform.position);
                agent.isStopped = false;
            }
        }

        if (Time.time >= nextThinkTime)
        {
            nextThinkTime = Time.time + thinkInterval;
            ThinkChooseTarget();
        }
        // an toàn: in target info
        Debug.Log($"BotController: trying to attack. currentAttackTarget: {(currentAttackTarget == null ? "NULL" : currentAttackTarget.name)}, " +
                  $"botTeam: {this.GetComponent<UnitBase>()?.teamID}, targetTeam: {(currentAttackTarget == null ? "N/A" : (currentAttackTarget.GetComponent<UnitBase>() == null ? "no UnitBase" : currentAttackTarget.GetComponent<UnitBase>().teamID.ToString()))}");

        UpdateAnimationAndAttacks();

        if (currentAttackTarget != null && !agent.isStopped)
        {
            SetDestinationIfNeeded(currentAttackTarget.position);
        }
    }

    // Movement and rotation happen ONLY here (LateUpdate) to avoid conflicts:
    void LateUpdate()
    {
        MoveAlongAgent();
    }

    private void MoveAlongAgent()
    {
        if (agent == null || controller == null) return;

        // If agent stopped or has no path, only apply gravity
        if (agent.isStopped || !agent.hasPath)
        {
            if (controller.isGrounded) velocity.y = -2f;
            else velocity.y += gravity * Time.deltaTime;

            controller.Move(velocity * Time.deltaTime);
            agent.nextPosition = transform.position; // keep sync
            return;
        }

        // Compute horizontal delta from agent's internal nextPosition
        Vector3 worldDelta = agent.nextPosition - transform.position;
        worldDelta.y = 0f;
        float dist = worldDelta.magnitude;

        Vector3 horizontalMove = Vector3.zero;
        if (dist > 0.01f)
        {
            Vector3 desired = agent.desiredVelocity;
            desired.y = 0f;
            if (desired.sqrMagnitude < 0.001f)
                desired = worldDelta.normalized * agent.speed;

            horizontalMove = desired.normalized * Mathf.Min(agent.speed * Time.deltaTime, dist);
        }

        // Gravity
        if (controller.isGrounded)
            velocity.y = -1f;
        else
            velocity.y += gravity * Time.deltaTime;

        Vector3 move = horizontalMove + Vector3.up * velocity.y * Time.deltaTime;
        controller.Move(move);

        // Rotation smoothing based on horizontal movement
        Vector3 lookDir = horizontalMove;
        if (lookDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // Sync agent internal pos to actual transform to avoid drift/jitter
        agent.nextPosition = transform.position;
    }

    void ThinkChooseTarget()
    {
        float distToPlayer = float.MaxValue;
        float distToStone = float.MaxValue;
        Vector3 pos = transform.position;

        if (playerTransform != null) distToPlayer = Vector3.Distance(pos, playerTransform.position);
        if (stoneTransform != null) distToStone = Vector3.Distance(pos, stoneTransform.position);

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

        if (nearest == playerTransform && distToPlayer <= chaseRadius)
        {
            currentAttackTarget = playerTransform;
            agent.isStopped = false;
            agent.speed = runSpeed;
            SetDestinationIfNeeded(currentAttackTarget.position);
            return;
        }

        if (stoneTransform != null)
        {
            currentAttackTarget = stoneTransform;
            agent.isStopped = false;
            SetDestinationIfNeeded(currentAttackTarget.position);
            return;
        }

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
            // Prefer CharacterController.velocity; if too small, fallback to agent.desiredVelocity
            float ccSpeed = controller.velocity.magnitude;
            float agentSpeed = agent.desiredVelocity.magnitude;
            float speed = ccSpeed;
            if (speed < moveEpsilon * 0.5f) // fallback threshold
                speed = agentSpeed;

            bool moving = speed > moveEpsilon;
            running = speed >= runThreshold;
            walking = moving && !running;
        }

        if (attackPauseCoroutine != null)
        {
            walking = false;
            running = false;
        }

        bool inAttackRange = false;
        if (currentAttackTarget != null)
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                inAttackRange = true;
        }

        if (inAttackRange)
        {
            Debug.Log($"Botcontroller 1: currentAttackTarget: {(currentAttackTarget == null ? "NULL" : currentAttackTarget.name)}");
            walking = false; running = false;
            if (!isAttacking && Time.time >= nextAllowedAttackTime)
            {
                isAttacking = true;
                lastAttackTime = Time.time;
                int indexAttackType = Random.Range(0, 2);
                animator.SetInteger(paramAttackIndex, indexAttackType);
                animator.SetTrigger(paramAttackTrigger);
                agent.isStopped = true;
                agent.updateRotation = false;
                UnitBase targetUnit = null;
                if (currentAttackTarget != null)
                {
                    targetUnit = currentAttackTarget.GetComponent<UnitBase>() ?? currentAttackTarget.GetComponentInParent<UnitBase>();
                }

                // Diagnostic logs
                Debug.Log($"BotController: resolved targetUnit: {(targetUnit == null ? "NULL" : targetUnit.name)}");
                if (targetUnit != null)
                {
                    var hc = targetUnit.GetComponent<HealthComponent>();
                    Debug.Log($"DEBUG: target '{targetUnit.name}' HealthComponent present: {(hc == null ? "NO" : "YES")}. Current={hc?.Current.ToString() ?? "N/A"}, Max={hc?.MaxHealth.ToString() ?? "N/A"}");
                    var comps = targetUnit.GetComponents<Component>();
                    string compNames = string.Join(", ", System.Array.ConvertAll(comps, c => c.GetType().Name));
                    Debug.Log($"BotController: targetUnit components: {compNames}");
              
                }

                enemyController.Attack(targetUnit);
                Debug.Log($"Botcontroller: currentAttackTarget: {(currentAttackTarget == null ? "NULL" : currentAttackTarget.name)}");
                if (attackPauseCoroutine != null) StopCoroutine(attackPauseCoroutine);
                attackPauseCoroutine = StartCoroutine(WaitForAttackToFinishAndResume());
            }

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

            if (forceRunAnim)
            {
                if (controller.velocity.magnitude > moveEpsilon)
                    forceRunAnim = false;
            }
            if (forceWalkAnim)
            {
                if (controller.velocity.magnitude > moveEpsilon)
                    forceWalkAnim = false;
            }
        }
        else
        {
            // apply animator states when not in attack range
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
        }
    }

    private IEnumerator WaitForAttackToFinishAndResume()
    {
        bool prevStopped = agent.isStopped;
        agent.isStopped = true;
        // don't set agent.velocity directly

        float timeout = Mathf.Max(attackPauseDuration, attackCooldown) + 0.05f;
        float startT = Time.time;
        bool enteredAttackState = false;

        if (!string.IsNullOrEmpty(attackStateName))
        {
            float t0 = Time.time;
            float waitToEnterMax = 0.25f;
            while (Time.time - t0 < waitToEnterMax)
            {
                var si = animator.GetCurrentAnimatorStateInfo(0);
                if (si.IsName(attackStateName))
                {
                    enteredAttackState = true;
                    break;
                }
                yield return null;
            }
        }

        if (enteredAttackState)
        {
            while (Time.time - startT < timeout)
            {
                var si = animator.GetCurrentAnimatorStateInfo(0);
                if (!si.IsName(attackStateName)) break;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(timeout);
        }

        yield return new WaitForSeconds(attackEndGrace);

        agent.isStopped = prevStopped;
        attackPauseCoroutine = null;
        isAttacking = false;
        nextAllowedAttackTime = Time.time + attackCooldown;

        if (currentAttackTarget != null && !agent.isStopped)
            SetDestinationIfNeeded(currentAttackTarget.position);
    }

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

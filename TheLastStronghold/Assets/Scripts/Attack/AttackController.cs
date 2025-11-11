using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AttackController (multi-config)
/// - Hỗ trợ nhiều AttackConfig (list). Mỗi index tương ứng 1 kiểu attack (một projectile khác nhau).
/// - Cache AttackBase instance cho mỗi config.
/// - Cooldown quản lý riêng theo index.
/// - activeAttackIndex lưu index đang chơi để Animation Events gọi Execute/End đúng instance.
/// - Tương thích với Animator params: "Attack" (Trigger) và "AttackIndex" (Int).
/// </summary>
[RequireComponent(typeof(Animator))]
public class AttackController : MonoBehaviour
{
    [Header("Attack configs (index -> attack)")]
    [Tooltip("Kéo vào 4 MagicAttackConfig / MeleeConfig / RangedConfig tương ứng (0..N-1).")]
    public List<AttackConfig> attackConfigs = new List<AttackConfig>();

    [Tooltip("UnitBase của attacker; nếu để null sẽ tự GetComponent")]
    public UnitBase attacker;

    [Header("Cooldown (default)")]
    [Tooltip("Default cooldown (s) nếu attackConfig không có thông số cooldown riêng)")]
    public float defaultCooldown = 0.5f;

    [Tooltip("Nếu true: cooldown bắt đầu ngay khi TryAttack thành công. Nếu false: cooldown bắt đầu khi OnAttackEnd()")]
    public bool cooldownStartsOnStart = true;

    // internals
    private Animator animator;
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int AttackIndexHash = Animator.StringToHash("AttackIndex");

    // cache các instance AttackBase tương ứng index -> AttackBase
    private Dictionary<int, AttackBase> attackInstances = new Dictionary<int, AttackBase>();

    // cooldown per index (next allowed time)
    private float[] nextAvailableTime;

    // trạng thái
    private bool isAttacking = false;
    private int activeAttackIndex = -1; // index hiện đang active (được set trong TryAttack)

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (attacker == null)
        {
            attacker = GetComponent<UnitBase>();
            if (attacker == null)
            {
                Debug.LogError($"AttackController on {name}: No UnitBase found on same GameObject!");
            }
        }

        // init nextAvailableTime theo số config (còn rỗng nếu dùng inspector không set)
        int count = Mathf.Max(1, attackConfigs != null ? attackConfigs.Count : 0);
        nextAvailableTime = new float[count];
        for (int i = 0; i < nextAvailableTime.Length; i++) nextAvailableTime[i] = 0f;

        // clone configs if desired (so runtime changes don't modify assets)
        for (int i = 0; i < attackConfigs.Count; i++)
        {
            if (attackConfigs[i] != null)
            {
                attackConfigs[i] = Instantiate(attackConfigs[i]);
            }
        }
    }

    private void Start()
    {
        // optionally pre-create instances (lazy create is fine)
        // for (int i=0;i<attackConfigs.Count;i++) EnsureAttackInstance(i);
    }

    /// <summary>
    /// Ensure AttackBase instance exists for index (returns null if index invalid or config null).
    /// </summary>
    private AttackBase EnsureAttackInstance(int index)
    {
        if (index < 0 || index >= attackConfigs.Count) return null;
        if (attackConfigs[index] == null) return null;

        if (!attackInstances.TryGetValue(index, out var inst) || inst == null)
        {
            inst = AttackFactory.CreateAttackType(attackConfigs[index]);
            attackInstances[index] = inst;
        }
        return inst;
    }

    /// <summary>
    /// Gọi khi muốn tấn công (từ PlayerController).
    /// attackIndex chọn kiểu attack (0..attackConfigs.Count-1).
    /// Trả về true nếu attack bắt đầu.
    /// </summary>
    public bool TryAttack(int attackIndex = 0)
    {
        // bounds check
        if (attackIndex < 0 || attackIndex >= attackConfigs.Count)
        {
            Debug.LogWarning($"TryAttack: attackIndex {attackIndex} out of range (0..{attackConfigs.Count - 1}).");
            return false;
        }

        // cooldown check per index
        if (nextAvailableTime == null || attackIndex >= nextAvailableTime.Length)
        {
            // reinit array if config count changed at runtime
            nextAvailableTime = new float[Mathf.Max(attackConfigs.Count, 1)];
        }

        if (Time.time < nextAvailableTime[attackIndex])
        {
            // still cooling down
            // Debug.Log($"Attack {attackIndex} cooling down.");
            return false;
        }

        if (isAttacking)
        {
            // currently in attack animation; you may want to allow interrupting or queuing
            return false;
        }

        // ensure instance exist
        var attackInstance = EnsureAttackInstance(attackIndex);
        if (attackInstance == null)
        {
            Debug.LogWarning($"TryAttack: no Attack instance for index {attackIndex}.");
            return false;
        }

        // optional check CanStart (if AttackBase implements it)
        // try call CanStart(attacker) via reflection or if defined in API
        // omitted for now; assume StartAttack checks resource if needed

        // Set states
        isAttacking = true;
        activeAttackIndex = attackIndex;

        // StartAttack on that instance (consume mana, VFX prepare, etc)
        attackInstance.StartAttack(attacker);

        // set animator params and trigger
        animator.SetInteger(AttackIndexHash, attackIndex);
        animator.SetTrigger(AttackHash);

        // cooldown: start now if configured
        float cd = GetCooldownForIndex(attackIndex);
        if (cooldownStartsOnStart)
        {
            nextAvailableTime[attackIndex] = Time.time + cd;
        }
        // else we set cooldown when OnAttackEnd runs

        return true;
    }

    /// <summary>
    /// Called by Animation Event when impact frame reached.
    /// Will call ExecuteAttack on the active attack instance (if any).
    /// </summary>
    public void OnAttackImpact()
    {
        if (activeAttackIndex < 0) return;
        var inst = EnsureAttackInstance(activeAttackIndex);
        if (inst == null || attacker == null) return;

        inst.ExecuteAttack(attacker, null);
    }

    /// <summary>
    /// Called by Animation Event when animation ends.
    /// Ends the active attack and resets states. Also starts cooldown (if cooldownStartsOnStart == false).
    /// </summary>
    public void OnAttackEnd()
    {
        if (activeAttackIndex < 0)
        {
            isAttacking = false;
            return;
        }

        var inst = EnsureAttackInstance(activeAttackIndex);
        if (inst != null && attacker != null)
        {
            inst.EndAttack(attacker);
        }

        // start cooldown here if not started earlier
        if (!cooldownStartsOnStart)
        {
            float cd = GetCooldownForIndex(activeAttackIndex);
            if (nextAvailableTime == null || activeAttackIndex >= nextAvailableTime.Length)
            {
                nextAvailableTime = new float[Mathf.Max(attackConfigs.Count, 1)];
            }
            nextAvailableTime[activeAttackIndex] = Time.time + cd;
        }

        // reset state
        isAttacking = false;
        activeAttackIndex = -1;
    }

    /// <summary>
    /// Get cooldown for index: if AttackConfig exposes cooldown field you can read it here,
    /// otherwise use defaultCooldown. (Adapt if your AttackConfig contains specific cooldown setting.)
    /// </summary>
    private float GetCooldownForIndex(int index)
    {
        if (index < 0 || index >= attackConfigs.Count) return defaultCooldown;
        var cfg = attackConfigs[index];
        if (cfg == null) return defaultCooldown;

        // Try to read a "cooldown" float from config via reflection (non-breaking),
        // so AttackConfig can optionally define its own cooldown property/field named "cooldown" or "attackCooldown".
        var t = cfg.GetType();
        var f = t.GetField("cooldown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (f != null && f.FieldType == typeof(float))
        {
            try { return (float)f.GetValue(cfg); }
            catch { }
        }
        var p = t.GetProperty("cooldown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (p != null && p.PropertyType == typeof(float) && p.CanRead)
        {
            try { return (float)p.GetValue(cfg, null); }
            catch { }
        }

        // fallback
        return defaultCooldown;
    }

    // Debug draw for melee (if any instance is MeleeAttack)
    private void OnDrawGizmosSelected()
    {
        if (attacker?.AttackPoint == null) return;

        // draw based on active instance type (just show first melee instance if exists)
        foreach (var kv in attackInstances)
        {
            if (kv.Value is MeleeAttack melee)
            {
                Gizmos.color = Color.red;
                Gizmos.matrix = Matrix4x4.TRS(
                    attacker.AttackPoint.position,
                    attacker.AttackPoint.rotation,
                    Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, melee.boxSize);
                break;
            }
        }
    }

    #region Helpers (optional runtime utilities)

    /// <summary>
    /// Replace config at runtime for a given index (and recreate instance).
    /// </summary>
    public void SetAttackConfigAt(int index, AttackConfig cfg)
    {
        if (index < 0) return;
        if (index >= attackConfigs.Count)
        {
            // expand list if needed
            for (int i = attackConfigs.Count; i <= index; i++) attackConfigs.Add(null);
            // also resize nextAvailableTime
            var newArr = new float[attackConfigs.Count];
            for (int i = 0; i < nextAvailableTime.Length && i < newArr.Length; i++) newArr[i] = nextAvailableTime[i];
            nextAvailableTime = newArr;
        }

        attackConfigs[index] = cfg != null ? Instantiate(cfg) : null;
        if (attackInstances.ContainsKey(index)) attackInstances.Remove(index); // recreate on demand
    }

    #endregion
}

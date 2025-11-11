using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// MagicAttack (projectile-based) — lấy projectile prefab trực tiếp từ attackConfig bằng reflection.
// - Nếu target == null -> tìm nearest enemy trong range rồi bắn.
// - Nếu không tìm thấy target và spawnIfNoTarget == true -> spawn projectile bắn theo hướng attacker.forward.
// - Dùng Projectile.Init(target, damage, attacker)

public class MagicAttack : AttackBase
{
    // cache prefab nếu tìm được
    private GameObject cachedProjectilePrefab = null; // lưu trữ prefab projectile đã được tìm thấy
    private bool triedResolve = false; // đánh dấu đã thử tìm kiếm prefab chưa

    [Header("Magic Attack (override defaults if desired)")]
    [Tooltip("Tầm tìm mục tiêu (mặc định lấy từ config nếu có)")]
    public float debugRangeOverride = -1f; // nếu >0 sẽ override range trả về từ config (dùng để debug)
    [Tooltip("Nếu true: nếu không tìm thấy target vẫn spawn projectile bay theo forward của attacker")]
    public bool spawnIfNoTarget = true;
    [Tooltip("LayerMask để tìm target (mặc định = all)")]
    public LayerMask targetMask = ~0;

    public MagicAttack(AttackConfig attackConfig) : base(attackConfig) { }

    public override void ExecuteAttack(UnitBase attacker, UnitBase target)
    {
        if (attacker == null)
        {
            Debug.LogWarning("[MagicAttack] attacker is null.");
            return;
        }

        GameObject projectilePrefab = GetProjectilePrefab();
        if (projectilePrefab == null)
        {
            Debug.LogWarning("[MagicAttack] projectilePrefab is null (no prefab found in config).");
            return;
        }

        // lấy vị trí spawn: ưu tiên AttackPoint nếu có
        Transform spawnPoint = attacker.AttackPoint != null ? attacker.AttackPoint : attacker.transform;
        Vector3 spawnPos = spawnPoint.position;

        float damage = GetDamage();
        float range = GetRange();
        if (debugRangeOverride > 0f) range = debugRangeOverride;

        UnitBase actualTarget = target; // mục tiêu thực tế để bắn

        // nếu không có explicit target -> tìm nearest enemy in range bằng helper
        if (actualTarget == null)
        {
            Debug.Log($"[MagicAttack] No explicit target provided. Searching for targets around {spawnPos} with range {range} (mask {targetMask}).");
            actualTarget = FindNearestEnemyInRange(attacker, spawnPos, range);
            if (actualTarget != null)
                Debug.Log($"[MagicAttack] Found nearest target: {actualTarget.name}");
            else
                Debug.Log("[MagicAttack] No target found in range via helper.");
        }

        if (actualTarget == null)
        {
            Debug.LogWarning("[MagicAttack] No target found in range.");
            if (!spawnIfNoTarget)
            {
                Debug.Log("[MagicAttack] spawnIfNoTarget == false; abort spawn.");
                return;
            }
            // else continue to spawn projectile forward
        }

        // instantiate projectile and set rotation towards target or forward
        Quaternion spawnRot;
        if (actualTarget != null)
        {
            Vector3 dirToTarget = (actualTarget.transform.position - spawnPos);
            if (dirToTarget.sqrMagnitude <= 0.0001f)
                spawnRot = attacker.transform.rotation;
            else
                spawnRot = Quaternion.LookRotation(dirToTarget.normalized);
        }
        else
        {
            // bắn theo forward của attacker (hoặc spawnPoint)
            spawnRot = spawnPoint.rotation;
        }
        //----------------------------------- Debug
        float forwardOffsetDist = 0.1f; // bạn có thể tăng/giảm
        float upOffset = 0.15f;

        Vector3 forwardOffset = spawnRot * Vector3.forward * forwardOffsetDist;
        Vector3 finalSpawnPos = spawnPos + forwardOffset + Vector3.up * upOffset;
        //----------------------------------- Debug
        GameObject goObj = GameObject.Instantiate(projectilePrefab, finalSpawnPos, spawnRot);
        if (goObj == null)
        {
            Debug.LogError("[MagicAttack] Instantiate returned null for projectilePrefab.");
            return;
        }
        //------------------------------
        // make visible in Hierarchy and easy to find
        goObj.name = "DBG_PROJECTILE_" + projectilePrefab.name + "_" + Time.frameCount;
        goObj.hideFlags = HideFlags.None; // ensure it's not hidden
        goObj.SetActive(true);
        goObj.transform.SetParent(null); // chắc chắn không parent vào attacker
                                         //DontDestroyOnLoad(goObj); // giữ để inspect nếu scene change

        int iid = goObj.GetInstanceID();
        Debug.Log($"[DBG] Spawned {goObj.name} (id={iid}) at {goObj.transform.position}, active={goObj.activeSelf}, scene='{goObj.scene.name}'");

        // list parent chain
        string parentPath = goObj.name;
        Transform t = goObj.transform;
        while (t.parent != null) { parentPath = t.parent.name + "/" + parentPath; t = t.parent; }
        Debug.Log($"[DBG] Parent path: {parentPath}");

        // list key components (renderers/particles/colliders/monobehaviours)
        var renders = goObj.GetComponentsInChildren<Renderer>(true);
        var parts = goObj.GetComponentsInChildren<ParticleSystem>(true);
        var cols = goObj.GetComponentsInChildren<Collider>(true);
        var monos = goObj.GetComponentsInChildren<MonoBehaviour>(true);

        Debug.Log($"[DBG] Renderers={renders.Length}, Particles={parts.Length}, Colliders={cols.Length}, MonoBehaviours={monos.Length}");
        for (int i = 0; i < renders.Length; i++) Debug.Log($"  Renderer[{i}]={renders[i].GetType().Name}, enabled={renders[i].enabled}, mat?={(renders[i].sharedMaterial != null)}");
        for (int i = 0; i < parts.Length; i++) Debug.Log($"  Particle[{i}] playOnAwake={parts[i].main.playOnAwake}");
        for (int i = 0; i < cols.Length; i++) Debug.Log($"  Collider[{i}] type={cols[i].GetType().Name}, isTrigger={cols[i].isTrigger}, layer={LayerMask.LayerToName(cols[i].gameObject.layer)}");

        // Temporarily disable Projectile MonoBehaviour (prevent auto-destroy/movement) so you can inspect in Hierarchy
        var projComp = goObj.GetComponentInChildren<Projectile>();
        if (projComp != null)
        {
            projComp.enabled = false;
            Debug.Log("[DBG] Projectile component found and DISABLED temporarily (so it won't auto-destroy).");
        }
        else
        {
            Debug.LogWarning("[DBG] No Projectile component found on spawned prefab.");
        }

        // If no visible renderer/particle, create a temporary marker sphere so you can spot it in Game view
        if (renders.Length == 0 && parts.Length == 0)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "DBG_MARKER_FOR_" + goObj.name;
            marker.transform.position = goObj.transform.position;
            marker.transform.localScale = Vector3.one * 0.2f;
            var mr = marker.GetComponent<MeshRenderer>();
            if (mr != null) mr.material.color = Color.cyan;
            //Destroy(marker, 5f);
            Debug.Log("[DBG] No renderer/particle found — spawned a temporary visual marker (5s).");
        }
        //--------------------------------------------------------------------------------------
        Projectile proj = goObj.GetComponent<Projectile>();
        if (proj == null)
        {
            Debug.LogError("[MagicAttack] The configured projectile prefab does not contain a Projectile component. Destroying spawned object.");
            GameObject.Destroy(goObj);
            return;
        }

        // Nếu config chứa impactPrefab (ví dụ MagicAttackConfig có field impactPrefab), gán xuống projectile nếu có
        var mac = attackConfig as MagicAttackConfig;
        if (mac != null && mac.impactPrefab != null)
        {
            try { proj.impactPrefab = mac.impactPrefab; }
            catch { /* ignore if readonly */ }
        }

        // Khởi tạo projectile (projectile sẽ tự xử lý di chuyển -> va chạm -> gọi target.TakeDamage(...))
        proj.Init(actualTarget, damage, attacker);

        Debug.Log($"[MagicAttack] Spawned projectile '{goObj.name}' at {spawnPos} -> target {(actualTarget != null ? actualTarget.name : "forward")} (dmg {damage}).");
    }

    // Cố gắng lấy prefab từ attackConfig (giá trị được cache sau lần thử đầu)
    private GameObject GetProjectilePrefab()
    {
        if (triedResolve) return cachedProjectilePrefab;
        triedResolve = true;

        if (attackConfig == null)
        {
            Debug.LogError("[MagicAttack] attackConfig is null.");
            return null;
        }

        Type cfgType = attackConfig.GetType();
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // 1) Tìm field hoặc property có kiểu GameObject và tên có "projectile" hoặc "prefab"
        var candidates = new List<(MemberInfo member, Type memberType, string name)>();

        // fields
        foreach (var f in cfgType.GetFields(flags))
        {
            if (f.FieldType == typeof(GameObject))
                candidates.Add((f, f.FieldType, f.Name));
        }
        // properties
        foreach (var p in cfgType.GetProperties(flags))
        {
            if (p.PropertyType == typeof(GameObject))
                candidates.Add((p, p.PropertyType, p.Name));
        }

        // prioritise names containing "projectile" or "prefab"
        var best = candidates
            .OrderByDescending(c => (c.name.ToLower().Contains("projectile") ? 2 : 0) + (c.name.ToLower().Contains("prefab") ? 1 : 0))
            .FirstOrDefault();

        if (best.member != null)
        {
            try
            {
                object value = null;
                if (best.member is FieldInfo fi) value = fi.GetValue(attackConfig);
                else if (best.member is PropertyInfo pi && pi.CanRead) value = pi.GetValue(attackConfig, null);

                if (value is GameObject go && go != null)
                {
                    cachedProjectilePrefab = go;
                    return cachedProjectilePrefab;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MagicAttack] Reflection error when reading projectile prefab: {e.Message}");
            }
        }

        // 2) Nếu không tìm thấy tên phù hợp, nhưng có field/property kiểu GameObject nào đó -> dùng cái đầu tiên
        if (candidates.Count > 0)
        {
            var any = candidates[0].member;
            try
            {
                object value = null;
                if (any is FieldInfo fi) value = fi.GetValue(attackConfig);
                else if (any is PropertyInfo pi && pi.CanRead) value = pi.GetValue(attackConfig, null);

                if (value is GameObject go && go != null)
                {
                    cachedProjectilePrefab = go;
                    return cachedProjectilePrefab;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MagicAttack] Reflection fallback error: {e.Message}");
            }
        }

        // 3) Không tìm thấy -> null (caller sẽ log lỗi)
        return null;
    }

    private UnitBase FindNearestEnemyInRange(UnitBase attacker, Vector3 center, float radius)
    {
        Collider[] cols = Physics.OverlapSphere(center, radius, targetMask, QueryTriggerInteraction.Ignore);
        UnitBase nearest = null;
        float bestDistSqr = float.MaxValue;

        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            GameObject go = cols[i].gameObject;
            if (go == attacker.gameObject || go.transform.IsChildOf(attacker.transform)) continue;

            UnitBase unit = go.GetComponent<UnitBase>() ?? go.GetComponentInParent<UnitBase>();
            if (unit == null) continue;

            bool isEnemy = true;
            try { isEnemy = attacker.IsEnemy(unit); } catch { isEnemy = true; }
            if (!isEnemy) continue;

            float dSqr = (unit.transform.position - center).sqrMagnitude;
            if (dSqr < bestDistSqr) { bestDistSqr = dSqr; nearest = unit; }
        }

        return nearest;
    }

    // Có thể override StartAttack / EndAttack nếu muốn trigger animation events, sound, VFX, cooldown handling...
    public override void StartAttack(UnitBase attacker)
    {

    }

    public override void EndAttack(UnitBase attacker)
    {

    }
}
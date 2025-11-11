using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Projectile : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;          // units / s
    public float maxLifetime = 8f;

    [Header("Impact")]
    public GameObject impactPrefab;
    public float impactLife = 2f;

    [Header("Collision")]
    public LayerMask hitLayers = ~0;   // which layers can be hit

    // runtime state
    private UnitBase target;
    private float damage;
    private UnitBase attacker;
    private float spawnTime;
    private Collider myCollider;

    // optional explicit direction to use when target == null
    private Vector3? initialDirection = null;

    // debug rate limiting
    private float lastDebugTime = 0f;
    private float debugInterval = 0.5f;

    private void Awake()
    {
        myCollider = GetComponentInChildren<Collider>();
        if (myCollider != null) myCollider.isTrigger = true;
    }

    /// <summary>
    /// Init projectile. If initialDir is provided and target==null, projectile will fly in that direction.
    /// Ensures component enabled so Update runs.
    /// </summary>
    public void Init(UnitBase target, float damage, UnitBase attacker, Vector3? initialDir = null)
    {
        this.target = target;
        this.damage = damage;
        this.attacker = attacker;
        this.initialDirection = initialDir;
        spawnTime = Time.time;

        // ensure the component is enabled (in case spawner disabled it for debug)
        this.enabled = true;

        Debug.Log($"[Projectile] Init called. target={(target != null ? target.name : "null")}, damage={damage}, attacker={(attacker != null ? attacker.name : "null")}, initialDir={(initialDir.HasValue ? initialDir.Value.ToString() : "null")}, speed={speed}");
    }

    private void Update()
    {
        // if component disabled, Update won't run anyway
        // lifetime check
        if (Time.time - spawnTime > maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        // movement
        Vector3 moveDir = Vector3.zero;

        if (target != null)
        {
            // move towards target position (straight line)
            moveDir = (target.transform.position - transform.position).normalized;
            transform.position += moveDir * speed * Time.deltaTime;
        }
        else
        {
            // if spawner provided explicit initial direction, use it
            if (initialDirection.HasValue)
            {
                moveDir = initialDirection.Value.normalized;
                transform.position += moveDir * speed * Time.deltaTime;
                // optionally align rotation so that transform.up matches moveDir
                if (moveDir.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.FromToRotation(Vector3.forward, moveDir);
            }
            else
            {
                // default: move along local +Y (transform.up)
                moveDir = transform.up;
                transform.position += transform.up * speed * Time.deltaTime;
            }
        }

        // debug occasional info so we can see it's moving
        if (Time.time - lastDebugTime > debugInterval)
        {
            lastDebugTime = Time.time;
            Debug.Log($"[Projectile] Update pos={transform.position} moveDir={moveDir} speed={speed} target={(target != null ? target.name : "null")}");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null) return;

        // ignore attacker and its children
        if (attacker != null && (other.gameObject == attacker.gameObject || other.transform.IsChildOf(attacker.transform)))
            return;

        // layer mask check
        if ((hitLayers.value & (1 << other.gameObject.layer)) == 0)
        {
            DoImpact(transform.position);
            Destroy(gameObject);
            return;
        }

        UnitBase hitUnit = other.GetComponent<UnitBase>() ?? other.GetComponentInParent<UnitBase>();
        if (hitUnit != null)
        {
            if (attacker != null && hitUnit == attacker) return;

            hitUnit.TakeDamage(damage, attacker);
            DoImpact(transform.position);
            Destroy(gameObject);
            return;
        }

        DoImpact(transform.position);
        Destroy(gameObject);
    }

    private void DoImpact(Vector3 pos)
    {
        if (impactPrefab != null)
        {
            var v = Instantiate(impactPrefab, pos, Quaternion.identity);
            Destroy(v, impactLife);
        }
    }

    // Helper to temporarily ignore attacker's colliders (call from spawner)
    public void TemporarilyIgnoreColliders(Collider[] attackerCols, float duration = 0.4f)
    {
        if (myCollider == null || attackerCols == null || attackerCols.Length == 0) return;
        StartCoroutine(DoReenable(myCollider, attackerCols, duration));
    }

    private IEnumerator DoReenable(Collider myCol, Collider[] attackerCols, float duration)
    {
        foreach (var ac in attackerCols) if (ac != null) Physics.IgnoreCollision(myCol, ac, true);
        yield return new WaitForSeconds(duration);
        foreach (var ac in attackerCols) if (ac != null) Physics.IgnoreCollision(myCol, ac, false);
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Net;
using UnityEngine;
//Gán thanh máu  lên đối tượng khi nó được sinh ra
[DisallowMultipleComponent]
public class HealthBarSpawner : MonoBehaviour
{
    [Header("Prefab & Container")]
    [Tooltip("Prefab root (RectTransform) containing HealthBar + HealthBarFollow components")]
    [SerializeField] private GameObject healthBarPrefab;

    [Tooltip("Attach point on the unit (HeadPoint). If empty, uses this.transform")]
    [SerializeField] private Transform attachPoint;

    [Tooltip("The single World-Space Canvas container (RectTransform) that holds all HP bars")]
    [SerializeField] private RectTransform hpBarContainer;

    [Header("Options")]
    [Tooltip("If true, the spawned healthbar will use a CanvasGroup to hide/show; recommended.")]
    [SerializeField] private bool ensureCanvasGroupOnPrefab = true;

    [Tooltip("If true, the spawned bar will be destroyed when the owner is disabled. If false, it will be left (not recommended).")]
    [SerializeField] private bool destroyOnDisable = true;

    private GameObject spawnedBar;
    private HealthBar spawnedHealthBar;
    private HealthBarFollow spawnedFollow;
    private HealthComponent healthComponent;
    //simple pool
    private static Queue<GameObject> pool = new Queue<GameObject>();
    private void Awake()
    {
        healthComponent = GetComponent<HealthComponent>();
        if (healthComponent == null)
        {
            Debug.Log("$\"HealthBarSpawner ({name}): No HealthComponent found on owner. Spawner will not create UI.");
        }
        //tìm hpBarContainer neeus null
        if (hpBarContainer == null)
        {
            Canvas[] canvases = FindObjectsOfType<Canvas>();
            foreach (var c in canvases)
            {
                if (c.renderMode == RenderMode.WorldSpace)
                {
                    hpBarContainer = c.transform as RectTransform;
                    break;
                }
            }

            // fallback: any canvas
            if (hpBarContainer == null && canvases.Length > 0)
                hpBarContainer = canvases[0].transform as RectTransform;
        }
    }
    private void OnEnable()
    {
        // spawn and attach healthbar when this enemy is enabled (spawned from enemy pool)
        TrySpawnHealthBar();
    }
    private void OnDisable()
    {
        // remove/destroy healthbar when enemy is disabled (returned to enemy pool)
        if (destroyOnDisable)
            ReleaseHealthBarImmediate();
        else
            UnsubscribeHealthEvents();
    }
    private void OnDestroy()
    {
        // cleanup
        ReleaseHealthBarImmediate();
    }
    private void TrySpawnHealthBar()
    {
        if (healthBarPrefab == null)
        {
            Debug.LogWarning($"[{name}] HealthBarSpawner: healthBarPrefab is null. Skipping spawn.");
            return;
        }

        if (hpBarContainer == null)
        {
            Debug.LogWarning($"[{name}] HealthBarSpawner: hpBarContainer is null. Skipping spawn.");
            return;
        }

        // If one already exists (possible if reused incorrectly), release it first
        if (spawnedBar != null)
        {
            ReleaseHealthBarImmediate();
        }

        // Instantiate prefab WITHOUT preserving world transform (important to avoid inheriting scale/position)
        spawnedBar = Instantiate(healthBarPrefab);
        spawnedBar.transform.SetParent(hpBarContainer, false); // false = do not keep world position

        // ensure RectTransform scale reset
        var rt = spawnedBar.GetComponent<RectTransform>();
        if (rt != null) rt.localScale = Vector3.one;

        // ensure CanvasGroup exists if required
        if (ensureCanvasGroupOnPrefab)
        {
            var cg = spawnedBar.GetComponent<CanvasGroup>();
            if (cg == null) spawnedBar.AddComponent<CanvasGroup>();
        }

        // Find components
        spawnedHealthBar = spawnedBar.GetComponent<HealthBar>();
        spawnedFollow = spawnedBar.GetComponent<HealthBarFollow>();

        if (spawnedHealthBar == null)
            Debug.LogWarning($"[{name}] HealthBarSpawner: spawned prefab missing HealthBar component.");

        if (spawnedFollow == null)
            Debug.LogWarning($"[{name}] HealthBarSpawner: spawned prefab missing HealthBarFollow component.");

        // disable follow until we set target / camera to avoid flicker
        if (spawnedFollow != null)
            spawnedFollow.enabled = false;

        // set up follow target / camera
        Transform target = attachPoint != null ? attachPoint : this.transform;
        if (spawnedFollow != null)
        {
            spawnedFollow.target = target;
            if (spawnedFollow.myCamera == null)
                spawnedFollow.myCamera = Camera.main;
            // ensure localScale kept
            var srt = spawnedBar.GetComponent<RectTransform>();
            if (srt != null) srt.localScale = Vector3.one * spawnedFollow.keepScale;
        }

        // set initial health display (if we have HealthComponent)
        if (spawnedHealthBar != null && healthComponent != null)
        {
            spawnedHealthBar.SetHealth(healthComponent.Current, healthComponent.MaxHealth);
        }

        // subscribe to health updates
        if (healthComponent != null && spawnedHealthBar != null)
        {
            healthComponent.OnHealthChanged += spawnedHealthBar.SetHealth;
            // subscribe to death if you want special effect (optional)
            healthComponent.OnDied += OnOwnerDied;
        }

        // enable follow now
        if (spawnedFollow != null)
            spawnedFollow.enabled = true;
    }
    private void OnOwnerDied()
    {
        // Owner died -> optionally destroy healthbar after a short time
        // If you want it immediate, call ReleaseHealthBarImmediate()
        StartCoroutine(ReapAfterDeath());
    }

    private IEnumerator ReapAfterDeath()
    {
        // short delay for death animation or hit-effect
        yield return new WaitForSeconds(0.45f);
        ReleaseHealthBarImmediate();
    }
    /// <summary>
    /// Unsubscribe and destroy spawned bar immediately.
    /// </summary>
    private void ReleaseHealthBarImmediate()
    {
        if (spawnedBar == null) return;

        // unsubscribe
        UnsubscribeHealthEvents();

        // destroy gameobject
        Destroy(spawnedBar);
        spawnedBar = null;
        spawnedHealthBar = null;
        spawnedFollow = null;
    }
    private void UnsubscribeHealthEvents()
    {
        if (healthComponent != null && spawnedHealthBar != null)
        {
            healthComponent.OnHealthChanged -= spawnedHealthBar.SetHealth;
            healthComponent.OnDied -= OnOwnerDied;
        }
    }
    public void SetHPBarContainer(RectTransform container)
    {
        hpBarContainer = container;
    }

}

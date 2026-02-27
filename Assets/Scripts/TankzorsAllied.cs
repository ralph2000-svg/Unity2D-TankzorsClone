using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class TankzorsAllied : MonoBehaviour
{
    [Header("VFX")]
    public TrailRenderer leftTrail;
    public TrailRenderer rightTrail;

    [Header("Stats")]
    public float maxHP = 60f;
    public float currentHP;

    [Header("HP Bar UI")]
    public Image hpFillImage;
    public Canvas healthCanvas;
    public Vector3 hpBarOffset = new Vector3(0, 1.2f, 0);
    public Color healthyColor = Color.green; // Allies usually green
    public Color criticalColor = Color.red;

    [Header("Advanced AI")]
    public float stuckThreshold = 0.5f;
    private float timeSinceLastMoved;

    [Header("Movement")]
    public float moveSpeed = 2.5f;
    public float rotationSmoothness = 720f;

    [Header("Combat & Ammo")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireRate = 0.8f;
    public int ammoCount = 100;
    private float nextFireTime;

    [Header("Intelligence")]
    public float detectionRange = 10f;
    public LayerMask detectionLayers; // Ensure this includes the Enemy layer
    public float logicTickRate = 1.0f; // Faster reaction for allies

    private Rigidbody2D rb;
    private Transform currentTarget;
    private Vector2 currentDirection;
    private float targetZ;
    private float logicTimer;
    private bool isTurning;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        currentHP = maxHP;
        UpdateHPBarFill();

        FindNearestEnemy();
        MakeDecision();
    }

    void Update()
    {
        // 1. Scan the 4 cardinal directions for an immediate target
        ScanForEnemies();

        // 2. Periodic logic for movement pathfinding
        logicTimer -= Time.deltaTime;
        if (logicTimer <= 0)
        {
            FindNearestEnemy();
            MakeDecision();
            logicTimer = logicTickRate;
        }
    }

    void LateUpdate()
    {
        if (healthCanvas != null)
        {
            healthCanvas.transform.rotation = Quaternion.identity;
            healthCanvas.transform.position = transform.position + hpBarOffset;
        }
    }

    // Allied AI searches for the closest object tagged "Enemy"
    void FindNearestEnemy()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float closestDistance = Mathf.Infinity;
        Transform bestTarget = null;

        foreach (GameObject enemy in enemies)
        {
            float dist = Vector2.Distance(transform.position, enemy.transform.position);
            if (dist < closestDistance)
            {
                closestDistance = dist;
                bestTarget = enemy.transform;
            }
        }
        currentTarget = bestTarget;
    }

    void ScanForEnemies()
    {
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        foreach (Vector2 dir in directions)
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, detectionRange, detectionLayers);
            if (hit.collider != null && hit.collider.CompareTag("Enemy"))
            {
                SetDirection(dir);
                if (Time.time >= nextFireTime && ammoCount > 0) Shoot();
                return;
            }
        }
    }

    public void TakeDamage(float amount)
    {
        currentHP -= amount;
        UpdateHPBarFill();

        // Allied logic: If hit, immediately look for revenge
        logicTimer = 0;

        if (currentHP <= 0) Die();
    }

    void UpdateHPBarFill()
    {
        if (hpFillImage == null) return;
        float hpPercent = Mathf.Clamp01(currentHP / maxHP);
        hpFillImage.fillAmount = hpPercent;
        hpFillImage.color = Color.Lerp(criticalColor, healthyColor, hpPercent);
    }

   
    void Die()
    {
        // Tell the RespawnManager to start the 5-second timer
        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.OnAllyDeath();
        }

        // Destroy the ally tank
        Destroy(gameObject);
    }

    void MakeDecision()
    {
        if (currentTarget == null) { PickRandomDirection(); return; }

        Vector2 delta = (Vector2)currentTarget.position - (Vector2)transform.position;
        Vector2 primaryDir;
        Vector2 secondaryDir;

        // Determine horizontal vs vertical movement priority
        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            primaryDir = delta.x > 0 ? Vector2.right : Vector2.left;
            secondaryDir = delta.y > 0 ? Vector2.up : Vector2.down;
        }
        else
        {
            primaryDir = delta.y > 0 ? Vector2.up : Vector2.down;
            secondaryDir = delta.x > 0 ? Vector2.right : Vector2.left;
        }

        if (!IsDirectionBlocked(primaryDir)) SetDirection(primaryDir);
        else if (!IsDirectionBlocked(secondaryDir)) SetDirection(secondaryDir);
        else PickRandomDirection();
    }

    bool IsDirectionBlocked(Vector2 dir)
    {
        RaycastHit2D hit = Physics2D.BoxCast(transform.position, new Vector2(0.7f, 0.7f), 0f, dir, 1.0f, detectionLayers);
        return hit.collider != null && !hit.collider.CompareTag("Enemy"); // Blocked by walls/allies, but not the target
    }

    void SetDirection(Vector2 dir)
    {
        currentDirection = dir;
        if (dir == Vector2.up) targetZ = 0;
        else if (dir == Vector2.down) targetZ = 180;
        else if (dir == Vector2.left) targetZ = 90;
        else if (dir == Vector2.right) targetZ = -90;
    }

    void Shoot()
    {
        if (ammoCount <= 0) return;
        ammoCount--;
        Instantiate(bulletPrefab, firePoint.position, transform.rotation);
        nextFireTime = Time.time + fireRate;
    }

    void PickRandomDirection()
    {
        int rand = Random.Range(0, 4);
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        SetDirection(dirs[rand]);
    }

    void FixedUpdate()
    {
        bool isMoving = rb.linearVelocity.magnitude > 0.1f;

        if (leftTrail != null) leftTrail.emitting = isMoving;
        if (rightTrail != null) rightTrail.emitting = isMoving;

        Quaternion targetRot = Quaternion.Euler(0, 0, targetZ);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSmoothness * Time.fixedDeltaTime);

        // Movement check
        RaycastHit2D hit = Physics2D.BoxCast(transform.position, new Vector2(0.7f, 0.7f), 0f, transform.up, 0.5f, detectionLayers);

        if (hit.collider == null)
        {
            if (Quaternion.Angle(transform.rotation, targetRot) < 5f)
            {
                rb.linearVelocity = currentDirection * moveSpeed;
                timeSinceLastMoved = 0;
            }
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            timeSinceLastMoved += Time.fixedDeltaTime;

            // Allied units shoot at walls/bricks to clear a path, just like the player!
            bool isWall = hit.collider.GetComponent<Tilemap>() != null || hit.collider.GetComponentInParent<Tilemap>() != null;

            if (isWall && Time.time >= nextFireTime) Shoot();

            if (!isWall || timeSinceLastMoved > stuckThreshold)
            {
                MakeDecision();
                timeSinceLastMoved = 0;
            }
        }
    }
}
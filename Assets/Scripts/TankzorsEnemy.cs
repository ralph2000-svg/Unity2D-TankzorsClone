using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class TankzorsEnemy : MonoBehaviour
{
    [Header("VFX")]
    public TrailRenderer leftTrail;
    public TrailRenderer rightTrail;

    [Header("Stats")]
    public float maxHP = 50f;
    public float currentHP;

    [Header("HP Bar UI")]
    public Image hpFillImage;
    public Canvas healthCanvas;
    public Vector3 hpBarOffset = new Vector3(0, 1.2f, 0);
    public Color healthyColor = Color.red;
    public Color criticalColor = Color.yellow;

    [Header("Movement")]
    public float moveSpeed = 2.5f;
    public float rotationSmoothness = 720f;
    public float stuckThreshold = 0.5f;

    [Header("Combat")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireRate = 0.8f;
    public int ammoCount = 100;
    private float nextFireTime;

    [Header("Intelligence Layers")]
    public float detectionRange = 10f;
    public LayerMask obstacleLayers; // Should include Walls and Tanks
    public LayerMask wallLayer;     // ONLY the Tilemap/Wall layer
    public float logicTickRate = 0.8f; // Faster thinking for "Advanced" feel

    private Rigidbody2D rb;
    private Transform player;
    private Vector2 currentDirection;
    private float targetZ;
    private float logicTimer;
    private bool isTurning;
    private float timeSinceLastMoved;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        currentHP = maxHP;
        UpdateHPBarFill();

        FindPlayer();
        MakeDecision();
    }

    void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (player == null) { FindPlayer(); return; }

        ScanForPlayerAndWalls();

        logicTimer -= Time.deltaTime;
        if (logicTimer <= 0)
        {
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

    // 1. ADVANCED SCAN: Attacks walls if player is behind them
    void ScanForPlayerAndWalls()
    {
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        foreach (Vector2 dir in directions)
        {
            // Raycast far to see if Player is in this "Lane"
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, detectionRange, obstacleLayers | (1 << LayerMask.NameToLayer("Player")));

            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Player"))
                {
                    SetDirection(dir);
                    if (Time.time >= nextFireTime) Shoot();
                }
                // If a WALL is blocking the lane but we are facing the player's general direction
                else if (((1 << hit.collider.gameObject.layer) & wallLayer) != 0)
                {
                    // Check if player is likely behind this wall (Simple proximity check)
                    if (Vector2.Distance(transform.position, player.position) < detectionRange)
                    {
                        // If we are already facing this wall, blast it!
                        if (Vector2.Dot(transform.up, dir) > 0.9f) Shoot();
                    }
                }
            }
        }
    }

    void MakeDecision()
    {
        if (player == null) { PickRandomDirection(); return; }

        Vector2 delta = player.position - transform.position;
        Vector2 primaryDir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ?
            (delta.x > 0 ? Vector2.right : Vector2.left) :
            (delta.y > 0 ? Vector2.up : Vector2.down);

        Vector2 secondaryDir = primaryDir.x != 0 ?
            (delta.y > 0 ? Vector2.up : Vector2.down) :
            (delta.x > 0 ? Vector2.right : Vector2.left);

        // 2. OPEN PATH LOGIC: Prioritize lanes without tanks or walls
        if (!IsBlockedByAnything(primaryDir)) SetDirection(primaryDir);
        else if (!IsBlockedByAnything(secondaryDir)) SetDirection(secondaryDir);
        else if (IsBlockedByWall(primaryDir)) SetDirection(primaryDir); // Attack wall if necessary
        else PickRandomDirection();
    }

    // 3. ANTI-STUCK: Don't push other tanks
    bool IsBlockedByAnything(Vector2 dir)
    {
        RaycastHit2D hit = Physics2D.BoxCast(transform.position, new Vector2(0.8f, 0.8f), 0f, dir, 1.1f, obstacleLayers);
        return hit.collider != null;
    }

    bool IsBlockedByWall(Vector2 dir)
    {
        RaycastHit2D hit = Physics2D.BoxCast(transform.position, new Vector2(0.8f, 0.8f), 0f, dir, 1.1f, wallLayer);
        return hit.collider != null;
    }

    void SetDirection(Vector2 dir)
    {
        currentDirection = dir;
        if (dir == Vector2.up) targetZ = 0;
        else if (dir == Vector2.down) targetZ = 180;
        else if (dir == Vector2.left) targetZ = 90;
        else if (dir == Vector2.right) targetZ = -90;
    }

    void FixedUpdate()
    {
        Quaternion targetRot = Quaternion.Euler(0, 0, targetZ);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSmoothness * Time.fixedDeltaTime);
        float angleDiff = Quaternion.Angle(transform.rotation, targetRot);
        isTurning = angleDiff > 5f;

        // Check if path is blocked by a TANK specifically
        RaycastHit2D hit = Physics2D.BoxCast(transform.position, new Vector2(0.75f, 0.75f), 0f, transform.up, 0.6f, obstacleLayers);

        bool blockedByTank = hit.collider != null && !hit.collider.CompareTag("Untagged") && hit.collider.gameObject != gameObject;

        if (!isTurning && !blockedByTank)
        {
            rb.linearVelocity = currentDirection * moveSpeed;

            // Check if we are physically moving (velocity check)
            if (rb.linearVelocity.magnitude < 0.1f) timeSinceLastMoved += Time.fixedDeltaTime;
            else timeSinceLastMoved = 0;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            timeSinceLastMoved += Time.fixedDeltaTime;
        }

        // If stuck for too long (pushing a tank or corner), rethink immediately
        if (timeSinceLastMoved > stuckThreshold)
        {
            timeSinceLastMoved = 0;
            PickRandomDirection();
            MakeDecision();
        }
    }

    void Shoot()
    {
        if (Time.time < nextFireTime || ammoCount <= 0) return;
        ammoCount--;
        Instantiate(bulletPrefab, firePoint.position, transform.rotation);
        nextFireTime = Time.time + fireRate;
    }

    void PickRandomDirection()
    {
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        SetDirection(dirs[Random.Range(0, 4)]);
    }

    public void TakeDamage(float amount)
    {
        currentHP -= amount;
        UpdateHPBarFill();
        logicTimer = 0; // Rethink immediately when hit
        if (currentHP <= 0) Die();
    }

    void UpdateHPBarFill()
    {
        if (hpFillImage == null) return;
        float hpPercent = Mathf.Clamp01(currentHP / maxHP);
        hpFillImage.fillAmount = hpPercent;
        hpFillImage.color = Color.Lerp(criticalColor, healthyColor, hpPercent);
    }

    void Die() => Destroy(gameObject);
}
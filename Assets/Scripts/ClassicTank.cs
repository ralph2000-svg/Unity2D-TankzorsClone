using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

public class ClassicTank : MonoBehaviour
{
    [Header("VFX")]
    public TrailRenderer leftTrail;
    public TrailRenderer rightTrail;

    [Header("Stats")]
    public float maxHP = 100f;
    public float currentHP;
    public TextMeshProUGUI hpTextDisplay;
    public Image hpFillImage1; // The UI HUD Bar

    [Header("Ammo HUD")]
    public int maxAmmo = 20;
    public int currentAmmo;
    public TextMeshProUGUI ammoTextDisplay;

    [Header("HP Bar UI (Overhead)")]
    public Image hpFillImage; // The Floating Bar
    public Canvas healthCanvas;
    public Vector3 hpBarOffset = new Vector3(0, 1.2f, 0);
    public Color healthyColor = Color.green;
    public Color criticalColor = Color.red;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float rotationSmoothness = 900f;
    private float targetZ;
    private bool isTurning;

    [Header("Combat")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireRate = 0.5f;
    private float nextFireTime;

    private Rigidbody2D rb;
    private Vector2 moveInput;

    void Start()
    {
        if (GlobalGameManager.Instance != null)
        {
            // PULL stats from the Global Manager
            maxHP = GlobalGameManager.Instance.playerMaxHP;
            currentHP = maxHP; // Start with full health of your upgraded max

            maxAmmo = GlobalGameManager.Instance.maxAmmo;
            currentAmmo = GlobalGameManager.Instance.currentAmmoCount;
        }

        UpdateHPUI();
        UpdateAmmoUI();
        // Initialization
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.simulated = true;
        currentHP = maxHP;
        currentAmmo = maxAmmo;
        targetZ = transform.eulerAngles.z;

        // 1. AUTO-FIND OVERHEAD BAR (Child of Prefab)
        if (hpFillImage == null)
            hpFillImage = GetComponentInChildren<Image>();

        // 2. AUTO-FIND HUD ELEMENTS (By Tag)
        // This solves the "Prefab loses reference" problem
        if (hpFillImage1 == null)
        {
            GameObject hudTarget = GameObject.FindWithTag("MainHUD_HP");
            if (hudTarget != null) hpFillImage1 = hudTarget.GetComponent<Image>();
        }

        if (ammoTextDisplay == null)
        {
            GameObject ammoTarget = GameObject.FindWithTag("Ammo");
            if (ammoTarget != null) ammoTextDisplay = ammoTarget.GetComponent<TextMeshProUGUI>();
        }

        UpdateHPUI();
        UpdateAmmoUI();
    }

    void Update()
    {
        HandleInput();

        if (Keyboard.current.spaceKey.isPressed && Time.time >= nextFireTime && currentAmmo > 0)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    void LateUpdate()
    {
        // Keep the floating HP bar from rotating with the tank
        if (healthCanvas != null)
        {
            healthCanvas.transform.rotation = Quaternion.identity;
            healthCanvas.transform.position = transform.position + hpBarOffset;
        }
    }

    private void HandleInput()
    {
        float x = 0; float y = 0;
        bool hasInput = false;

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
        { y = 1; targetZ = 0f; hasInput = true; }
        else if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
        { y = -1; targetZ = 180f; hasInput = true; }
        else if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        { x = -1; targetZ = 90f; hasInput = true; }
        else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        { x = 1; targetZ = -90f; hasInput = true; }

        moveInput = hasInput ? new Vector2(x, y) : Vector2.zero;
    }

    void FixedUpdate()
    {
        // Tracks logic
        bool isMoving = rb.linearVelocity.magnitude > 0.1f && !isTurning;
        if (leftTrail != null) leftTrail.emitting = isMoving;
        if (rightTrail != null) rightTrail.emitting = isMoving;

        // Rotation logic
        Quaternion targetRotation = Quaternion.Euler(0, 0, targetZ);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSmoothness * Time.fixedDeltaTime);

        float angleDiff = Quaternion.Angle(transform.rotation, targetRotation);
        isTurning = angleDiff > 0.1f;

        // Velocity logic
        if (moveInput != Vector2.zero && !isTurning)
            rb.linearVelocity = moveInput * moveSpeed;
        else
            rb.linearVelocity = Vector2.zero;
    }

    void Shoot()
    {
        if (bulletPrefab != null && firePoint != null)
        {
            Instantiate(bulletPrefab, firePoint.position, transform.rotation);
            currentAmmo--;
            UpdateAmmoUI();
        }
        if (bulletPrefab != null && firePoint != null)
        {
            Instantiate(bulletPrefab, firePoint.position, transform.rotation);
            currentAmmo--;

            // PUSH to Global Manager
            if (GlobalGameManager.Instance != null)
            {
                GlobalGameManager.Instance.currentAmmoCount = currentAmmo;
            }

            UpdateAmmoUI();
        }
    }

    public void TakeDamage(float amount)
    {
        currentHP = Mathf.Clamp(currentHP - amount, 0, maxHP);
        UpdateHPUI();

        if (currentHP <= 0)
        {
            Die();
        }
    }

    void UpdateHPUI()
    {
        float hpPercent = Mathf.Clamp01(currentHP / maxHP);

        // Update the floating bar (if exists)
        if (hpFillImage != null)
        {
            hpFillImage.fillAmount = hpPercent;
            hpFillImage.color = Color.Lerp(criticalColor, healthyColor, hpPercent);
        }

        // Update the HUD bar (if exists)
        if (hpFillImage1 != null)
        {
            hpFillImage1.fillAmount = hpPercent;
            hpFillImage1.color = Color.Lerp(criticalColor, healthyColor, hpPercent);
        }
    }

    void UpdateAmmoUI()
    {
        if (ammoTextDisplay != null)
            ammoTextDisplay.text = "Ammo: " + currentAmmo.ToString();
    }

    void Die()
    {
        // Tell the manager to pan camera and respawn us
        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.OnPlayerDeath();
        }

        Destroy(gameObject);
    }
}
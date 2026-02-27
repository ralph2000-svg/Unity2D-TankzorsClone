using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class StationaryTurret : MonoBehaviour
{
    [Header("Settings")]
    public bool canRotate = true;
    public string[] targetTags = { "Player", "Enemy" }; // Add "Enemy" to attack other tanks!

    [Header("Stats")]
    public float maxHP = 80f;
    public float currentHP;

    [Header("Combat")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireRate = 1.2f;
    public float detectionRange = 10f;
    public LayerMask detectionLayers;
    private float nextFireTime;

    [Header("Movement (Rotation Only)")]
    public float rotationSmoothness = 900f;
    private float targetZ;

    [Header("HP Bar UI")]
    public Image hpFillImage;
    public Canvas healthCanvas;
    public Vector3 hpBarOffset = new Vector3(0, 1.2f, 0);
    public Color healthyColor = Color.green;
    public Color criticalColor = Color.red;

    private Transform currentTarget;

    void Start()
    {
        currentHP = maxHP;
        UpdateHPBarFill();
        targetZ = transform.eulerAngles.z;
    }

    void Update()
    {
        // 1. Find the best target (closest one we can actually see)
        FindNearestTarget();

        if (currentTarget == null) return;

        // 2. Check if the current target is still in range and visible
        float distanceToTarget = Vector2.Distance(transform.position, currentTarget.position);

        if (distanceToTarget <= detectionRange && CanSeeTarget(currentTarget))
        {
            if (canRotate)
            {
                DetermineTargetDirection();
                Quaternion targetRot = Quaternion.Euler(0, 0, targetZ);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSmoothness * Time.deltaTime);
            }

            if (Time.time >= nextFireTime && IsTargetInFiringLane())
            {
                Shoot();
            }
        }
        else
        {
            currentTarget = null; // Lost them
        }
    }

    void FindNearestTarget()
    {
        float closestDistance = detectionRange;
        Transform bestTarget = null;

        // Find all potential targets in a circle around the turret
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, detectionRange);

        foreach (var col in colliders)
        {
            // Check if the collider tag is in our target list
            bool isValidTag = false;
            foreach (string t in targetTags)
            {
                if (col.CompareTag(t)) { isValidTag = true; break; }
            }

            if (isValidTag)
            {
                float dist = Vector2.Distance(transform.position, col.transform.position);
                if (dist < closestDistance)
                {
                    // Only pick them if we have Line of Sight
                    if (CanSeeTarget(col.transform))
                    {
                        closestDistance = dist;
                        bestTarget = col.transform;
                    }
                }
            }
        }

        currentTarget = bestTarget;
    }

    bool IsTargetInFiringLane()
    {
        if (currentTarget == null) return false;

        if (canRotate)
        {
            return Quaternion.Angle(transform.rotation, Quaternion.Euler(0, 0, targetZ)) < 5f;
        }

        Vector2 dirToTarget = (currentTarget.position - transform.position).normalized;
        float angleToTarget = Vector2.Angle(transform.up, dirToTarget);
        return angleToTarget < 10f;
    }

    bool CanSeeTarget(Transform target)
    {
        Vector2 directionToTarget = (target.position - transform.position).normalized;

        // We ignore the turret's own collider for the raycast
        RaycastHit2D hit = Physics2D.Raycast(transform.position, directionToTarget, detectionRange, detectionLayers);

        if (hit.collider != null)
        {
            // If the ray hits the target we are looking at
            if (hit.transform == target)
            {
                return true;
            }
        }
        return false;
    }

    void DetermineTargetDirection()
    {
        if (currentTarget == null) return;

        Vector2 direction = currentTarget.position - transform.position;
        if (Mathf.Abs(direction.y) < 0.5f)
        {
            targetZ = (direction.x > 0) ? -90f : 90f;
        }
        else if (Mathf.Abs(direction.x) < 0.5f)
        {
            targetZ = (direction.y > 0) ? 0f : 180f;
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

    void Shoot()
    {
        if (bulletPrefab != null && firePoint != null)
        {
            Instantiate(bulletPrefab, firePoint.position, transform.rotation);
            nextFireTime = Time.time + fireRate;
        }
    }

    public void TakeDamage(float amount)
    {
        currentHP -= amount;
        UpdateHPBarFill();
        if (currentHP <= 0) Die();
    }

    void UpdateHPBarFill()
    {
        if (hpFillImage != null)
        {
            float hpPercent = Mathf.Clamp01(currentHP / maxHP);
            hpFillImage.fillAmount = hpPercent;
            hpFillImage.color = Color.Lerp(criticalColor, healthyColor, hpPercent);
        }
    }

    void Die() { Destroy(gameObject); }

    // Visualizes the detection range in the Editor
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
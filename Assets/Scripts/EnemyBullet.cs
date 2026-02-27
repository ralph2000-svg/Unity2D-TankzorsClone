using UnityEngine;
using UnityEngine.Tilemaps;

public class EnemyBullet : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 12f;
    public float damage = 10f;       // 1. Customized damage
    public float maxRange = 15f;     // 3. Customized range limit

    [Header("Wall Interaction")]
    public WallData brickWallData;

    private Vector3 startPosition;

    void Start()
    {
        // Store where the bullet was born to calculate distance
        startPosition = transform.position;
    }

    void Update()
    {
        // Move the bullet forward
        transform.Translate(Vector2.up * speed * Time.deltaTime);

        // 3. Optimize: Destroy bullet if it exceeds its range
        if (Vector3.Distance(startPosition, transform.position) > maxRange)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 2. Fix: Find the exact point of impact (even on the side of a wall)
        // We use ClosestPoint to see exactly where the bullet touched the collider
        Vector3 impactPoint = collision.ClosestPoint(transform.position);

        // Check for Tanks/Turrets using your customized damage variable
        if (collision.CompareTag("Player"))
        {
            collision.GetComponent<ClassicTank>().TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (collision.CompareTag("Ally"))
        {
            collision.GetComponent<TankzorsAllied>().TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (collision.CompareTag("TurretAllied"))
        {
            collision.GetComponent<StationaryTurret>().TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // Tilemap Logic
        Tilemap tilemap = collision.GetComponent<Tilemap>();
        if (tilemap == null) tilemap = collision.GetComponentInParent<Tilemap>();

        if (tilemap != null)
        {
            // We nudge the impact point slightly forward (0.1f) into the tile 
            // to ensure WorldToCell doesn't get stuck on the very edge of a grid line
            Vector3 nudgePoint = impactPoint + (transform.up * 0.1f);
            Vector3Int cellPos = tilemap.WorldToCell(nudgePoint);
            TileBase hitTile = tilemap.GetTile(cellPos);

            if (hitTile != null)
            {
                HandleDamage(tilemap, cellPos, hitTile);
                Destroy(gameObject);
            }
        }
    }

    void HandleDamage(Tilemap map, Vector3Int pos, TileBase hitTile)
    {
        if (brickWallData == null) return;

        for (int i = 0; i < brickWallData.stages.Length; i++)
        {
            if (brickWallData.stages[i] == hitTile)
            {
                // If there's a next stage of destruction
                if (i + 1 < brickWallData.stages.Length)
                {
                    map.SetTile(pos, brickWallData.stages[i + 1]);
                }
                else
                {
                    // Wall is totally destroyed
                    map.SetTile(pos, null);
                }

                // Force the Tilemap collider to update so tanks can drive through the hole
                CompositeCollider2D composite = map.GetComponent<CompositeCollider2D>();
                if (composite != null) composite.GenerateGeometry();

                return;
            }
        }
    }
}
using UnityEngine;
using UnityEngine.Tilemaps;

public class Bullet : MonoBehaviour
{
    public float speed = 12f;
    [HideInInspector] public string ownerTag;
    public WallData brickWallData; // Drag your WallData asset here in the Inspector

    void Update()
    {
        // Move the bullet forward
        transform.Translate(Vector2.up * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Tilemap tilemap = collision.GetComponent<Tilemap>();
        if (tilemap == null) tilemap = collision.GetComponentInParent<Tilemap>();


        if (collision.CompareTag("Enemy"))

        {

            collision.GetComponent<TankzorsEnemy>().TakeDamage(10f);

            Destroy(gameObject); // Bullet disappears

        }
        if (collision.CompareTag("Enemy1"))

        {

            collision.GetComponent<StationaryTurret>().TakeDamage(10f);

            Destroy(gameObject); // Bullet disappears

        }


        if (tilemap != null)
        {
            // FIX: Look 0.5 units ahead of the bullet's current position
            // This 'reaches' into the tile even if the bullet just touched the edge
            Vector3 impactPoint = transform.position + (transform.up * 0.5f);

            Vector3Int cellPos = tilemap.WorldToCell(impactPoint);
            TileBase hitTile = tilemap.GetTile(cellPos);

            if (hitTile != null)
            {
                HandleDamage(tilemap, cellPos, hitTile);
                Destroy(gameObject); // Only destroy if we actually hit a tile
            }
            else
            {
                // If we hit the collider but no tile was found (edge case), 
                // still destroy bullet so it doesn't hang there
                Destroy(gameObject);
            }
        }
    }
    void HandleDamage(Tilemap map, Vector3Int pos, TileBase hitTile)
    {
        // Loop through the 4 stages in your WallData
        for (int i = 0; i < brickWallData.stages.Length; i++)
        {
            if (brickWallData.stages[i] == hitTile)
            {
                // If there's a NEXT stage (e.g., stage 1 -> 2)
                if (i + 1 < brickWallData.stages.Length)
                {
                    map.SetTile(pos, brickWallData.stages[i + 1]);
                }
                else
                {
                    // It was the last stage (stage 4), so remove it!
                    map.SetTile(pos, null);
                    // This is where you would spawn an explosion effect
                }
                return; // Exit once we find a match
            }
            if (i + 1 < brickWallData.stages.Length)
            {
                map.SetTile(pos, brickWallData.stages[i + 1]);
            }
            else
            {
                map.SetTile(pos, null);

                // FORCE COLLIDER UPDATE (Add this line)
                // This tells the Composite Collider to recalculate its shape immediately
                map.GetComponent<CompositeCollider2D>().GenerateGeometry();
            }
        }
    }
}
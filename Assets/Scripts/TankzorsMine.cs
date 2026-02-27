using UnityEngine;

public class TankzorsMine : MonoBehaviour
{
    public enum TargetType { PlayerOnly, EnemyOnly, Everyone }

    [Header("Mine Settings")]
    public TargetType whoDoesItHit = TargetType.Everyone;
    public float damage = 50f;
    public GameObject explosionEffect; // Drag an explosion prefab here

    [Header("Visuals (Optional)")]
    public bool isHidden = false; // If true, mine only appears when close

    private void OnTriggerEnter2D(Collider2D collision)
    {
        bool hitPlayer = collision.CompareTag("Player");
        bool hitEnemy = collision.CompareTag("Enemy");

        // Logic to check if the mine should explode based on who it touched
        if (whoDoesItHit == TargetType.PlayerOnly && hitPlayer)
        {
            Explode(collision.gameObject, "Player");
        }
        else if (whoDoesItHit == TargetType.EnemyOnly && hitEnemy)
        {
            Explode(collision.gameObject, "Enemy");
        }
        else if (whoDoesItHit == TargetType.Everyone && (hitPlayer || hitEnemy))
        {
            string type = hitPlayer ? "Player" : "Enemy";
            Explode(collision.gameObject, type);
        }
    }

    void Explode(GameObject victim, string type)
    {
        // Deal Damage
        if (type == "Player")
        {
            victim.GetComponent<ClassicTank>().TakeDamage(damage);
        }
        else if (type == "Enemy")
        {
            // Works for both TankzorsEnemy and StationaryTurret if they share a TakeDamage method
            victim.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }

        // Visuals and Cleanup
        if (explosionEffect != null)
        {
            Instantiate(explosionEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
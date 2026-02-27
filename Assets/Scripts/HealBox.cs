using UnityEngine;

public class HealBox : MonoBehaviour
{
    [Header("Settings")]
    public float healAmount = 50f;
    public GameObject pickUpEffect; // Optional: Explosion or spark prefab

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Check if the object that touched the box has a health system
        // This works for both Player (ClassicTank) and Enemy (TankzorsEnemy)

        // 1. Check for Player
        if (collision.CompareTag("Player"))
        {
            ClassicTank player = collision.GetComponent<ClassicTank>();
            if (player != null && player.currentHP < player.maxHP)
            {
                ApplyHeal(player.gameObject, "Player");
            }
        }
        // 2. Check for Enemy (If you want enemies to be able to heal too!)
        else if (collision.CompareTag("Enemy"))
        {
            TankzorsEnemy enemy = collision.GetComponent<TankzorsEnemy>();
            if (enemy != null && enemy.currentHP < enemy.maxHP)
            {
                ApplyHeal(enemy.gameObject, "Enemy");
            }
        }
    }

    void ApplyHeal(GameObject recipient, string type)
    {
        if (type == "Player")
        {
            recipient.GetComponent<ClassicTank>().currentHP = Mathf.Min(
                recipient.GetComponent<ClassicTank>().currentHP + healAmount,
                recipient.GetComponent<ClassicTank>().maxHP
            );
            // Manually trigger the UI updates
            recipient.SendMessage("UpdateHPUI");
            recipient.SendMessage("UpdateHPBarFill");
        }
        else if (type == "Enemy")
        {
            TankzorsEnemy e = recipient.GetComponent<TankzorsEnemy>();
            e.currentHP = Mathf.Min(e.currentHP + healAmount, e.maxHP);
            // Manually trigger the Enemy UI update
            recipient.SendMessage("UpdateHPBarFill");
        }

        // Play effect and destroy the box
        if (pickUpEffect != null) Instantiate(pickUpEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
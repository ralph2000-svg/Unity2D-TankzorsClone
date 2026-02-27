using UnityEngine;

public class GlobalGameManager : MonoBehaviour
{
    public static GlobalGameManager Instance;

    [Header("Global Player Stats")]
    public int retries = 3;
    public float playerMaxHP = 100f;
    public int currentAmmoCount = 20;
    public int maxAmmo = 30;

    [Header("Upgrades")]
    public int engineLevel = 1;
    public int armorLevel = 1;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Keeps stats between levels
        }
        else
        {
            Destroy(gameObject);
        }
    }
   
    public bool SpendRetry()
    {
        if (retries > 0)
        {
            retries--;
            return true;
        }
        return false;
    }
}
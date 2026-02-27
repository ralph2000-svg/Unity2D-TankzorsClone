using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

public class RespawnManager : MonoBehaviour
{
    public static RespawnManager Instance;

    [Header("Prefabs")]
    public GameObject playerPrefab;
    public GameObject alliedAiPrefab;

    [Header("Spawn Points")]
    public Transform playerSpawnPoint;
    public Transform alliedSpawnPoint;

    [Header("Ally Reinforcement Settings")]
    public int startAlliedCount = 1;      // How many spawn when game starts
    public int maxLevelAllies = 5;        // Total reinforcements allowed for the level
    private int alliesRemaining;          // Internal counter for reinforcements

    [Header("Camera")]
    public CinemachineCamera vCam;
    public float cameraMoveSpeed = 5f;

    private GameObject currentPlayer;
    private bool isMovingCamera = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        // Set the level stock from our max setting
        alliesRemaining = maxLevelAllies;

        SpawnPlayer();

        // Spawn the starting fleet of allies
        for (int i = 0; i < startAlliedCount; i++)
        {
            SpawnInitialAllies();
        }
    }

    public void SpawnPlayer()
    {
        isMovingCamera = false;
        currentPlayer = Instantiate(playerPrefab, playerSpawnPoint.position, playerSpawnPoint.rotation);

        if (vCam != null)
        {
            vCam.Follow = currentPlayer.transform;
            vCam.ForceCameraPosition(playerSpawnPoint.position, playerSpawnPoint.rotation);
        }

        ClassicTank tankScript = currentPlayer.GetComponent<ClassicTank>();
        if (tankScript != null && GlobalGameManager.Instance != null)
        {
            tankScript.maxHP = GlobalGameManager.Instance.playerMaxHP;
            tankScript.currentHP = GlobalGameManager.Instance.playerMaxHP;
            tankScript.currentAmmo = GlobalGameManager.Instance.currentAmmoCount;
            tankScript.TakeDamage(0);
        }
    }

    public void OnPlayerDeath()
    {
        StartCoroutine(HandleDeathSequence());
    }

    IEnumerator HandleDeathSequence()
    {
        yield return new WaitForSeconds(1.5f);
        if (vCam != null) vCam.Follow = null;
        isMovingCamera = true;
        yield return new WaitForSeconds(2.0f);

        if (GlobalGameManager.Instance != null && GlobalGameManager.Instance.SpendRetry())
        {
            SpawnPlayer();
        }
        else
        {
            Debug.Log("GAME OVER");
        }
    }

    public void SpawnInitialAllies()
    {
        if (alliedAiPrefab != null && alliedSpawnPoint != null)
        {
            Instantiate(alliedAiPrefab, alliedSpawnPoint.position, alliedSpawnPoint.rotation);
        }
    }

    // Called by the Ally script when it dies
    public void OnAllyDeath()
    {
        if (alliesRemaining > 0)
        {
            alliesRemaining--;
            StartCoroutine(AllyRespawnTimer());
        }
        else
        {
            Debug.Log("No more Allied reinforcements left for this level!");
        }
    }

    IEnumerator AllyRespawnTimer()
    {
        yield return new WaitForSeconds(5.0f);

        if (alliedAiPrefab != null && alliedSpawnPoint != null)
        {
            Instantiate(alliedAiPrefab, alliedSpawnPoint.position, alliedSpawnPoint.rotation);
            Debug.Log("Allied Reinforcements Spawned! Remaining Stock: " + alliesRemaining);
        }
    }

    // FIXED: Update was inside the Coroutine, moved it back to the class level
    void Update()
    {
        if (isMovingCamera && vCam != null)
        {
            Vector3 targetPos = new Vector3(playerSpawnPoint.position.x, playerSpawnPoint.position.y, vCam.transform.position.z);
            vCam.transform.position = Vector3.Lerp(vCam.transform.position, targetPos, cameraMoveSpeed * Time.deltaTime);
        }
    }
}
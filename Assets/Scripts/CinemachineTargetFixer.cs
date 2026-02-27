using UnityEngine;
using Unity.Cinemachine;

public class CinemachineTargetFixer : MonoBehaviour
{
    private CinemachineCamera vCam;

    void Start()
    {
        vCam = GetComponent<CinemachineCamera>();
    }

    void Update()
    {
        // If the camera has no target, hunt for the Player tag
        if (vCam.Follow == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                vCam.Follow = player.transform;
            }
        }
    }
}
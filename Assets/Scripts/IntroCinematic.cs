using UnityEngine;
using Cinemachine;

public class IntroCinematic : MonoBehaviour
{
    public CinemachineVirtualCamera cinematicCam;
    public PlayerController player;

    // TIMELINE SIGNAL BURAYI ÇAĞIRACAK
    public void EndIntro()
    {
        cinematicCam.Priority = 0;
        if (player != null)
            player.canControl = true;
    }
}

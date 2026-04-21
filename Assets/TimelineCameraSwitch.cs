using UnityEngine;
using UnityEngine.Playables;
using Cinemachine;

public class TimelineCameraSwitch : MonoBehaviour
{
    public PlayableDirector director;
    public CinemachineVirtualCamera cinematicCamera;
    public Camera mainCamera;

    void Start()
    {
        // Başlangıç durumu
        mainCamera.enabled = true;
        cinematicCamera.enabled = true;

        director.stopped += OnTimelineStopped;
    }

    void OnTimelineStopped(PlayableDirector d)
    {
        // Cinematic bitti → fallback player kamerası
        cinematicCamera.enabled = false;
    }
}

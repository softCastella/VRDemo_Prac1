using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class RespawnOnFall : MonoBehaviour
{
    [SerializeField]
    [Tooltip("비워 두면 시작 시 위치·회전을 스폰 지점으로 사용합니다.")]
    Transform m_SpawnPoint;

    Pose m_SpawnPose;
    Rigidbody m_Rigidbody;
    XRGrabInteractable m_GrabInteractable;

    void Awake()
    {
        m_Rigidbody = GetComponent<Rigidbody>();
        m_GrabInteractable = GetComponent<XRGrabInteractable>();
    }

    void Start()
    {
        if (m_SpawnPoint != null)
            m_SpawnPose = new Pose(m_SpawnPoint.position, m_SpawnPoint.rotation);
        else
            m_SpawnPose = new Pose(transform.position, transform.rotation);
    }

    void Update()
    {
        if (transform.position.y >= 0f)
            return;

        Respawn();
    }

    void Respawn()
    {
        ReleaseIfGrabbed();

        transform.SetPositionAndRotation(m_SpawnPose.position, m_SpawnPose.rotation);

        if (m_Rigidbody == null)
            return;

        m_Rigidbody.linearVelocity = Vector3.zero;
        m_Rigidbody.angularVelocity = Vector3.zero;
        StartCoroutine(ResetRigidbodyRoutine());
    }

    void ReleaseIfGrabbed()
    {
        if (m_GrabInteractable == null || !m_GrabInteractable.isSelected)
            return;

        var manager = m_GrabInteractable.interactionManager;
        if (manager == null)
            return;

        var interactors = new List<IXRSelectInteractor>();
        foreach (var interactor in m_GrabInteractable.interactorsSelecting)
            interactors.Add(interactor);

        foreach (var interactor in interactors)
            manager.SelectExit(interactor, m_GrabInteractable);
    }

    IEnumerator ResetRigidbodyRoutine()
    {
        m_Rigidbody.isKinematic = true;
        yield return new WaitForFixedUpdate();
        m_Rigidbody.isKinematic = false;
    }
}

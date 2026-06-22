using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class CubeGrabHandLogger : MonoBehaviour
{
    XRBaseInteractor[] m_Interactors;
    bool m_IsSubscribed;
    readonly Dictionary<int, InteractableCubeInfo> m_DeferredHoverExits = new();

    void Awake()
    {
        CacheInteractors();
    }

    void OnEnable()
    {
        Subscribe();
    }

    void Start()
    {
        CacheInteractors();
        Subscribe();
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void CacheInteractors()
    {
        m_Interactors = GetComponentsInChildren<XRBaseInteractor>(true);
        if (m_Interactors.Length == 0)
            Debug.LogWarning("[CubeGrabHandLogger] 이 컨트롤러에서 XR Interactor를 찾지 못했습니다.", this);
    }

    void Subscribe()
    {
        if (m_IsSubscribed)
            return;

        if (m_Interactors == null || m_Interactors.Length == 0)
            CacheInteractors();

        foreach (var interactor in m_Interactors)
        {
            if (interactor == null)
                continue;

            interactor.hoverEntered.AddListener(OnHoverEntered);
            interactor.hoverExited.AddListener(OnHoverExited);
            interactor.selectEntered.AddListener(OnSelectEntered);
            interactor.selectExited.AddListener(OnSelectExited);
        }

        m_IsSubscribed = true;
    }

    void Unsubscribe()
    {
        if (!m_IsSubscribed || m_Interactors == null)
            return;

        foreach (var interactor in m_Interactors)
        {
            if (interactor == null)
                continue;

            interactor.hoverEntered.RemoveListener(OnHoverEntered);
            interactor.hoverExited.RemoveListener(OnHoverExited);
            interactor.selectEntered.RemoveListener(OnSelectEntered);
            interactor.selectExited.RemoveListener(OnSelectExited);
        }

        m_IsSubscribed = false;
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (args.interactorObject is Object interactorObject)
            m_DeferredHoverExits.Remove(interactorObject.GetInstanceID());

        if (!TryGetCubeInfo(args.interactableObject, out var cubeInfo))
            return;

        LogCubeAction(cubeInfo, "닿았");
    }

    void OnHoverExited(HoverExitEventArgs args)
    {
        if (!TryGetCubeInfo(args.interactableObject, out var cubeInfo))
            return;

        if (args.interactorObject is XRBaseInteractor interactor &&
            interactor.IsSelecting(args.interactableObject as IXRSelectInteractable))
        {
            m_DeferredHoverExits[interactor.GetInstanceID()] = cubeInfo;
            return;
        }

        LogCubeAction(cubeInfo, "벗어났");
    }

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (!TryGetCubeInfo(args.interactableObject, out var cubeInfo))
            return;

        LogCubeAction(cubeInfo, "잡았");
    }

    void OnSelectExited(SelectExitEventArgs args)
    {
        if (!TryGetCubeInfo(args.interactableObject, out var cubeInfo))
            return;

        LogCubeAction(cubeInfo, "놓았");

        if (args.interactorObject is Object interactorObject &&
            m_DeferredHoverExits.TryGetValue(interactorObject.GetInstanceID(), out var deferredCube) &&
            deferredCube == cubeInfo)
        {
            m_DeferredHoverExits.Remove(interactorObject.GetInstanceID());
            LogCubeAction(cubeInfo, "벗어났");
        }
    }

    void LogCubeAction(InteractableCubeInfo cubeInfo, string verb)
    {
        Debug.Log($"[CubeGrabHandLogger] {GetHandLabel()}으로 {cubeInfo.ColorLabel} 큐브에 {verb}습니다", this);
    }

    static bool TryGetCubeInfo(IXRInteractable interactable, out InteractableCubeInfo cubeInfo)
    {
        cubeInfo = null;

        if (interactable is not Component component)
            return false;

        cubeInfo = component.GetComponent<InteractableCubeInfo>();
        return cubeInfo != null;
    }

    string GetHandLabel()
    {
        if (gameObject.name.Contains("Right"))
            return "오른손";

        if (gameObject.name.Contains("Left"))
            return "왼손";

        return "알 수 없는 손";
    }
}

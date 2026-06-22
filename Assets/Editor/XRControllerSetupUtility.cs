using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

public static class XRControllerSetupUtility
{
    public const string DefaultInputActionsGuid = "c348712bda248c246b8c49b3db54643f";
    public const string DefaultXROriginPrefabPath = "Assets/Prefabs/XR Origin (VR).prefab";

    public static bool TrySetupTrackedPoseDriver(
        GameObject controller,
        InputActionAsset inputActions,
        string actionMapName,
        out string errorMessage)
    {
        errorMessage = string.Empty;

        if (controller == null)
        {
            errorMessage = "컨트롤러 오브젝트가 없습니다.";
            return false;
        }

        if (inputActions == null)
        {
            errorMessage = "Input Actions 에셋이 없습니다.";
            return false;
        }

        var assetPath = AssetDatabase.GetAssetPath(inputActions);
        var actionMap = inputActions.FindActionMap(actionMapName);
        if (actionMap == null)
        {
            errorMessage = $"'{actionMapName}' Action Map을 찾을 수 없습니다.";
            return false;
        }

        var positionReference = FindActionReference(assetPath, actionMap, "Position");
        var rotationReference = FindActionReference(assetPath, actionMap, "Rotation");
        var trackingStateReference = FindActionReference(assetPath, actionMap, "Tracking State");

        if (positionReference == null || rotationReference == null || trackingStateReference == null)
        {
            errorMessage = "Position / Rotation / Tracking State Action Reference를 찾을 수 없습니다.";
            return false;
        }

        var driver = controller.GetComponent<TrackedPoseDriver>();
        if (driver == null)
            driver = Undo.AddComponent<TrackedPoseDriver>(controller);
        else
            Undo.RecordObject(driver, $"Setup {controller.name} Tracked Pose Driver");

        driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        driver.ignoreTrackingState = false;
        driver.positionInput = new InputActionProperty(positionReference);
        driver.rotationInput = new InputActionProperty(rotationReference);
        driver.trackingStateInput = new InputActionProperty(trackingStateReference);

        EditorUtility.SetDirty(driver);
        return true;
    }

    public static bool TrySetupIndexTriggerDetector(
        GameObject controller,
        InputActionAsset inputActions,
        string actionMapName,
        out string errorMessage)
    {
        errorMessage = string.Empty;

        if (controller == null)
        {
            errorMessage = "컨트롤러 오브젝트가 없습니다.";
            return false;
        }

        if (inputActions == null)
        {
            errorMessage = "Input Actions 에셋이 없습니다.";
            return false;
        }

        var assetPath = AssetDatabase.GetAssetPath(inputActions);
        var deviceMap = inputActions.FindActionMap(actionMapName);
        var interactionMapName = GetInteractionMapName(actionMapName);
        var interactionMap = inputActions.FindActionMap(interactionMapName);

        if (deviceMap == null)
        {
            errorMessage = $"'{actionMapName}' Action Map을 찾을 수 없습니다.";
            return false;
        }

        if (interactionMap == null)
        {
            errorMessage = $"'{interactionMapName}' Action Map을 찾을 수 없습니다.";
            return false;
        }

        var activateReference = FindActionReference(assetPath, interactionMap, "Activate");
        var activateValueReference = FindActionReference(assetPath, interactionMap, "Activate Value");
        var selectReference = FindActionReference(assetPath, interactionMap, "Select");
        var selectValueReference = FindActionReference(assetPath, interactionMap, "Select Value");
        var thumbstickReference = FindActionReference(assetPath, deviceMap, "Thumbstick");

        if (activateReference == null || activateValueReference == null)
        {
            errorMessage = "Activate / Activate Value Action Reference를 찾을 수 없습니다.";
            return false;
        }

        if (selectReference == null || selectValueReference == null)
        {
            errorMessage = "Select / Select Value Action Reference를 찾을 수 없습니다.";
            return false;
        }

        if (thumbstickReference == null)
        {
            errorMessage = "Thumbstick Action Reference를 찾을 수 없습니다.";
            return false;
        }

        var detector = controller.GetComponent<IndexTriggerDetector>();
        if (detector == null)
            detector = Undo.AddComponent<IndexTriggerDetector>(controller);
        else
            Undo.RecordObject(detector, $"Setup {controller.name} Index Trigger Detector");

        var hand = actionMapName.Contains("Right")
            ? IndexTriggerDetector.ControllerHand.Right
            : IndexTriggerDetector.ControllerHand.Left;

        var serializedObject = new SerializedObject(detector);
        serializedObject.FindProperty("m_Hand").enumValueIndex = (int)hand;
        serializedObject.FindProperty("m_ActivateAction").objectReferenceValue = activateReference;
        serializedObject.FindProperty("m_ActivateValueAction").objectReferenceValue = activateValueReference;
        serializedObject.FindProperty("m_SelectAction").objectReferenceValue = selectReference;
        serializedObject.FindProperty("m_SelectValueAction").objectReferenceValue = selectValueReference;
        serializedObject.FindProperty("m_ThumbstickAction").objectReferenceValue = thumbstickReference;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(detector);
        return true;
    }

    public static InputActionAsset LoadDefaultInputActionAsset()
    {
        var path = AssetDatabase.GUIDToAssetPath(DefaultInputActionsGuid);
        return string.IsNullOrEmpty(path)
            ? null
            : AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
    }

    public static GameObject FindChildByName(Transform root, string objectName)
    {
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
        {
            if (transform.name == objectName)
                return transform.gameObject;
        }

        return null;
    }

    public static InputActionReference FindActionReference(string assetPath, InputActionMap actionMap, string actionName)
    {
        var action = actionMap.FindAction(actionName);
        if (action == null)
            return null;

        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<InputActionReference>()
            .Where(reference => !reference.hideFlags.HasFlag(HideFlags.HideInHierarchy))
            .FirstOrDefault(reference => reference.action != null && reference.action.id == action.id);
    }

    static string GetInteractionMapName(string deviceMapName)
    {
        return deviceMapName switch
        {
            "XRI Left" => "XRI Left Interaction",
            "XRI Right" => "XRI Right Interaction",
            _ => deviceMapName,
        };
    }
}

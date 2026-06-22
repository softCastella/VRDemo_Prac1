using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PoseDriverSetupWindow : EditorWindow
{
    bool m_SetupLeft = true;
    bool m_SetupRight = true;
    bool m_SetupControllerInput = true;
    InputActionAsset m_InputActionAsset;
    GameObject m_XROriginPrefab;
    string m_StatusMessage = string.Empty;
    MessageType m_StatusType = MessageType.Info;

    [MenuItem("Tools/Pose Driver Setup")]
    static void OpenWindow()
    {
        var window = GetWindow<PoseDriverSetupWindow>("Pose Driver Setup");
        window.minSize = new Vector2(380f, 300f);
        window.Show();
    }

    void OnEnable()
    {
        if (m_InputActionAsset == null)
            m_InputActionAsset = XRControllerSetupUtility.LoadDefaultInputActionAsset();

        if (m_XROriginPrefab == null)
            m_XROriginPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XRControllerSetupUtility.DefaultXROriginPrefabPath);
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("XR Controller 자동 설정", EditorStyles.boldLabel);
        EditorGUILayout.Space(4f);

        EditorGUILayout.HelpBox(
            "현재 씬 또는 XR Origin 프리팹의 Left / Right Controller에 " +
            "Tracked Pose Driver와 컨트롤러 입력 감지(인덱스 트리거, Grip)를 설정합니다.",
            MessageType.None);

        EditorGUILayout.Space(4f);
        m_SetupLeft = EditorGUILayout.ToggleLeft("Left Controller (XRI Left)", m_SetupLeft);
        m_SetupRight = EditorGUILayout.ToggleLeft("Right Controller (XRI Right)", m_SetupRight);
        m_SetupControllerInput = EditorGUILayout.ToggleLeft("컨트롤러 입력 감지 (Trigger / Grip / X,Y / Thumbstick)", m_SetupControllerInput);
        m_InputActionAsset = (InputActionAsset)EditorGUILayout.ObjectField(
            "Input Actions", m_InputActionAsset, typeof(InputActionAsset), false);
        m_XROriginPrefab = (GameObject)EditorGUILayout.ObjectField(
            "XR Origin Prefab", m_XROriginPrefab, typeof(GameObject), false);

        EditorGUILayout.Space(8f);

        using (new EditorGUI.DisabledScope(!m_SetupLeft && !m_SetupRight && !m_SetupControllerInput))
        {
            if (GUILayout.Button("현재 씬에 적용", GUILayout.Height(28f)))
                ApplyToActiveScene();

            if (GUILayout.Button("XR Origin 프리팹에 적용", GUILayout.Height(28f)))
                ApplyToXROriginPrefab();
        }

        if (!string.IsNullOrEmpty(m_StatusMessage))
            EditorGUILayout.HelpBox(m_StatusMessage, m_StatusType);
    }

    void ApplyToActiveScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            SetStatus("유효한 씬이 열려 있지 않습니다.", MessageType.Error);
            return;
        }

        ApplyToRootObjects(scene.GetRootGameObjects(), scene.name, markSceneDirty: true);
    }

    void ApplyToXROriginPrefab()
    {
        if (m_XROriginPrefab == null)
        {
            SetStatus("XR Origin 프리팹이 지정되지 않았습니다.", MessageType.Error);
            return;
        }

        var prefabPath = AssetDatabase.GetAssetPath(m_XROriginPrefab);
        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            ApplyToRootObjects(new[] { prefabRoot }, prefabRoot.name, markSceneDirty: false);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    void ApplyToRootObjects(GameObject[] roots, string targetName, bool markSceneDirty)
    {
        var inputActions = m_InputActionAsset != null ? m_InputActionAsset : XRControllerSetupUtility.LoadDefaultInputActionAsset();
        if (inputActions == null)
        {
            SetStatus("XRI Default Input Actions 에셋을 찾을 수 없습니다.", MessageType.Error);
            return;
        }

        var successes = new List<string>();
        var failures = new List<string>();
        GameObject lastController = null;

        foreach (var root in roots)
        {
            if (m_SetupLeft)
            {
                TryApplyController(root.transform, "Left Controller", "XRI Left", inputActions, successes, failures, ref lastController);
                if (m_SetupControllerInput)
                    TryApplyControllerInput(root.transform, "Left Controller", "XRI Left", inputActions, successes, failures, ref lastController);
            }

            if (m_SetupRight)
            {
                TryApplyController(root.transform, "Right Controller", "XRI Right", inputActions, successes, failures, ref lastController);
                if (m_SetupControllerInput)
                    TryApplyControllerInput(root.transform, "Right Controller", "XRI Right", inputActions, successes, failures, ref lastController);
            }
        }

        if (markSceneDirty)
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        if (lastController != null)
        {
            Selection.activeGameObject = lastController;
            EditorGUIUtility.PingObject(lastController);
        }

        if (successes.Count == 0)
        {
            SetStatus(string.Join("\n", failures), MessageType.Error);
            return;
        }

        var message = new StringBuilder();
        message.AppendLine($"'{targetName}' 설정 완료: {string.Join(", ", successes)}");

        if (failures.Count > 0)
            message.AppendLine(string.Join("\n", failures));

        SetStatus(
            message.ToString().TrimEnd(),
            failures.Count > 0 ? MessageType.Warning : MessageType.Info);
    }

    void TryApplyController(
        Transform root,
        string controllerName,
        string actionMapName,
        InputActionAsset inputActions,
        List<string> successes,
        List<string> failures,
        ref GameObject lastController)
    {
        var controller = XRControllerSetupUtility.FindChildByName(root, controllerName);
        if (XRControllerSetupUtility.TrySetupTrackedPoseDriver(controller, inputActions, actionMapName, out var errorMessage))
        {
            successes.Add($"{controllerName} TPD");
            lastController = controller;
        }
        else
        {
            failures.Add($"{controllerName} TPD: {errorMessage}");
        }
    }

    void TryApplyControllerInput(
        Transform root,
        string controllerName,
        string actionMapName,
        InputActionAsset inputActions,
        List<string> successes,
        List<string> failures,
        ref GameObject lastController)
    {
        var controller = XRControllerSetupUtility.FindChildByName(root, controllerName);
        if (XRControllerSetupUtility.TrySetupIndexTriggerDetector(controller, inputActions, actionMapName, out var errorMessage))
        {
            successes.Add($"{controllerName} Input Detector");
            lastController = controller;
        }
        else
        {
            failures.Add($"{controllerName} Input Detector: {errorMessage}");
        }
    }

    void SetStatus(string message, MessageType type)
    {
        m_StatusMessage = message;
        m_StatusType = type;
        Repaint();

        if (type == MessageType.Error)
            Debug.LogError(message);
        else if (type == MessageType.Warning)
            Debug.LogWarning(message);
        else
            Debug.Log(message);
    }
}

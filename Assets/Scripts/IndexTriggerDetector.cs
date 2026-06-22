using UnityEngine;
using UnityEngine.InputSystem;

public class IndexTriggerDetector : MonoBehaviour
{
    public enum ControllerHand
    {
        Auto = 0,
        Left = 1,
        Right = 2,
    }

    [SerializeField, Range(0.1f, 1f)]
    [Tooltip("마지막으로 출력한 썸스틱 값 대비 x 또는 y 변화량이 이 값 이상일 때만 로그합니다.")]
    float m_StickLogDeltaThreshold = 0.25f;

    [SerializeField]
    ControllerHand m_Hand = ControllerHand.Auto;

    [SerializeField]
    InputActionReference m_ActivateAction;

    [SerializeField]
    InputActionReference m_ActivateValueAction;

    [SerializeField]
    InputActionReference m_SelectAction;

    [SerializeField]
    InputActionReference m_SelectValueAction;

    [SerializeField]
    InputActionReference m_ThumbstickAction;

    InputAction m_XButtonAction;
    InputAction m_YButtonAction;
    Vector2 m_LastLoggedStick;

    string HandLabel => m_Hand switch
    {
        ControllerHand.Left => "왼손",
        ControllerHand.Right => "오른손",
        _ => gameObject.name.Contains("Left") ? "왼손"
            : gameObject.name.Contains("Right") ? "오른손"
            : "알 수 없음",
    };

    bool IsRightHand => m_Hand == ControllerHand.Right
        || (m_Hand == ControllerHand.Auto && gameObject.name.Contains("Right"));

    string XButtonLabel => IsRightHand ? "A" : "X";
    string YButtonLabel => IsRightHand ? "B" : "Y";

    void Awake()
    {
        EnsureFaceButtonActions();
    }

    void OnEnable()
    {
        if (m_ActivateAction != null)
        {
            m_ActivateAction.action.performed += OnTriggerPressed;
            m_ActivateAction.action.canceled += OnTriggerReleased;
        }

        if (m_SelectAction != null)
        {
            m_SelectAction.action.performed += OnGripPressed;
            m_SelectAction.action.canceled += OnGripReleased;
        }

        if (m_ThumbstickAction != null)
        {
            m_ThumbstickAction.action.performed += OnThumbstickChanged;
            m_ThumbstickAction.action.canceled += OnThumbstickReleased;
        }

        EnsureFaceButtonActions();
        m_XButtonAction.performed += OnXButtonPressed;
        m_XButtonAction.canceled += OnXButtonReleased;
        m_YButtonAction.performed += OnYButtonPressed;
        m_YButtonAction.canceled += OnYButtonReleased;
        m_XButtonAction.Enable();
        m_YButtonAction.Enable();
    }

    void OnDisable()
    {
        if (m_ActivateAction != null)
        {
            m_ActivateAction.action.performed -= OnTriggerPressed;
            m_ActivateAction.action.canceled -= OnTriggerReleased;
        }

        if (m_SelectAction != null)
        {
            m_SelectAction.action.performed -= OnGripPressed;
            m_SelectAction.action.canceled -= OnGripReleased;
        }

        if (m_ThumbstickAction != null)
        {
            m_ThumbstickAction.action.performed -= OnThumbstickChanged;
            m_ThumbstickAction.action.canceled -= OnThumbstickReleased;
        }

        if (m_XButtonAction != null)
        {
            m_XButtonAction.performed -= OnXButtonPressed;
            m_XButtonAction.canceled -= OnXButtonReleased;
            m_XButtonAction.Disable();
        }

        if (m_YButtonAction != null)
        {
            m_YButtonAction.performed -= OnYButtonPressed;
            m_YButtonAction.canceled -= OnYButtonReleased;
            m_YButtonAction.Disable();
        }
    }

    void EnsureFaceButtonActions()
    {
        if (m_XButtonAction != null && m_YButtonAction != null)
            return;

        var handTag = IsRightHand ? "RightHand" : "LeftHand";

        m_XButtonAction = new InputAction($"{XButtonLabel} Button", type: InputActionType.Button);
        m_XButtonAction.AddBinding($"<XRController>{{{handTag}}}/primaryButton");

        m_YButtonAction = new InputAction($"{YButtonLabel} Button", type: InputActionType.Button);
        m_YButtonAction.AddBinding($"<XRController>{{{handTag}}}/secondaryButton");
    }

    void OnTriggerPressed(InputAction.CallbackContext context)
    {
        var value = ReadActionValue(m_ActivateValueAction);
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - 인덱스 트리거 눌림 (value: {value:F2})", this);
    }

    void OnTriggerReleased(InputAction.CallbackContext context)
    {
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - 인덱스 트리거 뗌", this);
    }

    void OnGripPressed(InputAction.CallbackContext context)
    {
        var value = ReadActionValue(m_SelectValueAction);
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - Grip 버튼 눌림 (value: {value:F2})", this);
    }

    void OnGripReleased(InputAction.CallbackContext context)
    {
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - Grip 버튼 뗌", this);
    }

    void OnXButtonPressed(InputAction.CallbackContext context)
    {
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - {XButtonLabel} 버튼 눌림", this);
    }

    void OnXButtonReleased(InputAction.CallbackContext context)
    {
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - {XButtonLabel} 버튼 뗌", this);
    }

    void OnYButtonPressed(InputAction.CallbackContext context)
    {
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - {YButtonLabel} 버튼 눌림", this);
    }

    void OnYButtonReleased(InputAction.CallbackContext context)
    {
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - {YButtonLabel} 버튼 뗌", this);
    }

    void OnThumbstickChanged(InputAction.CallbackContext context)
    {
        var value = context.ReadValue<Vector2>();
        if (!HasSignificantStickDelta(value))
            return;

        m_LastLoggedStick = value;
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - 썸스틱 (x: {value.x:F2}, y: {value.y:F2})", this);
    }

    void OnThumbstickReleased(InputAction.CallbackContext context)
    {
        if (!HasSignificantStickDelta(Vector2.zero))
            return;

        m_LastLoggedStick = Vector2.zero;
        Debug.Log($"[IndexTriggerDetector] {HandLabel} - 썸스틱 (x: 0.00, y: 0.00)", this);
    }

    bool HasSignificantStickDelta(Vector2 value)
    {
        var delta = value - m_LastLoggedStick;
        return Mathf.Abs(delta.x) >= m_StickLogDeltaThreshold
            || Mathf.Abs(delta.y) >= m_StickLogDeltaThreshold;
    }

    static float ReadActionValue(InputActionReference actionReference)
    {
        return actionReference != null
            ? actionReference.action.ReadValue<float>()
            : 0f;
    }
}

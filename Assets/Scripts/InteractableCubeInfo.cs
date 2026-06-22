using UnityEngine;

public enum InteractableCubeColor
{
    Red,
    Blue,
}

public class InteractableCubeInfo : MonoBehaviour
{
    [SerializeField]
    InteractableCubeColor m_Color;

    public string ColorLabel => m_Color switch
    {
        InteractableCubeColor.Red => "빨강",
        InteractableCubeColor.Blue => "파랑",
        _ => "알 수 없는 색",
    };
}

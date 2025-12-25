using UnityEngine;
using UnityEngine.InputSystem;

//자기 Action Map만 읽도록 만드는 스크립트(프리팹에 들어감)
public class PlayerInputScript : MonoBehaviour
{
    private PlayerInput playerInput;

    private InputAction UpAction;
    private InputAction LeftAction;
    private InputAction DownAction;
    private InputAction RightAction;
    private InputAction JumpAction;

    public bool Up { get; private set; }
    public bool Left { get; private set; }
    public bool Down { get; private set; }
    public bool Right { get; private set; }
    public bool Jump { get; private set; }

    void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
    }

    public void SetActionMap(string actionMapName)
    {
        playerInput.SwitchCurrentActionMap(actionMapName);

        var map = playerInput.currentActionMap;

        UpAction = map.FindAction("Up");
        LeftAction = map.FindAction("Left");
        DownAction = map.FindAction("Down");
        RightAction = map.FindAction("Right");
        JumpAction = map.FindAction("Jump");

        // 방향
        UpAction.performed += _ => Up = true;
        UpAction.canceled += _ => Up = false;

        LeftAction.performed += _ => Left = true;
        LeftAction.canceled += _ => Left = false;

        DownAction.performed += _ => Down = true;
        DownAction.canceled += _ => Down = false;

        RightAction.performed += _ => Right = true;
        RightAction.canceled += _ => Right = false;

        // 점프
        JumpAction.performed += _ => Jump = true;
        JumpAction.canceled += _ => Jump = false;
    }
}

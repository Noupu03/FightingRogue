using UnityEngine;
using UnityEngine.InputSystem;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [SerializeField] private PlayerInput playerInput;

    private InputActionMap actionMap;

    void Awake()
    {
        actionMap = playerInput.actions.FindActionMap("P1");
    }

    void OnEnable()
    {
        foreach (var action in actionMap)
        {
            action.performed += OnAnyActionPerformed;
        }
    }

    void OnDisable()
    {
        foreach (var action in actionMap)
        {
            action.performed -= OnAnyActionPerformed;
        }
    }

    private void OnAnyActionPerformed(InputAction.CallbackContext ctx)
    {
        Debug.Log($"´­¸²: {ctx.action.name}");
    }
}

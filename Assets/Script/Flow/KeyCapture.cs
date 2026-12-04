using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// 키 설정 화면에서 다음에 눌리는 키를 받는다.
public class KeyCapture : MonoBehaviour
{
    // 받는 동안에는 ESC 와 방향키가 메뉴를 움직이지 않아야 한다.
    public static bool Active { get; private set; }

    private Coroutine routine;

    // done 에는 눌린 키의 경로가, 취소하면 null 이 온다.
    public void Begin(Action<string> done)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Wait(done));
    }

    private IEnumerator Wait(Action<string> done)
    {
        Active = true;
        SetNavigation(false);

        // 이 화면을 연 Enter 가 그대로 지정되지 않게 한 프레임 넘긴다.
        yield return null;

        string result = null;
        bool finished = false;
        while (!finished)
        {
            yield return null;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) continue;

            if (keyboard.escapeKey.wasPressedThisFrame) break;

            foreach (KeyControl key in keyboard.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame) continue;
                // Enter 는 메뉴 조작에 쓴다.
                if (key == keyboard.enterKey || key == keyboard.numpadEnterKey) continue;

                result = "<Keyboard>/" + key.name;
                finished = true;
                break;
            }
        }

        done(result);

        // 누른 키가 같은 프레임에 메뉴를 움직이지 않게 다음 프레임에 푼다.
        yield return null;
        Release();
    }

    private void OnDisable()
    {
        if (routine != null) Release();
    }

    private void Release()
    {
        routine = null;
        Active = false;
        SetNavigation(true);
    }

    private static void SetNavigation(bool enabled)
    {
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = enabled;
    }
}

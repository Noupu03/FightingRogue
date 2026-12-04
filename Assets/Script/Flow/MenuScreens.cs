using UnityEngine;

// 첫 화면에서 들어가는 설정·키 설정·조작법. 타이틀과 일시정지 메뉴가 같이 쓴다.
public class MenuScreens
{
    private readonly MenuPage home;
    private readonly MenuPage settings;
    private readonly MenuPage keys;
    private readonly MenuPage controls;

    public MenuPage Current { get; private set; }

    public MenuScreens(Transform canvas, MenuPage home)
    {
        this.home = home;
        settings = CommonPages.Settings(canvas, () => Open(keys), () => Open(home));
        keys = KeyBindPage.Create(canvas, () => Open(settings));
        controls = CommonPages.Controls(canvas, () => Open(home));
    }

    public void OpenSettings() => Open(settings);
    public void OpenControls() => Open(controls);
    public void OpenHome() => Open(home);

    public void Open(MenuPage page)
    {
        Current?.Hide();
        Current = page;
        Current.Show();
    }

    public void Close()
    {
        Current?.Hide();
        Current = null;
    }

    // ESC: 한 단계 위로. 첫 화면이면 false.
    public bool Back()
    {
        if (Current == home) return false;
        Open(Current == keys ? settings : home);
        return true;
    }
}

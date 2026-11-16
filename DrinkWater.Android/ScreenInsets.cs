using Android.Views;

namespace DrinkWater.Android;

public static class ScreenInsets
{
    public static void Apply(View root)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            root.SetOnApplyWindowInsetsListener(new InsetsListener());
            root.RequestApplyInsets();
        }
        else root.SetFitsSystemWindows(true);
    }

    private sealed class InsetsListener : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View view, WindowInsets insets)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(35))
            {
                var bars = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
                var keyboard = insets.GetInsets(WindowInsets.Type.Ime());
                view.SetPadding(bars.Left, bars.Top, bars.Right, Math.Max(bars.Bottom, keyboard.Bottom));
            }
            return insets;
        }
    }
}

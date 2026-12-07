using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using OpenShiina.App;
using OpenShiina.Game;

namespace Tyranor.OpenShiina.Host;

public sealed class TyranorShiinaRioApp : global::Avalonia.Application
{
    public static ContentControl RootHost { get; } = new();

    public override void Initialize()
    {
        Styles.Add(PlayerTheme.Fluent());
        PlayerTheme.Apply(this, AppTheme.Shiina);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            // GameView 按安全区调整触控栏和帧率浮层，游戏画面可延伸到屏幕边缘。
            TopLevel.SetAutoSafeAreaPadding(RootHost, false);
            singleView.MainView = RootHost;
        }
        base.OnFrameworkInitializationCompleted();
    }
}

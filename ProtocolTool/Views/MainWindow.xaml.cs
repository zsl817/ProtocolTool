using System;
using System.Windows;
using ProtocolTool.Framework;
using ProtocolTool.ViewModels.Shell;

namespace ProtocolTool.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        // 1. XAML 加载本身也可能失败，单独兜底
        try
        {
            InitializeComponent();
        }
        catch (Exception ex)
        {
            ShowStartupError("界面初始化失败", ex);
            return;
        }

        // 2. 业务启动逻辑统一兜底
        try
        {
            // 扫描并注册所有模块（自动发现）
            ModuleRegistry.ScanAndRegister();

            // 创建主 ViewModel 并设为窗口数据上下文
            var vm = new MainViewModel();
            DataContext = vm;

            // 默认选中第一个模块
            vm.SelectDefaultModule();
        }
        catch (Exception ex)
        {
            ShowStartupError("启动初始化失败", ex);
        }
    }

    /// <summary>统一显示启动异常，避免窗口直接崩掉。</summary>
    private static void ShowStartupError(string title, Exception ex)
    {
        var msg =
            $"【{title}】\n\n" +
            $"{ex.Message}\n\n" +
            $"类型：{ex.GetType().FullName}\n" +
            $"位置：{ex.StackTrace}";

        MessageBox.Show(
            msg,
            "ProtocolTool 启动错误",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
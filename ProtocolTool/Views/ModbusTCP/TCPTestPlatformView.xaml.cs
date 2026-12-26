using ProtocolTool.Framework;
using ProtocolTool.Mvvm;
using ProtocolTool.ViewModels.ModbusRTUCase;
using ProtocolTool.ViewModels.ModbusTCPCase;
using ProtocolTool.Views.Modules;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ProtocolTool.Views.ModbusTCP
{
    /// <summary>
    /// 模块 5：Modbus协议
    /// </summary>
    [ToolModule("Modbus协议", 5)]
    public class RTUTestPlatformModule : IToolModule
    {
        public string Title => "ModbusTCP测试";
        public string Icon => "🔢";
        public string Description => "针对ModbusTCP协议进行连接测试";
        public ObservableObject ViewModel => _vm ??= new TCPTestPlatformViewModel();
        private TCPTestPlatformViewModel? _vm;
        public UserControl CreateView() => new TCPTestPlatformView();
    }
    /// <summary>
    /// TCPTestPlatformView.xaml 的交互逻辑
    /// </summary>
    public partial class TCPTestPlatformView : UserControl
    {
        public TCPTestPlatformView()
        {
            InitializeComponent();  
            // 新增：拿到 DataContext 里的 ViewModel，订阅日志集合变化，自动滚到底
            DataContextChanged += (s, e) =>
            {
                if (DataContext is RTUTestPlatformViewModel vm)
                {
                    vm.Logs.CollectionChanged += (sender, args) =>
                        Dispatcher.BeginInvoke(new Action(() => scrollLogs.ScrollToEnd()));
                }
            };
        }
    }
}

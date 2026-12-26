using ProtocolTool.Framework;
using ProtocolTool.Mvvm;
using ProtocolTool.ViewModels.ModbusRTUCase;
using ProtocolTool.ViewModels.Modules;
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

namespace ProtocolTool.Views.ModbusRTU
{
    /// <summary>
    /// 模块 6：ModbusRTU多路温湿度采集案例
    /// </summary>
    [ToolModule("Modbus协议", 5)]
    public class HumitureCollectModule : IToolModule
    {
        public string Title => "ModbusRTU多路温湿度采集";
        public string Icon => "🔢";
        public string Description => "针对ModbusRTU协议开发多路温湿度采集";
        public ObservableObject ViewModel => _vm ??= new HumitureCollectViewModel();
        private HumitureCollectViewModel? _vm;
        public UserControl CreateView() => new HumitureCollectView();
    }
    /// <summary>
    /// HumitureCollectView.xaml 的交互逻辑
    /// </summary>
    public partial class HumitureCollectView : UserControl
    {
        public HumitureCollectView()
        {
            InitializeComponent();
            // 新增：拿到 DataContext 里的 ViewModel，订阅日志集合变化，自动滚到底
            DataContextChanged += (s, e) =>
            {
                if (DataContext is HumitureCollectViewModel vm)
                {
                    vm.Logs.CollectionChanged += (sender, args) =>
                        Dispatcher.BeginInvoke(new Action(() => scrollLogs.ScrollToEnd()));
                }
            };
        }
    }
}

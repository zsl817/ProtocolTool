using ProtocolTool.Framework;
using ProtocolTool.Mvvm;
using ProtocolTool.ViewModels.ModbusTCPCase;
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
    public class S7MBTcpToolModule : IToolModule
    {
        public string Title => "ModbusTCP与西门子PLC通信";
        public string Icon => "🔢";
        public string Description => "针对ModbusTCP实现西门子PLC通信";
        public ObservableObject ViewModel => _vm ??= new S7MBTcpToolViewModel();
        private S7MBTcpToolViewModel? _vm;
        public UserControl CreateView() => new S7MBTcpToolView();
    }
    /// <summary>
    /// S7MBTcpToolView.xaml 的交互逻辑
    /// </summary>
    public partial class S7MBTcpToolView : UserControl
    {
        public S7MBTcpToolView()
        {
            InitializeComponent();
        }
    }
}

# ProtocolTool｜上位机通用 Modbus 调试工具

基于 C# WPF + .NET 8 开发的模块化工控上位测试平台，用于 Modbus 设备调试、传感器采集、西门子 PLC 通信验证与协议辅助分析。

## 项目简介

本项目是一套一体化 Modbus 调试上位软件，采用模块化页面架构，将串口 Modbus RTU、以太网 Modbus TCP、PLC 通信、报文辅助工具整合在同一个程序内。
项目目标：解决工控调试过程中，需要多个不同调试软件来回切换的痛点，支持传感器数据采集、寄存器 / 线圈读写、PLC 数据交互、报文解析校验，同时作为 WPF 上位开发实践，练习 MVVM 思想、串口 / 网络异步通信、多设备轮询、数据类型转换。

## 核心功能

1. **Modbus RTU 通用测试**
串口通信，支持波特率、校验位、大小端配置；支持线圈、离散输入、保持寄存器、输入寄存器读写，报文日志输出，用于各类 Modbus 串口设备调试。
<img width="1662" height="1131" alt="image" src="https://github.com/user-attachments/assets/0f537c81-2b7e-4aab-905b-a56bde23d7b7" />
3. **Modbus RTU 多路温湿度采集**
多传感器自动轮询页面，定时读取温湿度数据并展示，带运行日志，适配温湿度变送器这类现场采集设备(以下是设备实况图片，以及编写的轮询页面)。
<img width="1662" height="1131" alt="image" src="https://github.com/user-attachments/assets/84a3380f-8f07-4d03-a824-125ab366fb76" />
<img width="1812" height="1607" alt="image" src="https://github.com/user-attachments/assets/059b9885-0f2a-4c02-bd96-d20ebe825993" />
4. **Modbus TCP 通用测试**
以太网协议调试，IP + 端口配置，支持 Modbus TCP 标准读写，方便网口设备快速验证通信。
<img width="1662" height="1131" alt="image" src="https://github.com/user-attachments/assets/e3a2058a-2c1e-45e6-8eb5-436f8984a073" />
6. **Modbus TCP 与西门子 PLC 通信专用页面**
针对西门子 PLC Modbus TCP 交互封装，支持布尔点位、整型、浮点数、字符串的读取与批量写入，快速验证 PLC 和上位机的数据交互逻辑。
<img width="1662" height="1131" alt="image" src="https://github.com/user-attachments/assets/47ddbfcb-384f-4b87-baed-34b8baa0ad0a" />
<img width="2298" height="1308" alt="image" src="https://github.com/user-attachments/assets/9e5d5134-e71f-4f1e-ade4-440bab401eb7" />
8. **协议辅助工具集（调试工具箱）**
   - 位运算与反转：字节取反、位序反转、大小端转换，排查点位报文
   - 线圈展开 / 打包：Modbus 线圈报文可视化展开、0/1 序列反向打包成报文
   - 进制转换：十 / 十六 / 二 / 八进制互转
   - 文本编码互转：UTF-8 文本 ↔ 十六进制、二进制

## 技术栈 & 工程亮点

- **语言 & 框架：C#、WPF、.NET 8**
- **通信：SerialPort 串口异步通信、Socket 网络通信，Modbus RTU / TCP 协议自主解析**
- **架构：模块化导航设计，页面解耦，新增设备 / 协议页面只需要新增视图，便于扩展**
- **并发处理：异步轮询采集，避免 UI 卡死，使用 CancellationToken 控制轮询启停**
- **数据处理：浮点数大小端转换、高低字节拼接、线圈位解析、字符串编码转换**
- **UI：WPF 布局、数据绑定，分离界面和业务逻辑，实践 MVVM 思路**

## 适用场景

- 工业 Modbus 传感器调试（温湿度、压力等）
- 西门子 PLC Modbus TCP 通信测试
- 开发上位机前期验证通信逻辑、报文排错
- 协议开发、报文解析、点位校验辅助工具

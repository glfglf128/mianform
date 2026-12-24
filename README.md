# mianform / ISITnetTool

中控网络配置工具。根目录 `MainForm.cs` 为原版生产代码（保留不改）；
`ISITnetTool.Modern/` 为现代化界面重构版：暗色 + 橙色左侧菜单，
协议层（Protocol.cs）与网络层（UdpDeviceClient.cs）已从 UI 分离。

## 现代化版功能

- 设备搜索：UDP 8015 广播 `AA BB CC DD` 0x00 / ISITsearch，8014 接收 0x80 回复并解析
- 添加 IP 单播搜索、双击设备读取参数（0x01）、导出 CSV
- 录播命令 0xB0、操作日志
- 参数配置页为新版分组界面；写参数需接入原 AppParam 结构体定义后启用，避免误写现场设备

## 编译

需要 .NET SDK（Windows）：

```bat
dotnet build ISITnetTool.Modern -c Release
```

产物：`ISITnetTool.Modern/bin/Release/net48/ISITnetTool.exe`（.NET Framework 4.8，Win7 SP1 / Win10 可运行）。
GitHub Actions 每次 push 自动编译并上传 exe artifact。


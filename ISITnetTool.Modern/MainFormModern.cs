using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net;
using System.Windows.Forms;

namespace ISITnetTool.Modern
{
    public sealed class MainFormModern : Form
    {
        static readonly Color Bg = Color.FromArgb(18, 20, 26);
        static readonly Color Sidebar = Color.FromArgb(24, 27, 36);
        static readonly Color Card = Color.FromArgb(31, 35, 47);
        static readonly Color Card2 = Color.FromArgb(38, 43, 57);
        static readonly Color TextMain = Color.FromArgb(238, 240, 245);
        static readonly Color TextSub = Color.FromArgb(154, 162, 178);
        static readonly Color Orange = Color.FromArgb(255, 122, 26);
        static readonly Color Green = Color.FromArgb(46, 204, 143);
        static readonly Color Line = Color.FromArgb(52, 58, 74);

        readonly UdpDeviceClient _udp = new UdpDeviceClient();
        readonly Dictionary<string, DeviceInfo> _devices = new Dictionary<string, DeviceInfo>();
        Panel _content;
        Label _title, _subtitle, _status, _count;
        ListView _list;
        TextBox _search, _log;
        readonly Dictionary<string, Panel> _pages = new Dictionary<string, Panel>();
        readonly Dictionary<string, Button> _nav = new Dictionary<string, Button>();
        DeviceInfo _selected;

        public MainFormModern()
        {
            Text = "ISITnetTool · 中控网络配置";
            Width = 1280; Height = 800;
            MinimumSize = new Size(1080, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            BuildLayout();
            LoadSampleDevices();
            ShowPage("devices");
            _udp.PacketReceived += OnPacket;
            _udp.Error += msg => BeginInvoke((Action)(() => Log("UDP 错误：" + msg)));
            try { _udp.Start(); Log("已监听 UDP 8014，广播端口 8015"); }
            catch (Exception ex) { Log("UDP 8014 启动失败：" + ex.Message); }
            FormClosing += (s, e) => _udp.Dispose();
        }

        void BuildLayout()
        {
            var side = new Panel { Dock = DockStyle.Left, Width = 228, BackColor = Sidebar };
            Controls.Add(side);

            var logo = new Label {
                Text = "ISITnetTool", ForeColor = TextMain,
                Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold),
                Location = new Point(22, 22), AutoSize = true
            };
            side.Controls.Add(logo);
            side.Controls.Add(new Label {
                Text = "中控网络配置工具", ForeColor = TextSub,
                Location = new Point(24, 58), AutoSize = true
            });
            var accent = new Panel { BackColor = Orange, Location = new Point(24, 88), Size = new Size(42, 3) };
            side.Controls.Add(accent);

            string[,] items = {
                { "devices", "01   设备搜索" }, { "config", "02   参数配置" },
                { "record", "03   录播控制" }, { "batch", "04   批量工具" },
                { "logs", "05   操作日志" }
            };
            int y = 118;
            for (int i = 0; i < items.GetLength(0); i++)
            {
                string key = items[i, 0];
                var b = new Button {
                    Text = items[i, 1], Tag = key, FlatStyle = FlatStyle.Flat,
                    ForeColor = TextSub, BackColor = Sidebar, TextAlign = ContentAlignment.MiddleLeft,
                    Location = new Point(14, y), Size = new Size(200, 46),
                    Font = new Font("Microsoft YaHei UI", 10.5f), Cursor = Cursors.Hand
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (s, e) => ShowPage(key);
                side.Controls.Add(b);
                _nav[key] = b;
                y += 54;
            }

            var sideCard = new Panel { BackColor = Card, Location = new Point(16, 470), Size = new Size(196, 118) };
            side.Controls.Add(sideCard);
            sideCard.Controls.Add(new Label { Text = "网络状态", ForeColor = TextSub, Location = new Point(16, 14), AutoSize = true });
            _count = new Label { Text = "0 台设备", ForeColor = TextMain, Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold), Location = new Point(16, 40), AutoSize = true };
            sideCard.Controls.Add(_count);
            sideCard.Controls.Add(new Label { Text = "●  UDP 8014 监听中", ForeColor = Green, Location = new Point(16, 78), AutoSize = true });

            side.Controls.Add(new Label {
                Text = "Modern UI · v2.0\n兼容原 AA BB CC DD 协议",
                ForeColor = TextSub, Location = new Point(22, 716), AutoSize = true
            });

            var main = new Panel { Dock = DockStyle.Fill, BackColor = Bg, Padding = new Padding(28, 24, 28, 24) };
            Controls.Add(main);
            main.BringToFront();

            _title = new Label { ForeColor = TextMain, Font = new Font("Microsoft YaHei UI", 20f, FontStyle.Bold), Location = new Point(28, 22), AutoSize = true };
            _subtitle = new Label { ForeColor = TextSub, Location = new Point(30, 62), AutoSize = true };
            _status = new Label { Text = "就绪", ForeColor = Green, Location = new Point(900, 34), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            main.Controls.Add(_title); main.Controls.Add(_subtitle); main.Controls.Add(_status);

            _content = new Panel { Location = new Point(28, 96), Size = new Size(980, 640), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, BackColor = Bg };
            main.Controls.Add(_content);

            BuildDevicesPage();
            BuildConfigPage();
            BuildRecordPage();
            BuildBatchPage();
            BuildLogsPage();
        }

        Panel NewPage(string key)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Bg, Visible = false };
            _content.Controls.Add(p);
            _pages[key] = p;
            return p;
        }

        Button Btn(string text, int x, int y, int w, bool primary)
        {
            var b = new Button {
                Text = text, Location = new Point(x, y), Size = new Size(w, 40),
                FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                BackColor = primary ? Orange : Card2,
                ForeColor = primary ? Color.White : TextMain,
                Font = new Font("Microsoft YaHei UI", 10f, primary ? FontStyle.Bold : FontStyle.Regular)
            };
            b.FlatAppearance.BorderColor = primary ? Orange : Line;
            return b;
        }

        TextBox Input(int x, int y, int w, string hint)
        {
            var t = new TextBox {
                Location = new Point(x, y), Size = new Size(w, 36),
                BackColor = Card, ForeColor = TextMain, BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 10f)
            };
            if (!string.IsNullOrEmpty(hint)) t.Text = hint;
            return t;
        }

        Label Lab(string text, int x, int y, bool bold)
        {
            return new Label {
                Text = text, Location = new Point(x, y), AutoSize = true,
                ForeColor = bold ? TextMain : TextSub,
                Font = new Font("Microsoft YaHei UI", bold ? 11f : 9.5f, bold ? FontStyle.Bold : FontStyle.Regular)
            };
        }

        Panel CardPanel(int x, int y, int w, int h)
        {
            return new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Card };
        }

        void BuildDevicesPage()
        {
            var p = NewPage("devices");
            var bar = CardPanel(0, 0, 980, 76); bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            p.Controls.Add(bar);
            _search = Input(18, 20, 300, ""); _search.Text = "";
            bar.Controls.Add(_search);
            bar.Controls.Add(Lab("搜索设备名 / IP / MAC", 18, 2, false));
            var btnSearch = Btn("搜索设备", 336, 18, 128, true);
            btnSearch.Click += (s, e) => SearchDevices();
            bar.Controls.Add(btnSearch);
            var btnAdd = Btn("添加 IP", 476, 18, 104, false);
            btnAdd.Click += (s, e) => AddByIp();
            bar.Controls.Add(btnAdd);
            var btnRead = Btn("读取参数", 592, 18, 118, false);
            btnRead.Click += (s, e) => ReadParams();
            bar.Controls.Add(btnRead);
            var btnExport = Btn("导出 CSV", 722, 18, 112, false);
            btnExport.Click += (s, e) => ExportCsv();
            bar.Controls.Add(btnExport);

            _list = new ListView {
                Location = new Point(0, 92), Size = new Size(980, 500),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                View = View.Details, FullRowSelect = true, GridLines = false,
                BackColor = Card, ForeColor = TextMain, BorderStyle = BorderStyle.None,
                Font = new Font("Microsoft YaHei UI", 10f), HeaderStyle = ColumnHeaderStyle.Nonclickable
            };
            _list.Columns.Add("状态", 76);
            _list.Columns.Add("设备名称", 180);
            _list.Columns.Add("IP 地址", 150);
            _list.Columns.Add("MAC", 190);
            _list.Columns.Add("硬件类型", 150);
            _list.Columns.Add("固件版本", 130);
            _list.Columns.Add("MQTT 服务器", 150);
            _list.DoubleClick += (s, e) => ReadParams();
            _list.SelectedIndexChanged += (s, e) =>
            {
                if (_list.SelectedItems.Count > 0)
                    _selected = _list.SelectedItems[0].Tag as DeviceInfo;
            };
            p.Controls.Add(_list);
            p.Controls.Add(Lab("双击设备自动读取参数 · 示例数据仅用于界面预览，点击“搜索设备”获取真实设备", 2, 606, false));
        }

        void BuildConfigPage()
        {
            var p = NewPage("config");
            string[] groups = { "网络参数", "MQTT / DNS / NTP", "控制联动", "串口与信号源" };
            string[][] fields = {
                new[] { "设备名称", "IP 地址", "子网掩码", "网关", "MAC 地址" },
                new[] { "MQTT 服务器", "组织机构", "设备 ID", "用户名", "密码" },
                new[] { "强电延时(秒)", "弱电锁时(秒)", "设备音量", "麦克风音量", "默认信号源" },
                new[] { "投影1 波特率", "投影2 波特率", "扩展1 波特率", "扩展2 波特率", "IC卡模式" }
            };
            for (int g = 0; g < 4; g++)
            {
                int x = (g % 2) * 498, y = (g / 2) * 272;
                var card = CardPanel(x, y, 482, 256);
                p.Controls.Add(card);
                card.Controls.Add(Lab(groups[g], 20, 16, true));
                var dot = new Panel { BackColor = Orange, Location = new Point(20, 44), Size = new Size(34, 3) };
                card.Controls.Add(dot);
                for (int i = 0; i < fields[g].Length; i++)
                {
                    card.Controls.Add(Lab(fields[g][i], 20, 62 + i * 38, false));
                    card.Controls.Add(Input(150, 56 + i * 38, 300, ""));
                }
            }
            var save = Btn("写参数到设备", 0, 560, 168, true);
            save.Click += (s, e) => MessageBox.Show("写参数需接入原 AppParam 结构体定义后启用。\n当前版本已完成界面与协议层分离，避免误写现场设备。", "ISITnetTool");
            p.Controls.Add(save);
            p.Controls.Add(Btn("导入 .gcs", 184, 560, 128, false));
            p.Controls.Add(Btn("导出 .gcs", 328, 560, 128, false));
            p.Controls.Add(Lab("写参数前建议自动备份并显示差异（规划中）", 480, 570, false));
        }

        void BuildRecordPage()
        {
            var p = NewPage("record");
            string[] cmds = { "测试开始录制", "暂停录制", "停止录制", "开始直播", "停止直播", "读取录播参数" };
            string[] data = { "TestRecordStat", "TestRecordPaus", "TestRecordStop", "StartLive", "StopLive", "ReadRecord" };
            for (int i = 0; i < cmds.Length; i++)
            {
                int x = (i % 3) * 330, y = (i / 3) * 150;
                var card = CardPanel(x, y, 314, 132);
                p.Controls.Add(card);
                card.Controls.Add(Lab(cmds[i], 20, 18, true));
                card.Controls.Add(Lab("命令 0xB0 · " + data[i], 20, 48, false));
                string cmd = data[i], label = cmds[i];
                var b = Btn("发送", 20, 78, 110, i == 0);
                b.Click += (s, e) => SendRecord(cmd, label);
                card.Controls.Add(b);
            }
            p.Controls.Add(Lab("录播命令沿用原协议 0xB0，发送前请先在设备搜索页选中设备。", 2, 330, false));
        }

        void BuildBatchPage()
        {
            var p = NewPage("batch");
            var card = CardPanel(0, 0, 980, 300);
            p.Controls.Add(card);
            card.Controls.Add(Lab("批量工具", 22, 20, true));
            card.Controls.Add(Lab("勾选设备后批量下发，逐台记录成功 / 失败 / 超时。", 22, 52, false));
            string[] ops = { "批量开机", "批量关机", "批量重启", "批量读参数", "导入设备清单", "导出设备清单" };
            for (int i = 0; i < ops.Length; i++)
            {
                var b = Btn(ops[i], 22 + (i % 3) * 220, 96 + (i / 3) * 64, 196, i == 0);
                string op = ops[i];
                b.Click += (s, e) => Log(op + "：已记录，等待接入批量执行器");
                card.Controls.Add(b);
            }
            p.Controls.Add(Lab("建议流程：搜索 → 勾选/按楼栋筛选 → 差异确认 → 下发 → 日志落盘。", 2, 326, false));
        }

        void BuildLogsPage()
        {
            var p = NewPage("logs");
            _log = new TextBox {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Location = new Point(0, 0), Size = new Size(980, 560),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                BackColor = Card, ForeColor = TextMain, BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 10f)
            };
            p.Controls.Add(_log);
            var clear = Btn("清空日志", 0, 576, 128, false);
            clear.Click += (s, e) => _log.Clear();
            p.Controls.Add(clear);
        }

        void ShowPage(string key)
        {
            foreach (var kv in _pages) kv.Value.Visible = kv.Key == key;
            foreach (var kv in _nav)
            {
                bool active = kv.Key == key;
                kv.Value.BackColor = active ? Card2 : Sidebar;
                kv.Value.ForeColor = active ? Orange : TextSub;
                kv.Value.Font = new Font("Microsoft YaHei UI", 10.5f, active ? FontStyle.Bold : FontStyle.Regular);
            }
            if (key == "devices") { _title.Text = "设备搜索"; _subtitle.Text = "广播发现局域网中控 · UDP 8015 / 8014"; }
            else if (key == "config") { _title.Text = "参数配置"; _subtitle.Text = "网络、MQTT、控制联动与串口参数分组管理"; }
            else if (key == "record") { _title.Text = "录播控制"; _subtitle.Text = "录制、直播与录播参数命令"; }
            else if (key == "batch") { _title.Text = "批量工具"; _subtitle.Text = "多设备勾选下发与结果记录"; }
            else { _title.Text = "操作日志"; _subtitle.Text = "发送、接收与异常记录"; }
        }

        void LoadSampleDevices()
        {
            AddDevice(new DeviceInfo { Name = "1号楼-101教室", Ip = "172.100.14.101", Mac = "00:1A:2B:3C:4D:01", Hardware = "Master", Firmware = "V3.2.1", MqttServer = "172.100.1.10", NetworkState = "static" });
            AddDevice(new DeviceInfo { Name = "1号楼-102教室", Ip = "172.100.14.102", Mac = "00:1A:2B:3C:4D:02", Hardware = "Master", Firmware = "V3.2.1", MqttServer = "172.100.1.10", NetworkState = "static" });
            AddDevice(new DeviceInfo { Name = "2号楼-201教室", Ip = "172.100.15.201", Mac = "00:1A:2B:3C:4D:03", Hardware = "Master", Firmware = "V3.1.8", MqttServer = "172.100.1.10", NetworkState = "static" });
        }

        void AddDevice(DeviceInfo d)
        {
            string key = string.IsNullOrEmpty(d.Mac) ? d.Ip : d.Mac;
            _devices[key] = d;
            RefreshList();
        }

        void RefreshList()
        {
            if (_list == null) return;
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (var d in _devices.Values)
            {
                var it = new ListViewItem(new[] { "● 在线", d.Name, d.Ip, d.Mac, d.Hardware, d.Firmware, d.MqttServer });
                it.Tag = d;
                it.ForeColor = TextMain;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            _count.Text = _devices.Count + " 台设备";
        }

        void SearchDevices()
        {
            try
            {
                _devices.Clear(); RefreshList();
                byte[] frame = Protocol.Build(0x00, null, "ISITsearch");
                _udp.Broadcast(frame);
                _status.Text = "搜索中…";
                Log("广播搜索设备（0x00 / ISITsearch）");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "搜索失败"); }
        }

        void AddByIp()
        {
            string ip = _search.Text.Trim();
            IPAddress addr;
            if (!IPAddress.TryParse(ip, out addr))
            {
                MessageBox.Show("请先在搜索框输入设备 IP，例如 192.168.1.222", "添加设备");
                return;
            }
            _udp.SendTo(Protocol.Build(0x00, null, "ISITsearch"), ip);
            Log("单播添加设备：" + ip);
        }

        void ReadParams()
        {
            if (_selected == null)
            {
                MessageBox.Show("请先选中一台设备", "读取参数");
                return;
            }
            byte[] mac = Protocol.ParseMac(_selected.Mac);
            _udp.Broadcast(Protocol.Build(0x01, mac, "ReadParameters"));
            Log("读取参数：" + _selected.Name + " (" + _selected.Mac + ")");
            ShowPage("config");
        }

        void SendRecord(string command, string label)
        {
            if (_selected == null)
            {
                MessageBox.Show("请先在设备搜索页选中设备", "录播控制");
                return;
            }
            byte[] mac = Protocol.ParseMac(_selected.Mac);
            _udp.Broadcast(Protocol.Build(0xB0, mac, command.PadRight(14).Substring(0, 14)));
            Log(label + "：" + _selected.Name);
        }

        void ExportCsv()
        {
            using (var dlg = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "DeviceTab.csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var lines = new List<string> { "设备名称,IP,MAC,硬件类型,固件版本,MQTT服务器" };
                foreach (var d in _devices.Values)
                    lines.Add(string.Join(",", d.Name, d.Ip, d.Mac, d.Hardware, d.Firmware, d.MqttServer));
                System.IO.File.WriteAllLines(dlg.FileName, lines.ToArray(), System.Text.Encoding.UTF8);
                Log("导出 CSV：" + dlg.FileName);
            }
        }

        void OnPacket(byte[] data, IPEndPoint remote)
        {
            DeviceInfo d;
            if (Protocol.TryParseDevice(data, out d))
            {
                BeginInvoke((Action)(() =>
                {
                    AddDevice(d);
                    _status.Text = "已发现 " + _devices.Count + " 台";
                    Log("发现设备：" + d.Name + " " + d.Ip + " " + d.Mac);
                }));
            }
            else if (data != null && data.Length >= 5)
            {
                BeginInvoke((Action)(() => Log("收到回复 0x" + data[4].ToString("X2") + "，长度 " + data.Length + "，来自 " + remote.Address)));
            }
        }

        void Log(string msg)
        {
            if (_log == null) return;
            _log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine);
        }
    }
}

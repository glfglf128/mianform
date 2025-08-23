using System;
using System.Windows.Forms;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using tftpClient;
using System.Text;
using System.Data;
using Microsoft.VisualBasic;
using System.Runtime.InteropServices;
using StructDemo;
using System.Text.RegularExpressions;
using System.IO;
using System.Data.OleDb;
using CSV2DataTable;
using System.Globalization;
using System.Collections;
using System.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
namespace ISITnetTool
{
    public partial class MainForm: Form
    {
        UdpClient myUdpClient = new UdpClient();
        static int dev_cont = 0;
        public DataTable dt = new DataTable("DeviceTab");
        delegate void AppendStringCallback(byte[] bytes);
        AppendStringCallback appendStringCallback;
        private int port = 8014;
        private UdpClient udpClient;
        public MainForm()
        {
            InitializeComponent();
            appendStringCallback = new AppendStringCallback(UnpackString);
            DEV_listView.SmallImageList = imageList1;
            DEV_listView.FullRowSelect = true;
            DEV_listView.GridLines = true;
            DEV_listView.View = View.Details;
            toolStripStatusLabel3.Text = dev_cont.ToString();
            DataColumn onlineStatus = new DataColumn("NetworkType", Type.GetType("System.String"));
            dt.Columns.Add(onlineStatus);
            DataColumn deviceID = new DataColumn("DeviceName", Type.GetType("System.String"));
            dt.Columns.Add(deviceID);
            DataColumn 硬件类型 = new DataColumn("HardwareType", Type.GetType("System.String"));
            dt.Columns.Add(硬件类型);
            DataColumn networkStatus = new DataColumn("NetworkStatus", Type.GetType("System.String"));
            dt.Columns.Add(networkStatus);
            DataColumn DevIP = new DataColumn("IPaddr", Type.GetType("System.String"));
            dt.Columns.Add(DevIP);
            DataColumn DevNetmask = new DataColumn("NetMask", Type.GetType("System.String"));
            dt.Columns.Add(DevNetmask);
            DataColumn DevGateway = new DataColumn("Gateway", Type.GetType("System.String"));
            dt.Columns.Add(DevGateway);
            DataColumn DevMac = new DataColumn("MAC", Type.GetType("System.String"));
            dt.Columns.Add(DevMac);
            DataColumn 固件版本 = new DataColumn("FirmwareVersion", Type.GetType("System.String"));
            dt.Columns.Add(固件版本);
            DataColumn MqttServerIP = new DataColumn("MQTTserverIP", Type.GetType("System.String"));
            dt.Columns.Add(MqttServerIP);
            DEV_listView.Clear();
            dataTableToListview(dt, DEV_listView);
            DEV_listView.AutoResizeColumns(ColumnHeaderAutoResizeStyle.HeaderSize);
            timer1.Start();
        }
        private void MainForm_Load(object sender, EventArgs e)
        {
            Thread myThread = new Thread(ReceiveData);
            myThread.IsBackground = true;
            myThread.Start();
        }
        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            udpClient.Close();
        }
        private void ReceiveData()
        {
            udpClient = new UdpClient(port);
            IPEndPoint remote = null;
            while (true)
            {
                try
                {
                    byte[] bytes = udpClient.Receive(ref remote);
                    UnpackString(bytes);
                }
                catch
                {
                    break;
                }
            }
        }
        public static DataTable DeleteSameRow(DataTable dt, string Field)
        {
            ArrayList indexList = new ArrayList();
            for (int i = 0; i < dt.Rows.Count - 1; i++)
            {
                if (!IsContain(indexList, i))
                {
                    for (int j = i + 1; j < dt.Rows.Count; j++)
                    {
                        if (dt.Rows[i][Field].ToString() == dt.Rows[j][Field].ToString())
                        {
                            indexList.Add(j);
                        }
                    }
                }
            }
            indexList.Sort();
            for (int i = indexList.Count - 1; i >= 0; i--)
            {
                int index = Convert.ToInt32(indexList[i]);
                dt.Rows.RemoveAt(index);
            }
            return dt;
        }
        public static bool IsContain(ArrayList indexList, int index)
        {
            for (int i = 0; i < indexList.Count; i++)
            {
                int tempIndex = Convert.ToInt32(indexList[i]);
                if (tempIndex == index)
                {
                    return true;
                }
            }
            return false;
        }
        private static void SetParityText(ComboBox box, byte parity)
        {
            switch (parity)
            {
                case 1:
                    box.Text = "奇校验";
                    break;
                case 2:
                    box.Text = "偶校验";
                    break;
                default:
                    box.Text = "无校验";
                    break;
            }
        }
        private static void SetBaudRateText(ComboBox box, byte code)
        {
            string[] rates = { "1200", "2400", "4800", "9600", "14400", "19200", "38400", "56000", "57600", "115200" };
            if (code >= 0 && code < rates.Length)
            {
                box.Text = rates[code];
            }
        }
        private static void SetHexText(TextBox box, byte[] data, int length)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < length; i++)
            {
                sb.AppendFormat("{0:X2} ", data[i]);
            }
            box.Text = sb.ToString();
        }
        private void UnpackString(byte[] bytes)
        {
            if (DEV_listView.InvokeRequired == true)
            {
                this.Invoke(appendStringCallback, bytes);
            }
            else
            {
                byte[] FrameHead = new byte[7];
                System.Array.Copy(bytes, 0, FrameHead, 0, FrameHead.Length);
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x80)
                {
                    var s = StructHelper.ByteToStuct<DevInfoPackType>(bytes);
                    DataRow dr = dt.NewRow();
                    dr["NetworkType"] = "Master";
                    dr["DeviceName"] = s.DevInfo.DevAlias.GetString();
                    dr["HardwareType"] = s.DevInfo.HardName.GetString();
                    dr["NetworkStatus"] = s.DevInfo.NetState.GetString();
                    dr["IPaddr"] = s.DevInfo.IPadd.GetString();
                    dr["NetMask"] = s.DevInfo.NetMask.GetString();
                    dr["Gateway"] = s.DevInfo.GatewayAdd.GetString();
                    dr["MAC"] = s.DevInfo.PhyAdd.GetString();
                    dr["FirmwareVersion"] = s.DevInfo.AppVersion.GetString();
                    dr["MQTTserverIP"] = s.DevInfo.MQTT服务器IP.GetString();
                    dt.Rows.Add(dr);
                    DataView dv = new DataView(dt);
                    dt = DeleteSameRow(dt, "MAC");
                    dt = dv.ToTable(true, new string[] {
                        "NetworkType", "DeviceName","HardwareType","NetworkStatus",
                        "IPaddr","NetMask","Gateway","MAC",
                        "FirmwareVersion", "MQTTserverIP"
                   });
                    dataTableToListview(dt, DEV_listView);
                    dev_cont = DEV_listView.Items.Count;
                    toolStripStatusLabel3.Text = dev_cont.ToString();
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x81)
                {
                    var s = StructHelper.ByteToStuct<AppParamPackType>(bytes);
                    textBox1.Text = s.appParam.DevInfo.DevAlias.GetString();
                    if (s.appParam.DevInfo.NetState.GetString() == "static")
                    {
                        radioButton6.Checked = true;
                        radioButton5.Checked = false;
                    }
                    else {
                        radioButton6.Checked = false;
                        radioButton5.Checked = true;
                    }
                    textBox17.Text = s.appParam.MQTTorg.GetString();
                    textBox32.Text = s.appParam.MQTTdeviceID.GetString();
                    textBox20.Text = s.appParam.DevInfo.MQTT服务器IP.GetString();
                    textBox19.Text = s.appParam.MqttUserName.GetString();
                    textBox18.Text = s.appParam.MqttPassWord.GetString();
                    textBox8.Text = s.appParam.DnsServerAdd.GetString();
                    textBox6.Text = s.appParam.NtpServerAdd.GetString();
                    textBox45.Text = s.appParam.Ctrl_str.Dev1PowDelay_sec.ToString();
                    textBox44.Text = s.appParam.Ctrl_str.Dev2PowDelay_sec.ToString();
                    textBox43.Text = s.appParam.Ctrl_str.Dev3PowDelay_sec.ToString();
                    textBox42.Text = s.appParam.Ctrl_str.Dev4PowDelay_sec.ToString();
                    textBox41.Text = s.appParam.Ctrl_str.Dev5PowDelay_sec.ToString();
                    textBox40.Text = s.appParam.Ctrl_str.Sce1Delay_sec.ToString();
                    textBox38.Text = s.appParam.Ctrl_str.Sce2Delay_sec.ToString();
                    textBox39.Text = s.appParam.Ctrl_str.LockTime_sec.ToString();
                    textBox37.Text = s.appParam.Ctrl_str.AlarmOutTime_sec.ToString();
                    textBox36.Text = s.appParam.Ctrl_str.ExpOutTime_sec.ToString();
                    textBox33.Text = s.appParam.Ctrl_str.PcSwitchTime_sec.ToString();
                    comboBox12.Text = s.appParam.Ctrl_str.AudioDev_DefaultVOL.ToString();
                    comboBox11.Text = s.appParam.Ctrl_str.AudioMic_DefaultVOL.ToString();
                    switch (s.appParam.Ctrl_str.SYS_DefaultSignaA)
                    {
                        case 0x00:
                            radioButton14.Checked = false;
                            radioButton15.Checked = false;
                            radioButton17.Checked = false;
                            radioButton16.Checked = false;
                            break;
                        case 0x01:
                            radioButton14.Checked = true;
                            radioButton15.Checked = false;
                            radioButton17.Checked = false;
                            radioButton16.Checked = false;
                            break;
                        case 0x02:
                            radioButton14.Checked = false;
                            radioButton15.Checked = true;
                            radioButton17.Checked = false;
                            radioButton16.Checked = false;
                            break;
                        case 0x03:
                            radioButton14.Checked = false;
                            radioButton15.Checked = false;
                            radioButton17.Checked = true;
                            radioButton16.Checked = false;
                            break;
                        case 0x04:
                            radioButton14.Checked = false;
                            radioButton15.Checked = false;
                            radioButton17.Checked = false;
                            radioButton16.Checked = true;
                            break;
                    }
                    switch (s.appParam.Ctrl_str.SYS_DefaultSignaB)
                    {
                        case 0x00:
                            radioButton13.Checked = false;
                            radioButton12.Checked = false;
                            radioButton11.Checked = false;
                            radioButton10.Checked = false;
                            break;
                        case 0x01:
                            radioButton13.Checked = true;
                            radioButton12.Checked = false;
                            radioButton11.Checked = false;
                            radioButton10.Checked = false;
                            break;
                        case 0x02:
                            radioButton13.Checked = false;
                            radioButton12.Checked = true;
                            radioButton11.Checked = false;
                            radioButton10.Checked = false;
                            break;
                        case 0x03:
                            radioButton13.Checked = false;
                            radioButton12.Checked = false;
                            radioButton11.Checked = true;
                            radioButton10.Checked = false;
                            break;
                        case 0x04:
                            radioButton13.Checked = false;
                            radioButton12.Checked = false;
                            radioButton11.Checked = false;
                            radioButton10.Checked = true;
                            break;
                    }
                    switch (s.appParam.Ctrl_str.SYS_DefaultSignaVGA)
                    {
                        case 0x00:
                            radioButton7.Checked = false;
                            radioButton8.Checked = false;
                            radioButton9.Checked = false;
                            break;
                        case 0x01:
                            radioButton7.Checked = true;
                            radioButton8.Checked = false;
                            radioButton9.Checked = false;
                            break;
                        case 0x02:
                            radioButton7.Checked = false;
                            radioButton8.Checked = true;
                            radioButton9.Checked = false;
                            break;
                        case 0x03:
                            radioButton7.Checked = false;
                            radioButton8.Checked = false;
                            radioButton9.Checked = true;
                            break;
                    }
                    if (s.appParam.Ctrl_str.SYS_DIS_MODE ==1) { checkBox14.Checked = true; }
                    else { checkBox14.Checked = false; }
                    checkBox15.Checked = s.appParam.Ctrl_str.Proj_1_str.ClassLinkage == 1;
                    textBox46.Text = s.appParam.Ctrl_str.Proj_1_str.ClassLinkageSec.ToString();
                    SetParityText(comboBox14, s.appParam.Ctrl_str.Proj_1_str.ParityCheck);
                    SetBaudRateText(comboBox13, s.appParam.Ctrl_str.Proj_1_str.BaudRate);
                    SetHexText(textBox49, s.appParam.Ctrl_str.Proj_1_str.SerialData_1, s.appParam.Ctrl_str.Proj_1_str.SerialData_1_len);
                    SetHexText(textBox50, s.appParam.Ctrl_str.Proj_1_str.SerialData_2, s.appParam.Ctrl_str.Proj_1_str.SerialData_2_len);
                    SetHexText(textBox47, s.appParam.Ctrl_str.Proj_1_str.SerialData_3, s.appParam.Ctrl_str.Proj_1_str.SerialData_3_len);
                    SetHexText(textBox48, s.appParam.Ctrl_str.Proj_1_str.SerialData_4, s.appParam.Ctrl_str.Proj_1_str.SerialData_4_len);
                    if (s.appParam.Ctrl_str.Proj_2_str.ClassLinkage == 1)
                    {
                        checkBox16.Checked = true;
                    }
                    else
                    {
                        checkBox16.Checked = false;
                    }
                    textBox99.Text = s.appParam.Ctrl_str.Proj_2_str.ClassLinkageSec.ToString();
                    switch (s.appParam.Ctrl_str.Proj_2_str.ParityCheck)
                    {
                        case 0:
                            comboBox19.Text = "无校验";
                            break;
                        case 1:
                            comboBox19.Text = "奇校验";
                            break;
                        case 2:
                            comboBox19.Text = "偶校验";
                            break;
                    }
                    switch (s.appParam.Ctrl_str.Proj_2_str.BaudRate)
                    {
                        case 0:
                            comboBox18.Text = "1200";
                            break;
                        case 1:
                            comboBox18.Text = "2400";
                            break;
                        case 2:
                            comboBox18.Text = "4800";
                            break;
                        case 3:
                            comboBox18.Text = "9600";
                            break;
                        case 4:
                            comboBox18.Text = "14400";
                            break;
                        case 5:
                            comboBox18.Text = "19200";
                            break;
                        case 6:
                            comboBox18.Text = "38400";
                            break;
                        case 7:
                            comboBox18.Text = "56000";
                            break;
                        case 8:
                            comboBox18.Text = "57600";
                            break;
                        case 9:
                            comboBox18.Text = "115200";
                            break;
                    }
                    this.textBox97.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_1_len; i++)
                    {
                        textBox97.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox98.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_2_len; i++)
                    {
                        textBox98.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    this.textBox69.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_3_len; i++)
                    {
                        textBox69.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_3[i].ToString("X2") + " ";
                    }
                    this.textBox96.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_4_len; i++)
                    {
                        textBox96.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_4[i].ToString("X2") + " ";
                    }
                    if (s.appParam.Ctrl_str.Expand_1_str.ClassLinkage == 1)
                    {
                        checkBox20.Checked = true;
                    }
                    else
                    {
                        checkBox20.Checked = false;
                    }
                    textBox105.Text = s.appParam.Ctrl_str.Expand_1_str.ClassLinkageSec.ToString();
                    if (s.appParam.Ctrl_str.Expand_1_str.finishClassLinkage == 1)
                    {
                        checkBox19.Checked = true;
                    }
                    else
                    {
                        checkBox19.Checked = false;
                    }
                    switch (s.appParam.Ctrl_str.Expand_1_str.ParityCheck)
                    {
                        case 0:
                            comboBox23.Text = "无校验";
                            break;
                        case 1:
                            comboBox23.Text = "奇校验";
                            break;
                        case 2:
                            comboBox23.Text = "偶校验";
                            break;
                    }
                    switch (s.appParam.Ctrl_str.Expand_1_str.BaudRate)
                    {
                        case 0:
                            comboBox22.Text = "1200";
                            break;
                        case 1:
                            comboBox22.Text = "2400";
                            break;
                        case 2:
                            comboBox22.Text = "4800";
                            break;
                        case 3:
                            comboBox22.Text = "9600";
                            break;
                        case 4:
                            comboBox22.Text = "14400";
                            break;
                        case 5:
                            comboBox22.Text = "19200";
                            break;
                        case 6:
                            comboBox22.Text = "38400";
                            break;
                        case 7:
                            comboBox22.Text = "56000";
                            break;
                        case 8:
                            comboBox22.Text = "57600";
                            break;
                        case 9:
                            comboBox22.Text = "115200";
                            break;
                    }
                    this.textBox103.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_1_str.SerialData_1_len; i++)
                    {
                        textBox103.Text += s.appParam.Ctrl_str.Expand_1_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox104.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_1_str.SerialData_2_len; i++)
                    {
                        textBox104.Text += s.appParam.Ctrl_str.Expand_1_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    if (s.appParam.Ctrl_str.Expand_2_str.ClassLinkage == 1)
                    {
                        checkBox18.Checked = true;
                    }
                    else
                    {
                        checkBox18.Checked = false;
                    }
                    textBox102.Text = s.appParam.Ctrl_str.Expand_2_str.ClassLinkageSec.ToString();
                    if (s.appParam.Ctrl_str.Expand_2_str.finishClassLinkage == 1)
                    {
                        checkBox17.Checked = true;
                    }
                    else
                    {
                        checkBox17.Checked = false;
                    }
                    switch (s.appParam.Ctrl_str.Expand_2_str.ParityCheck)
                    {
                        case 0:
                            comboBox21.Text = "无校验";
                            break;
                        case 1:
                            comboBox21.Text = "奇校验";
                            break;
                        case 2:
                            comboBox21.Text = "偶校验";
                            break;
                    }
                    switch (s.appParam.Ctrl_str.Expand_2_str.BaudRate)
                    {
                        case 0:
                            comboBox20.Text = "1200";
                            break;
                        case 1:
                            comboBox20.Text = "2400";
                            break;
                        case 2:
                            comboBox20.Text = "4800";
                            break;
                        case 3:
                            comboBox20.Text = "9600";
                            break;
                        case 4:
                            comboBox20.Text = "14400";
                            break;
                        case 5:
                            comboBox20.Text = "19200";
                            break;
                        case 6:
                            comboBox20.Text = "38400";
                            break;
                        case 7:
                            comboBox20.Text = "56000";
                            break;
                        case 8:
                            comboBox20.Text = "57600";
                            break;
                        case 9:
                            comboBox20.Text = "115200";
                            break;
                    }
                    this.textBox100.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_2_str.SerialData_1_len; i++)
                    {
                        textBox100.Text += s.appParam.Ctrl_str.Expand_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox101.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_2_str.SerialData_2_len; i++)
                    {
                        textBox101.Text += s.appParam.Ctrl_str.Expand_2_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    if (s.appParam.Ctrl_str.Expand_3_str.ClassLinkage == 1)
                    {
                        checkBox24.Checked = true;
                    }
                    else
                    {
                        checkBox24.Checked = false;
                    }
                    textBox111.Text = s.appParam.Ctrl_str.Expand_3_str.ClassLinkageSec.ToString();
                    if (s.appParam.Ctrl_str.Expand_3_str.finishClassLinkage == 1)
                    {
                        checkBox23.Checked = true;
                    }
                    else
                    {
                        checkBox23.Checked = false;
                    }
                    switch (s.appParam.Ctrl_str.Expand_3_str.ParityCheck)
                    {
                        case 0:
                            comboBox27.Text = "无校验";
                            break;
                        case 1:
                            comboBox27.Text = "奇校验";
                            break;
                        case 2:
                            comboBox27.Text = "偶校验";
                            break;
                    }
                    switch (s.appParam.Ctrl_str.Expand_3_str.BaudRate)
                    {
                        case 0:
                            comboBox26.Text = "1200";
                            break;
                        case 1:
                            comboBox26.Text = "2400";
                            break;
                        case 2:
                            comboBox26.Text = "4800";
                            break;
                        case 3:
                            comboBox26.Text = "9600";
                            break;
                        case 4:
                            comboBox26.Text = "14400";
                            break;
                        case 5:
                            comboBox26.Text = "19200";
                            break;
                        case 6:
                            comboBox26.Text = "38400";
                            break;
                        case 7:
                            comboBox26.Text = "56000";
                            break;
                        case 8:
                            comboBox26.Text = "57600";
                            break;
                        case 9:
                            comboBox26.Text = "115200";
                            break;
                    }
                    this.textBox222.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_3_str.SerialData_1_len; i++)
                    {
                        textBox222.Text += s.appParam.Ctrl_str.Expand_3_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox223.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_3_str.SerialData_2_len; i++)
                    {
                        textBox223.Text += s.appParam.Ctrl_str.Expand_3_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    if (s.appParam.Ctrl_str.Expand_4_str.ClassLinkage == 1)
                    {
                        checkBox22.Checked = true;
                    }
                    else
                    {
                        checkBox22.Checked = false;
                    }
                    textBox108.Text = s.appParam.Ctrl_str.Expand_4_str.ClassLinkageSec.ToString();
                    if (s.appParam.Ctrl_str.Expand_4_str.finishClassLinkage == 1)
                    {
                        checkBox21.Checked = true;
                    }
                    else
                    {
                        checkBox21.Checked = false;
                    }
                    switch (s.appParam.Ctrl_str.Expand_4_str.ParityCheck)
                    {
                        case 0:
                            comboBox25.Text = "无校验";
                            break;
                        case 1:
                            comboBox25.Text = "奇校验";
                            break;
                        case 2:
                            comboBox25.Text = "偶校验";
                            break;
                    }
                    switch (s.appParam.Ctrl_str.Expand_4_str.BaudRate)
                    {
                        case 0:
                            comboBox24.Text = "1200";
                            break;
                        case 1:
                            comboBox24.Text = "2400";
                            break;
                        case 2:
                            comboBox24.Text = "4800";
                            break;
                        case 3:
                            comboBox24.Text = "9600";
                            break;
                        case 4:
                            comboBox24.Text = "14400";
                            break;
                        case 5:
                            comboBox24.Text = "19200";
                            break;
                        case 6:
                            comboBox24.Text = "38400";
                            break;
                        case 7:
                            comboBox24.Text = "56000";
                            break;
                        case 8:
                            comboBox24.Text = "57600";
                            break;
                        case 9:
                            comboBox24.Text = "115200";
                            break;
                    }
                    this.textBox224.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_4_str.SerialData_1_len; i++)
                    {
                        textBox224.Text += s.appParam.Ctrl_str.Expand_4_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox225.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_4_str.SerialData_2_len; i++)
                    {
                        textBox225.Text += s.appParam.Ctrl_str.Expand_4_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    switch (s.appParam.Ctrl_str.IcCardMode)
                    {
                        case 0:
                            comboBox28.Text = "试运行模式"; break;
                        case 1:
                            comboBox28.Text = "一卡通模式"; break;
                        case 2:
                            comboBox28.Text = "网络课表模式"; break;
                        case 3:
                            comboBox28.Text = "离线课表模式"; break;
                    }
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "设备"+ textBox1.Text + "("+ textBox14.Text + ")" + "读取参数成功!" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x82)
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " +"设备" + textBox1.Text + "(" + textBox14.Text +")"+"写入参数成功!" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x83)
                {
                    var s = StructHelper.ByteToStuct<RecordParamPackType>(bytes);
                    if (s.RecordParam.R_RecordUartSwitch == 1)
                    {
                        checkBox27.Checked = true;
                    }
                    else
                    {
                        checkBox27.Checked = false;
                    }
                    if (s.RecordParam.R_ClassLinkage == 1)
                    {
                        checkBox29.Checked = true;
                    }
                    else
                    {
                        checkBox29.Checked = false;
                    }
                    textBox158.Text = s.RecordParam.R_ClassLinkageSec.ToString();
                    if (s.RecordParam.R_ClassfinishLinkage == 1)
                    {
                        checkBox28.Checked = true;
                    }
                    else
                    {
                        checkBox28.Checked = false;
                    }
                    switch (s.RecordParam.R_ParityCheck)
                    {
                        case 0:
                            comboBox30.Text = "无校验";
                            break;
                        case 1:
                            comboBox30.Text = "奇校验";
                            break;
                        case 2:
                            comboBox30.Text = "偶校验";
                            break;
                    }
                    switch (s.RecordParam.R_BaudRate)
                    {
                        case 0:
                            comboBox29.Text = "1200";
                            break;
                        case 1:
                            comboBox29.Text = "2400";
                            break;
                        case 2:
                            comboBox29.Text = "4800";
                            break;
                        case 3:
                            comboBox29.Text = "9600";
                            break;
                        case 4:
                            comboBox29.Text = "14400";
                            break;
                        case 5:
                            comboBox29.Text = "19200";
                            break;
                        case 6:
                            comboBox29.Text = "38400";
                            break;
                        case 7:
                            comboBox29.Text = "56000";
                            break;
                        case 8:
                            comboBox29.Text = "57600";
                            break;
                        case 9:
                            comboBox29.Text = "115200";
                            break;
                    }
                    this.textBox156.Text = "";
                    if (s.RecordParam.R_PowON_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_PowON_Data_len; i++)
                        {
                            textBox156.Text += s.RecordParam.R_PowON_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox157.Text = "";
                    if (s.RecordParam.R_PowOFF_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_PowOFF_Data_len; i++)
                        {
                            textBox157.Text += s.RecordParam.R_PowOFF_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox159.Text = "";
                    if (s.RecordParam.R_Start_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Start_Data_len; i++)
                        {
                            textBox159.Text += s.RecordParam.R_Start_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox160.Text = "";
                    if (s.RecordParam.R_Suspend_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Suspend_Data_len; i++)
                        {
                            textBox160.Text += s.RecordParam.R_Suspend_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox161.Text = "";
                    if (s.RecordParam.R_Recovery_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Recovery_Data_len; i++)
                        {
                            textBox161.Text += s.RecordParam.R_Recovery_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox162.Text = "";
                    if (s.RecordParam.R_Stop_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Stop_Data_len; i++)
                        {
                            textBox162.Text += s.RecordParam.R_Stop_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox167.Text = "";
                    if (s.RecordParam.R_StartLive_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StartLive_Data_len; i++)
                        {
                            textBox167.Text += s.RecordParam.R_StartLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox168.Text = "";
                    if (s.RecordParam.R_StopLive_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StopLive_Data_len; i++)
                        {
                            textBox168.Text += s.RecordParam.R_StopLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox165.Text = "";
                    if (s.RecordParam.R_StartFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StartFeedback_Data_len; i++)
                        {
                            textBox165.Text += s.RecordParam.R_StartFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox166.Text = "";
                    if (s.RecordParam.R_SuspendFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_SuspendFeedback_Data_len; i++)
                        {
                            textBox166.Text += s.RecordParam.R_SuspendFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox164.Text = "";
                    if (s.RecordParam.R_RecoveryFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_RecoveryFeedback_Data_len; i++)
                        {
                            textBox164.Text += s.RecordParam.R_RecoveryFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox163.Text = "";
                    if (s.RecordParam.R_StopFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StopFeedback_Data_len; i++)
                        {
                            textBox163.Text += s.RecordParam.R_StopFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox170.Text = "";
                    if (s.RecordParam.R_StartLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StartLiveFeedback_Data_len; i++)
                        {
                            textBox170.Text += s.RecordParam.R_StartLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox169.Text = "";
                    if (s.RecordParam.R_StopLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StopLiveFeedback_Data_len; i++)
                        {
                            textBox169.Text += s.RecordParam.R_StopLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox171.Text = "";
                    if (s.RecordParam.R_AutoMode_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_AutoMode_Data_len; i++)
                        {
                            textBox171.Text += s.RecordParam.R_AutoMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox172.Text = "";
                    if (s.RecordParam.R_ManualMode_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ManualMode_Data_len; i++)
                        {
                            textBox172.Text += s.RecordParam.R_ManualMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox173.Text = "";
                    if (s.RecordParam.R_TeacherPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_TeacherPicture_Data_len; i++)
                        {
                            textBox173.Text += s.RecordParam.R_TeacherPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox174.Text = "";
                    if (s.RecordParam.R_StudentPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StudentPicture_Data_len; i++)
                        {
                            textBox174.Text += s.RecordParam.R_StudentPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox175.Text = "";
                    if (s.RecordParam.R_ComputerPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ComputerPicture_Data_len; i++)
                        {
                            textBox175.Text += s.RecordParam.R_ComputerPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox176.Text = "";
                    if (s.RecordParam.R_ExtendedControl1_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ExtendedControl1_Data_len; i++)
                        {
                            textBox176.Text += s.RecordParam.R_ExtendedControl1_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox177.Text = "";
                    if (s.RecordParam.R_ExtendedControl2_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ExtendedControl2_Data_len; i++)
                        {
                            textBox177.Text += s.RecordParam.R_ExtendedControl2_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox178.Text = "";
                    if (s.RecordParam.R_ExtendedControl3_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ExtendedControl3_Data_len; i++)
                        {
                            textBox178.Text += s.RecordParam.R_ExtendedControl3_Data[i].ToString("X2") + " ";
                        }
                    }
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "设备" + textBox1.Text + "(" + textBox14.Text + ")" + "读出录播参数成功!" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x84)
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "设备" + textBox1.Text + "(" + textBox14.Text + ")" + "写入录播参数成功!" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xCA)
                {
                    var s = StructHelper.ByteToStuct<ZigbeeInfoPackType>(bytes);
                    textBox106.Text = s.CMDstr[0].ToString()+s.CMDstr[1].ToString()+s.CMDstr[2].ToString()+s.CMDstr[3].ToString();
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "读取本地ZIGBEE协调器信息成功" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xCB)
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "读取远端ZIGBEE模块信息成功" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xCD)
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "绑定远端模块到本地协调器成功" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xA0)
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "写环境映射命令成功" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x85)
                {
                    var s = StructHelper.ByteToStuct<WOLCInfoPackType>(bytes);
                    textBox109.Text = "";
                    for (int i = 0; i < 5; i++)
                    {
                        textBox109.Text += s.WolMACaddr[i].ToString("X2") + "-";
                    }
                    textBox109.Text += s.WolMACaddr[5].ToString("X2");
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "读取网络唤醒MAC成功" + "\r\n";
                }
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x86)
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "设备" + textBox1.Text + "(" + textBox14.Text + ")" + "写入网络唤醒MAC成功!" + "\r\n";
                }
            }
        }
        public static byte[] StringToByte(string InString)
        {
            InString = InString.Replace(" ", "");
            if ((InString.Length % 2) != 0)
                InString += " ";
            byte[] returnBytes = new byte[InString.Length / 2];
            for (int i = 0; i < returnBytes.Length; i++)
                returnBytes[i] = Convert.ToByte(InString.Substring(i * 2, 2), 16);
            return returnBytes;
        }
        public static string byteToHexStr(byte[] bytes)
        {
            string returnStr = "";
            if (bytes != null)
            {
                for (int i = 0; i < bytes.Length; i++)
                {
                    returnStr += bytes[i].ToString("X2");
                }
            }
            return returnStr;
        }
        public byte GetByteArrayChecksum(byte[] bytes ,int len)
        {
            int result = 0;
            for (int i = 0; i < len; i++)
            {
                result += bytes[i];
            }
            return (byte)(result % 256);
        }
        private static void BroadcastMessage(string message, int port)
        {
            BroadcastMessage(Encoding.ASCII.GetBytes(message), port);
        }
        private static void BroadcastMessage(byte[] message, int port)
        {
            using (var sock = new Socket(AddressFamily.InterNetwork, SocketType.Dgram,
             ProtocolType.Udp))
            {
                sock.EnableBroadcast = true;
                sock.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, true);
                var iep = new IPEndPoint(IPAddress.Broadcast, port);
                sock.SendTo(message, iep);
            }
        }
        private void button_Search(object sender, EventArgs e)
        {
            UdpClient myUdpClient = new UdpClient();
            try
            {
                    dev_cont = 0;
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "设备搜索中,请稍等 ..." + "\r\n";
                    IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                    SearchPackageType SearchPack;
                    SearchPack.Head = new byte[4];
                    SearchPack.Head[0] = 0xaa;
                    SearchPack.Head[1] = 0xbb;
                    SearchPack.Head[2] = 0xcc;
                    SearchPack.Head[3] = 0xdd;
                    SearchPack.Command = 0x00;
                    SearchPack.MacID = new byte[6];
                    for (int j = 0; j < 6; j++) { SearchPack.MacID[j] = 0xff; }
                    SearchPack.DataLen = new byte[2];
                    SearchPack.CommandData = "ISITsearch".GetFixLengthChar(10);
                    SearchPack.DataLen[0] = 0;
                    SearchPack.DataLen[1] = Convert.ToByte(SearchPack.CommandData.Length);
                    SearchPack.Checksum = 0x00;
                    byte[] bytes = StructHelper.StuctToByte(SearchPack);
                    SearchPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                    bytes = StructHelper.StuctToByte(SearchPack);
                    myUdpClient.Send(bytes, bytes.Length, local);
            }
            catch (Exception err)
            {
                MessageBox.Show(err.Message, "搜索命令发送失败！");
            }
            finally
            {
                myUdpClient.Close();
            }
        }
        private void button2_Click(object sender, EventArgs e)
        {
            string str = Interaction.InputBox("添加已知IP地址中控设备", "添加设备", "192.168.1.222", -1, -1);
            if (true == IsRightIP(str))
            {
                UdpClient myUdpClient = new UdpClient();
                try
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "添加设备中 ..." + "\r\n";
                    IPEndPoint local = new IPEndPoint(IPAddress.Parse(str), int.Parse("8015"));
                    SearchPackageType SearchPack;
                    SearchPack.Head = new byte[4];
                    SearchPack.Head[0] = 0xaa;
                    SearchPack.Head[1] = 0xbb;
                    SearchPack.Head[2] = 0xcc;
                    SearchPack.Head[3] = 0xdd;
                    SearchPack.Command = 0x00;
                    SearchPack.MacID = new byte[6];
                    for (int i = 0; i < 6; i++) { SearchPack.MacID[i] = 0xff; }
                    SearchPack.DataLen = new byte[2];
                    SearchPack.CommandData = "ISITsearch".GetFixLengthChar(10);
                    SearchPack.DataLen[0] = 0;
                    SearchPack.DataLen[1] = Convert.ToByte(SearchPack.CommandData.Length);
                    SearchPack.Checksum = 0x00;
                    byte[] bytes = StructHelper.StuctToByte(SearchPack);
                    SearchPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                    bytes = StructHelper.StuctToByte(SearchPack);
                    myUdpClient.Send(bytes, bytes.Length, local);
                }
                catch (Exception err)
                {
                    MessageBox.Show(err.Message, "添加设备指令发送失败！");
                }
                finally
                {
                    myUdpClient.Close();
                }
            }
            else {
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "IP地址不合法" + "\r\n";
            }
        }
        private bool IsRightIP(string strLocalIP)
        {
            bool bFlag = false;
            bool Result = true;
            Regex regex = new Regex("^[0-9]{1,3}.[0-9]{1,3}.[0-9]{1,3}.[0-9]{1,3}$");
            bFlag = regex.IsMatch(strLocalIP);
            if (bFlag == true)
            {
                string[] strTemp = strLocalIP.Split(new char[] { '.' });
                int nDotCount = strTemp.Length - 1;
                if (3 == nDotCount)
                {
                    for (int i = 0; i < strTemp.Length; i++)
                    {
                        if (Convert.ToInt32(strTemp[i]) > 255)
                        {
                            Result = false;
                        }
                    }
                }
                else
                {
                    Result = false;
                }
            }
            else
            {
                Result = false;
            }
            return Result;
        }
        private void button39_Click(object sender, EventArgs e)
        {
            int Index = 0;
            if (this.DEV_listView.SelectedItems.Count > 0)
            {
                DialogResult result = MessageBox.Show("您确认删除选中设备吗？", "操作提示", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "删除设备！" + "\r\n";
                }
            }
            else
            {
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "你没选中任何设备！" + "\r\n";
            }
        }
        private void button4_Click(object sender, EventArgs e)
        {
            Program.dt2 = dt;
            UpdateForm fm4 = new UpdateForm(DEV_listView);
            fm4.Show();
        }
        public DataSet getData()
        {
            OpenFileDialog file = new OpenFileDialog();
            file.Filter = "Excel(*.xls)|*.xls";
            file.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            file.Multiselect = false;
            if (file.ShowDialog() == DialogResult.Cancel)
                return null;
            var path = file.FileName;
            string fileSuffix = System.IO.Path.GetExtension(path);
            if (string.IsNullOrEmpty(fileSuffix))
                return null;
            using (DataSet ds = new DataSet())
            {
                string connString = "";
                if (fileSuffix == ".xls")
                    connString = "Provider=Microsoft.Jet.OLEDB.4.0;" + "Data Source=" + path + ";" + ";Extended Properties=\"Excel 8.0;HDR=YES;IMEX=1\"";
                else
                    connString = "Provider=Microsoft.ACE.OLEDB.12.0;" + "Data Source=" + path + ";" + ";Extended Properties=\"Excel 12.0;HDR=YES;IMEX=1\"";
                string sql_select = " SELECT * FROM [Sheet1$]";
                using (OleDbConnection conn = new OleDbConnection(connString))
                using (OleDbDataAdapter cmd = new OleDbDataAdapter(sql_select, conn))
                {
                    conn.Open();
                    cmd.Fill(ds);
                }
                if (ds == null || ds.Tables.Count <= 0) return null;
                return ds;
            }
        }
        private void richTextBox1_TextChanged(object sender, EventArgs e)
        {
            richTextBox1.SelectionStart = richTextBox1.Text.Length;
            richTextBox1.ScrollToCaret();
        }
        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {
        }
        private void listView1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (this.DEV_listView.FocusedItem != null)
            {
            }
        }
        private void listView1_ColumnClick(object sender, ColumnClickEventArgs e)
        {
        }
        private void toolStripStatusLabel2_Click(object sender, EventArgs e)
        {
        }
        private void toolStripStatusLabel2_Click_1(object sender, EventArgs e)
        {
        }
          
          
        public static void dataTableToListview(DataTable dt, System.Windows.Forms.ListView lv)
        {
            lv.View = View.Details;
            lv.GridLines = true;
            lv.Items.Clear();
            lv.Columns.Clear();
            lv.AllowColumnReorder = true;
            lv.GridLines = true;
            lv.BeginUpdate();
            int RowCount, ColCount, i, j;
            DataRow dr = null;
            if (dt == null) return;
            RowCount = dt.Rows.Count;
            ColCount = dt.Columns.Count;
            for (i = 0; i < ColCount; i++)
            {
                lv.Columns.Add(dt.Columns[i].Caption.Trim(), lv.Width / ColCount, HorizontalAlignment.Left);
            }
            if (RowCount == 0) return;
            for (i = 0; i < RowCount; i++)
            {
                dr = dt.Rows[i];
                lv.Items.Add(dr[0].ToString().Trim());
                lv.AutoResizeColumns(ColumnHeaderAutoResizeStyle.HeaderSize);
                for (j = 1; j < ColCount; j++)
                {
                    lv.Items[i].SubItems.Add((string)dr[j].ToString().Trim());
                }
            }
            lv.EndUpdate();
        }
        class ListViewNF : System.Windows.Forms.ListView
        {
            public ListViewNF()
            {
                this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
                this.SetStyle(ControlStyles.EnableNotifyMessage, true);
            }
            protected override void OnNotifyMessage(Message m)
            {
                if (m.Msg != 0x14)
                {
                    base.OnNotifyMessage(m);
                }
            }
        }
        static public void listViewToDataTable(System.Windows.Forms.ListView lv, DataTable dt)
        {
            DataRow dr;
            dt.Clear();
            dt.Columns.Clear();
            for (int k = 0; k < lv.Columns.Count; k++)
            {
                dt.Columns.Add(lv.Columns[k].Text.Trim().ToString());
            }
            for (int i = 0; i < lv.Items.Count; i++)
            {
                dr = dt.NewRow();
                for (int j = 0; j < lv.Columns.Count; j++)
                {
                    dr[j] = lv.Items[i].SubItems[j].Text.Trim();
                }
                dt.Rows.Add(dr);
            }
        }
        public static int IPToNumber(string strIPAddress)
        {
            string[] arrayIP = strIPAddress.Split('.');
            int sip1 = Int32.Parse(arrayIP[0]);
            int sip2 = Int32.Parse(arrayIP[1]);
            int sip3 = Int32.Parse(arrayIP[2]);
            int sip4 = Int32.Parse(arrayIP[3]);
            int tmpIpNumber;
            tmpIpNumber = (sip1 << 24) + (sip2 << 16) + (sip3 << 8) + sip4;
            return tmpIpNumber;
        }
        public static string NumberToIP(byte[] intIPAddress)
        {
            return string.Format("{3}.{2}.{1}.{0}", intIPAddress[3], intIPAddress[2], intIPAddress[1], intIPAddress[0]);
        }
        public static string NumberToMAC(byte[] MACAddress)
        {
            return string.Format("{5}.{4}.{3}.{2}.{1}.{0}", MACAddress[5], MACAddress[4],MACAddress[3], MACAddress[2], MACAddress[1], MACAddress[0]);
        }
        private void listView1_DoubleClick(object sender, EventArgs e)
        {
            label_DevName.Text = this.DEV_listView.FocusedItem.SubItems[1].Text;
            textBox1.Text = this.DEV_listView.FocusedItem.SubItems[1].Text;
            textBox16.Text = this.DEV_listView.FocusedItem.SubItems[4].Text;
            textBox15.Text = this.DEV_listView.FocusedItem.SubItems[5].Text;
            textBox12.Text = this.DEV_listView.FocusedItem.SubItems[6].Text;
            textBox14.Text = this.DEV_listView.FocusedItem.SubItems[7].Text;
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0x01;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadParameters".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void timer1_Tick(object sender, EventArgs e)
        {
            DateTime dt = DateTime.Now;
            string strDate = dt.ToLongDateString().ToString();
            string strTime = dt.ToLongTimeString().ToString();
            sysetmTime.Text = strDate + " " + strTime;
        }
        private void button36_Click(object sender, EventArgs e)
        {
        }
        private void label5_Click(object sender, EventArgs e)
        {
        }
        private void textBox5_TextChanged(object sender, EventArgs e)
        {
        }
        private void label6_Click(object sender, EventArgs e)
        {
        }
        private void groupBox1_Enter(object sender, EventArgs e)
        {
        }
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
        }
        private void button8_Click_1(object sender, EventArgs e)
        {
        }
        private void button6_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0x01;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text .Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadParameters".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
            }
            else {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button5_Click(object sender, EventArgs e)
        {
            if (textBox14.Text != "")
            {
                DialogResult result = MessageBox.Show("您确认写当前参数到"+ textBox1.Text + "(" + textBox14.Text + ")"+"设备么？", "写参数", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                    AppParamPackType RedParaPack;
                    RedParaPack.Head = new byte[4];
                    RedParaPack.Head[0] = 0xaa;
                    RedParaPack.Head[1] = 0xbb;
                    RedParaPack.Head[2] = 0xcc;
                    RedParaPack.Head[3] = 0xdd;
                    RedParaPack.Command = 0x02;
                    RedParaPack.MacID = new byte[6];
                    string macStrProc = textBox14.Text.Replace(":", "");
                    byte[] macArray = strToHexByte(macStrProc);
                    Array.Copy(macArray, RedParaPack.MacID, macArray.Length);
                    int datalen = Marshal.SizeOf(typeof(AppParamDataType));
                    byte[] lenbyte = BitConverter.GetBytes(datalen);
                    RedParaPack.DataLen = new byte[2];
                    RedParaPack.DataLen[0] = lenbyte[0];
                    RedParaPack.DataLen[1] = lenbyte[1];
                    RedParaPack.appParam.DevInfo.DevAlias = textBox1.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.DevInfo.HardName = new char[10];
                    if (radioButton6.Checked == true)
                    {
                        RedParaPack.appParam.DevInfo.NetState = "static".GetFixLengthChar(10);
                    }
                    else if (radioButton5.Checked == true)
                    {
                        RedParaPack.appParam.DevInfo.NetState = "dynamic".GetFixLengthChar(10);
                    }
                    else {
                        RedParaPack.appParam.DevInfo.NetState = "static".GetFixLengthChar(10);
                    }
                    RedParaPack.appParam.DevInfo.IPadd = textBox16.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.DevInfo.NetMask = textBox15.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.DevInfo.GatewayAdd = textBox12.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.DevInfo.PhyAdd = textBox14.Text.GetFixLengthChar(18);
                    RedParaPack.appParam.DevInfo.AppVersion = new char[24];
                    RedParaPack.appParam.DevInfo.MQTT服务器IP = textBox20.Text.GetFixLengthChar(17); ;
                    RedParaPack.appParam.MQTTorg = textBox17.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.MQTTdeviceID = textBox32.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.MqttUserName = textBox19.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.MqttPassWord = textBox18.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.DnsServerAdd = textBox8.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.NtpServerAdd = textBox6.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.Ctrl_str.Dev1PowDelay_sec = Convert.ToByte(textBox45.Text);
                    RedParaPack.appParam.Ctrl_str.Dev2PowDelay_sec = Convert.ToByte(textBox44.Text);
                    RedParaPack.appParam.Ctrl_str.Dev3PowDelay_sec = Convert.ToByte(textBox43.Text);
                    RedParaPack.appParam.Ctrl_str.Dev4PowDelay_sec = Convert.ToByte(textBox42.Text);
                    RedParaPack.appParam.Ctrl_str.Dev5PowDelay_sec = Convert.ToByte(textBox41.Text);
                    RedParaPack.appParam.Ctrl_str.Sce1Delay_sec = Convert.ToByte(textBox40.Text);
                    RedParaPack.appParam.Ctrl_str.Sce2Delay_sec = Convert.ToByte(textBox38.Text);
                    RedParaPack.appParam.Ctrl_str.LockTime_sec = Convert.ToByte(textBox39.Text);
                    RedParaPack.appParam.Ctrl_str.AlarmOutTime_sec = Convert.ToByte(textBox37.Text);
                    RedParaPack.appParam.Ctrl_str.ExpOutTime_sec = Convert.ToByte(textBox36.Text);
                    RedParaPack.appParam.Ctrl_str.PcSwitchTime_sec = Convert.ToByte(textBox33.Text);
                    RedParaPack.appParam.Ctrl_str.AudioDev_DefaultVOL = Convert.ToByte(comboBox12.Text);
                    RedParaPack.appParam.Ctrl_str.AudioMic_DefaultVOL = Convert.ToByte(comboBox11.Text);
                    if (radioButton14.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 1; }
                    else if(radioButton15.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 2; }
                    else if(radioButton17.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 3; }
                    else if (radioButton16.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 4; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 0; }
                    if (radioButton13.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 1; }
                    else if (radioButton12.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 2; }
                    else if (radioButton11.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 3; }
                    else if (radioButton10.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 4; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 0; }
                    if (radioButton7.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 1; }
                    else if (radioButton8.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 2; }
                    else if (radioButton9.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 3; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 0; }
                    if (checkBox14.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DIS_MODE = 1; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DIS_MODE = 0; }
                    if (checkBox15.Checked) { RedParaPack.appParam.Ctrl_str.Proj_1_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_1_str.ClassLinkage = 0; }
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.ClassLinkageSec = Convert.ToByte(textBox46.Text);
                    if (comboBox14.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 1; }
                    else if(comboBox14.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 2; }
                    else if(comboBox14.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    if (comboBox13.Text == "1200") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 0; }
                    else if(comboBox13.Text == "2400") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 1; }
                    else if(comboBox13.Text == "4800") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 2; }
                    else if(comboBox13.Text == "9600") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 3; }
                    else if(comboBox13.Text == "14400") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 4; }
                    else if (comboBox13.Text == "19200") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 5; }
                    else if (comboBox13.Text == "38400") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 6; }
                    else if (comboBox13.Text == "56000") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 7; }
                    else if (comboBox13.Text == "57600") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 8; }
                    else if (comboBox13.Text == "115200") { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 9; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_1_str.BaudRate = 3; }
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_1 = new byte[20];
                    string m1 = Regex.Replace(this.textBox49.Text.Trim(), @"\s", "");
                    byte[] array1 = strToHexByte(m1);
                    Array.Copy(array1, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_1, array1.Length);
                    byte[] len1 = ConvertHex(array1.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_1_len = len1[0];
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_2 = new byte[20];
                    string m2 = Regex.Replace(this.textBox50.Text.Trim(), @"\s", "");
                    byte[] array2 = strToHexByte(m2);
                    Array.Copy(array2, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_2, array2.Length);
                    byte[] len2 = ConvertHex(array2.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_2_len = len2[0];
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_3 = new byte[20];
                    string m3 = Regex.Replace(this.textBox47.Text.Trim(), @"\s", "");
                    byte[] array3 = strToHexByte(m3);
                    Array.Copy(array3, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_3, array3.Length);
                    byte[] len3 = ConvertHex(array3.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_3_len = len3[0];
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_4 = new byte[20];
                    string m4 = Regex.Replace(this.textBox48.Text.Trim(), @"\s", "");
                    byte[] array4 = strToHexByte(m4);
                    Array.Copy(array4, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_4, array4.Length);
                    byte[] len4 = ConvertHex(array4.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_4_len = len4[0];
                    if (checkBox16.Checked) { RedParaPack.appParam.Ctrl_str.Proj_2_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_2_str.ClassLinkage = 0; }
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.ClassLinkageSec = Convert.ToByte(textBox99.Text);
                    if (comboBox19.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 1; }
                    else if (comboBox19.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 2; }
                    else if (comboBox19.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    if (comboBox18.Text == "1200") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 0; }
                    else if (comboBox18.Text == "2400") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 1; }
                    else if (comboBox18.Text == "4800") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 2; }
                    else if (comboBox18.Text == "9600") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 3; }
                    else if (comboBox18.Text == "14400") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 4; }
                    else if (comboBox18.Text == "19200") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 5; }
                    else if (comboBox18.Text == "38400") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 6; }
                    else if (comboBox18.Text == "56000") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 7; }
                    else if (comboBox18.Text == "57600") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 8; }
                    else if (comboBox18.Text == "115200") { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 9; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_2_str.BaudRate = 3; }
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_1 = new byte[20];
                    string m21 = Regex.Replace(this.textBox97.Text.Trim(), @"\s", "");
                    byte[] array21 = strToHexByte(m21);
                    Array.Copy(array21, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_1, array21.Length);
                    byte[] len21 = ConvertHex(array21.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_1_len = len21[0];
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_2 = new byte[20];
                    string m22 = Regex.Replace(this.textBox98.Text.Trim(), @"\s", "");
                    byte[] array22 = strToHexByte(m22);
                    Array.Copy(array22, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_2, array22.Length);
                    byte[] len22 = ConvertHex(array22.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_2_len = len22[0];
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_3 = new byte[20];
                    string m23 = Regex.Replace(this.textBox69.Text.Trim(), @"\s", "");
                    byte[] array23 = strToHexByte(m23);
                    Array.Copy(array23, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_3, array23.Length);
                    byte[] len23 = ConvertHex(array23.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_3_len = len23[0];
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_4 = new byte[20];
                    string m24 = Regex.Replace(this.textBox96.Text.Trim(), @"\s", "");
                    byte[] array24 = strToHexByte(m24);
                    Array.Copy(array24, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_4, array24.Length);
                    byte[] len24 = ConvertHex(array24.Length);
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_4_len = len24[0];
                    if (checkBox20.Checked) { RedParaPack.appParam.Ctrl_str.Expand_1_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_1_str.ClassLinkage = 0; }
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.ClassLinkageSec = Convert.ToByte(textBox105.Text);
                    if (checkBox19.Checked) { RedParaPack.appParam.Ctrl_str.Expand_1_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_1_str.finishClassLinkage = 0; }
                    if (comboBox23.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 1; }
                    else if (comboBox23.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 2; }
                    else if (comboBox23.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    if (comboBox22.Text == "1200") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 0; }
                    else if (comboBox22.Text == "2400") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 1; }
                    else if (comboBox22.Text == "4800") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 2; }
                    else if (comboBox22.Text == "9600") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 3; }
                    else if (comboBox22.Text == "14400") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 4; }
                    else if (comboBox22.Text == "19200") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 5; }
                    else if (comboBox22.Text == "38400") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 6; }
                    else if (comboBox22.Text == "56000") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 7; }
                    else if (comboBox22.Text == "57600") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 8; }
                    else if (comboBox22.Text == "115200") { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 9; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_1_str.BaudRate = 3; }
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_1 = new byte[20];
                    string m31 = Regex.Replace(this.textBox103.Text.Trim(), @"\s", "");
                    byte[] array31 = strToHexByte(m31);
                    Array.Copy(array31, RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_1, array31.Length);
                    byte[] len31 = ConvertHex(array31.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_1_len = len31[0];
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_2 = new byte[20];
                    string m32 = Regex.Replace(this.textBox104.Text.Trim(), @"\s", "");
                    byte[] array32 = strToHexByte(m32);
                    Array.Copy(array32, RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_2, array32.Length);
                    byte[] len32 = ConvertHex(array32.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_2_len = len32[0];
                    if (checkBox18.Checked) { RedParaPack.appParam.Ctrl_str.Expand_2_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_2_str.ClassLinkage = 0; }
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.ClassLinkageSec = Convert.ToByte(textBox102.Text);
                    if (checkBox17.Checked) { RedParaPack.appParam.Ctrl_str.Expand_2_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_2_str.finishClassLinkage = 0; }
                    if (comboBox21.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Expand_2_str.ParityCheck = 1; }
                    else if (comboBox21.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Expand_2_str.ParityCheck = 2; }
                    else if (comboBox21.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Expand_2_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_2_str.ParityCheck = 0; }
                    if (comboBox20.Text == "1200") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 0; }
                    else if (comboBox20.Text == "2400") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 1; }
                    else if (comboBox20.Text == "4800") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 2; }
                    else if (comboBox20.Text == "9600") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 3; }
                    else if (comboBox20.Text == "14400") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 4; }
                    else if (comboBox20.Text == "19200") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 5; }
                    else if (comboBox20.Text == "38400") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 6; }
                    else if (comboBox20.Text == "56000") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 7; }
                    else if (comboBox20.Text == "57600") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 8; }
                    else if (comboBox20.Text == "115200") { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 9; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_2_str.BaudRate = 3; }
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_1 = new byte[20];
                    string m41 = Regex.Replace(this.textBox100.Text.Trim(), @"\s", "");
                    byte[] array41 = strToHexByte(m41);
                    Array.Copy(array41, RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_1, array41.Length);
                    byte[] len41 = ConvertHex(array41.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_1_len = len41[0];
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_2 = new byte[20];
                    string m42 = Regex.Replace(this.textBox101.Text.Trim(), @"\s", "");
                    byte[] array42 = strToHexByte(m42);
                    Array.Copy(array42, RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_2, array42.Length);
                    byte[] len42 = ConvertHex(array42.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_2_len = len42[0];
                    if (checkBox24.Checked) { RedParaPack.appParam.Ctrl_str.Expand_3_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_3_str.ClassLinkage = 0; }
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.ClassLinkageSec = Convert.ToByte(textBox111.Text);
                    if (checkBox23.Checked) { RedParaPack.appParam.Ctrl_str.Expand_3_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_3_str.finishClassLinkage = 0; }
                    if (comboBox27.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 1; }
                    else if (comboBox27.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 2; }
                    else if (comboBox27.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    if (comboBox26.Text == "1200") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 0; }
                    else if (comboBox26.Text == "2400") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 1; }
                    else if (comboBox26.Text == "4800") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 2; }
                    else if (comboBox26.Text == "9600") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 3; }
                    else if (comboBox26.Text == "14400") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 4; }
                    else if (comboBox26.Text == "19200") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 5; }
                    else if (comboBox26.Text == "38400") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 6; }
                    else if (comboBox26.Text == "56000") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 7; }
                    else if (comboBox26.Text == "57600") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 8; }
                    else if (comboBox26.Text == "115200") { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 9; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_3_str.BaudRate = 3; }
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_1 = new byte[20];
                    string m51 = Regex.Replace(textBox222.Text.Trim(), @"\s", "");
                    byte[] array51 = strToHexByte(m51);
                    Array.Copy(array51, RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_1, array51.Length);
                    byte[] len51 = ConvertHex(array51.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_1_len = len51[0];
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_2 = new byte[20];
                    string m52 = Regex.Replace(textBox223.Text.Trim(), @"\s", "");
                    byte[] array52 = strToHexByte(m52);
                    Array.Copy(array52, RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_2, array52.Length);
                    byte[] len52 = ConvertHex(array52.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_2_len = len52[0];
                    if (checkBox22.Checked) { RedParaPack.appParam.Ctrl_str.Expand_4_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_4_str.ClassLinkage = 0; }
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.ClassLinkageSec = Convert.ToByte(textBox108.Text);
                    if (checkBox21.Checked) { RedParaPack.appParam.Ctrl_str.Expand_4_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_4_str.finishClassLinkage = 0; }
                    if (comboBox25.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 1; }
                    else if (comboBox25.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 2; }
                    else if (comboBox25.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    if (comboBox24.Text == "1200") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 0; }
                    else if (comboBox24.Text == "2400") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 1; }
                    else if (comboBox24.Text == "4800") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 2; }
                    else if (comboBox24.Text == "9600") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 3; }
                    else if (comboBox24.Text == "14400") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 4; }
                    else if (comboBox24.Text == "19200") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 5; }
                    else if (comboBox24.Text == "38400") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 6; }
                    else if (comboBox24.Text == "56000") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 7; }
                    else if (comboBox24.Text == "57600") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 8; }
                    else if (comboBox24.Text == "115200") { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 9; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_4_str.BaudRate = 3; }
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_1 = new byte[20];
                    string m61 = Regex.Replace(this.textBox224.Text.Trim(), @"\s", "");
                    byte[] array61 = strToHexByte(m61);
                    Array.Copy(array61, RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_1, array61.Length);
                    byte[] len61 = ConvertHex(array61.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_1_len = len61[0];
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_2 = new byte[20];
                    string m62 = Regex.Replace(this.textBox225.Text.Trim(), @"\s", "");
                    byte[] array62 = strToHexByte(m62);
                    Array.Copy(array62, RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_2, array62.Length);
                    byte[] len62 = ConvertHex(array62.Length);
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_2_len = len62[0];
                    if (comboBox28.Text == "试运行模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 0; }
                    else if (comboBox28.Text == "一卡通模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 1; }
                    else if (comboBox28.Text == "网络课表模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 2; }
                    else if (comboBox28.Text == "离线课表模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 3; }
                    else { RedParaPack.appParam.Ctrl_str.IcCardMode = 0; }
                    RedParaPack.Checksum = 0x00;
                    byte[] bytes = StructHelper.StuctToByte(RedParaPack);
                    RedParaPack.Checksum = GetByteArrayChecksum(bytes, (bytes.Length - 1));
                    bytes = StructHelper.StuctToByte(RedParaPack);
                    myUdpClient.Send(bytes, bytes.Length, local);
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "写参数..." + "\r\n";
                }
            }
            else {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void label1_Click(object sender, EventArgs e)
        {
        }
        private void label13_Click(object sender, EventArgs e)
        {
        }
        private void MQTTdeviceID_textBox_TextChanged(object sender, EventArgs e)
        {
        }
        private void textBox28_DoubleClick(object sender, EventArgs e)
        {
            textBox49.SelectAll();
        }
        private static byte[] strToToHexByte(string hexString)
        {
            hexString = hexString.Replace(" ", "");
            if ((hexString.Length % 2) != 0)
                hexString += " ";
            byte[] returnBytes = new byte[hexString.Length / 2];
            for (int i = 0; i < returnBytes.Length; i++)
                returnBytes[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            return returnBytes;
        }
        public static int[] ToIntArray(string[] Content)
        {
            int[] c = new int[Content.Length];
            for (int i = 0; i < Content.Length; i++)
            {
                c[i] = Convert.ToInt32(Content[i].ToString());
            }
            return c;
        }
        private static byte[] strToHexByte(string hexString)
        {
            hexString = hexString.Replace(" ", "");
            if ((hexString.Length % 2) != 0)
                hexString += " ";
            byte[] returnBytes = new byte[hexString.Length / 2];
            for (int i = 0; i < returnBytes.Length; i++)
                returnBytes[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            return returnBytes;
        }
        private byte[] ConvertHex(int vel)
        {
            int velocity = vel;
            byte[] hex = new byte[4];
            hex[0] = (byte)(velocity & 0xff);
            hex[1] = (byte)((velocity >> 8) & 0xff);
            hex[2] = (byte)((velocity >> 16) & 0xff);
            hex[3] = (byte)((velocity >> 24) & 0xff);
            return hex;
        }
        private void button37_Click(object sender, EventArgs e)
        {
            string file_types = "中控参数配置文件(*.gcs)|*.gcs;||";
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = file_types;
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                string strFile = dlg.FileName;
                FileStream fs = new FileStream(strFile, FileMode.Create, FileAccess.Write);
                    try
                    {
                        AppParamDataType ts = new AppParamDataType();
                        ts.DevInfo.MQTT服务器IP = textBox20.Text.GetFixLengthChar(17);
                        ts.MQTTorg = textBox17.Text.GetFixLengthChar(20);
                        ts.MQTTdeviceID = textBox32.Text.GetFixLengthChar(20);
                        ts.MqttUserName = textBox19.Text.GetFixLengthChar(20);
                        ts.MqttPassWord = textBox18.Text.GetFixLengthChar(20);
                        ts.DnsServerAdd = textBox8.Text.GetFixLengthChar(15);
                        ts.NtpServerAdd = textBox6.Text.GetFixLengthChar(15);
                    ts.Ctrl_str.Dev1PowDelay_sec = Convert.ToByte(textBox45.Text);
                    ts.Ctrl_str.Dev2PowDelay_sec = Convert.ToByte(textBox44.Text);
                    ts.Ctrl_str.Dev3PowDelay_sec = Convert.ToByte(textBox43.Text);
                    ts.Ctrl_str.Dev4PowDelay_sec = Convert.ToByte(textBox42.Text);
                    ts.Ctrl_str.Dev5PowDelay_sec = Convert.ToByte(textBox41.Text);
                    ts.Ctrl_str.Sce1Delay_sec = Convert.ToByte(textBox40.Text);
                    ts.Ctrl_str.Sce2Delay_sec = Convert.ToByte(textBox38.Text);
                    ts.Ctrl_str.LockTime_sec = Convert.ToByte(textBox39.Text);
                    ts.Ctrl_str.AlarmOutTime_sec = Convert.ToByte(textBox37.Text);
                    ts.Ctrl_str.ExpOutTime_sec = Convert.ToByte(textBox36.Text);
                    ts.Ctrl_str.PcSwitchTime_sec = Convert.ToByte(textBox33.Text);
                    ts.Ctrl_str.AudioDev_DefaultVOL = Convert.ToByte(comboBox12.Text);
                    ts.Ctrl_str.AudioMic_DefaultVOL = Convert.ToByte(comboBox11.Text);
                    if (radioButton14.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 1; }
                        else if (radioButton15.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 2; }
                        else if (radioButton17.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 3; }
                        else if (radioButton16.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 4; }
                        else { ts.Ctrl_str.SYS_DefaultSignaA = 0; }
                    if (radioButton13.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 1; }
                        else if (radioButton12.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 2; }
                        else if (radioButton11.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 3; }
                        else if (radioButton10.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 4; }
                        else { ts.Ctrl_str.SYS_DefaultSignaB = 0; }
                    if (radioButton7.Checked) { ts.Ctrl_str.SYS_DefaultSignaVGA = 1; }
                        else if (radioButton8.Checked) { ts.Ctrl_str.SYS_DefaultSignaVGA = 2; }
                        else if (radioButton9.Checked) { ts.Ctrl_str.SYS_DefaultSignaVGA = 3; }
                        else { ts.Ctrl_str.SYS_DefaultSignaVGA = 0; }
                    if (checkBox14.Checked) {ts.Ctrl_str.SYS_DIS_MODE = 1; }
                         else { ts.Ctrl_str.SYS_DIS_MODE = 0; }
                    if (checkBox15.Checked) { ts.Ctrl_str.Proj_1_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Proj_1_str.ClassLinkage = 0; }
                    ts.Ctrl_str.Proj_1_str.ClassLinkageSec = Convert.ToByte(textBox46.Text);
                    if (comboBox14.Text == "奇校验") { ts.Ctrl_str.Proj_1_str.ParityCheck = 1; }
                    else if (comboBox14.Text == "偶校验") { ts.Ctrl_str.Proj_1_str.ParityCheck = 2; }
                    else if (comboBox14.Text == "无校验") { ts.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    if (comboBox13.Text == "1200") { ts.Ctrl_str.Proj_1_str.BaudRate = 0; }
                    else if (comboBox13.Text == "2400") { ts.Ctrl_str.Proj_1_str.BaudRate = 1; }
                    else if (comboBox13.Text == "4800") { ts.Ctrl_str.Proj_1_str.BaudRate = 2; }
                    else if (comboBox13.Text == "9600") { ts.Ctrl_str.Proj_1_str.BaudRate = 3; }
                    else if (comboBox13.Text == "14400") { ts.Ctrl_str.Proj_1_str.BaudRate = 4; }
                    else if (comboBox13.Text == "19200") { ts.Ctrl_str.Proj_1_str.BaudRate = 5; }
                    else if (comboBox13.Text == "38400") { ts.Ctrl_str.Proj_1_str.BaudRate = 6; }
                    else if (comboBox13.Text == "56000") { ts.Ctrl_str.Proj_1_str.BaudRate = 7; }
                    else if (comboBox13.Text == "57600") { ts.Ctrl_str.Proj_1_str.BaudRate = 8; }
                    else if (comboBox13.Text == "115200") { ts.Ctrl_str.Proj_1_str.BaudRate = 9; }
                    else { ts.Ctrl_str.Proj_1_str.BaudRate = 3; }
                    ts.Ctrl_str.Proj_1_str.SerialData_1 = new byte[20];
                    string m1 = Regex.Replace(this.textBox49.Text.Trim(), @"\s", "");
                    byte[] array1 = strToHexByte(m1);
                    Array.Copy(array1, ts.Ctrl_str.Proj_1_str.SerialData_1, array1.Length);
                    byte[] len1 = ConvertHex(array1.Length);
                    ts.Ctrl_str.Proj_1_str.SerialData_1_len = len1[0];
                    ts.Ctrl_str.Proj_1_str.SerialData_2 = new byte[20];
                    string m2 = Regex.Replace(this.textBox50.Text.Trim(), @"\s", "");
                    byte[] array2 = strToHexByte(m2);
                    Array.Copy(array2, ts.Ctrl_str.Proj_1_str.SerialData_2, array2.Length);
                    byte[] len2 = ConvertHex(array2.Length);
                    ts.Ctrl_str.Proj_1_str.SerialData_2_len = len2[0];
                    ts.Ctrl_str.Proj_1_str.SerialData_3 = new byte[20];
                    string m3 = Regex.Replace(this.textBox47.Text.Trim(), @"\s", "");
                    byte[] array3 = strToHexByte(m3);
                    Array.Copy(array3, ts.Ctrl_str.Proj_1_str.SerialData_3, array3.Length);
                    byte[] len3 = ConvertHex(array3.Length);
                    ts.Ctrl_str.Proj_1_str.SerialData_3_len = len3[0];
                    ts.Ctrl_str.Proj_1_str.SerialData_4 = new byte[20];
                    string m4 = Regex.Replace(this.textBox48.Text.Trim(), @"\s", "");
                    byte[] array4 = strToHexByte(m4);
                    Array.Copy(array4, ts.Ctrl_str.Proj_1_str.SerialData_4, array4.Length);
                    byte[] len4 = ConvertHex(array4.Length);
                    ts.Ctrl_str.Proj_1_str.SerialData_4_len = len4[0];
                    if (checkBox16.Checked) { ts.Ctrl_str.Proj_2_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Proj_2_str.ClassLinkage = 0; }
                    ts.Ctrl_str.Proj_2_str.ClassLinkageSec = Convert.ToByte(textBox99.Text);
                    if (comboBox19.Text == "奇校验") { ts.Ctrl_str.Proj_2_str.ParityCheck = 1; }
                    else if (comboBox19.Text == "偶校验") { ts.Ctrl_str.Proj_2_str.ParityCheck = 2; }
                    else if (comboBox19.Text == "无校验") { ts.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    if (comboBox18.Text == "1200") { ts.Ctrl_str.Proj_2_str.BaudRate = 0; }
                    else if (comboBox18.Text == "2400") { ts.Ctrl_str.Proj_2_str.BaudRate = 1; }
                    else if (comboBox18.Text == "4800") { ts.Ctrl_str.Proj_2_str.BaudRate = 2; }
                    else if (comboBox18.Text == "9600") { ts.Ctrl_str.Proj_2_str.BaudRate = 3; }
                    else if (comboBox18.Text == "14400") { ts.Ctrl_str.Proj_2_str.BaudRate = 4; }
                    else if (comboBox18.Text == "19200") { ts.Ctrl_str.Proj_2_str.BaudRate = 5; }
                    else if (comboBox18.Text == "38400") { ts.Ctrl_str.Proj_2_str.BaudRate = 6; }
                    else if (comboBox18.Text == "56000") { ts.Ctrl_str.Proj_2_str.BaudRate = 7; }
                    else if (comboBox18.Text == "57600") { ts.Ctrl_str.Proj_2_str.BaudRate = 8; }
                    else if (comboBox18.Text == "115200") { ts.Ctrl_str.Proj_2_str.BaudRate = 9; }
                    else { ts.Ctrl_str.Proj_2_str.BaudRate = 3; }
                    ts.Ctrl_str.Proj_2_str.SerialData_1 = new byte[20];
                    string m21 = Regex.Replace(this.textBox97.Text.Trim(), @"\s", "");
                    byte[] array21 = strToHexByte(m21);
                    Array.Copy(array21, ts.Ctrl_str.Proj_2_str.SerialData_1, array21.Length);
                    byte[] len21 = ConvertHex(array21.Length);
                    ts.Ctrl_str.Proj_2_str.SerialData_1_len = len21[0];
                    ts.Ctrl_str.Proj_2_str.SerialData_2 = new byte[20];
                    string m22 = Regex.Replace(this.textBox98.Text.Trim(), @"\s", "");
                    byte[] array22 = strToHexByte(m22);
                    Array.Copy(array22, ts.Ctrl_str.Proj_2_str.SerialData_2, array22.Length);
                    byte[] len22 = ConvertHex(array22.Length);
                    ts.Ctrl_str.Proj_2_str.SerialData_2_len = len22[0];
                    ts.Ctrl_str.Proj_2_str.SerialData_3 = new byte[20];
                    string m23 = Regex.Replace(this.textBox69.Text.Trim(), @"\s", "");
                    byte[] array23 = strToHexByte(m23);
                    Array.Copy(array23, ts.Ctrl_str.Proj_2_str.SerialData_3, array23.Length);
                    byte[] len23 = ConvertHex(array23.Length);
                    ts.Ctrl_str.Proj_2_str.SerialData_3_len = len23[0];
                    ts.Ctrl_str.Proj_2_str.SerialData_4 = new byte[20];
                    string m24 = Regex.Replace(this.textBox96.Text.Trim(), @"\s", "");
                    byte[] array24 = strToHexByte(m24);
                    Array.Copy(array24, ts.Ctrl_str.Proj_2_str.SerialData_4, array24.Length);
                    byte[] len24 = ConvertHex(array24.Length);
                    ts.Ctrl_str.Proj_2_str.SerialData_4_len = len24[0];
                    if (checkBox20.Checked) { ts.Ctrl_str.Expand_1_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_1_str.ClassLinkage = 0; }
                    ts.Ctrl_str.Expand_1_str.ClassLinkageSec = Convert.ToByte(textBox105.Text);
                    if (checkBox19.Checked) { ts.Ctrl_str.Expand_1_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_1_str.finishClassLinkage = 0; }
                    if (comboBox23.Text == "奇校验") { ts.Ctrl_str.Expand_1_str.ParityCheck = 1; }
                    else if (comboBox23.Text == "偶校验") { ts.Ctrl_str.Expand_1_str.ParityCheck = 2; }
                    else if (comboBox23.Text == "无校验") { ts.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    if (comboBox22.Text == "1200") { ts.Ctrl_str.Expand_1_str.BaudRate = 0; }
                    else if (comboBox22.Text == "2400") { ts.Ctrl_str.Expand_1_str.BaudRate = 1; }
                    else if (comboBox22.Text == "4800") { ts.Ctrl_str.Expand_1_str.BaudRate = 2; }
                    else if (comboBox22.Text == "9600") { ts.Ctrl_str.Expand_1_str.BaudRate = 3; }
                    else if (comboBox22.Text == "14400") { ts.Ctrl_str.Expand_1_str.BaudRate = 4; }
                    else if (comboBox22.Text == "19200") { ts.Ctrl_str.Expand_1_str.BaudRate = 5; }
                    else if (comboBox22.Text == "38400") { ts.Ctrl_str.Expand_1_str.BaudRate = 6; }
                    else if (comboBox22.Text == "56000") { ts.Ctrl_str.Expand_1_str.BaudRate = 7; }
                    else if (comboBox22.Text == "57600") { ts.Ctrl_str.Expand_1_str.BaudRate = 8; }
                    else if (comboBox22.Text == "115200") { ts.Ctrl_str.Expand_1_str.BaudRate = 9; }
                    else { ts.Ctrl_str.Expand_1_str.BaudRate = 3; }
                    ts.Ctrl_str.Expand_1_str.SerialData_1 = new byte[20];
                    string m31 = Regex.Replace(this.textBox103.Text.Trim(), @"\s", "");
                    byte[] array31 = strToHexByte(m31);
                    Array.Copy(array31, ts.Ctrl_str.Expand_1_str.SerialData_1, array31.Length);
                    byte[] len31 = ConvertHex(array31.Length);
                    ts.Ctrl_str.Expand_1_str.SerialData_1_len = len31[0];
                    ts.Ctrl_str.Expand_1_str.SerialData_2 = new byte[20];
                    string m32 = Regex.Replace(this.textBox104.Text.Trim(), @"\s", "");
                    byte[] array32 = strToHexByte(m32);
                    Array.Copy(array32, ts.Ctrl_str.Expand_1_str.SerialData_2, array32.Length);
                    byte[] len32 = ConvertHex(array32.Length);
                    ts.Ctrl_str.Expand_1_str.SerialData_2_len = len32[0];
                    if (checkBox18.Checked) { ts.Ctrl_str.Expand_2_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_2_str.ClassLinkage = 0; }
                    ts.Ctrl_str.Expand_2_str.ClassLinkageSec = Convert.ToByte(textBox102.Text);
                    if (checkBox17.Checked) { ts.Ctrl_str.Expand_2_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_2_str.finishClassLinkage = 0; }
                    if (comboBox21.Text == "奇校验") { ts.Ctrl_str.Expand_2_str.ParityCheck = 1; }
                    else if (comboBox21.Text == "偶校验") { ts.Ctrl_str.Expand_2_str.ParityCheck = 2; }
                    else if (comboBox21.Text == "无校验") { ts.Ctrl_str.Expand_2_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Expand_2_str.ParityCheck = 0; }
                    if (comboBox20.Text == "1200") { ts.Ctrl_str.Expand_2_str.BaudRate = 0; }
                    else if (comboBox20.Text == "2400") { ts.Ctrl_str.Expand_2_str.BaudRate = 1; }
                    else if (comboBox20.Text == "4800") { ts.Ctrl_str.Expand_2_str.BaudRate = 2; }
                    else if (comboBox20.Text == "9600") { ts.Ctrl_str.Expand_2_str.BaudRate = 3; }
                    else if (comboBox20.Text == "14400") { ts.Ctrl_str.Expand_2_str.BaudRate = 4; }
                    else if (comboBox20.Text == "19200") { ts.Ctrl_str.Expand_2_str.BaudRate = 5; }
                    else if (comboBox20.Text == "38400") { ts.Ctrl_str.Expand_2_str.BaudRate = 6; }
                    else if (comboBox20.Text == "56000") { ts.Ctrl_str.Expand_2_str.BaudRate = 7; }
                    else if (comboBox20.Text == "57600") { ts.Ctrl_str.Expand_2_str.BaudRate = 8; }
                    else if (comboBox20.Text == "115200") { ts.Ctrl_str.Expand_2_str.BaudRate = 9; }
                    else { ts.Ctrl_str.Expand_2_str.BaudRate = 3; }
                    ts.Ctrl_str.Expand_2_str.SerialData_1 = new byte[20];
                    string m41 = Regex.Replace(textBox100.Text.Trim(), @"\s", "");
                    byte[] array41 = strToHexByte(m41);
                    Array.Copy(array41, ts.Ctrl_str.Expand_2_str.SerialData_1, array41.Length);
                    byte[] len41 = ConvertHex(array41.Length);
                    ts.Ctrl_str.Expand_2_str.SerialData_1_len = len41[0];
                    ts.Ctrl_str.Expand_2_str.SerialData_2 = new byte[20];
                    string m42 = Regex.Replace(textBox101.Text.Trim(), @"\s", "");
                    byte[] array42 = strToHexByte(m42);
                    Array.Copy(array42, ts.Ctrl_str.Expand_2_str.SerialData_2, array42.Length);
                    byte[] len42 = ConvertHex(array42.Length);
                    ts.Ctrl_str.Expand_2_str.SerialData_2_len = len42[0];
                    if (checkBox24.Checked) { ts.Ctrl_str.Expand_3_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_3_str.ClassLinkage = 0; }
                    ts.Ctrl_str.Expand_3_str.ClassLinkageSec = Convert.ToByte(textBox111.Text);
                    if (checkBox23.Checked) { ts.Ctrl_str.Expand_3_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_3_str.finishClassLinkage = 0; }
                    if (comboBox27.Text == "奇校验") { ts.Ctrl_str.Expand_3_str.ParityCheck = 1; }
                    else if (comboBox27.Text == "偶校验") { ts.Ctrl_str.Expand_3_str.ParityCheck = 2; }
                    else if (comboBox27.Text == "无校验") { ts.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    if (comboBox26.Text == "1200") { ts.Ctrl_str.Expand_3_str.BaudRate = 0; }
                    else if (comboBox26.Text == "2400") { ts.Ctrl_str.Expand_3_str.BaudRate = 1; }
                    else if (comboBox26.Text == "4800") { ts.Ctrl_str.Expand_3_str.BaudRate = 2; }
                    else if (comboBox26.Text == "9600") { ts.Ctrl_str.Expand_3_str.BaudRate = 3; }
                    else if (comboBox26.Text == "14400") { ts.Ctrl_str.Expand_3_str.BaudRate = 4; }
                    else if (comboBox26.Text == "19200") { ts.Ctrl_str.Expand_3_str.BaudRate = 5; }
                    else if (comboBox26.Text == "38400") { ts.Ctrl_str.Expand_3_str.BaudRate = 6; }
                    else if (comboBox26.Text == "56000") { ts.Ctrl_str.Expand_3_str.BaudRate = 7; }
                    else if (comboBox26.Text == "57600") { ts.Ctrl_str.Expand_3_str.BaudRate = 8; }
                    else if (comboBox26.Text == "115200") { ts.Ctrl_str.Expand_3_str.BaudRate = 9; }
                    else { ts.Ctrl_str.Expand_3_str.BaudRate = 3; }
                    ts.Ctrl_str.Expand_3_str.SerialData_1 = new byte[20];
                    string m51 = Regex.Replace(textBox222.Text.Trim(), @"\s", "");
                    byte[] array51 = strToHexByte(m51);
                    Array.Copy(array51, ts.Ctrl_str.Expand_3_str.SerialData_1, array51.Length);
                    byte[] len51 = ConvertHex(array51.Length);
                    ts.Ctrl_str.Expand_3_str.SerialData_1_len = len51[0];
                    ts.Ctrl_str.Expand_3_str.SerialData_2 = new byte[20];
                    string m52 = Regex.Replace(textBox223.Text.Trim(), @"\s", "");
                    byte[] array52 = strToHexByte(m52);
                    Array.Copy(array52, ts.Ctrl_str.Expand_3_str.SerialData_2, array52.Length);
                    byte[] len52 = ConvertHex(array52.Length);
                    ts.Ctrl_str.Expand_3_str.SerialData_2_len = len52[0];
                    if (checkBox22.Checked) { ts.Ctrl_str.Expand_4_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_4_str.ClassLinkage = 0; }
                    ts.Ctrl_str.Expand_4_str.ClassLinkageSec = Convert.ToByte(textBox108.Text);
                    if (checkBox21.Checked) { ts.Ctrl_str.Expand_4_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_4_str.finishClassLinkage = 0; }
                    if (comboBox25.Text == "奇校验") { ts.Ctrl_str.Expand_4_str.ParityCheck = 1; }
                    else if (comboBox25.Text == "偶校验") { ts.Ctrl_str.Expand_4_str.ParityCheck = 2; }
                    else if (comboBox25.Text == "无校验") { ts.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    if (comboBox24.Text == "1200") { ts.Ctrl_str.Expand_4_str.BaudRate = 0; }
                    else if (comboBox24.Text == "2400") { ts.Ctrl_str.Expand_4_str.BaudRate = 1; }
                    else if (comboBox24.Text == "4800") { ts.Ctrl_str.Expand_4_str.BaudRate = 2; }
                    else if (comboBox24.Text == "9600") { ts.Ctrl_str.Expand_4_str.BaudRate = 3; }
                    else if (comboBox24.Text == "14400") { ts.Ctrl_str.Expand_4_str.BaudRate = 4; }
                    else if (comboBox24.Text == "19200") { ts.Ctrl_str.Expand_4_str.BaudRate = 5; }
                    else if (comboBox24.Text == "38400") { ts.Ctrl_str.Expand_4_str.BaudRate = 6; }
                    else if (comboBox24.Text == "56000") { ts.Ctrl_str.Expand_4_str.BaudRate = 7; }
                    else if (comboBox24.Text == "57600") { ts.Ctrl_str.Expand_4_str.BaudRate = 8; }
                    else if (comboBox24.Text == "115200") { ts.Ctrl_str.Expand_4_str.BaudRate = 9; }
                    else { ts.Ctrl_str.Expand_4_str.BaudRate = 3; }
                    ts.Ctrl_str.Expand_4_str.SerialData_1 = new byte[20];
                    string m61 = Regex.Replace(textBox224.Text.Trim(), @"\s", "");
                    byte[] array61 = strToHexByte(m61);
                    Array.Copy(array61, ts.Ctrl_str.Expand_4_str.SerialData_1, array61.Length);
                    byte[] len61 = ConvertHex(array61.Length);
                    ts.Ctrl_str.Expand_4_str.SerialData_1_len = len61[0];
                    ts.Ctrl_str.Expand_4_str.SerialData_2 = new byte[20];
                    string m62 = Regex.Replace(textBox225.Text.Trim(), @"\s", "");
                    byte[] array62 = strToHexByte(m62);
                    Array.Copy(array62, ts.Ctrl_str.Expand_4_str.SerialData_2, array62.Length);
                    byte[] len62 = ConvertHex(array62.Length);
                    ts.Ctrl_str.Expand_4_str.SerialData_2_len = len62[0];
                    if (comboBox28.Text == "试运行模式") { ts.Ctrl_str.IcCardMode = 0; }
                    else if (comboBox28.Text == "一卡通模式") { ts.Ctrl_str.IcCardMode = 1; }
                    else if (comboBox28.Text == "网络课表模式") { ts.Ctrl_str.IcCardMode = 2; }
                    else if (comboBox28.Text == "离线课表模式") { ts.Ctrl_str.IcCardMode = 3; }
                    else { ts.Ctrl_str.IcCardMode = 0; }
                    byte[] bytData = StructHelper.StuctToByte(ts);
                        fs.Write(bytData, 0, bytData.Length);
                    }
                    catch
                    {
                    }
                fs.Close();
                MessageBox.Show("中控参数配置文件导出成功");
            }
        }
        private void button38_Click(object sender, EventArgs e)
        {
            string file_types = "中控参数配置文件(*.gcs)|*.gcs;||";
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = file_types;
            dlg.Multiselect = false;
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                string strFile = dlg.FileName;
                if (!File.Exists(strFile))
                {
                    MessageBox.Show("文件不存在");
                    return;
                }
                FileStream fs = new FileStream(strFile, FileMode.Open, FileAccess.ReadWrite);
                AppParamDataType ts = new AppParamDataType();
                byte[] bytData = new byte[Marshal.SizeOf(ts)];
                while (fs.Read(bytData, 0, bytData.Length) > 0)
                {
                    ts = StructHelper.ByteToStuct<AppParamDataType>(bytData);
                    textBox20.Text = ts.DevInfo.MQTT服务器IP.GetString();
                    textBox17.Text = ts.MQTTorg.GetString();
                    textBox32.Text = ts.MQTTdeviceID.GetString();
                    textBox19.Text = ts.MqttUserName.GetString();
                    textBox18.Text = ts.MqttPassWord .GetString();
                    textBox8.Text = ts.DnsServerAdd.GetString();
                    textBox6.Text = ts.NtpServerAdd.GetString();
                    textBox45.Text = ts.Ctrl_str.Dev1PowDelay_sec.ToString();
                    textBox44.Text = ts.Ctrl_str.Dev2PowDelay_sec.ToString();
                    textBox43.Text = ts.Ctrl_str.Dev3PowDelay_sec.ToString();
                    textBox42.Text = ts.Ctrl_str.Dev4PowDelay_sec.ToString();
                    textBox41.Text = ts.Ctrl_str.Dev5PowDelay_sec.ToString();
                    textBox40.Text = ts.Ctrl_str.Sce1Delay_sec.ToString();
                    textBox38.Text = ts.Ctrl_str.Sce2Delay_sec.ToString();
                    textBox39.Text = ts.Ctrl_str.LockTime_sec.ToString();
                    textBox37.Text = ts.Ctrl_str.AlarmOutTime_sec.ToString();
                    textBox36.Text = ts.Ctrl_str.ExpOutTime_sec.ToString();
                    textBox33.Text = ts.Ctrl_str.PcSwitchTime_sec.ToString();
                    comboBox12.Text = ts.Ctrl_str.AudioDev_DefaultVOL.ToString();
                    comboBox11.Text = ts.Ctrl_str.AudioMic_DefaultVOL.ToString();
                    switch (ts.Ctrl_str.SYS_DefaultSignaA)
                    {
                        case 0x00:
                            radioButton14.Checked = false;
                            radioButton15.Checked = false;
                            radioButton17.Checked = false;
                            radioButton16.Checked = false;
                            break;
                        case 0x01:
                            radioButton14.Checked = true;
                            radioButton15.Checked = false;
                            radioButton17.Checked = false;
                            radioButton16.Checked = false;
                            break;
                        case 0x02:
                            radioButton14.Checked = false;
                            radioButton15.Checked = true;
                            radioButton17.Checked = false;
                            radioButton16.Checked = false;
                            break;
                        case 0x03:
                            radioButton14.Checked = false;
                            radioButton15.Checked = false;
                            radioButton17.Checked = true;
                            radioButton16.Checked = false;
                            break;
                        case 0x04:
                            radioButton14.Checked = false;
                            radioButton15.Checked = false;
                            radioButton17.Checked = false;
                            radioButton16.Checked = true;
                            break;
                    }
                    switch (ts.Ctrl_str.SYS_DefaultSignaB)
                    {
                        case 0x00:
                            radioButton13.Checked = false;
                            radioButton12.Checked = false;
                            radioButton11.Checked = false;
                            radioButton10.Checked = false;
                            break;
                        case 0x01:
                            radioButton13.Checked = true;
                            radioButton12.Checked = false;
                            radioButton11.Checked = false;
                            radioButton10.Checked = false;
                            break;
                        case 0x02:
                            radioButton13.Checked = false;
                            radioButton12.Checked = true;
                            radioButton11.Checked = false;
                            radioButton10.Checked = false;
                            break;
                        case 0x03:
                            radioButton13.Checked = false;
                            radioButton12.Checked = false;
                            radioButton11.Checked = true;
                            radioButton10.Checked = false;
                            break;
                        case 0x04:
                            radioButton13.Checked = false;
                            radioButton12.Checked = false;
                            radioButton11.Checked = false;
                            radioButton10.Checked = true;
                            break;
                    }
                    switch (ts.Ctrl_str.SYS_DefaultSignaVGA)
                    {
                        case 0x00:
                            radioButton7.Checked = false;
                            radioButton8.Checked = false;
                            radioButton9.Checked = false;
                            break;
                        case 0x01:
                            radioButton7.Checked = true;
                            radioButton8.Checked = false;
                            radioButton9.Checked = false;
                            break;
                        case 0x02:
                            radioButton7.Checked = false;
                            radioButton8.Checked = true;
                            radioButton9.Checked = false;
                            break;
                        case 0x03:
                            radioButton7.Checked = false;
                            radioButton8.Checked = false;
                            radioButton9.Checked = true;
                            break;
                    }
                    if (ts.Ctrl_str.SYS_DIS_MODE == 1) { checkBox14.Checked = true; }
                    else { checkBox14.Checked = false; }
                    if (ts.Ctrl_str.Proj_1_str.ClassLinkage == 1)
                    {
                        checkBox15.Checked = true;
                    }
                    else
                    {
                        checkBox15.Checked = false;
                    }
                    textBox46.Text = ts.Ctrl_str.Proj_1_str.ClassLinkageSec.ToString();
                    switch (ts.Ctrl_str.Proj_1_str.ParityCheck)
                    {
                        case 0:
                            comboBox14.Text = "无校验";
                            break;
                        case 1:
                            comboBox14.Text = "奇校验";
                            break;
                        case 2:
                            comboBox14.Text = "偶校验";
                            break;
                    }
                    switch (ts.Ctrl_str.Proj_1_str.BaudRate)
                    {
                        case 0:
                            comboBox13.Text = "1200";
                            break;
                        case 1:
                            comboBox13.Text = "2400";
                            break;
                        case 2:
                            comboBox13.Text = "4800";
                            break;
                        case 3:
                            comboBox13.Text = "9600";
                            break;
                        case 4:
                            comboBox13.Text = "14400";
                            break;
                        case 5:
                            comboBox13.Text = "19200";
                            break;
                        case 6:
                            comboBox13.Text = "38400";
                            break;
                        case 7:
                            comboBox13.Text = "56000";
                            break;
                        case 8:
                            comboBox13.Text = "57600";
                            break;
                        case 9:
                            comboBox13.Text = "115200";
                            break;
                    }
                    this.textBox49.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_1_len; i++)
                    {
                        textBox49.Text += ts.Ctrl_str.Proj_1_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox50.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_2_len; i++)
                    {
                        textBox50.Text += ts.Ctrl_str.Proj_1_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    this.textBox47.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_3_len; i++)
                    {
                        textBox47.Text += ts.Ctrl_str.Proj_1_str.SerialData_3[i].ToString("X2") + " ";
                    }
                    this.textBox48.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_4_len; i++)
                    {
                        textBox48.Text += ts.Ctrl_str.Proj_1_str.SerialData_4[i].ToString("X2") + " ";
                    }
                    if (ts.Ctrl_str.Proj_2_str.ClassLinkage == 1)
                    {
                        checkBox16.Checked = true;
                    }
                    else
                    {
                        checkBox16.Checked = false;
                    }
                    textBox99.Text = ts.Ctrl_str.Proj_2_str.ClassLinkageSec.ToString();
                    switch (ts.Ctrl_str.Proj_2_str.ParityCheck)
                    {
                        case 0:
                            comboBox19.Text = "无校验";
                            break;
                        case 1:
                            comboBox19.Text = "奇校验";
                            break;
                        case 2:
                            comboBox19.Text = "偶校验";
                            break;
                    }
                    switch (ts.Ctrl_str.Proj_2_str.BaudRate)
                    {
                        case 0:
                            comboBox18.Text = "1200";
                            break;
                        case 1:
                            comboBox18.Text = "2400";
                            break;
                        case 2:
                            comboBox18.Text = "4800";
                            break;
                        case 3:
                            comboBox18.Text = "9600";
                            break;
                        case 4:
                            comboBox18.Text = "14400";
                            break;
                        case 5:
                            comboBox18.Text = "19200";
                            break;
                        case 6:
                            comboBox18.Text = "38400";
                            break;
                        case 7:
                            comboBox18.Text = "56000";
                            break;
                        case 8:
                            comboBox18.Text = "57600";
                            break;
                        case 9:
                            comboBox18.Text = "115200";
                            break;
                    }
                    this.textBox97.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_1_len; i++)
                    {
                        textBox97.Text += ts.Ctrl_str.Proj_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox98.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_2_len; i++)
                    {
                        textBox98.Text += ts.Ctrl_str.Proj_2_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    this.textBox69.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_3_len; i++)
                    {
                        textBox69.Text += ts.Ctrl_str.Proj_2_str.SerialData_3[i].ToString("X2") + " ";
                    }
                    this.textBox96.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_4_len; i++)
                    {
                        textBox96.Text += ts.Ctrl_str.Proj_2_str.SerialData_4[i].ToString("X2") + " ";
                    }
                    if (ts.Ctrl_str.Expand_1_str.ClassLinkage == 1)
                    {
                        checkBox20.Checked = true;
                    }
                    else
                    {
                        checkBox20.Checked = false;
                    }
                    textBox105.Text = ts.Ctrl_str.Expand_1_str.ClassLinkageSec.ToString();
                    if (ts.Ctrl_str.Expand_1_str.finishClassLinkage == 1)
                    {
                        checkBox19.Checked = true;
                    }
                    else
                    {
                        checkBox19.Checked = false;
                    }
                    switch (ts.Ctrl_str.Expand_1_str.ParityCheck)
                    {
                        case 0:
                            comboBox23.Text = "无校验";
                            break;
                        case 1:
                            comboBox23.Text = "奇校验";
                            break;
                        case 2:
                            comboBox23.Text = "偶校验";
                            break;
                    }
                    switch (ts.Ctrl_str.Expand_1_str.BaudRate)
                    {
                        case 0:
                            comboBox22.Text = "1200";
                            break;
                        case 1:
                            comboBox22.Text = "2400";
                            break;
                        case 2:
                            comboBox22.Text = "4800";
                            break;
                        case 3:
                            comboBox22.Text = "9600";
                            break;
                        case 4:
                            comboBox22.Text = "14400";
                            break;
                        case 5:
                            comboBox22.Text = "19200";
                            break;
                        case 6:
                            comboBox22.Text = "38400";
                            break;
                        case 7:
                            comboBox22.Text = "56000";
                            break;
                        case 8:
                            comboBox22.Text = "57600";
                            break;
                        case 9:
                            comboBox22.Text = "115200";
                            break;
                    }
                    this.textBox103.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_1_str.SerialData_1_len; i++)
                    {
                        textBox103.Text += ts.Ctrl_str.Expand_1_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox104.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_1_str.SerialData_2_len; i++)
                    {
                        textBox104.Text += ts.Ctrl_str.Expand_1_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    if (ts.Ctrl_str.Expand_2_str.ClassLinkage == 1)
                    {
                        checkBox18.Checked = true;
                    }
                    else
                    {
                        checkBox18.Checked = false;
                    }
                    textBox102.Text = ts.Ctrl_str.Expand_2_str.ClassLinkageSec.ToString();
                    if (ts.Ctrl_str.Expand_2_str.finishClassLinkage == 1)
                    {
                        checkBox17.Checked = true;
                    }
                    else
                    {
                        checkBox17.Checked = false;
                    }
                    switch (ts.Ctrl_str.Expand_2_str.ParityCheck)
                    {
                        case 0:
                            comboBox21.Text = "无校验";
                            break;
                        case 1:
                            comboBox21.Text = "奇校验";
                            break;
                        case 2:
                            comboBox21.Text = "偶校验";
                            break;
                    }
                    switch (ts.Ctrl_str.Expand_2_str.BaudRate)
                    {
                        case 0:
                            comboBox20.Text = "1200";
                            break;
                        case 1:
                            comboBox20.Text = "2400";
                            break;
                        case 2:
                            comboBox20.Text = "4800";
                            break;
                        case 3:
                            comboBox20.Text = "9600";
                            break;
                        case 4:
                            comboBox20.Text = "14400";
                            break;
                        case 5:
                            comboBox20.Text = "19200";
                            break;
                        case 6:
                            comboBox20.Text = "38400";
                            break;
                        case 7:
                            comboBox20.Text = "56000";
                            break;
                        case 8:
                            comboBox20.Text = "57600";
                            break;
                        case 9:
                            comboBox20.Text = "115200";
                            break;
                    }
                    this.textBox100.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_2_str.SerialData_1_len; i++)
                    {
                        textBox100.Text += ts.Ctrl_str.Expand_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox101.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_2_str.SerialData_2_len; i++)
                    {
                        textBox101.Text += ts.Ctrl_str.Expand_2_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    if (ts.Ctrl_str.Expand_3_str.ClassLinkage == 1)
                    {
                        checkBox24.Checked = true;
                    }
                    else
                    {
                        checkBox24.Checked = false;
                    }
                    textBox111.Text = ts.Ctrl_str.Expand_3_str.ClassLinkageSec.ToString();
                    if (ts.Ctrl_str.Expand_3_str.finishClassLinkage == 1)
                    {
                        checkBox23.Checked = true;
                    }
                    else
                    {
                        checkBox23.Checked = false;
                    }
                    switch (ts.Ctrl_str.Expand_3_str.ParityCheck)
                    {
                        case 0:
                            comboBox27.Text = "无校验";
                            break;
                        case 1:
                            comboBox27.Text = "奇校验";
                            break;
                        case 2:
                            comboBox27.Text = "偶校验";
                            break;
                    }
                    switch (ts.Ctrl_str.Expand_3_str.BaudRate)
                    {
                        case 0:
                            comboBox26.Text = "1200";
                            break;
                        case 1:
                            comboBox26.Text = "2400";
                            break;
                        case 2:
                            comboBox26.Text = "4800";
                            break;
                        case 3:
                            comboBox26.Text = "9600";
                            break;
                        case 4:
                            comboBox26.Text = "14400";
                            break;
                        case 5:
                            comboBox26.Text = "19200";
                            break;
                        case 6:
                            comboBox26.Text = "38400";
                            break;
                        case 7:
                            comboBox26.Text = "56000";
                            break;
                        case 8:
                            comboBox26.Text = "57600";
                            break;
                        case 9:
                            comboBox26.Text = "115200";
                            break;
                    }
                    this.textBox222.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_3_str.SerialData_1_len; i++)
                    {
                        textBox222.Text += ts.Ctrl_str.Expand_3_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox223.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_3_str.SerialData_2_len; i++)
                    {
                        textBox223.Text += ts.Ctrl_str.Expand_3_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    if (ts.Ctrl_str.Expand_4_str.ClassLinkage == 1)
                    {
                        checkBox22.Checked = true;
                    }
                    else
                    {
                        checkBox22.Checked = false;
                    }
                    textBox108.Text = ts.Ctrl_str.Expand_4_str.ClassLinkageSec.ToString();
                    if (ts.Ctrl_str.Expand_4_str.finishClassLinkage == 1)
                    {
                        checkBox21.Checked = true;
                    }
                    else
                    {
                        checkBox21.Checked = false;
                    }
                    switch (ts.Ctrl_str.Expand_4_str.ParityCheck)
                    {
                        case 0:
                            comboBox25.Text = "无校验";
                            break;
                        case 1:
                            comboBox25.Text = "奇校验";
                            break;
                        case 2:
                            comboBox25.Text = "偶校验";
                            break;
                    }
                    switch (ts.Ctrl_str.Expand_4_str.BaudRate)
                    {
                        case 0:
                            comboBox24.Text = "1200";
                            break;
                        case 1:
                            comboBox24.Text = "2400";
                            break;
                        case 2:
                            comboBox24.Text = "4800";
                            break;
                        case 3:
                            comboBox24.Text = "9600";
                            break;
                        case 4:
                            comboBox24.Text = "14400";
                            break;
                        case 5:
                            comboBox24.Text = "19200";
                            break;
                        case 6:
                            comboBox24.Text = "38400";
                            break;
                        case 7:
                            comboBox24.Text = "56000";
                            break;
                        case 8:
                            comboBox24.Text = "57600";
                            break;
                        case 9:
                            comboBox24.Text = "115200";
                            break;
                    }
                    this.textBox224.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_4_str.SerialData_1_len; i++)
                    {
                        textBox224.Text += ts.Ctrl_str.Expand_4_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    this.textBox225.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_4_str.SerialData_2_len; i++)
                    {
                        textBox225.Text += ts.Ctrl_str.Expand_4_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    switch (ts.Ctrl_str.IcCardMode)
                    {
                        case 0:
                            comboBox28.Text = "试运行模式"; break;
                        case 1:
                            comboBox28.Text = "一卡通模式"; break;
                        case 2:
                            comboBox28.Text = "网络课表模式"; break;
                        case 3:
                            comboBox28.Text = "离线课表模式"; break;
                    }
                }
                fs.Close();
            }
        }
        private void textBox27_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox26_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox25_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox23_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox24_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox21_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox22_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox34_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox35_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox4_DoubleClick(object sender, EventArgs e)
        {
            textBox224.SelectAll();
        }
        private void textBox5_DoubleClick(object sender, EventArgs e)
        {
            textBox225.SelectAll();
        }
        private void textBox10_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox11_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox2_DoubleClick(object sender, EventArgs e)
        {
        }
        private void textBox3_DoubleClick(object sender, EventArgs e)
        {
        }
        private void timer2_Tick(object sender, EventArgs e)
        {
        }
        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {
        }
        private void toolStripMenuItem3_Click(object sender, EventArgs e)
        {
            CSVHelper.SaveToCSV(dt, "DeviceTab.csv", true);
            richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "更新设备列表文件。" + "\r\n";
        }
        private void toolStripMenuItem4_Click(object sender, EventArgs e)
        {
        }
        private void toolStripMenuItem12_Click(object sender, EventArgs e)
        {
        }
        private void toolStripMenuItem13_Click(object sender, EventArgs e)
        {
            MessageBox.Show("== ISITnetTool中控网络配置软件 == \r\n" +
                            "作者：苟凌峰\r\n" +
                            "联系方式：826667879@qq.com", "关于");
        }
        private void button8_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("您确认复位设备" + textBox1.Text + "(" + textBox14.Text + ")" + "吗？复位后设备会重启！", "操作提示", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                RestartPackType restatpack;
                restatpack.Head = new byte[4];
                restatpack.Head[0] = 0xaa;
                restatpack.Head[1] = 0xbb;
                restatpack.Head[2] = 0xcc;
                restatpack.Head[3] = 0xdd;
                restatpack.Command = 0xfe;
                restatpack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, restatpack.MacID, macArray.Length);
                int datalen = Marshal.SizeOf(typeof(RestartPackType));
                byte[] lenbyte = BitConverter.GetBytes(datalen);
                restatpack.DataLen = new byte[2];
                restatpack.DataLen[0] = lenbyte[0];
                restatpack.DataLen[1] = lenbyte[1];
                restatpack.CMDstr = "RestartNow".GetFixLengthChar(10);
                restatpack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(restatpack);
                restatpack.Checksum = GetByteArrayChecksum(bytes, (bytes.Length - 1));
                bytes = StructHelper.StuctToByte(restatpack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "复位中控..." + "\r\n";
            }
        }
        private void comboBox12_SelectedIndexChanged(object sender, EventArgs e)
        {
        }
        private void button96_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                RecordParamPackType ParaPack;
                ParaPack.Head = new byte[4];
                ParaPack.Head[0] = 0xaa;
                ParaPack.Head[1] = 0xbb;
                ParaPack.Head[2] = 0xcc;
                ParaPack.Head[3] = 0xdd;
                ParaPack.Command = 0x04;
                ParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, ParaPack.MacID, macArray.Length);
                int datalen = Marshal.SizeOf(typeof(AppParamDataType));
                byte[] lenbyte = BitConverter.GetBytes(datalen);
                ParaPack.DataLen = new byte[2];
                ParaPack.DataLen[0] = lenbyte[0];
                ParaPack.DataLen[1] = lenbyte[1];
                if (checkBox27.Checked) { ParaPack.RecordParam.R_RecordUartSwitch = 1; }
                else { ParaPack.RecordParam.R_RecordUartSwitch = 0; }
                if (checkBox29.Checked) { ParaPack.RecordParam.R_ClassLinkage = 1; }
                else { ParaPack.RecordParam.R_ClassLinkage = 0; }
                ParaPack.RecordParam.R_ClassLinkageSec = Convert.ToByte(textBox158.Text);
                if (checkBox28.Checked) { ParaPack.RecordParam.R_ClassfinishLinkage = 1; }
                else { ParaPack.RecordParam.R_ClassfinishLinkage = 0; }
                if (comboBox30.Text == "奇校验") { ParaPack.RecordParam.R_ParityCheck = 1; }
                else if (comboBox30.Text == "偶校验") { ParaPack.RecordParam.R_ParityCheck = 2; }
                else if (comboBox30.Text == "无校验") { ParaPack.RecordParam.R_ParityCheck = 0; }
                else { ParaPack.RecordParam.R_ParityCheck = 0; }
                if (comboBox29.Text == "1200") { ParaPack.RecordParam.R_BaudRate = 0; }
                else if (comboBox29.Text == "2400") { ParaPack.RecordParam.R_BaudRate = 1; }
                else if (comboBox29.Text == "4800") { ParaPack.RecordParam.R_BaudRate = 2; }
                else if (comboBox29.Text == "9600") { ParaPack.RecordParam.R_BaudRate = 3; }
                else if (comboBox29.Text == "14400") { ParaPack.RecordParam.R_BaudRate = 4; }
                else if (comboBox29.Text == "19200") { ParaPack.RecordParam.R_BaudRate = 5; }
                else if (comboBox29.Text == "38400") { ParaPack.RecordParam.R_BaudRate = 6; }
                else if (comboBox29.Text == "56000") { ParaPack.RecordParam.R_BaudRate = 7; }
                else if (comboBox29.Text == "57600") { ParaPack.RecordParam.R_BaudRate = 8; }
                else if (comboBox29.Text == "115200") { ParaPack.RecordParam.R_BaudRate = 9; }
                else { ParaPack.RecordParam.R_BaudRate = 3; }
                ParaPack.RecordParam.R_PowON_Data = new byte[32];
                string mb1 = Regex.Replace(this.textBox156.Text.Trim(), @"\s", "");
                byte[] arrayb1 = strToHexByte(mb1);
                Array.Copy(arrayb1, ParaPack.RecordParam.R_PowON_Data, arrayb1.Length);
                byte[] lenb1 = ConvertHex(arrayb1.Length);
                ParaPack.RecordParam.R_PowON_Data_len = lenb1[0];
                ParaPack.RecordParam.R_PowOFF_Data = new byte[32];
                string mb2 = Regex.Replace(this.textBox157.Text.Trim(), @"\s", "");
                byte[] arrayb2 = strToHexByte(mb2);
                Array.Copy(arrayb2, ParaPack.RecordParam.R_PowOFF_Data, arrayb2.Length);
                byte[] lenb2 = ConvertHex(arrayb2.Length);
                ParaPack.RecordParam.R_PowOFF_Data_len = lenb2[0];
                ParaPack.RecordParam.R_Start_Data = new byte[32];
                string mb3 = Regex.Replace(this.textBox159.Text.Trim(), @"\s", "");
                byte[] arrayb3 = strToHexByte(mb3);
                Array.Copy(arrayb3, ParaPack.RecordParam.R_Start_Data, arrayb3.Length);
                byte[] lenb3 = ConvertHex(arrayb3.Length);
                ParaPack.RecordParam.R_Start_Data_len = lenb3[0];
                ParaPack.RecordParam.R_Suspend_Data = new byte[32];
                string mb4 = Regex.Replace(this.textBox160.Text.Trim(), @"\s", "");
                byte[] arrayb4 = strToHexByte(mb4);
                Array.Copy(arrayb4, ParaPack.RecordParam.R_Suspend_Data, arrayb4.Length);
                byte[] lenb4 = ConvertHex(arrayb4.Length);
                ParaPack.RecordParam.R_Suspend_Data_len = lenb4[0];
                ParaPack.RecordParam.R_Recovery_Data = new byte[32];
                string mb5 = Regex.Replace(this.textBox161.Text.Trim(), @"\s", "");
                byte[] arrayb5 = strToHexByte(mb5);
                Array.Copy(arrayb5, ParaPack.RecordParam.R_Recovery_Data, arrayb5.Length);
                byte[] lenb5 = ConvertHex(arrayb5.Length);
                ParaPack.RecordParam.R_Recovery_Data_len = lenb5[0];
                ParaPack.RecordParam.R_Stop_Data = new byte[32];
                string mb6 = Regex.Replace(this.textBox162.Text.Trim(), @"\s", "");
                byte[] arrayb6 = strToHexByte(mb6);
                Array.Copy(arrayb6, ParaPack.RecordParam.R_Stop_Data, arrayb6.Length);
                byte[] lenb6 = ConvertHex(arrayb6.Length);
                ParaPack.RecordParam.R_Stop_Data_len = lenb6[0];
                ParaPack.RecordParam.R_StartLive_Data = new byte[32];
                string mb7 = Regex.Replace(this.textBox167.Text.Trim(), @"\s", "");
                byte[] arrayb7 = strToHexByte(mb7);
                Array.Copy(arrayb7, ParaPack.RecordParam.R_StartLive_Data, arrayb7.Length);
                byte[] lenb7 = ConvertHex(arrayb7.Length);
                ParaPack.RecordParam.R_StartLive_Data_len = lenb7[0];
                ParaPack.RecordParam.R_StopLive_Data = new byte[32];
                string mb8 = Regex.Replace(this.textBox168.Text.Trim(), @"\s", "");
                byte[] arrayb8 = strToHexByte(mb8);
                Array.Copy(arrayb8, ParaPack.RecordParam.R_StopLive_Data, arrayb8.Length);
                byte[] lenb8 = ConvertHex(arrayb8.Length);
                ParaPack.RecordParam.R_StopLive_Data_len = lenb8[0];
                ParaPack.RecordParam.R_StartFeedback_Data = new byte[32];
                string mb9 = Regex.Replace(this.textBox165.Text.Trim(), @"\s", "");
                byte[] arrayb9 = strToHexByte(mb9);
                Array.Copy(arrayb9, ParaPack.RecordParam.R_StartFeedback_Data, arrayb9.Length);
                byte[] lenb9 = ConvertHex(arrayb9.Length);
                ParaPack.RecordParam.R_StartFeedback_Data_len = lenb9[0];
                ParaPack.RecordParam.R_SuspendFeedback_Data = new byte[32];
                string mb10 = Regex.Replace(this.textBox166.Text.Trim(), @"\s", "");
                byte[] arrayb10 = strToHexByte(mb10);
                Array.Copy(arrayb10, ParaPack.RecordParam.R_SuspendFeedback_Data, arrayb10.Length);
                byte[] lenb10 = ConvertHex(arrayb10.Length);
                ParaPack.RecordParam.R_SuspendFeedback_Data_len = lenb10[0];
                ParaPack.RecordParam.R_RecoveryFeedback_Data = new byte[32];
                string mb11 = Regex.Replace(this.textBox164.Text.Trim(), @"\s", "");
                byte[] arrayb11 = strToHexByte(mb11);
                Array.Copy(arrayb11, ParaPack.RecordParam.R_RecoveryFeedback_Data, arrayb11.Length);
                byte[] lenb11 = ConvertHex(arrayb11.Length);
                ParaPack.RecordParam.R_RecoveryFeedback_Data_len = lenb11[0];
                ParaPack.RecordParam.R_StopFeedback_Data = new byte[32];
                string mb12 = Regex.Replace(this.textBox163.Text.Trim(), @"\s", "");
                byte[] arrayb12 = strToHexByte(mb12);
                Array.Copy(arrayb12, ParaPack.RecordParam.R_StopFeedback_Data, arrayb12.Length);
                byte[] lenb12 = ConvertHex(arrayb12.Length);
                ParaPack.RecordParam.R_StopFeedback_Data_len = lenb12[0];
                ParaPack.RecordParam.R_StartLiveFeedback_Data = new byte[32];
                string mb13 = Regex.Replace(this.textBox170.Text.Trim(), @"\s", "");
                byte[] arrayb13 = strToHexByte(mb13);
                Array.Copy(arrayb13, ParaPack.RecordParam.R_StartLiveFeedback_Data, arrayb13.Length);
                byte[] lenb13 = ConvertHex(arrayb13.Length);
                ParaPack.RecordParam.R_StartLiveFeedback_Data_len = lenb13[0];
                ParaPack.RecordParam.R_StopLiveFeedback_Data = new byte[32];
                string mb14 = Regex.Replace(this.textBox169.Text.Trim(), @"\s", "");
                byte[] arrayb14 = strToHexByte(mb14);
                Array.Copy(arrayb14, ParaPack.RecordParam.R_StopLiveFeedback_Data, arrayb14.Length);
                byte[] lenb14 = ConvertHex(arrayb14.Length);
                ParaPack.RecordParam.R_StopLiveFeedback_Data_len = lenb14[0];
                ParaPack.RecordParam.R_AutoMode_Data = new byte[32];
                string mb15 = Regex.Replace(this.textBox171.Text.Trim(), @"\s", "");
                byte[] arrayb15 = strToHexByte(mb15);
                Array.Copy(arrayb15, ParaPack.RecordParam.R_AutoMode_Data, arrayb15.Length);
                byte[] lenb15 = ConvertHex(arrayb15.Length);
                ParaPack.RecordParam.R_AutoMode_Data_len = lenb15[0];
                ParaPack.RecordParam.R_ManualMode_Data = new byte[32];
                string mb16 = Regex.Replace(this.textBox172.Text.Trim(), @"\s", "");
                byte[] arrayb16 = strToHexByte(mb16);
                Array.Copy(arrayb16, ParaPack.RecordParam.R_ManualMode_Data, arrayb16.Length);
                byte[] lenb16 = ConvertHex(arrayb16.Length);
                ParaPack.RecordParam.R_ManualMode_Data_len = lenb16[0];
                ParaPack.RecordParam.R_TeacherPicture_Data = new byte[32];
                string mb17 = Regex.Replace(this.textBox173.Text.Trim(), @"\s", "");
                byte[] arrayb17 = strToHexByte(mb17);
                Array.Copy(arrayb17, ParaPack.RecordParam.R_TeacherPicture_Data, arrayb17.Length);
                byte[] lenb17 = ConvertHex(arrayb17.Length);
                ParaPack.RecordParam.R_TeacherPicture_Data_len = lenb17[0];
                ParaPack.RecordParam.R_StudentPicture_Data = new byte[32];
                string mb18 = Regex.Replace(this.textBox174.Text.Trim(), @"\s", "");
                byte[] arrayb18 = strToHexByte(mb18);
                Array.Copy(arrayb18, ParaPack.RecordParam.R_StudentPicture_Data, arrayb18.Length);
                byte[] lenb18 = ConvertHex(arrayb18.Length);
                ParaPack.RecordParam.R_StudentPicture_Data_len = lenb18[0];
                ParaPack.RecordParam.R_ComputerPicture_Data = new byte[32];
                string mb19 = Regex.Replace(this.textBox175.Text.Trim(), @"\s", "");
                byte[] arrayb19 = strToHexByte(mb19);
                Array.Copy(arrayb19, ParaPack.RecordParam.R_ComputerPicture_Data, arrayb19.Length);
                byte[] lenb19 = ConvertHex(arrayb19.Length);
                ParaPack.RecordParam.R_ComputerPicture_Data_len = lenb19[0];
                ParaPack.RecordParam.R_ExtendedControl1_Data = new byte[32];
                string mb20 = Regex.Replace(this.textBox176.Text.Trim(), @"\s", "");
                byte[] arrayb20 = strToHexByte(mb20);
                Array.Copy(arrayb20, ParaPack.RecordParam.R_ExtendedControl1_Data, arrayb20.Length);
                byte[] lenb20 = ConvertHex(arrayb20.Length);
                ParaPack.RecordParam.R_ExtendedControl1_Data_len = lenb20[0];
                ParaPack.RecordParam.R_ExtendedControl2_Data = new byte[32];
                string mb21 = Regex.Replace(this.textBox177.Text.Trim(), @"\s", "");
                byte[] arrayb21 = strToHexByte(mb21);
                Array.Copy(arrayb21, ParaPack.RecordParam.R_ExtendedControl2_Data, arrayb21.Length);
                byte[] lenb21 = ConvertHex(arrayb21.Length);
                ParaPack.RecordParam.R_ExtendedControl2_Data_len = lenb21[0];
                ParaPack.RecordParam.R_ExtendedControl3_Data = new byte[32];
                string mb22 = Regex.Replace(this.textBox178.Text.Trim(), @"\s", "");
                byte[] arrayb22 = strToHexByte(mb22);
                Array.Copy(arrayb22, ParaPack.RecordParam.R_ExtendedControl3_Data, arrayb22.Length);
                byte[] lenb22 = ConvertHex(arrayb22.Length);
                ParaPack.RecordParam.R_ExtendedControl3_Data_len = lenb22[0];
                ParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(ParaPack);
                ParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(ParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "写录播参数..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button97_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0x03;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadRecordPara".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "读录播参数..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button94_Click(object sender, EventArgs e)
        {
            string file_types = "录播控制参数文件(*.rcs)|*.rcs;||";
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = file_types;
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                string strFile = dlg.FileName;
                FileStream fs = new FileStream(strFile, FileMode.Create, FileAccess.Write);
                try
                {
                    RecordUartClassDataType ts = new RecordUartClassDataType();
                    if (checkBox27.Checked) { ts.R_RecordUartSwitch = 1; }
                    else { ts.R_RecordUartSwitch = 0; }
                    if (checkBox29.Checked) { ts.R_ClassLinkage = 1; }
                    else { ts.R_ClassLinkage = 0; }
                    ts.R_ClassLinkageSec = Convert.ToByte(textBox158.Text);
                    if (checkBox28.Checked) { ts.R_ClassfinishLinkage = 1; }
                    else { ts.R_ClassfinishLinkage = 0; }
                    if (comboBox30.Text == "奇校验") { ts.R_ParityCheck = 1; }
                    else if (comboBox30.Text == "偶校验") { ts.R_ParityCheck = 2; }
                    else if (comboBox30.Text == "无校验") { ts.R_ParityCheck = 0; }
                    else { ts.R_ParityCheck = 0; }
                    if (comboBox29.Text == "1200") { ts.R_BaudRate = 0; }
                    else if (comboBox29.Text == "2400") { ts.R_BaudRate = 1; }
                    else if (comboBox29.Text == "4800") { ts.R_BaudRate = 2; }
                    else if (comboBox29.Text == "9600") { ts.R_BaudRate = 3; }
                    else if (comboBox29.Text == "14400") { ts.R_BaudRate = 4; }
                    else if (comboBox29.Text == "19200") { ts.R_BaudRate = 5; }
                    else if (comboBox29.Text == "38400") { ts.R_BaudRate = 6; }
                    else if (comboBox29.Text == "56000") { ts.R_BaudRate = 7; }
                    else if (comboBox29.Text == "57600") { ts.R_BaudRate = 8; }
                    else if (comboBox29.Text == "115200") { ts.R_BaudRate = 9; }
                    else { ts.R_BaudRate = 3; }
                    ts.R_PowON_Data = new byte[32];
                    string mb1 = Regex.Replace(this.textBox156.Text.Trim(), @"\s", "");
                    byte[] arrayb1 = strToHexByte(mb1);
                    Array.Copy(arrayb1, ts.R_PowON_Data, arrayb1.Length);
                    byte[] lenb1 = ConvertHex(arrayb1.Length);
                    ts.R_PowON_Data_len = lenb1[0];
                    ts.R_PowOFF_Data = new byte[32];
                    string mb2 = Regex.Replace(this.textBox157.Text.Trim(), @"\s", "");
                    byte[] arrayb2 = strToHexByte(mb2);
                    Array.Copy(arrayb2, ts.R_PowOFF_Data, arrayb2.Length);
                    byte[] lenb2 = ConvertHex(arrayb2.Length);
                    ts.R_PowOFF_Data_len = lenb2[0];
                    ts.R_Start_Data = new byte[32];
                    string mb3 = Regex.Replace(this.textBox159.Text.Trim(), @"\s", "");
                    byte[] arrayb3 = strToHexByte(mb3);
                    Array.Copy(arrayb3, ts.R_Start_Data, arrayb3.Length);
                    byte[] lenb3 = ConvertHex(arrayb3.Length);
                    ts.R_Start_Data_len = lenb3[0];
                    ts.R_Suspend_Data = new byte[32];
                    string mb4 = Regex.Replace(this.textBox160.Text.Trim(), @"\s", "");
                    byte[] arrayb4 = strToHexByte(mb4);
                    Array.Copy(arrayb4, ts.R_Suspend_Data, arrayb4.Length);
                    byte[] lenb4 = ConvertHex(arrayb4.Length);
                    ts.R_Suspend_Data_len = lenb4[0];
                    ts.R_Recovery_Data = new byte[32];
                    string mb5 = Regex.Replace(this.textBox161.Text.Trim(), @"\s", "");
                    byte[] arrayb5 = strToHexByte(mb5);
                    Array.Copy(arrayb5, ts.R_Recovery_Data, arrayb5.Length);
                    byte[] lenb5 = ConvertHex(arrayb5.Length);
                    ts.R_Recovery_Data_len = lenb5[0];
                    ts.R_Stop_Data = new byte[32];
                    string mb6 = Regex.Replace(this.textBox162.Text.Trim(), @"\s", "");
                    byte[] arrayb6 = strToHexByte(mb6);
                    Array.Copy(arrayb6, ts.R_Stop_Data, arrayb6.Length);
                    byte[] lenb6 = ConvertHex(arrayb6.Length);
                    ts.R_Stop_Data_len = lenb6[0];
                    ts.R_StartLive_Data = new byte[32];
                    string mb7 = Regex.Replace(this.textBox167.Text.Trim(), @"\s", "");
                    byte[] arrayb7 = strToHexByte(mb7);
                    Array.Copy(arrayb7, ts.R_StartLive_Data, arrayb7.Length);
                    byte[] lenb7 = ConvertHex(arrayb7.Length);
                    ts.R_StartLive_Data_len = lenb7[0];
                    ts.R_StopLive_Data = new byte[32];
                    string mb8 = Regex.Replace(this.textBox168.Text.Trim(), @"\s", "");
                    byte[] arrayb8 = strToHexByte(mb8);
                    Array.Copy(arrayb8, ts.R_StopLive_Data, arrayb8.Length);
                    byte[] lenb8 = ConvertHex(arrayb8.Length);
                    ts.R_StopLive_Data_len = lenb8[0];
                    ts.R_StartFeedback_Data = new byte[32];
                    string mb9 = Regex.Replace(this.textBox165.Text.Trim(), @"\s", "");
                    byte[] arrayb9 = strToHexByte(mb9);
                    Array.Copy(arrayb9, ts.R_StartFeedback_Data, arrayb9.Length);
                    byte[] lenb9 = ConvertHex(arrayb9.Length);
                    ts.R_StartFeedback_Data_len = lenb9[0];
                    ts.R_SuspendFeedback_Data = new byte[32];
                    string mb10 = Regex.Replace(this.textBox166.Text.Trim(), @"\s", "");
                    byte[] arrayb10 = strToHexByte(mb10);
                    Array.Copy(arrayb10, ts.R_SuspendFeedback_Data, arrayb10.Length);
                    byte[] lenb10 = ConvertHex(arrayb10.Length);
                    ts.R_SuspendFeedback_Data_len = lenb10[0];
                    ts.R_RecoveryFeedback_Data = new byte[32];
                    string mb11 = Regex.Replace(this.textBox164.Text.Trim(), @"\s", "");
                    byte[] arrayb11 = strToHexByte(mb11);
                    Array.Copy(arrayb11, ts.R_RecoveryFeedback_Data, arrayb11.Length);
                    byte[] lenb11 = ConvertHex(arrayb11.Length);
                    ts.R_RecoveryFeedback_Data_len = lenb11[0];
                    ts.R_StopFeedback_Data = new byte[32];
                    string mb12 = Regex.Replace(this.textBox163.Text.Trim(), @"\s", "");
                    byte[] arrayb12 = strToHexByte(mb12);
                    Array.Copy(arrayb12, ts.R_StopFeedback_Data, arrayb12.Length);
                    byte[] lenb12 = ConvertHex(arrayb12.Length);
                    ts.R_StopFeedback_Data_len = lenb12[0];
                    ts.R_StartLiveFeedback_Data = new byte[32];
                    string mb13 = Regex.Replace(this.textBox170.Text.Trim(), @"\s", "");
                    byte[] arrayb13 = strToHexByte(mb13);
                    Array.Copy(arrayb13, ts.R_StartLiveFeedback_Data, arrayb13.Length);
                    byte[] lenb13 = ConvertHex(arrayb13.Length);
                    ts.R_StartLiveFeedback_Data_len = lenb13[0];
                    ts.R_StopLiveFeedback_Data = new byte[32];
                    string mb14 = Regex.Replace(this.textBox169.Text.Trim(), @"\s", "");
                    byte[] arrayb14 = strToHexByte(mb14);
                    Array.Copy(arrayb14, ts.R_StopLiveFeedback_Data, arrayb14.Length);
                    byte[] lenb14 = ConvertHex(arrayb14.Length);
                    ts.R_StopLiveFeedback_Data_len = lenb14[0];
                    ts.R_AutoMode_Data = new byte[32];
                    string mb15 = Regex.Replace(this.textBox171.Text.Trim(), @"\s", "");
                    byte[] arrayb15 = strToHexByte(mb15);
                    Array.Copy(arrayb15, ts.R_AutoMode_Data, arrayb15.Length);
                    byte[] lenb15 = ConvertHex(arrayb15.Length);
                    ts.R_AutoMode_Data_len = lenb15[0];
                    ts.R_ManualMode_Data = new byte[32];
                    string mb16 = Regex.Replace(this.textBox172.Text.Trim(), @"\s", "");
                    byte[] arrayb16 = strToHexByte(mb16);
                    Array.Copy(arrayb16, ts.R_ManualMode_Data, arrayb16.Length);
                    byte[] lenb16 = ConvertHex(arrayb16.Length);
                    ts.R_ManualMode_Data_len = lenb16[0];
                    ts.R_TeacherPicture_Data = new byte[32];
                    string mb17 = Regex.Replace(this.textBox173.Text.Trim(), @"\s", "");
                    byte[] arrayb17 = strToHexByte(mb17);
                    Array.Copy(arrayb17, ts.R_TeacherPicture_Data, arrayb17.Length);
                    byte[] lenb17 = ConvertHex(arrayb17.Length);
                    ts.R_TeacherPicture_Data_len = lenb17[0];
                    ts.R_StudentPicture_Data = new byte[32];
                    string mb18 = Regex.Replace(this.textBox174.Text.Trim(), @"\s", "");
                    byte[] arrayb18 = strToHexByte(mb18);
                    Array.Copy(arrayb18, ts.R_StudentPicture_Data, arrayb18.Length);
                    byte[] lenb18 = ConvertHex(arrayb18.Length);
                    ts.R_StudentPicture_Data_len = lenb18[0];
                    ts.R_ComputerPicture_Data = new byte[32];
                    string mb19 = Regex.Replace(this.textBox175.Text.Trim(), @"\s", "");
                    byte[] arrayb19 = strToHexByte(mb19);
                    Array.Copy(arrayb19, ts.R_ComputerPicture_Data, arrayb19.Length);
                    byte[] lenb19 = ConvertHex(arrayb19.Length);
                    ts.R_ComputerPicture_Data_len = lenb19[0];
                    ts.R_ExtendedControl1_Data = new byte[32];
                    string mb20 = Regex.Replace(this.textBox176.Text.Trim(), @"\s", "");
                    byte[] arrayb20 = strToHexByte(mb20);
                    Array.Copy(arrayb20, ts.R_ExtendedControl1_Data, arrayb20.Length);
                    byte[] lenb20 = ConvertHex(arrayb20.Length);
                    ts.R_ExtendedControl1_Data_len = lenb20[0];
                    ts.R_ExtendedControl2_Data = new byte[32];
                    string mb21 = Regex.Replace(this.textBox177.Text.Trim(), @"\s", "");
                    byte[] arrayb21 = strToHexByte(mb21);
                    Array.Copy(arrayb21, ts.R_ExtendedControl2_Data, arrayb21.Length);
                    byte[] lenb21 = ConvertHex(arrayb21.Length);
                    ts.R_ExtendedControl2_Data_len = lenb21[0];
                    ts.R_ExtendedControl3_Data = new byte[32];
                    string mb22 = Regex.Replace(this.textBox178.Text.Trim(), @"\s", "");
                    byte[] arrayb22 = strToHexByte(mb22);
                    Array.Copy(arrayb22, ts.R_ExtendedControl3_Data, arrayb22.Length);
                    byte[] lenb22 = ConvertHex(arrayb22.Length);
                    ts.R_ExtendedControl3_Data_len = lenb22[0];
                    byte[] bytData = StructHelper.StuctToByte(ts);
                    fs.Write(bytData, 0, bytData.Length);
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "保存录播参数文件" + "\r\n";
                }
                catch
                {
                }
                fs.Close();
                MessageBox.Show("录播控制参数文件导出成功");
            }
        }
        private void button95_Click(object sender, EventArgs e)
        {
            string file_types = "录播控制参数文件(*.rcs)|*.rcs;||";
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = file_types;
            dlg.Multiselect = false;
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                string strFile = dlg.FileName;
                if (!File.Exists(strFile))
                {
                    MessageBox.Show("文件不存在");
                    return;
                }
                FileStream fs = new FileStream(strFile, FileMode.Open, FileAccess.ReadWrite);
                RecordUartClassDataType ts = new RecordUartClassDataType();
                byte[] bytData = new byte[Marshal.SizeOf(ts)];
                while (fs.Read(bytData, 0, bytData.Length) > 0)
                {
                    ts = StructHelper.ByteToStuct<RecordUartClassDataType>(bytData);
                    if (ts.R_RecordUartSwitch == 1)
                    {
                        checkBox27.Checked = true;
                    }
                    else
                    {
                        checkBox27.Checked = false;
                    }
                    if (ts.R_ClassLinkage == 1)
                    {
                        checkBox29.Checked = true;
                    }
                    else
                    {
                        checkBox29.Checked = false;
                    }
                    textBox158.Text = ts.R_ClassLinkageSec.ToString();
                    if (ts.R_ClassfinishLinkage == 1)
                    {
                        checkBox28.Checked = true;
                    }
                    else
                    {
                        checkBox28.Checked = false;
                    }
                    switch (ts.R_ParityCheck)
                    {
                        case 0:
                            comboBox30.Text = "无校验";
                            break;
                        case 1:
                            comboBox30.Text = "奇校验";
                            break;
                        case 2:
                            comboBox30.Text = "偶校验";
                            break;
                    }
                    switch (ts.R_BaudRate)
                    {
                        case 0:
                            comboBox29.Text = "1200";
                            break;
                        case 1:
                            comboBox29.Text = "2400";
                            break;
                        case 2:
                            comboBox29.Text = "4800";
                            break;
                        case 3:
                            comboBox29.Text = "9600";
                            break;
                        case 4:
                            comboBox29.Text = "14400";
                            break;
                        case 5:
                            comboBox29.Text = "19200";
                            break;
                        case 6:
                            comboBox29.Text = "38400";
                            break;
                        case 7:
                            comboBox29.Text = "56000";
                            break;
                        case 8:
                            comboBox29.Text = "57600";
                            break;
                        case 9:
                            comboBox29.Text = "115200";
                            break;
                    }
                    this.textBox156.Text = "";
                    if (ts.R_PowON_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_PowON_Data_len; i++)
                        {
                            textBox156.Text += ts.R_PowON_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox157.Text = "";
                    if (ts.R_PowOFF_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_PowOFF_Data_len; i++)
                        {
                            textBox157.Text += ts.R_PowOFF_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox159.Text = "";
                    if (ts.R_Start_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Start_Data_len; i++)
                        {
                            textBox159.Text += ts.R_Start_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox160.Text = "";
                    if (ts.R_Suspend_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Suspend_Data_len; i++)
                        {
                            textBox160.Text += ts.R_Suspend_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox161.Text = "";
                    if (ts.R_Recovery_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Recovery_Data_len; i++)
                        {
                            textBox161.Text += ts.R_Recovery_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox162.Text = "";
                    if (ts.R_Stop_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Stop_Data_len; i++)
                        {
                            textBox162.Text += ts.R_Stop_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox167.Text = "";
                    if (ts.R_StartLive_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StartLive_Data_len; i++)
                        {
                            textBox167.Text += ts.R_StartLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox168.Text = "";
                    if (ts.R_StopLive_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StopLive_Data_len; i++)
                        {
                            textBox168.Text += ts.R_StopLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox165.Text = "";
                    if (ts.R_StartFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StartFeedback_Data_len; i++)
                        {
                            textBox165.Text += ts.R_StartFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox166.Text = "";
                    if (ts.R_SuspendFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_SuspendFeedback_Data_len; i++)
                        {
                            textBox166.Text += ts.R_SuspendFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox164.Text = "";
                    if (ts.R_RecoveryFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_RecoveryFeedback_Data_len; i++)
                        {
                            textBox164.Text += ts.R_RecoveryFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox163.Text = "";
                    if (ts.R_StopFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StopFeedback_Data_len; i++)
                        {
                            textBox163.Text += ts.R_StopFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox170.Text = "";
                    if (ts.R_StartLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StartLiveFeedback_Data_len; i++)
                        {
                            textBox170.Text += ts.R_StartLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox169.Text = "";
                    if (ts.R_StopLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StopLiveFeedback_Data_len; i++)
                        {
                            textBox169.Text += ts.R_StopLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox171.Text = "";
                    if (ts.R_AutoMode_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_AutoMode_Data_len; i++)
                        {
                            textBox171.Text += ts.R_AutoMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox172.Text = "";
                    if (ts.R_ManualMode_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ManualMode_Data_len; i++)
                        {
                            textBox172.Text += ts.R_ManualMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox173.Text = "";
                    if (ts.R_TeacherPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_TeacherPicture_Data_len; i++)
                        {
                            textBox173.Text += ts.R_TeacherPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox174.Text = "";
                    if (ts.R_StudentPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StudentPicture_Data_len; i++)
                        {
                            textBox174.Text += ts.R_StudentPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox175.Text = "";
                    if (ts.R_ComputerPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ComputerPicture_Data_len; i++)
                        {
                            textBox175.Text += ts.R_ComputerPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox176.Text = "";
                    if (ts.R_ExtendedControl1_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ExtendedControl1_Data_len; i++)
                        {
                            textBox176.Text += ts.R_ExtendedControl1_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox177.Text = "";
                    if (ts.R_ExtendedControl2_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ExtendedControl2_Data_len; i++)
                        {
                            textBox177.Text += ts.R_ExtendedControl2_Data[i].ToString("X2") + " ";
                        }
                    }
                    this.textBox178.Text = "";
                    if (ts.R_ExtendedControl3_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ExtendedControl3_Data_len; i++)
                        {
                            textBox178.Text += ts.R_ExtendedControl3_Data[i].ToString("X2") + " ";
                        }
                    }
                }
                fs.Close();
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + "调入录播参数文件" + "\r\n";
            }
        }
        private void SendRecordCommand(string command, string log)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), 8015);
                SendReadParamPackType pack;
                pack.Head = new byte[] { 0xaa, 0xbb, 0xcc, 0xdd };
                pack.Command = 0xB0;
                pack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, pack.MacID, macArray.Length);
                pack.DataLen = new byte[2];
                pack.CommandData = command.GetFixLengthChar(14);
                pack.DataLen[0] = 0;
                pack.DataLen[1] = Convert.ToByte(pack.CommandData.Length);
                pack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(pack);
                pack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(pack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + textBox1.Text + log + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button98_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordStat", "测试开始录制...");
        }
        private void button99_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordPaus", "测试暂停录制...");
        }
        private void button100_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordRega", "测试恢复录制...");
        }
        private void button101_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordStop", "测试停止录制...");
        }
        private void button105_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordLSta", "测试开始直播...");
        }
        private void button104_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordLStp", "测试停止直播...");
        }
        private void button103_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordAuto", "测试自动导播...");
        }
        private void button102_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordManu", "测试手动导播...");
        }
        private void button109_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordTech", "测试教师画面...");
        }
        private void button108_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordStud", "测试学生画面...");
        }
        private void button107_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordComp", "测试电脑画面...");
        }
        private void button106_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordExp1", "测试录制扩展控制1...");
        }
        private void button110_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordExp2", "测试录制扩展控制2...");
        }
        private void button111_Click(object sender, EventArgs e)
        {
            if (textBox16.Text == "")
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button113_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordTurn", "测试录播开机...");
        }
        private void button112_Click(object sender, EventArgs e)
        {
            SendRecordCommand("TestRecordRoff", "测试录播关机...");
        }
        private void button61_Click(object sender, EventArgs e)
        {
        }
        private void button9_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0xC1;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadZgbLnetAdd".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + textBox1.Text + "读协调器ID..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button10_Click(object sender, EventArgs e)
        {
            if ((textBox16.Text != "") && (textBox107.Text != ""))
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0xC2;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = textBox107.Text .GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + textBox1.Text + "读远端模块参数..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请填写正确的模块ID", "操作提示");
            }
        }
        private void button76_Click(object sender, EventArgs e)
        {
            if ((textBox16.Text != "")&&(textBox106.Text != ""))
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0xC3;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = textBox107.Text.GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + textBox1.Text + "绑定模块到本地协调器..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请点击读协调器ID按钮", "操作提示");
            }
        }
        private void button88_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0xC4;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = textBox107.Text.GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + textBox1.Text + "复位远端模块..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button36_Click_1(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                SendReadParamPackType SendReadParaPack;
                textBox109.Text = "";
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0x05;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadWOLMacPara".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + textBox1.Text + "读网络唤醒mac..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        private void button39_Click_1(object sender, EventArgs e)
        {
            if ((textBox16.Text != "") && (textBox109.Text != ""))
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                WOLCInfoPackType SendReadParaPack;
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                SendReadParaPack.Command = 0x06;
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                SendReadParaPack.WolMACaddr = new byte[6];
                string mb1 = Regex.Replace(this.textBox109.Text.Trim(), @"[^a-zA-Z0-9]", "");
                byte[] arrayb1 = strToHexByte(mb1);
                Array.Copy(arrayb1, SendReadParaPack.WolMACaddr, arrayb1.Length);
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.WolMACaddr.Length);
                SendReadParaPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ": " + textBox1.Text + "写网络唤醒MAC..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请填写正确MAC格式", "操作提示");
            }
        }
        private void radioButton6_CheckedChanged(object sender, EventArgs e)
        {
        }
        private void radioButton5_CheckedChanged(object sender, EventArgs e)
        {
        }
        private DataTable ReadDataFromCSV(string filePath)
        {
            DataTable dataTable = new DataTable();
            try
            {
                string[] csvLines = File.ReadAllLines(filePath);
                if (csvLines.Length > 0)
                {
                    string[] columnNames = csvLines[0].Split(',');
                    foreach (string columnName in columnNames)
                    {
                        dataTable.Columns.Add(columnName.Trim());
                    }
                    for (int i = 1; i < csvLines.Length; i++)
                    {
                        string[] values = csvLines[i].Split(',');
                        dataTable.Rows.Add(values);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading CSV data: {ex.Message}");
            }
            return dataTable;
        }
        private void ExportToCSV(DataTable data, string filePath)
        {
            using (StreamWriter writer = new StreamWriter(filePath, false, Encoding.ASCII))
            {
                writer.WriteLine(string.Join(",", data.Columns.Cast<DataColumn>().Select(column => column.ColumnName)));
                foreach (DataRow row in data.Rows)
                {
                    writer.WriteLine(string.Join(",", row.ItemArray.Select(value => value.ToString())));
                }
            }
        }
        private void button50_Click(object sender, EventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "CSV Files (*.csv)|*.csv";
                openFileDialog.Title = "Import from CSV";
                openFileDialog.ShowDialog();
                if (!string.IsNullOrEmpty(openFileDialog.FileName))
                {
                    dt = ReadDataFromCSV(openFileDialog.FileName);
                    dataTableToListview(dt, DEV_listView);
                    dev_cont= DEV_listView.Items.Count;
                    toolStripStatusLabel3.Text = dev_cont.ToString();
                    MessageBox.Show("导入成功！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnExport_Click(object sender, EventArgs e)
        {
            try
            {
                dt.Clear();
                foreach (ListViewItem item in DEV_listView.Items)
                {
                    DataRow row = dt.NewRow();
                    row["NetworkType"] = item.SubItems[0].Text;
                    row["DeviceName"] = item.SubItems[1].Text;
                    row["HardwareType"] = item.SubItems[2].Text;
                    row["NetworkStatus"] = item.SubItems[3].Text;
                    row["IPaddr"] = item.SubItems[4].Text;
                    row["NetMask"] = item.SubItems[5].Text;
                    row["Gateway"] = item.SubItems[6].Text;
                    row["MAC"] = item.SubItems[7].Text;
                    row["FirmwareVersion"] = item.SubItems[8].Text;
                    row["MQTTserverIP"] = item.SubItems[9].Text;
                    dt.Rows.Add(row);
                }
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Filter = "CSV Files (*.csv)|*.csv";
                saveFileDialog.Title = "Export to CSV";
                saveFileDialog.ShowDialog();
                if (!string.IsNullOrEmpty(saveFileDialog.FileName))
                {
                    ExportToCSV(dt, saveFileDialog.FileName);
                    MessageBox.Show("导出成功！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void button_L1_Mapping_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                EnvCInfoPackType SendEnvPack;
                SendEnvPack.Head = new byte[4];
                SendEnvPack.Head[0] = 0xaa;
                SendEnvPack.Head[1] = 0xbb;
                SendEnvPack.Head[2] = 0xcc;
                SendEnvPack.Head[3] = 0xdd;
                SendEnvPack.Command = 0xA0;
                SendEnvPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendEnvPack.MacID, macArray.Length);
                SendEnvPack.DataLen = new byte[2];
                SendEnvPack.DataLen[0] = 0;
                SendEnvPack.DataLen[1] = 18;
                SendEnvPack.L1_IDaddr = string.IsNullOrEmpty(L1_ID.Text) ? new byte[4] : strToHexByte(L1_ID.Text);
                SendEnvPack.L1_Channel = string.IsNullOrEmpty(L1_passage.Text) ? (byte)0 : Convert.ToByte(L1_passage.Text);
                SendEnvPack.L2_IDaddr = string.IsNullOrEmpty(L2_ID.Text) ? new byte[4] : strToHexByte(L2_ID.Text);
                SendEnvPack.L2_Channel = string.IsNullOrEmpty(L2_passage.Text) ? (byte)0 : Convert.ToByte(L2_passage.Text);
                SendEnvPack.L3_IDaddr = string.IsNullOrEmpty(L3_ID.Text) ? new byte[4] : strToHexByte(L3_ID.Text);
                SendEnvPack.L3_Channel = string.IsNullOrEmpty(L3_passage.Text) ? (byte)0 : Convert.ToByte(L3_passage.Text);
                SendEnvPack.L4_IDaddr = string.IsNullOrEmpty(L4_ID.Text) ? new byte[4] : strToHexByte(L4_ID.Text);
                SendEnvPack.L4_Channel = string.IsNullOrEmpty(L4_passage.Text) ? (byte)0 : Convert.ToByte(L4_passage.Text);
                SendEnvPack.L5_IDaddr = string.IsNullOrEmpty(L5_ID.Text) ? new byte[4] : strToHexByte(L5_ID.Text);
                SendEnvPack.L5_Channel = string.IsNullOrEmpty(L5_passage.Text) ? (byte)0 : Convert.ToByte(L5_passage.Text);
                SendEnvPack.L6_IDaddr = string.IsNullOrEmpty(L6_ID.Text) ? new byte[4] : strToHexByte(L6_ID.Text);
                SendEnvPack.L6_Channel = string.IsNullOrEmpty(L6_passage.Text) ? (byte)0 : Convert.ToByte(L6_passage.Text);
                SendEnvPack.AC1_IDaddr = string.IsNullOrEmpty(AC1_ID.Text) ? new byte[4] : strToHexByte(AC1_ID.Text);
                SendEnvPack.AC1_Channel = string.IsNullOrEmpty(AC1_passage.Text) ? (byte)0 : Convert.ToByte(AC1_passage.Text);
                SendEnvPack.AC2_IDaddr = string.IsNullOrEmpty(AC2_ID.Text) ? new byte[4] : strToHexByte(AC2_ID.Text);
                SendEnvPack.AC2_Channel = string.IsNullOrEmpty(AC2_passage.Text) ? (byte)0 : Convert.ToByte(AC2_passage.Text);
                SendEnvPack.Checksum = 0x00;
                byte[] bytes = StructHelper.StuctToByte(SendEnvPack);
                SendEnvPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                bytes = StructHelper.StuctToByte(SendEnvPack);
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.AppendText(DateTime.Now.ToString("HH:mm:ss") + ": 发送环境模块映射命令...\r\n");
            }
            else
            {
                MessageBox.Show("请填写正确的MAC地址和指令值", "操作提示");
            }
        }
    }
}

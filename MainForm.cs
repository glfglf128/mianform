using System;
using System.Windows.Forms;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using tftpClient;
using System.Text;
//datatable
using System.Data;

//简易输入框
using Microsoft.VisualBasic;
using System.Runtime.InteropServices;
using StructDemo;
using System.Text.RegularExpressions;
using System.IO;
using System.Data.OleDb;
using CSV2DataTable;
//引入中文
using System.Globalization;
using System.Collections;
using System.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace ISITnetTool
{
    public partial class MainForm: Form
    {


        //创建一个UDP客户端
        UdpClient myUdpClient = new UdpClient();
        //设备数量全局变量
        static     int dev_cont = 0;
        //内部数据表datatable，全局变量，用来保存当前软件搜索添加的设备
        public DataTable dt = new DataTable("DeviceTab");
        //******** 设置回调 
        // 定义委托，这个委托需要获取一个string型参数，返回void
        delegate void AppendStringCallback(byte[] bytes);
        AppendStringCallback appendStringCallback;
        //*********使用的接收端口号
        private int port = 8014;
        private UdpClient udpClient;
        public MainForm()
        {
            InitializeComponent();
            appendStringCallback = new AppendStringCallback(UnpackString);
            //UI初始化
            DEV_listView.SmallImageList = imageList1;
            DEV_listView.FullRowSelect = true;
            DEV_listView.GridLines = true;
            DEV_listView.View = View.Details;
            toolStripStatusLabel3.Text = dev_cont.ToString(); //显示行数
            //datatable列表头初始化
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
            //绑定数表到listview
            DEV_listView.Clear();
            dataTableToListview(dt, DEV_listView);
            DEV_listView.AutoResizeColumns(ColumnHeaderAutoResizeStyle.HeaderSize);//自动调整列的宽度
            //时间显示
            timer1.Start();
        }
        //窗体启动时加载对象
        private void MainForm_Load(object sender, EventArgs e)
        {
            Thread myThread = new Thread(ReceiveData);
            //将线程设为后台运行
            myThread.IsBackground = true;
            myThread.Start();
        }
        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            udpClient.Close();
        }

        /// <summary>
        /// 在后台运行的接收线程
        /// </summary>
        private void ReceiveData()
        {
            //在本机指定的端口接收
            udpClient = new UdpClient(port);
            IPEndPoint remote = null;
            //接收从远程主机发送过来的信息；
            while (true)
            {
                try
                {
                    //关闭udpClient时此句会产生异常
                    byte[] bytes = udpClient.Receive(ref remote);
                    UnpackString(bytes); //将接受到的数据通过委托处理
                    //string str = Encoding.UTF8.GetString(bytes, 0, bytes.Length);
                    //string str = byteToHexStr(bytes);
                    //UnpackString(string.Format(  str + "\r\n"));
                }
                catch
                {
                    //退出循环，结束线程
                    break;
                }
            }
        }

        #region 删除DataTable重复列，类似distinct
        /// <summary>   
        /// 删除DataTable重复列，类似distinct   
        /// </summary>   
        /// <param name="dt">DataTable</param>   
        /// <param name="Field">字段名</param>   
        /// <returns></returns>   
        public static DataTable DeleteSameRow(DataTable dt, string Field)
        {
            ArrayList indexList = new ArrayList();
            // 找出待删除的行索引   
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
            // 排序
            for (int i = indexList.Count - 1; i >= 0; i--)// 根据待删除索引列表删除行  
            {
                int index = Convert.ToInt32(indexList[i]);
                dt.Rows.RemoveAt(index);
            }
            return dt;
        }

        /// <summary>   
        /// 判断数组中是否存在   
        /// </summary>   
        /// <param name="indexList">数组</param>   
        /// <param name="index">索引</param>   
        /// <returns></returns>   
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
        #endregion

        //委托函数解网络接收数据包
        private void UnpackString(byte[] bytes)
        {

            //如果是listView1跨线程调用
            if (DEV_listView.InvokeRequired == true)
            {
                this.Invoke(appendStringCallback, bytes);
            }
            else
            {
                byte[] FrameHead = new byte[7];//包头+指令+datalen
                System.Array.Copy(bytes, 0, FrameHead, 0, FrameHead.Length);
                //搜索反馈处理
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x80)
                {
                    //数据包转换为结构体
                    var s = StructHelper.ByteToStuct<DevInfoPackType>(bytes);
                    //定义一个数据表行处理类dr
                    DataRow dr = dt.NewRow();
                    //更新行内容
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
                    //将DataRow添加到DataTable对象
                    dt.Rows.Add(dr);
                    DataView dv = new DataView(dt);
                    //删除字段重复列    
                    //去重数据
                    dt = DeleteSameRow(dt, "MAC");
                    //对数据过滤，true表示使用distinct方法去重
                    dt = dv.ToTable(true, new string[] {
                        "NetworkType", "DeviceName","HardwareType","NetworkStatus", 
                        "IPaddr","NetMask","Gateway","MAC",
                        "FirmwareVersion", "MQTTserverIP"
                   });
                  
                    //绑定数表到listview
                    //更新UI
                    dataTableToListview(dt, DEV_listView);
                    //本地保存参数表
                    //CSVHelper.SaveToCSV(dt, "DeviceTab.csv", true);
                    //DEV_listView.AutoResizeColumns(ColumnHeaderAutoResizeStyle.HeaderSize);//自动调整列的宽度

                    dev_cont = DEV_listView.Items.Count; //得出行数
                    toolStripStatusLabel3.Text = dev_cont.ToString(); //显示行数
                }

                //读参数反馈处理
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x81)
                {
                    //数据包转换为结构体
                    var s = StructHelper.ByteToStuct<AppParamPackType>(bytes);
                    //更新UI
                    textBox1.Text      = s.appParam.DevInfo.DevAlias.GetString();

                    if (s.appParam.DevInfo.NetState.GetString() == "static")
                    {

                        radioButton6.Checked = true;
                        radioButton5.Checked = false;
                    }
                    else {

                        radioButton6.Checked = false;
                        radioButton5.Checked = true;

                    }
                    //MQTT
                    textBox17.Text   = s.appParam.MQTTorg.GetString(); 	//MQTT组织机构
                    textBox32.Text   = s.appParam.MQTTdeviceID.GetString();//MQTT设备ID
                    textBox20.Text   = s.appParam.DevInfo.MQTT服务器IP.GetString();//MQTT服务器IP地址                                                                   
                    textBox19.Text   = s.appParam.MqttUserName.GetString();//登录MQTT服务器IP的用户名
                    textBox18.Text   = s.appParam.MqttPassWord.GetString();//登录MQTT服务器IP的密码
                    textBox8.Text    = s.appParam.DnsServerAdd.GetString();//dns 服务器地址
                    textBox6.Text    = s.appParam.NtpServerAdd.GetString();//ntp服务器地址
                    //强电开关
                    textBox45.Text = s.appParam.Ctrl_str.Dev1PowDelay_sec.ToString();
                    textBox44.Text = s.appParam.Ctrl_str.Dev2PowDelay_sec.ToString();
                    textBox43.Text = s.appParam.Ctrl_str.Dev3PowDelay_sec.ToString();
                    textBox42.Text = s.appParam.Ctrl_str.Dev4PowDelay_sec.ToString();
                    textBox41.Text = s.appParam.Ctrl_str.Dev5PowDelay_sec.ToString();
                    textBox40.Text = s.appParam.Ctrl_str.Sce1Delay_sec.ToString();
                    textBox38.Text = s.appParam.Ctrl_str.Sce2Delay_sec.ToString();
                    //弱电开关
                    textBox39.Text = s.appParam.Ctrl_str.LockTime_sec.ToString();
                    textBox37.Text = s.appParam.Ctrl_str.AlarmOutTime_sec.ToString();
                    textBox36.Text = s.appParam.Ctrl_str.ExpOutTime_sec.ToString();
                    textBox33.Text = s.appParam.Ctrl_str.PcSwitchTime_sec.ToString();
                    //音量
                    comboBox12.Text = s.appParam.Ctrl_str.AudioDev_DefaultVOL.ToString();  //设备音量
                    comboBox11.Text = s.appParam.Ctrl_str.AudioMic_DefaultVOL.ToString();  //麦克风音量
                    //HDMI-A  默认信号源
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
                    //HDMI-B  默认信号源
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
                    //VGA 默认信号源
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

                    //VGA/HDMI模式选择
                    if (s.appParam.Ctrl_str.SYS_DIS_MODE ==1) { checkBox14.Checked = true; }
                    else { checkBox14.Checked = false; }
                    //投影1串口数据
                    //投影1上课联动选项
                    if (s.appParam.Ctrl_str.Proj_1_str.ClassLinkage == 1)
                    {
                        checkBox15.Checked = true;
                    }
                    else
                    {
                        checkBox15.Checked = false;
                    }
                    //投影1上课联动秒数
                    textBox46.Text = s.appParam.Ctrl_str.Proj_1_str.ClassLinkageSec.ToString();
                    //投影1校验位
                    switch (s.appParam.Ctrl_str.Proj_1_str.ParityCheck)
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
                    //投影1波特率
                    switch (s.appParam.Ctrl_str.Proj_1_str.BaudRate)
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
                    //投影1串口数据1
                    this.textBox49.Text = "";
                    for (int i = 0; i < s.appParam .Ctrl_str.Proj_1_str.SerialData_1_len; i++)
                    {
                        textBox49.Text += s.appParam.Ctrl_str.Proj_1_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //投影1串口数据
                    this.textBox50.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_1_str.SerialData_2_len; i++)
                    {
                        textBox50.Text += s.appParam.Ctrl_str.Proj_1_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    //投影1串口数据3
                    this.textBox47.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_1_str.SerialData_3_len; i++)
                    {
                        textBox47.Text += s.appParam.Ctrl_str.Proj_1_str.SerialData_3[i].ToString("X2") + " ";
                    }
                    //投影1串口数据4
                    this.textBox48.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_1_str.SerialData_4_len; i++)
                    {
                        textBox48.Text += s.appParam.Ctrl_str.Proj_1_str.SerialData_4[i].ToString("X2") + " ";
                    }

                    //投影2串口数据
                    //投影2上课联动选项
                    if (s.appParam.Ctrl_str.Proj_2_str.ClassLinkage == 1)
                    {
                        checkBox16.Checked = true;
                    }
                    else
                    {
                        checkBox16.Checked = false;
                    }
                    //投影2上课联动秒数
                    textBox99.Text = s.appParam.Ctrl_str.Proj_2_str.ClassLinkageSec.ToString();
                    //投影2校验位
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
                    //投影2波特率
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
                    //投影2串口数据1
                    this.textBox97.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_1_len; i++)
                    {
                        textBox97.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //投影2串口数据
                    this.textBox98.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_2_len; i++)
                    {
                        textBox98.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    //投影2串口数据3
                    this.textBox69.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_3_len; i++)
                    {
                        textBox69.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_3[i].ToString("X2") + " ";
                    }
                    //投影2串口数据4
                    this.textBox96.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Proj_2_str.SerialData_4_len; i++)
                    {
                        textBox96.Text += s.appParam.Ctrl_str.Proj_2_str.SerialData_4[i].ToString("X2") + " ";
                    }

                    //扩展通信1
                    //扩展1上课联动选项
                    if (s.appParam.Ctrl_str.Expand_1_str.ClassLinkage == 1)
                    {
                        checkBox20.Checked = true;
                    }
                    else
                    {
                        checkBox20.Checked = false;
                    }
                    //扩展1上课联动秒数
                    textBox105.Text = s.appParam.Ctrl_str.Expand_1_str.ClassLinkageSec.ToString();
                    //扩展1下课联动选项
                    if (s.appParam.Ctrl_str.Expand_1_str.finishClassLinkage == 1)
                    {
                        checkBox19.Checked = true;
                    }
                    else
                    {
                        checkBox19.Checked = false;
                    }
                    //扩展1校验位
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
                    //扩展1波特率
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
                    //扩展1串口数据A
                    this.textBox103.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_1_str.SerialData_1_len; i++)
                    {
                        textBox103.Text += s.appParam.Ctrl_str.Expand_1_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展1串口数据B
                    this.textBox104.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_1_str.SerialData_2_len; i++)
                    {
                        textBox104.Text += s.appParam.Ctrl_str.Expand_1_str.SerialData_2[i].ToString("X2") + " ";
                    }

                    //扩展通信2
                    //扩展2上课联动选项
                    if (s.appParam.Ctrl_str.Expand_2_str.ClassLinkage == 1)
                    {
                        checkBox18.Checked = true;
                    }
                    else
                    {
                        checkBox18.Checked = false;
                    }
                    //扩展2上课联动秒数
                    textBox102.Text = s.appParam.Ctrl_str.Expand_2_str.ClassLinkageSec.ToString();
                    //扩展2下课联动选项
                    if (s.appParam.Ctrl_str.Expand_2_str.finishClassLinkage == 1)
                    {
                        checkBox17.Checked = true;
                    }
                    else
                    {
                        checkBox17.Checked = false;
                    }
                    //扩展2校验位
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
                    //扩展2波特率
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
                    //扩展2串口数据A
                    this.textBox100.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_2_str.SerialData_1_len; i++)
                    {
                        textBox100.Text += s.appParam.Ctrl_str.Expand_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展2串口数据B
                    this.textBox101.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_2_str.SerialData_2_len; i++)
                    {
                        textBox101.Text += s.appParam.Ctrl_str.Expand_2_str.SerialData_2[i].ToString("X2") + " ";
                    }

                    //扩展通信3
                    //扩展3上课联动选项
                    if (s.appParam.Ctrl_str.Expand_3_str.ClassLinkage == 1)
                    {
                        checkBox24.Checked = true;
                    }
                    else
                    {
                        checkBox24.Checked = false;
                    }
                    //扩展3上课联动秒数
                    textBox111.Text = s.appParam.Ctrl_str.Expand_3_str.ClassLinkageSec.ToString();
                    //扩展3下课联动选项
                    if (s.appParam.Ctrl_str.Expand_3_str.finishClassLinkage == 1)
                    {
                        checkBox23.Checked = true;
                    }
                    else
                    {
                        checkBox23.Checked = false;
                    }
                    //扩展3校验位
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
                    //扩展3波特率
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
                    //扩展3串口数据A
                    this.textBox222.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_3_str.SerialData_1_len; i++)
                    {
                        textBox222.Text += s.appParam.Ctrl_str.Expand_3_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展3串口数据B
                    this.textBox223.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_3_str.SerialData_2_len; i++)
                    {
                        textBox223.Text += s.appParam.Ctrl_str.Expand_3_str.SerialData_2[i].ToString("X2") + " ";
                    }

                    //扩展通信4
                    //扩展4上课联动选项
                    if (s.appParam.Ctrl_str.Expand_4_str.ClassLinkage == 1)
                    {
                        checkBox22.Checked = true;
                    }
                    else
                    {
                        checkBox22.Checked = false;
                    }
                    //扩展4上课联动秒数
                    textBox108.Text = s.appParam.Ctrl_str.Expand_4_str.ClassLinkageSec.ToString();
                    //扩展4下课联动选项
                    if (s.appParam.Ctrl_str.Expand_4_str.finishClassLinkage == 1)
                    {
                        checkBox21.Checked = true;
                    }
                    else
                    {
                        checkBox21.Checked = false;
                    }
                    //扩展4校验位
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
                    //扩展4波特率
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
                    //扩展4串口数据A
                    this.textBox224.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_4_str.SerialData_1_len; i++)
                    {
                        textBox224.Text += s.appParam.Ctrl_str.Expand_4_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展4串口数据B
                    this.textBox225.Text = "";
                    for (int i = 0; i < s.appParam.Ctrl_str.Expand_4_str.SerialData_2_len; i++)
                    {
                        textBox225.Text += s.appParam.Ctrl_str.Expand_4_str.SerialData_2[i].ToString("X2") + " ";
                    }
  
                    //IC卡机参数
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
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "设备"+ textBox1.Text + "("+ textBox14.Text + ")" + "读取参数成功!" + "\r\n";
                }
                //写参数反馈处理
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x82)
                {
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " +"设备" + textBox1.Text + "(" + textBox14.Text +")"+"写入参数成功!" + "\r\n";
                }

                //读取录播参数处理（数据--》UI）
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x83)
                {
                    //数据包转换为录播数据结构体
                    var s = StructHelper.ByteToStuct<RecordParamPackType>(bytes);
                    //更新UI
                    //启用录播串口选项
                    if (s.RecordParam.R_RecordUartSwitch == 1)
                    {
                        checkBox27.Checked = true;
                    }
                    else
                    {
                        checkBox27.Checked = false;
                    }

                    //上课联动开录播选项
                    if (s.RecordParam.R_ClassLinkage == 1)
                    {
                        checkBox29.Checked = true;
                    }
                    else
                    {
                        checkBox29.Checked = false;
                    }
                    //上课联动开录播延迟秒数
                    textBox158.Text = s.RecordParam.R_ClassLinkageSec.ToString();
                    //下课联动关闭录播选项
                    if (s.RecordParam.R_ClassfinishLinkage == 1)
                    {
                        checkBox28.Checked = true;
                    }
                    else
                    {
                        checkBox28.Checked = false;
                    }
                    //录播串口奇偶校验校验位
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
                    //录播串口波特率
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
                    //录播开机
                    this.textBox156.Text = "";
                    if (s.RecordParam.R_PowON_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_PowON_Data_len; i++)
                        {
                            textBox156.Text += s.RecordParam.R_PowON_Data[i].ToString("X2") + " ";
                        }
                    }
                    //录播关机
                    this.textBox157.Text = "";
                    if (s.RecordParam.R_PowOFF_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_PowOFF_Data_len; i++)
                        {
                            textBox157.Text += s.RecordParam.R_PowOFF_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始录制命令
                    this.textBox159.Text = "";
                    if (s.RecordParam.R_Start_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Start_Data_len; i++)
                        {
                            textBox159.Text += s.RecordParam.R_Start_Data[i].ToString("X2") + " ";
                        }
                    }
                    //暂停录制命令
                    this.textBox160.Text = "";
                    if (s.RecordParam.R_Suspend_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Suspend_Data_len; i++)
                        {
                            textBox160.Text += s.RecordParam.R_Suspend_Data[i].ToString("X2") + " ";
                        }
                    }
                    //恢复录制命令
                    this.textBox161.Text = "";
                    if (s.RecordParam.R_Recovery_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Recovery_Data_len; i++)
                        {
                            textBox161.Text += s.RecordParam.R_Recovery_Data[i].ToString("X2") + " ";
                        }
                    }
                    //停止复录制命令
                    this.textBox162.Text = "";
                    if (s.RecordParam.R_Stop_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_Stop_Data_len; i++)
                        {
                            textBox162.Text += s.RecordParam.R_Stop_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始直播命令
                    this.textBox167.Text = "";
                    if (s.RecordParam.R_StartLive_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StartLive_Data_len; i++)
                        {
                            textBox167.Text += s.RecordParam.R_StartLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    //停止直播命令
                    this.textBox168.Text = "";
                    if (s.RecordParam.R_StopLive_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StopLive_Data_len; i++)
                        {
                            textBox168.Text += s.RecordParam.R_StopLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始录制反馈命令
                    this.textBox165.Text = "";
                    if (s.RecordParam.R_StartFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StartFeedback_Data_len; i++)
                        {
                            textBox165.Text += s.RecordParam.R_StartFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //暂停录制反馈命令
                    this.textBox166.Text = "";
                    if (s.RecordParam.R_SuspendFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_SuspendFeedback_Data_len; i++)
                        {
                            textBox166.Text += s.RecordParam.R_SuspendFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //恢复录制反馈命令
                    this.textBox164.Text = "";
                    if (s.RecordParam.R_RecoveryFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_RecoveryFeedback_Data_len; i++)
                        {
                            textBox164.Text += s.RecordParam.R_RecoveryFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //停止录制反馈命令
                    this.textBox163.Text = "";
                    if (s.RecordParam.R_StopFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StopFeedback_Data_len; i++)
                        {
                            textBox163.Text += s.RecordParam.R_StopFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始直播反馈命令
                    this.textBox170.Text = "";
                    if (s.RecordParam.R_StartLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StartLiveFeedback_Data_len; i++)
                        {
                            textBox170.Text += s.RecordParam.R_StartLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始直播反馈命令
                    this.textBox169.Text = "";
                    if (s.RecordParam.R_StopLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StopLiveFeedback_Data_len; i++)
                        {
                            textBox169.Text += s.RecordParam.R_StopLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }

                    //自动导播
                    this.textBox171.Text = "";
                    if (s.RecordParam.R_AutoMode_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_AutoMode_Data_len; i++)
                        {
                            textBox171.Text += s.RecordParam.R_AutoMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    //手动导播
                    this.textBox172.Text = "";
                    if (s.RecordParam.R_ManualMode_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ManualMode_Data_len; i++)
                        {
                            textBox172.Text += s.RecordParam.R_ManualMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    //教师画面
                    this.textBox173.Text = "";
                    if (s.RecordParam.R_TeacherPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_TeacherPicture_Data_len; i++)
                        {
                            textBox173.Text += s.RecordParam.R_TeacherPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    //学生画面
                    this.textBox174.Text = "";
                    if (s.RecordParam.R_StudentPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_StudentPicture_Data_len; i++)
                        {
                            textBox174.Text += s.RecordParam.R_StudentPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    //电脑画面
                    this.textBox175.Text = "";
                    if (s.RecordParam.R_ComputerPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ComputerPicture_Data_len; i++)
                        {
                            textBox175.Text += s.RecordParam.R_ComputerPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    //扩展控制1
                    this.textBox176.Text = "";
                    if (s.RecordParam.R_ExtendedControl1_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ExtendedControl1_Data_len; i++)
                        {
                            textBox176.Text += s.RecordParam.R_ExtendedControl1_Data[i].ToString("X2") + " ";
                        }
                    }
                    //扩展控制2
                    this.textBox177.Text = "";
                    if (s.RecordParam.R_ExtendedControl2_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ExtendedControl2_Data_len; i++)
                        {
                            textBox177.Text += s.RecordParam.R_ExtendedControl2_Data[i].ToString("X2") + " ";
                        }
                    }
                    //扩展控制3
                    this.textBox178.Text = "";
                    if (s.RecordParam.R_ExtendedControl3_Data_len <= 32)
                    {
                        for (int i = 0; i < s.RecordParam.R_ExtendedControl3_Data_len; i++)
                        {
                            textBox178.Text += s.RecordParam.R_ExtendedControl3_Data[i].ToString("X2") + " ";
                        }
                    }
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "设备" + textBox1.Text + "(" + textBox14.Text + ")" + "读出录播参数成功!" + "\r\n";
                }
                //写录播参数处理
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x84)
                {
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "设备" + textBox1.Text + "(" + textBox14.Text + ")" + "写入录播参数成功!" + "\r\n";
                }

                //读本地zigbee模块ID
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xCA)
                {
                    //数据包转换为结构体
                    var s = StructHelper.ByteToStuct<ZigbeeInfoPackType>(bytes);
                    //转换为协调器ID
                    textBox106.Text = s.CMDstr[0].ToString()+s.CMDstr[1].ToString()+s.CMDstr[2].ToString()+s.CMDstr[3].ToString();
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "读取本地ZIGBEE协调器信息成功" + "\r\n";
                }

                //读远端zigbee模块ID
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xCB)
                {
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " +  "读取远端ZIGBEE模块信息成功" + "\r\n";
                }
                //绑定模块到协调器
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xCD)
                {
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "绑定远端模块到本地协调器成功" + "\r\n";
                }
                //写环境映射
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0xA0)
                {
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "写环境映射命令成功" + "\r\n";
                }



                //读网络唤醒MAC
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x85)
                {
                    //数据包转换为结构体
                    var s = StructHelper.ByteToStuct<WOLCInfoPackType>(bytes);
                    //转换为xx-xx-xx-xx-xx-xx格式字符
                    textBox109.Text = "";
                    for (int i = 0; i < 5; i++)
                    {
                        textBox109.Text += s.WolMACaddr[i].ToString("X2") + "-";
                    }
                    textBox109.Text += s.WolMACaddr[5].ToString("X2");


                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "读取网络唤醒MAC成功" + "\r\n";
                }

                //写网络唤醒MAC反馈处理
                if (FrameHead[0] == 0xaa && FrameHead[1] == 0xbb && FrameHead[2] == 0xcc && FrameHead[3] == 0xdd && FrameHead[4] == 0x86)
                {
                    //操作记录
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "设备" + textBox1.Text + "(" + textBox14.Text + ")" + "写入网络唤醒MAC成功!" + "\r\n";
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
        ////字节数组转16进制字符串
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

        ///累加和校验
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

        //搜索设备按键
        private void button_Search(object sender, EventArgs e)
        {
            //先清空数据，保证表中都是最新设备
            //dt.Clear();  //清空数据表
            //DEV_listView.Items.Clear();     //清空ListView内容

            //1.创建UDPclient并指定本机特定端口
            UdpClient myUdpClient = new UdpClient();
            try
            {

                //// 阻塞界面操作
                //this.Enabled = false;

                //// 进行3次搜索
                //for (int i = 0; i < 3; i++)
                //{
                    // 执行搜索操作

                    //设备数量清零
                    dev_cont = 0;
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "设备搜索中,请稍等 ..." + "\r\n";
                    //配置访问的IP地址，端口     
                    IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                    SearchPackageType SearchPack;
                    //包头赋值
                    SearchPack.Head = new byte[4];
                    SearchPack.Head[0] = 0xaa;
                    SearchPack.Head[1] = 0xbb;
                    SearchPack.Head[2] = 0xcc;
                    SearchPack.Head[3] = 0xdd;
                    //指令
                    SearchPack.Command = 0x00;
                    //MAC
                    SearchPack.MacID = new byte[6];
                    for (int j = 0; j < 6; j++) { SearchPack.MacID[j] = 0xff; } //初始化MAC地址
                                                                                //数据长度
                    SearchPack.DataLen = new byte[2];
                    SearchPack.CommandData = "ISITsearch".GetFixLengthChar(10);
                    SearchPack.DataLen[0] = 0;
                    SearchPack.DataLen[1] = Convert.ToByte(SearchPack.CommandData.Length);
                    //计算校验和
                    SearchPack.Checksum = 0x00;  //校验和先初始化
                                                 //将参数结构反序列化为数组，方便计算校验和        
                    byte[] bytes = StructHelper.StuctToByte(SearchPack);
                    SearchPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                    //再次反序列化为数组
                    bytes = StructHelper.StuctToByte(SearchPack);
                    //广播发送数组
                    myUdpClient.Send(bytes, bytes.Length, local);

                //    // 可以在每次搜索之间添加一些延迟，避免搜索操作过于频繁
                //    System.Threading.Thread.Sleep(1000); // 1秒延迟
                //}

                //// 恢复界面操作
                //this.Enabled = true;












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
        //添加设备按键
        private void button2_Click(object sender, EventArgs e)
        {

            string str = Interaction.InputBox("添加已知IP地址中控设备", "添加设备", "192.168.1.222", -1, -1);
            //1添加IP地址合法判断

            //2.判断IP地址是否合法
            if (true == IsRightIP(str))
            {
                //3.与该IP通讯单播，验证该IP是否是合法设备。
                //1.创建UDPclient并指定本机特定端口
                UdpClient myUdpClient = new UdpClient();
                try
                {
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "添加设备中 ..." + "\r\n";
                    //配置访问的IP地址，端口     
                    IPEndPoint local = new IPEndPoint(IPAddress.Parse(str), int.Parse("8015"));
                    //组包
                    SearchPackageType SearchPack;
                    SearchPack.Head = new byte[4];
                    SearchPack.Head[0] = 0xaa;
                    SearchPack.Head[1] = 0xbb;
                    SearchPack.Head[2] = 0xcc;
                    SearchPack.Head[3] = 0xdd;
                    //指令
                    SearchPack.Command = 0x00;
                    //MAC
                    SearchPack.MacID = new byte[6];
                    for (int i = 0; i < 6; i++) { SearchPack.MacID[i] = 0xff; } //初始化MAC地址
                                                                                //数据长度
                    SearchPack.DataLen = new byte[2];
                    SearchPack.CommandData = "ISITsearch".GetFixLengthChar(10);
                    SearchPack.DataLen[0] = 0;
                    SearchPack.DataLen[1] = Convert.ToByte(SearchPack.CommandData.Length);
                    //计算校验和
                    SearchPack.Checksum = 0x00;  //校验和先初始化
                                                 //将参数结构反序列化为数组，方便计算校验和        
                    byte[] bytes = StructHelper.StuctToByte(SearchPack);
                    SearchPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                    //再次反序列化为数组
                    bytes = StructHelper.StuctToByte(SearchPack);
                    //广播发送数组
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

                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "IP地址不合法" + "\r\n";

            }
            
        }

        ///
        /// 判断ip地址是否正确，正确返回true 错误false
        ///

        /// 需要判断的字符串(IP地址)
        /// TRUE OR FALSE
        private bool IsRightIP(string strLocalIP)
        {
            bool bFlag = false;
            bool Result = true;
            Regex regex = new Regex("^[0-9]{1,3}.[0-9]{1,3}.[0-9]{1,3}.[0-9]{1,3}$");
            bFlag = regex.IsMatch(strLocalIP);
            if (bFlag == true)
            {
                string[] strTemp = strLocalIP.Split(new char[] { '.' });
                int nDotCount = strTemp.Length - 1; //字符串中.的数量，若.的数量小于3，则是非法的ip地址
                if (3 == nDotCount)//判断 .的数量
                {
                    for (int i = 0; i < strTemp.Length; i++)
                    {
                        if (Convert.ToInt32(strTemp[i]) > 255)   //大于255不符合返回false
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
                //输入非数字则提示，不符合IP格式
                //MessageBox.Show("不符合IP格式");
                Result = false;
            }
            return Result;
        }
        /// 删除设备按钮
        /// TRUE OR FALSE
        private void button39_Click(object sender, EventArgs e)
        {
            //删除设备按键
            int Index = 0;
            if (this.DEV_listView.SelectedItems.Count > 0)
            {
                DialogResult result = MessageBox.Show("您确认删除选中设备吗？", "操作提示", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    //删除界面数据
                    //Index = this.DEV_listView.SelectedItems[0].Index;//取当前选中项的index,SelectedItems[0]这必须为0       
                    //DEV_listView.Items[Index].Remove();
                    //删除datatab数据

                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "删除设备！" + "\r\n";
                }
            }
            else
            {
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "你没选中任何设备！" + "\r\n";
            }
        }
        /// 升级设备按钮
        /// TRUE OR FALSE
        private void button4_Click(object sender, EventArgs e)
        {
            //升级设备按键
            //遍历listView1

            Program.dt2 = dt; //传递表
            UpdateForm fm4 = new UpdateForm(DEV_listView);
            //fm4.ShowDialog();
            fm4.Show();
        }


        public DataSet getData()
        {
            //打开文件

            OpenFileDialog file = new OpenFileDialog();
            file.Filter = "Excel(*.xls)|*.xls";
            file.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            file.Multiselect = false;
            if (file.ShowDialog() == DialogResult.Cancel)
                return null;
            //判断文件后缀
            var path = file.FileName;
            string fileSuffix = System.IO.Path.GetExtension(path);
            if (string.IsNullOrEmpty(fileSuffix))
                return null;
            using (DataSet ds = new DataSet())

            {

                //判断Excel文件是2003版本还是2007版本

                string connString = "";

                if (fileSuffix == ".xls")

                    connString = "Provider=Microsoft.Jet.OLEDB.4.0;" + "Data Source=" + path + ";" + ";Extended Properties=\"Excel 8.0;HDR=YES;IMEX=1\"";

                else

                    connString = "Provider=Microsoft.ACE.OLEDB.12.0;" + "Data Source=" + path + ";" + ";Extended Properties=\"Excel 12.0;HDR=YES;IMEX=1\"";

                //读取文件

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
            //使richtextbox组件每次都显示最新的字符数据
            richTextBox1.SelectionStart = richTextBox1.Text.Length;
            richTextBox1.ScrollToCaret();
        }
        //让listview失去焦点后，选中的还是蓝色
        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
        //鼠标双击listview表格,获取当前数据
        private void listView1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (this.DEV_listView.FocusedItem != null)//这个if必须的，不然会得到值但会报错  
            {

            }
        }
        //自动按表头排序
        private void listView1_ColumnClick(object sender, ColumnClickEventArgs e)
        {

        }
        private void toolStripStatusLabel2_Click(object sender, EventArgs e)
        {

        }

        private void toolStripStatusLabel2_Click_1(object sender, EventArgs e)
        {

        }

        /// <summary>
          /// 在ListView 控件中显示 DataTable的数据;
          /// </summary> 
        public static void dataTableToListview(DataTable dt, System.Windows.Forms.ListView lv)
        {
            //lv.Clear();
            lv.View = View.Details;
            lv.GridLines = true;//显示网格线
            lv.Items.Clear();//所有的项
            lv.Columns.Clear();//标题
            lv.AllowColumnReorder = true;//用户可以调整列的位置
            lv.GridLines = true;
            lv.BeginUpdate(); //更新UI前，先使用本句防止闪烁
            int RowCount, ColCount, i, j;
            DataRow dr = null;

            if (dt == null) return;
            RowCount = dt.Rows.Count;
            ColCount = dt.Columns.Count;
            ////添加列标题名
            for (i = 0; i < ColCount; i++)
            {
                lv.Columns.Add(dt.Columns[i].Caption.Trim(), lv.Width / ColCount, HorizontalAlignment.Left);
            }

            if (RowCount == 0) return;

            for (i = 0; i < RowCount; i++)
            {
                dr = dt.Rows[i];
                lv.Items.Add(dr[0].ToString().Trim());
                lv.AutoResizeColumns(ColumnHeaderAutoResizeStyle.HeaderSize);//自动调整列的宽度
                for (j = 1; j < ColCount; j++)
                {
                    lv.Items[i].SubItems.Add((string)dr[j].ToString().Trim());
                }

            }
            lv.EndUpdate(); //更新UI前，先使用本句防止闪烁

         
        }
        class ListViewNF : System.Windows.Forms.ListView
        {
            public ListViewNF()
            {
                // 开启双缓冲
                this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

                // Enable the OnNotifyMessage event so we get a chance to filter out 
                // Windows messages before they get to the form's WndProc
                this.SetStyle(ControlStyles.EnableNotifyMessage, true);
            }

            protected override void OnNotifyMessage(Message m)
            {
                //Filter out the WM_ERASEBKGND message
                if (m.Msg != 0x14)
                {
                    base.OnNotifyMessage(m);
                }

            }


        }



        /// <summary>
        /// ListView反向填充DataTable数据项
        /// </summary>
        /// <param name="lv">ListView控件</param>
        /// <param name="dt">DataTable</param>
        static public void listViewToDataTable(System.Windows.Forms.ListView lv, DataTable dt)
        {
            DataRow dr;
            dt.Clear();
            dt.Columns.Clear();
            for (int k = 0; k < lv.Columns.Count; k++)
            {
                dt.Columns.Add(lv.Columns[k].Text.Trim().ToString());//生成DataTable列头
            }
            for (int i = 0; i < lv.Items.Count; i++)
            {
                dr = dt.NewRow();
                for (int j = 0; j < lv.Columns.Count; j++)
                {
                    dr[j] = lv.Items[i].SubItems[j].Text.Trim();
                }
                dt.Rows.Add(dr);//每行内容
            }
        }


        /// <summary>
        /// 将IPv4格式的字符串转换为int型表示
        /// </summary>
        /// <param name="strIPAddress">IPv4格式的字符</param>
        /// <returns></returns>
        public static int IPToNumber(string strIPAddress)
        {
            //将目标IP地址字符串strIPAddress转换为数字   
            string[] arrayIP = strIPAddress.Split('.');
            int sip1 = Int32.Parse(arrayIP[0]);
            int sip2 = Int32.Parse(arrayIP[1]);
            int sip3 = Int32.Parse(arrayIP[2]);
            int sip4 = Int32.Parse(arrayIP[3]);
            int tmpIpNumber;
            tmpIpNumber = (sip1 << 24) + (sip2 << 16) + (sip3 << 8) + sip4;
            return tmpIpNumber;
        }


        /// <summary>
        /// 将byte型表示的IP还原成正常IPv4格式字符。
        /// </summary>/// <param name="intIPAddress">
        /// int型表示的IP
        ///</param>
        /// <returns></returns>
        public static string NumberToIP(byte[] intIPAddress)
        {
            return string.Format("{3}.{2}.{1}.{0}", intIPAddress[3], intIPAddress[2], intIPAddress[1], intIPAddress[0]);
        }
        public static string NumberToMAC(byte[] MACAddress)
        {
            return string.Format("{5}.{4}.{3}.{2}.{1}.{0}", MACAddress[5], MACAddress[4],MACAddress[3], MACAddress[2], MACAddress[1], MACAddress[0]);
        }
        //双击listViews事件处理
        private void listView1_DoubleClick(object sender, EventArgs e)
        {
            //设备名称
            label_DevName.Text  = this.DEV_listView.FocusedItem.SubItems[1].Text; //设备名称
            textBox1.Text = this.DEV_listView.FocusedItem.SubItems[1].Text; //设备名称
            //IP地址
            textBox16.Text = this.DEV_listView.FocusedItem.SubItems[4].Text; //IP
            textBox15.Text = this.DEV_listView.FocusedItem.SubItems[5].Text; //掩码
            textBox12.Text = this.DEV_listView.FocusedItem.SubItems[6].Text; //网关
            //mac
            textBox14.Text = this.DEV_listView.FocusedItem.SubItems[7].Text; //MAC
            //添加双击后，自动发送读参数功能
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //读参数指令
                SendReadParaPack.Command = 0x01;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadParameters".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }



        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            DateTime dt = DateTime.Now; // 声明一个DateTime的对象；
            //获取当前的日期；
            string strDate = dt.ToLongDateString().ToString();
            // 获取当前的时间；
            string strTime = dt.ToLongTimeString().ToString();
            // 用控件显示出来；
            sysetmTime.Text = strDate + "  " + strTime;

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
        //复位中控按钮
        private void button8_Click_1(object sender, EventArgs e)
        {

        }
        //读参数按钮
        private void button6_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //读参数指令
                SendReadParaPack.Command = 0x01;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text .Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadParameters".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length  - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
            }
            else {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //写参数按钮
        private void button5_Click(object sender, EventArgs e)
        {
            //选中一个网络设备，这里用mac地址区分设备
            if (textBox14.Text != "")
            {
                DialogResult result = MessageBox.Show("您确认写当前参数到"+ textBox1.Text + "(" + textBox14.Text + ")"+"设备么？", "写参数", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    //配置访问的IP地址，端口
                    IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                    //参数封包
                    AppParamPackType RedParaPack;
                    //数据封装
                    //包头
                    RedParaPack.Head = new byte[4];
                    RedParaPack.Head[0] = 0xaa;
                    RedParaPack.Head[1] = 0xbb;
                    RedParaPack.Head[2] = 0xcc;
                    RedParaPack.Head[3] = 0xdd;
                    ///写指令
                    RedParaPack.Command = 0x02;
                    //设备MAC
                    RedParaPack.MacID = new byte[6];
                    string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                    byte[] macArray = strToHexByte(macStrProc);//转换为数值
                    Array.Copy(macArray, RedParaPack.MacID, macArray.Length);


                    // 数据长度
                    int datalen = Marshal.SizeOf(typeof(AppParamDataType));
                    byte[] lenbyte = BitConverter.GetBytes(datalen);
                    RedParaPack.DataLen = new byte[2];
                    RedParaPack.DataLen[0] = lenbyte[0];
                    RedParaPack.DataLen[1] = lenbyte[1];

                    //devinfo
                    /// <summary>
                    /// devinfo
                    /// </summary>
                    RedParaPack.appParam.DevInfo.DevAlias = textBox1.Text.GetFixLengthChar(20);//设备名称
                    RedParaPack.appParam.DevInfo.HardName = new char[10];  //硬件类型，先忽略
                    //静态IP
                    if (radioButton6.Checked == true)
                    {
                        RedParaPack.appParam.DevInfo.NetState = "static".GetFixLengthChar(10);
                    }
                    //动态IP
                    else if (radioButton5.Checked == true)
                    {
                        RedParaPack.appParam.DevInfo.NetState = "dynamic".GetFixLengthChar(10);
                    }
                    //若两项未选，就默认为静态IP
                    else {
                        RedParaPack.appParam.DevInfo.NetState = "static".GetFixLengthChar(10);
                    }
                    RedParaPack.appParam.DevInfo.IPadd = textBox16.Text.GetFixLengthChar(15);         //textBox16
                    RedParaPack.appParam.DevInfo.NetMask = textBox15.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.DevInfo.GatewayAdd = textBox12.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.DevInfo.PhyAdd = textBox14.Text.GetFixLengthChar(18);
                    RedParaPack.appParam.DevInfo.AppVersion = new char[24]; //app版本，先忽略
                    RedParaPack.appParam.DevInfo.MQTT服务器IP = textBox20.Text.GetFixLengthChar(17); ; //mqtt 服务器地址
                                                                                                                    /// <summary>
                                                                                                                    /// MQTT,dns,ntp
                                                                                                                    /// </summary>
                    RedParaPack.appParam.MQTTorg      = textBox17.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.MQTTdeviceID = textBox32.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.MqttUserName = textBox19.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.MqttPassWord = textBox18.Text.GetFixLengthChar(20);
                    RedParaPack.appParam.DnsServerAdd = textBox8.Text.GetFixLengthChar(15);
                    RedParaPack.appParam.NtpServerAdd = textBox6.Text.GetFixLengthChar(15);
                    /// <summary>
                    ///强电控制开关
                    /// </summary>
                    RedParaPack.appParam.Ctrl_str.Dev1PowDelay_sec = Convert.ToByte(textBox45.Text);
                    RedParaPack.appParam.Ctrl_str.Dev2PowDelay_sec = Convert.ToByte(textBox44.Text);
                    RedParaPack.appParam.Ctrl_str.Dev3PowDelay_sec = Convert.ToByte(textBox43.Text);
                    RedParaPack.appParam.Ctrl_str.Dev4PowDelay_sec = Convert.ToByte(textBox42.Text);
                    RedParaPack.appParam.Ctrl_str.Dev5PowDelay_sec = Convert.ToByte(textBox41.Text);
                    RedParaPack.appParam.Ctrl_str.Sce1Delay_sec = Convert.ToByte(textBox40.Text);
                    RedParaPack.appParam.Ctrl_str.Sce2Delay_sec = Convert.ToByte(textBox38.Text);
                    /// <summary>
                    ///弱电控制开关
                    /// </summary>
                    RedParaPack.appParam.Ctrl_str.LockTime_sec = Convert.ToByte(textBox39.Text);
                    RedParaPack.appParam.Ctrl_str.AlarmOutTime_sec = Convert.ToByte(textBox37.Text);
                    RedParaPack.appParam.Ctrl_str.ExpOutTime_sec = Convert.ToByte(textBox36.Text);
                    RedParaPack.appParam.Ctrl_str.PcSwitchTime_sec = Convert.ToByte(textBox33.Text);
                    /// <summary>
                    ///音，视频初始值
                    /// </summary>
                    RedParaPack.appParam.Ctrl_str.AudioDev_DefaultVOL = Convert.ToByte(comboBox12.Text);
                    RedParaPack.appParam.Ctrl_str.AudioMic_DefaultVOL = Convert.ToByte(comboBox11.Text);
                    //HDMI1初始状态
                    if (radioButton14.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 1; }
                    else if(radioButton15.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 2; }
                    else if(radioButton17.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 3; }
                    else if (radioButton16.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 4; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaA = 0; }
                    //HDMI2初始状态
                    if (radioButton13.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 1; }
                    else if (radioButton12.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 2; }
                    else if (radioButton11.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 3; }
                    else if (radioButton10.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 4; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaB = 0; }
                    //VGA初始状态
                    if (radioButton7.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 1; }
                    else if (radioButton8.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 2; }
                    else if (radioButton9.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 3; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DefaultSignaVGA = 0; }
                    //VGA/HDMI模式选择
                    if (checkBox14.Checked) { RedParaPack.appParam.Ctrl_str.SYS_DIS_MODE = 1; }
                    else { RedParaPack.appParam.Ctrl_str.SYS_DIS_MODE = 0; }
                    /// <summary>
                    ///投影1串口数据
                    /// </summary>
                    // 联动状态
                    if (checkBox15.Checked) { RedParaPack.appParam.Ctrl_str.Proj_1_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_1_str.ClassLinkage = 0; }
                    //联动秒数
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.ClassLinkageSec = Convert.ToByte(textBox46.Text);
                    //奇偶校验
                    if (comboBox14.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 1; }
                    else if(comboBox14.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 2; }
                    else if(comboBox14.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    //波特率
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
                    //投影1 投影开数据
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_1 = new byte[20];
                    string m1 = Regex.Replace(this.textBox49.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array1 = strToHexByte(m1);//转换为数值
                    Array.Copy(array1, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_1, array1.Length);
                    byte[] len1 = ConvertHex(array1.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_1_len = len1[0];   //取低位
                                                                                           //投影1 投影关数据
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_2 = new byte[20];
                    string m2 = Regex.Replace(this.textBox50.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array2 = strToHexByte(m2);//转换为数值
                    Array.Copy(array2, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_2, array2.Length);
                    byte[] len2 = ConvertHex(array2.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_2_len = len2[0];   //取低位
                                                                                           //投影1 HDMI1串口码
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_3 = new byte[20];
                    string m3 = Regex.Replace(this.textBox47.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array3 = strToHexByte(m3);//转换为数值
                    Array.Copy(array3, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_3, array3.Length);
                    byte[] len3 = ConvertHex(array3.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_3_len = len3[0];   //取低位
                                                                                           //投影1 HDMI2串口码
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_4 = new byte[20];
                    string m4 = Regex.Replace(this.textBox48.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array4 = strToHexByte(m4);//转换为数值
                    Array.Copy(array4, RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_4, array4.Length);
                    byte[] len4 = ConvertHex(array4.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_1_str.SerialData_4_len = len4[0];   //取低位
                  /// <summary>
                                                                                           ///投影2串口数据
                                                                                           /// </summary>
                    // 联动状态
                    if (checkBox16.Checked) { RedParaPack.appParam.Ctrl_str.Proj_2_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_2_str.ClassLinkage = 0; }
                    //联动秒数
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.ClassLinkageSec = Convert.ToByte(textBox99.Text);
                    //奇偶校验
                    if (comboBox19.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 1; }
                    else if (comboBox19.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 2; }
                    else if (comboBox19.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    //波特率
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
                    //投影2串口1数据
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_1 = new byte[20];
                    string m21 = Regex.Replace(this.textBox97.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array21 = strToHexByte(m21);//转换为数值
                    Array.Copy(array21, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_1, array21.Length);
                    byte[] len21 = ConvertHex(array21.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_1_len = len21[0];   //取低位
                                                                                            //投影2串口2数据
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_2 = new byte[20];
                    string m22 = Regex.Replace(this.textBox98.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array22 = strToHexByte(m22);//转换为数值
                    Array.Copy(array22, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_2, array22.Length);
                    byte[] len22 = ConvertHex(array22.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_2_len = len22[0];   //取低位
                                                                                            //投影2串口3数据
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_3 = new byte[20];
                    string m23 = Regex.Replace(this.textBox69.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array23 = strToHexByte(m23);//转换为数值
                    Array.Copy(array23, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_3, array23.Length);
                    byte[] len23 = ConvertHex(array23.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_3_len = len23[0];   //取低位
                                                                                            //投影2串口4数据
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_4 = new byte[20];
                    string m24 = Regex.Replace(this.textBox96.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array24 = strToHexByte(m24);//转换为数值
                    Array.Copy(array24, RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_4, array24.Length);
                    byte[] len24 = ConvertHex(array24.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Proj_2_str.SerialData_4_len = len24[0];   //取低位
                                                                                            /// <summary>
                                                                                            ///扩展1串口数据
                                                                                            /// </summary>


                    // 联动状态
                    if (checkBox20.Checked) { RedParaPack.appParam.Ctrl_str.Expand_1_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_1_str.ClassLinkage = 0; }
                    //联动秒数
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.ClassLinkageSec = Convert.ToByte(textBox105.Text);
                    //下课联动选项
                    if (checkBox19.Checked) { RedParaPack.appParam.Ctrl_str.Expand_1_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_1_str.finishClassLinkage = 0; }
                    //奇偶校验
                    if (comboBox23.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 1; }
                    else if (comboBox23.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 2; }
                    else if (comboBox23.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    //波特率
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

                    //扩展1数据A
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_1 = new byte[20];
                    string m31 = Regex.Replace(this.textBox103.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array31 = strToHexByte(m31);//转换为数值
                    Array.Copy(array31, RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_1, array31.Length);
                    byte[] len31 = ConvertHex(array31.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_1_len = len31[0];   //取低位
                                                                                              //扩展1数据B
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_2 = new byte[20];
                    string m32 = Regex.Replace(this.textBox104.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array32 = strToHexByte(m32);//转换为数值
                    Array.Copy(array32, RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_2, array32.Length);
                    byte[] len32 = ConvertHex(array32.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_1_str.SerialData_2_len = len32[0];   //取低位

                    /// <summary>
                    ///扩展2串口
                    /// </summary>
                    // 联动状态
                    if (checkBox18.Checked) { RedParaPack.appParam.Ctrl_str.Expand_2_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_2_str.ClassLinkage = 0; }
                    //联动秒数
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.ClassLinkageSec = Convert.ToByte(textBox102.Text);
                    //下课联动选项
                    if (checkBox17.Checked) { RedParaPack.appParam.Ctrl_str.Expand_2_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_2_str.finishClassLinkage = 0; }
                    //奇偶校验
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
                    //扩展2数据A
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_1 = new byte[20];
                    string m41 = Regex.Replace(this.textBox100.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array41 = strToHexByte(m41);//转换为数值
                    Array.Copy(array41, RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_1, array41.Length);
                    byte[] len41 = ConvertHex(array41.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_1_len = len41[0];   //取低位
                                                                                              //扩展2数据B
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_2 = new byte[20];
                    string m42 = Regex.Replace(this.textBox101.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array42 = strToHexByte(m42);//转换为数值
                    Array.Copy(array42, RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_2, array42.Length);
                    byte[] len42 = ConvertHex(array42.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_2_str.SerialData_2_len = len42[0];   //取低位

                    /// <summary>
                    ///扩展3串口
                    /// </summary>
                    // 联动状态
                    if (checkBox24.Checked) { RedParaPack.appParam.Ctrl_str.Expand_3_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_3_str.ClassLinkage = 0; }
                    //联动秒数
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.ClassLinkageSec = Convert.ToByte(textBox111.Text);
                    //下课联动选项
                    if (checkBox23.Checked) { RedParaPack.appParam.Ctrl_str.Expand_3_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_3_str.finishClassLinkage = 0; }
                    //奇偶校验
                    if (comboBox27.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 1; }
                    else if (comboBox27.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 2; }
                    else if (comboBox27.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    //波特率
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
                    //扩展3串口数据A
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_1 = new byte[20];
                    string m51 = Regex.Replace(textBox222.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array51 = strToHexByte(m51);//转换为数值
                    Array.Copy(array51, RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_1, array51.Length);
                    byte[] len51 = ConvertHex(array51.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_1_len = len51[0];   //取低位
                                                                                              //扩展3串口数据B
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_2 = new byte[20];
                    string m52 = Regex.Replace(textBox223.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array52 = strToHexByte(m52);//转换为数值
                    Array.Copy(array52, RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_2, array52.Length);
                    byte[] len52 = ConvertHex(array52.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_3_str.SerialData_2_len = len52[0];   //取低位
                                                                                              /// <summary>
                                                                                              ///扩展4串口
                                                                                              /// </summary>
                    // 联动状态
                    if (checkBox22.Checked) { RedParaPack.appParam.Ctrl_str.Expand_4_str.ClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_4_str.ClassLinkage = 0; }
                    //联动秒数
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.ClassLinkageSec = Convert.ToByte(textBox108.Text);
                    //下课联动选项
                    if (checkBox21.Checked) { RedParaPack.appParam.Ctrl_str.Expand_4_str.finishClassLinkage = 1; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_4_str.finishClassLinkage = 0; }
                    //奇偶校验
                    if (comboBox25.Text == "奇校验") { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 1; }
                    else if (comboBox25.Text == "偶校验") { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 2; }
                    else if (comboBox25.Text == "无校验") { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    else { RedParaPack.appParam.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    //波特率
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
                    //扩展4串口数据A
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_1 = new byte[20];
                    string m61 = Regex.Replace(this.textBox224.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array61 = strToHexByte(m61);//转换为数值
                    Array.Copy(array61, RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_1, array61.Length);
                    byte[] len61 = ConvertHex(array61.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_1_len = len61[0];   //取低位
                                                                                              //扩展4串口数据B
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_2 = new byte[20];
                    string m62 = Regex.Replace(this.textBox225.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array62 = strToHexByte(m62);//转换为数值
                    Array.Copy(array62, RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_2, array62.Length);
                    byte[] len62 = ConvertHex(array62.Length);//获取int型长度
                    RedParaPack.appParam.Ctrl_str.Expand_4_str.SerialData_2_len = len62[0];   //取低位

                    /// <summary>
                    ///IC卡参数
                    /// </summary>
                    if (comboBox28.Text == "试运行模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 0; } //试运行
                    else if (comboBox28.Text == "一卡通模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 1; } //一卡通
                    else if (comboBox28.Text == "网络课表模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 2; } //网络课表模式
                    else if (comboBox28.Text == "离线课表模式") { RedParaPack.appParam.Ctrl_str.IcCardMode = 3; } //离线课表模式

                    else { RedParaPack.appParam.Ctrl_str.IcCardMode = 0; }

                    //校验和
                    RedParaPack.Checksum = 0x00;  //校验和先初始化
                                                  //将参数结构反序列化为数组        
                    byte[] bytes = StructHelper.StuctToByte(RedParaPack);
                    RedParaPack.Checksum = GetByteArrayChecksum(bytes, (bytes.Length - 1));
                    //再次反序列化为数组
                    bytes = StructHelper.StuctToByte(RedParaPack);
                    //广播发送数组
                    myUdpClient.Send(bytes, bytes.Length, local);
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "写参数..." + "\r\n";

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
        //双击全选
        private void textBox28_DoubleClick(object sender, EventArgs e)
        {
            textBox49.SelectAll();
        }


        /// <summary> 
        /// 字符串转16进制字节数组 
        /// </summary> 
        /// <param name="hexString"></param> 
        /// <returns></returns> 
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

        /// <summary>
        /// 字符串数组转换整形数组
        /// </summary>
        /// <param name="Content">字符串数组</param>
        /// <returns></returns>
        public static int[] ToIntArray(string[] Content)
        {
            int[] c = new int[Content.Length];
            for (int i = 0; i < Content.Length; i++)
            {
                c[i] = Convert.ToInt32(Content[i].ToString());
            }
            return c;
        }
    
        /// <summary>
        /// 字符串转16进制字节数组
        /// </summary>
        /// <param name="hexString"></param>
        /// <returns></returns>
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
            hex[1] = (byte)((velocity >> 8) & 0xff);   //先右移再与操作
            hex[2] = (byte)((velocity >> 16) & 0xff);
            hex[3] = (byte)((velocity >> 24) & 0xff);
            return hex;
        }
        //存储UI参数为文件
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
                    //mqtt参数保存
                        ts.DevInfo.MQTT服务器IP = textBox20.Text.GetFixLengthChar(17); //MQTT服务器IP
                        ts.MQTTorg = textBox17.Text.GetFixLengthChar(20);
                        ts.MQTTdeviceID = textBox32.Text.GetFixLengthChar(20);
                        ts.MqttUserName = textBox19.Text.GetFixLengthChar(20);
                        ts.MqttPassWord = textBox18.Text.GetFixLengthChar(20);
                        ts.DnsServerAdd = textBox8.Text.GetFixLengthChar(15);
                        ts.NtpServerAdd = textBox6.Text.GetFixLengthChar(15);

                    /// <summary>
                    ///强电控制开关
                    /// </summary>
                    ts.Ctrl_str.Dev1PowDelay_sec = Convert.ToByte(textBox45.Text);
                    ts.Ctrl_str.Dev2PowDelay_sec = Convert.ToByte(textBox44.Text);
                    ts.Ctrl_str.Dev3PowDelay_sec = Convert.ToByte(textBox43.Text);
                    ts.Ctrl_str.Dev4PowDelay_sec = Convert.ToByte(textBox42.Text);
                    ts.Ctrl_str.Dev5PowDelay_sec = Convert.ToByte(textBox41.Text);
                    ts.Ctrl_str.Sce1Delay_sec    = Convert.ToByte(textBox40.Text);
                    ts.Ctrl_str.Sce2Delay_sec    = Convert.ToByte(textBox38.Text);
                    /// <summary>
                    ///弱电控制开关
                    /// </summary>
                    ts.Ctrl_str.LockTime_sec     = Convert.ToByte(textBox39.Text);
                    ts.Ctrl_str.AlarmOutTime_sec = Convert.ToByte(textBox37.Text);
                    ts.Ctrl_str.ExpOutTime_sec   = Convert.ToByte(textBox36.Text);
                    ts.Ctrl_str.PcSwitchTime_sec = Convert.ToByte(textBox33.Text);
                    /// <summary>
                    ///音，视频初始值
                    /// </summary>
                    ts.Ctrl_str.AudioDev_DefaultVOL = Convert.ToByte(comboBox12.Text);
                    ts.Ctrl_str.AudioMic_DefaultVOL = Convert.ToByte(comboBox11.Text);


                    //HDMI1初始状态
                    if (radioButton14.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 1; }
                        else if (radioButton15.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 2; }
                        else if (radioButton17.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 3; }
                        else if (radioButton16.Checked) { ts.Ctrl_str.SYS_DefaultSignaA = 4; }
                        else { ts.Ctrl_str.SYS_DefaultSignaA = 0; }
                    //HDMI2初始状态
                    if (radioButton13.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 1; }
                        else if (radioButton12.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 2; }
                        else if (radioButton11.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 3; }
                        else if (radioButton10.Checked) { ts.Ctrl_str.SYS_DefaultSignaB = 4; }
                        else { ts.Ctrl_str.SYS_DefaultSignaB = 0; }
                    //VGA初始状态
                    if (radioButton7.Checked) { ts.Ctrl_str.SYS_DefaultSignaVGA = 1; }
                        else if (radioButton8.Checked) { ts.Ctrl_str.SYS_DefaultSignaVGA = 2; }
                        else if (radioButton9.Checked) { ts.Ctrl_str.SYS_DefaultSignaVGA = 3; }
                        else { ts.Ctrl_str.SYS_DefaultSignaVGA = 0; }
                    //VGA模式/HDMI模式选择
                    if (checkBox14.Checked) {ts.Ctrl_str.SYS_DIS_MODE = 1;  }
                         else { ts.Ctrl_str.SYS_DIS_MODE = 0; }
                        


                    /// <summary>
                    ///投影1串口数据
                    /// </summary>
                    // 联动状态
                    if (checkBox15.Checked) { ts.Ctrl_str.Proj_1_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Proj_1_str.ClassLinkage = 0; }
                    //联动秒数
                    ts.Ctrl_str.Proj_1_str.ClassLinkageSec = Convert.ToByte(textBox46.Text);
                    //奇偶校验
                    if (comboBox14.Text == "奇校验") { ts.Ctrl_str.Proj_1_str.ParityCheck = 1; }
                    else if (comboBox14.Text == "偶校验") { ts.Ctrl_str.Proj_1_str.ParityCheck = 2; }
                    else if (comboBox14.Text == "无校验") { ts.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Proj_1_str.ParityCheck = 0; }
                    //波特率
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
                    //投影1 投影开数据
                    ts.Ctrl_str.Proj_1_str.SerialData_1 = new byte[20];
                    string m1 = Regex.Replace(this.textBox49.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array1 = strToHexByte(m1);//转换为数值
                    Array.Copy(array1, ts.Ctrl_str.Proj_1_str.SerialData_1, array1.Length);
                    byte[] len1 = ConvertHex(array1.Length);//获取int型长度
                    ts.Ctrl_str.Proj_1_str.SerialData_1_len = len1[0];   //取低位
                                                                         //投影1 投影关数据
                    ts.Ctrl_str.Proj_1_str.SerialData_2 = new byte[20];
                    string m2 = Regex.Replace(this.textBox50.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array2 = strToHexByte(m2);//转换为数值
                    Array.Copy(array2, ts.Ctrl_str.Proj_1_str.SerialData_2, array2.Length);
                    byte[] len2 = ConvertHex(array2.Length);//获取int型长度
                    ts.Ctrl_str.Proj_1_str.SerialData_2_len = len2[0];   //取低位
                                                                         //投影1 HDMI1串口码
                    ts.Ctrl_str.Proj_1_str.SerialData_3 = new byte[20];
                    string m3 = Regex.Replace(this.textBox47.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array3 = strToHexByte(m3);//转换为数值
                    Array.Copy(array3, ts.Ctrl_str.Proj_1_str.SerialData_3, array3.Length);
                    byte[] len3 = ConvertHex(array3.Length);//获取int型长度
                    ts.Ctrl_str.Proj_1_str.SerialData_3_len = len3[0];   //取低位
                                                                         //投影1 HDMI2串口码
                    ts.Ctrl_str.Proj_1_str.SerialData_4 = new byte[20];
                    string m4 = Regex.Replace(this.textBox48.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array4 = strToHexByte(m4);//转换为数值
                    Array.Copy(array4, ts.Ctrl_str.Proj_1_str.SerialData_4, array4.Length);
                    byte[] len4 = ConvertHex(array4.Length);//获取int型长度
                    ts.Ctrl_str.Proj_1_str.SerialData_4_len = len4[0];   //取低位
                                                                                           /// <summary>
                                                                                           ///投影2串口数据
                                                                                           /// </summary>
                    // 联动状态
                    if (checkBox16.Checked) { ts.Ctrl_str.Proj_2_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Proj_2_str.ClassLinkage = 0; }
                    //联动秒数
                    ts.Ctrl_str.Proj_2_str.ClassLinkageSec = Convert.ToByte(textBox99.Text);
                    //奇偶校验
                    if (comboBox19.Text == "奇校验") { ts.Ctrl_str.Proj_2_str.ParityCheck = 1; }
                    else if (comboBox19.Text == "偶校验") { ts.Ctrl_str.Proj_2_str.ParityCheck = 2; }
                    else if (comboBox19.Text == "无校验") { ts.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Proj_2_str.ParityCheck = 0; }
                    //波特率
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
                    //投影2串口1数据
                    ts.Ctrl_str.Proj_2_str.SerialData_1 = new byte[20];
                    string m21 = Regex.Replace(this.textBox97.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array21 = strToHexByte(m21);//转换为数值
                    Array.Copy(array21, ts.Ctrl_str.Proj_2_str.SerialData_1, array21.Length);
                    byte[] len21 = ConvertHex(array21.Length);//获取int型长度
                    ts.Ctrl_str.Proj_2_str.SerialData_1_len = len21[0];   //取低位
                                                                          //投影2串口2数据
                    ts.Ctrl_str.Proj_2_str.SerialData_2 = new byte[20];
                    string m22 = Regex.Replace(this.textBox98.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array22 = strToHexByte(m22);//转换为数值
                    Array.Copy(array22, ts.Ctrl_str.Proj_2_str.SerialData_2, array22.Length);
                    byte[] len22 = ConvertHex(array22.Length);//获取int型长度
                    ts.Ctrl_str.Proj_2_str.SerialData_2_len = len22[0];   //取低位
                                                                          //投影2串口3数据
                    ts.Ctrl_str.Proj_2_str.SerialData_3 = new byte[20];
                    string m23 = Regex.Replace(this.textBox69.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array23 = strToHexByte(m23);//转换为数值
                    Array.Copy(array23, ts.Ctrl_str.Proj_2_str.SerialData_3, array23.Length);
                    byte[] len23 = ConvertHex(array23.Length);//获取int型长度
                    ts.Ctrl_str.Proj_2_str.SerialData_3_len = len23[0];   //取低位
                                                                          //投影2串口4数据
                    ts.Ctrl_str.Proj_2_str.SerialData_4 = new byte[20];
                    string m24 = Regex.Replace(this.textBox96.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array24 = strToHexByte(m24);//转换为数值
                    Array.Copy(array24, ts.Ctrl_str.Proj_2_str.SerialData_4, array24.Length);
                    byte[] len24 = ConvertHex(array24.Length);//获取int型长度
                    ts.Ctrl_str.Proj_2_str.SerialData_4_len = len24[0];   //取低位
                                                                                            /// <summary>
                                                                                            ///扩展1串口数据
                                                                                            /// </summary>


                    // 联动状态
                    if (checkBox20.Checked) { ts.Ctrl_str.Expand_1_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_1_str.ClassLinkage = 0; }
                    //联动秒数
                    ts.Ctrl_str.Expand_1_str.ClassLinkageSec = Convert.ToByte(textBox105.Text);
                    //下课联动选项
                    if (checkBox19.Checked) { ts.Ctrl_str.Expand_1_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_1_str.finishClassLinkage = 0; }
                    //奇偶校验
                    if (comboBox23.Text == "奇校验") { ts.Ctrl_str.Expand_1_str.ParityCheck = 1; }
                    else if (comboBox23.Text == "偶校验") { ts.Ctrl_str.Expand_1_str.ParityCheck = 2; }
                    else if (comboBox23.Text == "无校验") { ts.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Expand_1_str.ParityCheck = 0; }
                    //波特率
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

                    //扩展1数据A
                    ts.Ctrl_str.Expand_1_str.SerialData_1 = new byte[20];
                    string m31 = Regex.Replace(this.textBox103.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array31 = strToHexByte(m31);//转换为数值
                    Array.Copy(array31, ts.Ctrl_str.Expand_1_str.SerialData_1, array31.Length);
                    byte[] len31 = ConvertHex(array31.Length);//获取int型长度
                    ts.Ctrl_str.Expand_1_str.SerialData_1_len = len31[0];   //取低位
                                                                            //扩展1数据B
                    ts.Ctrl_str.Expand_1_str.SerialData_2 = new byte[20];
                    string m32 = Regex.Replace(this.textBox104.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array32 = strToHexByte(m32);//转换为数值
                    Array.Copy(array32, ts.Ctrl_str.Expand_1_str.SerialData_2, array32.Length);
                    byte[] len32 = ConvertHex(array32.Length);//获取int型长度
                    ts.Ctrl_str.Expand_1_str.SerialData_2_len = len32[0];   //取低位

                    /// <summary>
                    ///扩展2串口
                    /// </summary>
                    // 联动状态
                    if (checkBox18.Checked) { ts.Ctrl_str.Expand_2_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_2_str.ClassLinkage = 0; }
                    //联动秒数
                    ts.Ctrl_str.Expand_2_str.ClassLinkageSec = Convert.ToByte(textBox102.Text);
                    //下课联动选项
                    if (checkBox17.Checked) { ts.Ctrl_str.Expand_2_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_2_str.finishClassLinkage = 0; }
                    //奇偶校验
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
                    //扩展2数据A
                    ts.Ctrl_str.Expand_2_str.SerialData_1 = new byte[20];
                    string m41 = Regex.Replace(textBox100.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array41 = strToHexByte(m41);//转换为数值
                    Array.Copy(array41, ts.Ctrl_str.Expand_2_str.SerialData_1, array41.Length);
                    byte[] len41 = ConvertHex(array41.Length);//获取int型长度
                    ts.Ctrl_str.Expand_2_str.SerialData_1_len = len41[0];   //取低位
                                                                            //扩展2数据B
                    ts.Ctrl_str.Expand_2_str.SerialData_2 = new byte[20];
                    string m42 = Regex.Replace(textBox101.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array42 = strToHexByte(m42);//转换为数值
                    Array.Copy(array42, ts.Ctrl_str.Expand_2_str.SerialData_2, array42.Length);
                    byte[] len42 = ConvertHex(array42.Length);//获取int型长度
                    ts.Ctrl_str.Expand_2_str.SerialData_2_len = len42[0];   //取低位

                    /// <summary>
                    ///扩展3串口
                    /// </summary>
                    // 联动状态
                    if (checkBox24.Checked) { ts.Ctrl_str.Expand_3_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_3_str.ClassLinkage = 0; }
                    //联动秒数
                    ts.Ctrl_str.Expand_3_str.ClassLinkageSec = Convert.ToByte(textBox111.Text);
                    //下课联动选项
                    if (checkBox23.Checked) { ts.Ctrl_str.Expand_3_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_3_str.finishClassLinkage = 0; }
                    //奇偶校验
                    if (comboBox27.Text == "奇校验") { ts.Ctrl_str.Expand_3_str.ParityCheck = 1; }
                    else if (comboBox27.Text == "偶校验") { ts.Ctrl_str.Expand_3_str.ParityCheck = 2; }
                    else if (comboBox27.Text == "无校验") { ts.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Expand_3_str.ParityCheck = 0; }
                    //波特率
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
                    //扩展3串口数据A
                    ts.Ctrl_str.Expand_3_str.SerialData_1 = new byte[20];
                    string m51 = Regex.Replace(textBox222.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array51 = strToHexByte(m51);//转换为数值
                    Array.Copy(array51, ts.Ctrl_str.Expand_3_str.SerialData_1, array51.Length);
                    byte[] len51 = ConvertHex(array51.Length);//获取int型长度
                    ts.Ctrl_str.Expand_3_str.SerialData_1_len = len51[0];   //取低位
                                                                            //扩展3串口数据B
                    ts.Ctrl_str.Expand_3_str.SerialData_2 = new byte[20];
                    string m52 = Regex.Replace(textBox223.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array52 = strToHexByte(m52);//转换为数值
                    Array.Copy(array52, ts.Ctrl_str.Expand_3_str.SerialData_2, array52.Length);
                    byte[] len52 = ConvertHex(array52.Length);//获取int型长度
                    ts.Ctrl_str.Expand_3_str.SerialData_2_len = len52[0];   //取低位
                     /// <summary>
                     ///扩展4串口
                     /// </summary>
                    // 联动状态
                    if (checkBox22.Checked) { ts.Ctrl_str.Expand_4_str.ClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_4_str.ClassLinkage = 0; }
                    //联动秒数
                    ts.Ctrl_str.Expand_4_str.ClassLinkageSec = Convert.ToByte(textBox108.Text);
                    //下课联动选项
                    if (checkBox21.Checked) { ts.Ctrl_str.Expand_4_str.finishClassLinkage = 1; }
                    else { ts.Ctrl_str.Expand_4_str.finishClassLinkage = 0; }
                    //奇偶校验
                    if (comboBox25.Text == "奇校验") { ts.Ctrl_str.Expand_4_str.ParityCheck = 1; }
                    else if (comboBox25.Text == "偶校验") { ts.Ctrl_str.Expand_4_str.ParityCheck = 2; }
                    else if (comboBox25.Text == "无校验") { ts.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    else { ts.Ctrl_str.Expand_4_str.ParityCheck = 0; }
                    //波特率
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
                    //扩展4串口数据A
                    ts.Ctrl_str.Expand_4_str.SerialData_1 = new byte[20];
                    string m61 = Regex.Replace(textBox224.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array61 = strToHexByte(m61);//转换为数值
                    Array.Copy(array61, ts.Ctrl_str.Expand_4_str.SerialData_1, array61.Length);
                    byte[] len61 = ConvertHex(array61.Length);//获取int型长度
                    ts.Ctrl_str.Expand_4_str.SerialData_1_len = len61[0];   //取低位
                     //扩展4串口数据B
                    ts.Ctrl_str.Expand_4_str.SerialData_2 = new byte[20];
                    string m62 = Regex.Replace(textBox225.Text.Trim(), @"\s", "");//正则去空格
                    byte[] array62 = strToHexByte(m62);//转换为数值
                    Array.Copy(array62, ts.Ctrl_str.Expand_4_str.SerialData_2, array62.Length);
                    byte[] len62 = ConvertHex(array62.Length);//获取int型长度
                    ts.Ctrl_str.Expand_4_str.SerialData_2_len = len62[0];   //取低位

                    /// <summary>
                    ///IC卡参数
                    /// </summary>
                    /// 
                    if (comboBox28.Text == "试运行模式") { ts.Ctrl_str.IcCardMode = 0;  } //试运行
                    else if (comboBox28.Text == "一卡通模式") { ts.Ctrl_str.IcCardMode =  1; } //一卡通
                    else if (comboBox28.Text == "网络课表模式") { ts.Ctrl_str.IcCardMode = 2; } //网络课表模式
                    else if (comboBox28.Text == "离线课表模式") { ts.Ctrl_str.IcCardMode = 3; } //离线课表模式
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
        //调入指定文件到UI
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

                    //强电开关
                    textBox45.Text = ts.Ctrl_str.Dev1PowDelay_sec.ToString();
                    textBox44.Text = ts.Ctrl_str.Dev2PowDelay_sec.ToString();
                    textBox43.Text = ts.Ctrl_str.Dev3PowDelay_sec.ToString();
                    textBox42.Text = ts.Ctrl_str.Dev4PowDelay_sec.ToString();
                    textBox41.Text = ts.Ctrl_str.Dev5PowDelay_sec.ToString();
                    textBox40.Text = ts.Ctrl_str.Sce1Delay_sec.ToString();
                    textBox38.Text = ts.Ctrl_str.Sce2Delay_sec.ToString();
                    //弱电开关
                    textBox39.Text = ts.Ctrl_str.LockTime_sec.ToString();
                    textBox37.Text = ts.Ctrl_str.AlarmOutTime_sec.ToString();
                    textBox36.Text = ts.Ctrl_str.ExpOutTime_sec.ToString();
                    textBox33.Text = ts.Ctrl_str.PcSwitchTime_sec.ToString();
                    //音量
                    comboBox12.Text = ts.Ctrl_str.AudioDev_DefaultVOL.ToString();  //设备音量
                    comboBox11.Text = ts.Ctrl_str.AudioMic_DefaultVOL.ToString();  //麦克风音量


                    //HDMI-A  默认信号源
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
                    //HDMI-B  默认信号源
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
                    //VGA 默认信号源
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
                    //VGA 默认信号源
                    //vga/hdmi模式选择
                    //VGA/HDMI模式选择
                    if (ts.Ctrl_str.SYS_DIS_MODE == 1) { checkBox14.Checked = true; }
                    else { checkBox14.Checked = false; }


                    //投影1串口数据
                    //投影1上课联动选项
                    if (ts.Ctrl_str.Proj_1_str.ClassLinkage == 1)
                    {
                        checkBox15.Checked = true;
                    }
                    else
                    {
                        checkBox15.Checked = false;
                    }
                    //投影1上课联动秒数
                    textBox46.Text = ts.Ctrl_str.Proj_1_str.ClassLinkageSec.ToString();
                    //投影1校验位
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
                    //投影1波特率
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
                    //投影1串口数据1
                    this.textBox49.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_1_len; i++)
                    {
                        textBox49.Text += ts.Ctrl_str.Proj_1_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //投影1串口数据
                    this.textBox50.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_2_len; i++)
                    {
                        textBox50.Text += ts.Ctrl_str.Proj_1_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    //投影1串口数据3
                    this.textBox47.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_3_len; i++)
                    {
                        textBox47.Text += ts.Ctrl_str.Proj_1_str.SerialData_3[i].ToString("X2") + " ";
                    }
                    //投影1串口数据4
                    this.textBox48.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_1_str.SerialData_4_len; i++)
                    {
                        textBox48.Text += ts.Ctrl_str.Proj_1_str.SerialData_4[i].ToString("X2") + " ";
                    }

                    //投影2串口数据
                    //投影2上课联动选项
                    if (ts.Ctrl_str.Proj_2_str.ClassLinkage == 1)
                    {
                        checkBox16.Checked = true;
                    }
                    else
                    {
                        checkBox16.Checked = false;
                    }
                    //投影2上课联动秒数
                    textBox99.Text = ts.Ctrl_str.Proj_2_str.ClassLinkageSec.ToString();
                    //投影2校验位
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
                    //投影2波特率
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
                    //投影2串口数据1
                    this.textBox97.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_1_len; i++)
                    {
                        textBox97.Text += ts.Ctrl_str.Proj_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //投影2串口数据
                    this.textBox98.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_2_len; i++)
                    {
                        textBox98.Text += ts.Ctrl_str.Proj_2_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    //投影2串口数据3
                    this.textBox69.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_3_len; i++)
                    {
                        textBox69.Text += ts.Ctrl_str.Proj_2_str.SerialData_3[i].ToString("X2") + " ";
                    }
                    //投影2串口数据4
                    this.textBox96.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Proj_2_str.SerialData_4_len; i++)
                    {
                        textBox96.Text += ts.Ctrl_str.Proj_2_str.SerialData_4[i].ToString("X2") + " ";
                    }

                    //扩展通信1
                    //扩展1上课联动选项
                    if (ts.Ctrl_str.Expand_1_str.ClassLinkage == 1)
                    {
                        checkBox20.Checked = true;
                    }
                    else
                    {
                        checkBox20.Checked = false;
                    }
                    //扩展1上课联动秒数
                    textBox105.Text = ts.Ctrl_str.Expand_1_str.ClassLinkageSec.ToString();
                    //扩展1下课联动选项
                    if (ts.Ctrl_str.Expand_1_str.finishClassLinkage == 1)
                    {
                        checkBox19.Checked = true;
                    }
                    else
                    {
                        checkBox19.Checked = false;
                    }
                    //扩展1校验位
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
                    //扩展1波特率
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
                    //扩展1串口数据A
                    this.textBox103.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_1_str.SerialData_1_len; i++)
                    {
                        textBox103.Text += ts.Ctrl_str.Expand_1_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展1串口数据B
                    this.textBox104.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_1_str.SerialData_2_len; i++)
                    {
                        textBox104.Text += ts.Ctrl_str.Expand_1_str.SerialData_2[i].ToString("X2") + " ";
                    }

                    //扩展通信2
                    //扩展2上课联动选项
                    if (ts.Ctrl_str.Expand_2_str.ClassLinkage == 1)
                    {
                        checkBox18.Checked = true;
                    }
                    else
                    {
                        checkBox18.Checked = false;
                    }
                    //扩展2上课联动秒数
                    textBox102.Text = ts.Ctrl_str.Expand_2_str.ClassLinkageSec.ToString();
                    //扩展2下课联动选项
                    if (ts.Ctrl_str.Expand_2_str.finishClassLinkage == 1)
                    {
                        checkBox17.Checked = true;
                    }
                    else
                    {
                        checkBox17.Checked = false;
                    }
                    //扩展2校验位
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
                    //扩展2波特率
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
                    //扩展2串口数据A
                    this.textBox100.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_2_str.SerialData_1_len; i++)
                    {
                        textBox100.Text += ts.Ctrl_str.Expand_2_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展2串口数据B
                    this.textBox101.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_2_str.SerialData_2_len; i++)
                    {
                        textBox101.Text += ts.Ctrl_str.Expand_2_str.SerialData_2[i].ToString("X2") + " ";
                    }

                    //扩展通信3
                    //扩展3上课联动选项
                    if (ts.Ctrl_str.Expand_3_str.ClassLinkage == 1)
                    {
                        checkBox24.Checked = true;
                    }
                    else
                    {
                        checkBox24.Checked = false;
                    }
                    //扩展3上课联动秒数
                    textBox111.Text = ts.Ctrl_str.Expand_3_str.ClassLinkageSec.ToString();
                    //扩展3下课联动选项
                    if (ts.Ctrl_str.Expand_3_str.finishClassLinkage == 1)
                    {
                        checkBox23.Checked = true;
                    }
                    else
                    {
                        checkBox23.Checked = false;
                    }
                    //扩展3校验位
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
                    //扩展3波特率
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
                    //扩展3串口数据A
                    this.textBox222.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_3_str.SerialData_1_len; i++)
                    {
                        textBox222.Text += ts.Ctrl_str.Expand_3_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展3串口数据B
                    this.textBox223.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_3_str.SerialData_2_len; i++)
                    {
                        textBox223.Text += ts.Ctrl_str.Expand_3_str.SerialData_2[i].ToString("X2") + " ";
                    }

                    //扩展通信4
                    //扩展4上课联动选项
                    if (ts.Ctrl_str.Expand_4_str.ClassLinkage == 1)
                    {
                        checkBox22.Checked = true;
                    }
                    else
                    {
                        checkBox22.Checked = false;
                    }
                    //扩展4上课联动秒数
                    textBox108.Text = ts.Ctrl_str.Expand_4_str.ClassLinkageSec.ToString();
                    //扩展4下课联动选项
                    if (ts.Ctrl_str.Expand_4_str.finishClassLinkage == 1)
                    {
                        checkBox21.Checked = true;
                    }
                    else
                    {
                        checkBox21.Checked = false;
                    }
                    //扩展4校验位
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
                    //扩展4波特率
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
                    //扩展4串口数据A
                    this.textBox224.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_4_str.SerialData_1_len; i++)
                    {
                        textBox224.Text += ts.Ctrl_str.Expand_4_str.SerialData_1[i].ToString("X2") + " ";
                    }
                    //扩展4串口数据B
                    this.textBox225.Text = "";
                    for (int i = 0; i < ts.Ctrl_str.Expand_4_str.SerialData_2_len; i++)
                    {
                        textBox225.Text += ts.Ctrl_str.Expand_4_str.SerialData_2[i].ToString("X2") + " ";
                    }
                    //IC卡机参数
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
        //定时搜索设备
        private void timer2_Tick(object sender, EventArgs e)
        {



        }
        //菜单栏搜索
        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {

        }
        //菜单栏导出
        private void toolStripMenuItem3_Click(object sender, EventArgs e)
        {
            //ExportToExecl();
            CSVHelper.SaveToCSV(dt, "DeviceTab.csv", true);
            richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "更新设备列表文件。" + "\r\n";
        }
        //菜单栏导入
        private void toolStripMenuItem4_Click(object sender, EventArgs e)
        {
            //DEV_listView.Items.Clear();   //每次打开清空内容
            //try
            //{
            //    DataTable dt = getData().Tables[0];
            //    dataTableToListview(dt, DEV_listView);
            //    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "导入设备信息表成功。" + "\r\n";
            //}
            //catch
            //{
            //    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "导入设备信息表失败！" + "\r\n";
            //}
        }
        //菜单栏帮助
        private void toolStripMenuItem12_Click(object sender, EventArgs e)
        {

        }
        //菜单栏关于
        private void toolStripMenuItem13_Click(object sender, EventArgs e)
        {
            //关于菜单按键
            MessageBox.Show("==  ISITnetTool中控网络配置软件  == \r\n" +
                            "作者：苟凌峰\r\n" +
                            "联系方式：826667879@qq.com", "关于");//错误处理
        }
        //复位中控按钮

        private void button8_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("您确认复位设备" + textBox1.Text + "(" + textBox14.Text + ")" + "吗？复位后设备会重启！", "操作提示", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                //配置访问的IP地址，端口
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));
                //复位包
                RestartPackType restatpack;
                //数据封装
                //包头
                restatpack.Head = new byte[4];
                restatpack.Head[0] = 0xaa;
                restatpack.Head[1] = 0xbb;
                restatpack.Head[2] = 0xcc;
                restatpack.Head[3] = 0xdd;
                ///指令
                restatpack.Command = 0xfe;
                //设备MAC
                restatpack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, restatpack.MacID, macArray.Length);
                // 数据长度
                int datalen = Marshal.SizeOf(typeof(RestartPackType));
                byte[] lenbyte = BitConverter.GetBytes(datalen);
                restatpack.DataLen = new byte[2];
                restatpack.DataLen[0] = lenbyte[0];
                restatpack.DataLen[1] = lenbyte[1];
                //数据体
                restatpack.CMDstr = "RestartNow".GetFixLengthChar(10);
                //校验和
                restatpack.Checksum = 0x00;  //校验和先初始化

                //将参数结构反序列化为数组        
                byte[] bytes = StructHelper.StuctToByte(restatpack);
                restatpack.Checksum = GetByteArrayChecksum(bytes, (bytes.Length - 1));
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(restatpack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "复位中控..." + "\r\n";

            }
        }

        private void comboBox12_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
        //写入录播参数按钮
        private void button96_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                //参数封包
                RecordParamPackType ParaPack;
                //数据封装
                //包头
                ParaPack.Head = new byte[4];
                ParaPack.Head[0] = 0xaa;
                ParaPack.Head[1] = 0xbb;
                ParaPack.Head[2] = 0xcc;
                ParaPack.Head[3] = 0xdd;
                ///写录播参数指令
                ParaPack.Command = 0x04;
                //设备MAC
                ParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, ParaPack.MacID, macArray.Length);
                // 数据长度
                int datalen = Marshal.SizeOf(typeof(AppParamDataType));
                byte[] lenbyte = BitConverter.GetBytes(datalen);
                ParaPack.DataLen = new byte[2];
                ParaPack.DataLen[0] = lenbyte[0];
                ParaPack.DataLen[1] = lenbyte[1];
                //启用录播串口选项
                if (checkBox27.Checked) { ParaPack.RecordParam.R_RecordUartSwitch = 1; }
                else { ParaPack.RecordParam.R_RecordUartSwitch = 0; }
                // 上课联动状态
                if (checkBox29.Checked) { ParaPack.RecordParam.R_ClassLinkage = 1; }
                else { ParaPack.RecordParam.R_ClassLinkage = 0; }
                //联动秒数
                ParaPack.RecordParam.R_ClassLinkageSec = Convert.ToByte(textBox158.Text);
                //下课联动选项
                if (checkBox28.Checked) { ParaPack.RecordParam.R_ClassfinishLinkage = 1; }
                else { ParaPack.RecordParam.R_ClassfinishLinkage = 0; }
                //奇偶校验
                if (comboBox30.Text == "奇校验") { ParaPack.RecordParam.R_ParityCheck = 1; }
                else if (comboBox30.Text == "偶校验") { ParaPack.RecordParam.R_ParityCheck = 2; }
                else if (comboBox30.Text == "无校验") { ParaPack.RecordParam.R_ParityCheck = 0; }
                else { ParaPack.RecordParam.R_ParityCheck = 0; }
                //波特率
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
                //1录播开机数据
                ParaPack.RecordParam.R_PowON_Data = new byte[32];
                string mb1 = Regex.Replace(this.textBox156.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb1 = strToHexByte(mb1);//转换为数值
                Array.Copy(arrayb1, ParaPack.RecordParam.R_PowON_Data, arrayb1.Length);
                byte[] lenb1 = ConvertHex(arrayb1.Length);//获取int型长度
                ParaPack.RecordParam.R_PowON_Data_len = lenb1[0];   //取低位
                //2录播关机数据
                ParaPack.RecordParam.R_PowOFF_Data = new byte[32];
                string mb2 = Regex.Replace(this.textBox157.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb2 = strToHexByte(mb2);//转换为数值
                Array.Copy(arrayb2, ParaPack.RecordParam.R_PowOFF_Data, arrayb2.Length);
                byte[] lenb2 = ConvertHex(arrayb2.Length);//获取int型长度
                ParaPack.RecordParam.R_PowOFF_Data_len = lenb2[0];   //取低位
                //3开始录制数据
                ParaPack.RecordParam.R_Start_Data = new byte[32];
                string mb3 = Regex.Replace(this.textBox159.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb3 = strToHexByte(mb3);//转换为数值
                Array.Copy(arrayb3, ParaPack.RecordParam.R_Start_Data, arrayb3.Length);
                byte[] lenb3 = ConvertHex(arrayb3.Length);//获取int型长度
                ParaPack.RecordParam.R_Start_Data_len = lenb3[0];   //取低位
                //4暂停录制
                ParaPack.RecordParam.R_Suspend_Data = new byte[32];
                string mb4 = Regex.Replace(this.textBox160.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb4 = strToHexByte(mb4);//转换为数值
                Array.Copy(arrayb4, ParaPack.RecordParam.R_Suspend_Data, arrayb4.Length);
                byte[] lenb4 = ConvertHex(arrayb4.Length);//获取int型长度
                ParaPack.RecordParam.R_Suspend_Data_len = lenb4[0];   //取低位
                //5恢复录制
                ParaPack.RecordParam.R_Recovery_Data = new byte[32];
                string mb5 = Regex.Replace(this.textBox161.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb5 = strToHexByte(mb5);//转换为数值
                Array.Copy(arrayb5, ParaPack.RecordParam.R_Recovery_Data, arrayb5.Length);
                byte[] lenb5 = ConvertHex(arrayb5.Length);//获取int型长度
                ParaPack.RecordParam.R_Recovery_Data_len = lenb5[0];   //取低位
                //6停止录制
                ParaPack.RecordParam.R_Stop_Data = new byte[32];
                string mb6 = Regex.Replace(this.textBox162.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb6 = strToHexByte(mb6);//转换为数值
                Array.Copy(arrayb6, ParaPack.RecordParam.R_Stop_Data, arrayb6.Length);
                byte[] lenb6 = ConvertHex(arrayb6.Length);//获取int型长度
                ParaPack.RecordParam.R_Stop_Data_len = lenb6[0];   //取低位
                //7开始直播
                ParaPack.RecordParam.R_StartLive_Data = new byte[32];
                string mb7 = Regex.Replace(this.textBox167.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb7 = strToHexByte(mb7);//转换为数值
                Array.Copy(arrayb7, ParaPack.RecordParam.R_StartLive_Data, arrayb7.Length);
                byte[] lenb7 = ConvertHex(arrayb7.Length);//获取int型长度
                ParaPack.RecordParam.R_StartLive_Data_len = lenb7[0];   //取低位
                //8停止直播
                ParaPack.RecordParam.R_StopLive_Data = new byte[32];
                string mb8 = Regex.Replace(this.textBox168.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb8 = strToHexByte(mb8);//转换为数值
                Array.Copy(arrayb8, ParaPack.RecordParam.R_StopLive_Data, arrayb8.Length);
                byte[] lenb8 = ConvertHex(arrayb8.Length);//获取int型长度
                ParaPack.RecordParam.R_StopLive_Data_len = lenb8[0];   //取低位
                //9开始录制反馈
                ParaPack.RecordParam.R_StartFeedback_Data = new byte[32];
                string mb9 = Regex.Replace(this.textBox165.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb9 = strToHexByte(mb9);//转换为数值
                Array.Copy(arrayb9, ParaPack.RecordParam.R_StartFeedback_Data, arrayb9.Length);
                byte[] lenb9 = ConvertHex(arrayb9.Length);//获取int型长度
                ParaPack.RecordParam.R_StartFeedback_Data_len = lenb9[0];   //取低位
                //10暂停录制反馈
                ParaPack.RecordParam.R_SuspendFeedback_Data = new byte[32];
                string mb10 = Regex.Replace(this.textBox166.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb10 = strToHexByte(mb10);//转换为数值
                Array.Copy(arrayb10, ParaPack.RecordParam.R_SuspendFeedback_Data, arrayb10.Length);
                byte[] lenb10 = ConvertHex(arrayb10.Length);//获取int型长度
                ParaPack.RecordParam.R_SuspendFeedback_Data_len = lenb10[0];   //取低位
                //11恢复录制反馈
                ParaPack.RecordParam.R_RecoveryFeedback_Data = new byte[32];
                string mb11 = Regex.Replace(this.textBox164.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb11 = strToHexByte(mb11);//转换为数值
                Array.Copy(arrayb11, ParaPack.RecordParam.R_RecoveryFeedback_Data, arrayb11.Length);
                byte[] lenb11 = ConvertHex(arrayb11.Length);//获取int型长度
                ParaPack.RecordParam.R_RecoveryFeedback_Data_len = lenb11[0];   //取低位
                //12停止录制反馈
                ParaPack.RecordParam.R_StopFeedback_Data = new byte[32];
                string mb12 = Regex.Replace(this.textBox163.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb12 = strToHexByte(mb12);//转换为数值
                Array.Copy(arrayb12, ParaPack.RecordParam.R_StopFeedback_Data, arrayb12.Length);
                byte[] lenb12 = ConvertHex(arrayb12.Length);//获取int型长度
                ParaPack.RecordParam.R_StopFeedback_Data_len = lenb12[0];   //取低位
                //13开始直播反馈
                ParaPack.RecordParam.R_StartLiveFeedback_Data = new byte[32];
                string mb13 = Regex.Replace(this.textBox170.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb13 = strToHexByte(mb13);//转换为数值
                Array.Copy(arrayb13, ParaPack.RecordParam.R_StartLiveFeedback_Data, arrayb13.Length);
                byte[] lenb13 = ConvertHex(arrayb13.Length);//获取int型长度
                ParaPack.RecordParam.R_StartLiveFeedback_Data_len = lenb13[0];   //取低位
                //14停止直播反馈
                ParaPack.RecordParam.R_StopLiveFeedback_Data = new byte[32];
                string mb14 = Regex.Replace(this.textBox169.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb14 = strToHexByte(mb14);//转换为数值
                Array.Copy(arrayb14, ParaPack.RecordParam.R_StopLiveFeedback_Data, arrayb14.Length);
                byte[] lenb14 = ConvertHex(arrayb14.Length);//获取int型长度
                ParaPack.RecordParam.R_StopLiveFeedback_Data_len = lenb14[0];   //取低位
                //15自动录制模式
                ParaPack.RecordParam.R_AutoMode_Data = new byte[32];
                string mb15 = Regex.Replace(this.textBox171.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb15 = strToHexByte(mb15);//转换为数值
                Array.Copy(arrayb15, ParaPack.RecordParam.R_AutoMode_Data, arrayb15.Length);
                byte[] lenb15 = ConvertHex(arrayb15.Length);//获取int型长度
                ParaPack.RecordParam.R_AutoMode_Data_len = lenb15[0];   //取低位
                //16手动录制模式
                ParaPack.RecordParam.R_ManualMode_Data = new byte[32];
                string mb16 = Regex.Replace(this.textBox172.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb16 = strToHexByte(mb16);//转换为数值
                Array.Copy(arrayb16, ParaPack.RecordParam.R_ManualMode_Data, arrayb16.Length);
                byte[] lenb16 = ConvertHex(arrayb16.Length);//获取int型长度
                ParaPack.RecordParam.R_ManualMode_Data_len = lenb16[0];   //取低位
                //17教师画面
                ParaPack.RecordParam.R_TeacherPicture_Data = new byte[32];
                string mb17 = Regex.Replace(this.textBox173.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb17 = strToHexByte(mb17);//转换为数值
                Array.Copy(arrayb17, ParaPack.RecordParam.R_TeacherPicture_Data, arrayb17.Length);
                byte[] lenb17 = ConvertHex(arrayb17.Length);//获取int型长度
                ParaPack.RecordParam.R_TeacherPicture_Data_len = lenb17[0];   //取低位
                //18学生画面
                ParaPack.RecordParam.R_StudentPicture_Data = new byte[32];
                string mb18 = Regex.Replace(this.textBox174.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb18 = strToHexByte(mb18);//转换为数值
                Array.Copy(arrayb18, ParaPack.RecordParam.R_StudentPicture_Data, arrayb18.Length);
                byte[] lenb18 = ConvertHex(arrayb18.Length);//获取int型长度
                ParaPack.RecordParam.R_StudentPicture_Data_len = lenb18[0];   //取低位
                //19电脑画面
                ParaPack.RecordParam.R_ComputerPicture_Data = new byte[32];
                string mb19 = Regex.Replace(this.textBox175.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb19 = strToHexByte(mb19);//转换为数值
                Array.Copy(arrayb19, ParaPack.RecordParam.R_ComputerPicture_Data, arrayb19.Length);
                byte[] lenb19 = ConvertHex(arrayb19.Length);//获取int型长度
                ParaPack.RecordParam.R_ComputerPicture_Data_len = lenb19[0];   //取低位
                //20扩展1画面
                ParaPack.RecordParam.R_ExtendedControl1_Data = new byte[32];
                string mb20 = Regex.Replace(this.textBox176.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb20 = strToHexByte(mb20);//转换为数值
                Array.Copy(arrayb20, ParaPack.RecordParam.R_ExtendedControl1_Data, arrayb20.Length);
                byte[] lenb20 = ConvertHex(arrayb20.Length);//获取int型长度
                ParaPack.RecordParam.R_ExtendedControl1_Data_len = lenb20[0];   //取低位
                //21扩展2画面
                ParaPack.RecordParam.R_ExtendedControl2_Data = new byte[32];
                string mb21 = Regex.Replace(this.textBox177.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb21 = strToHexByte(mb21);//转换为数值
                Array.Copy(arrayb21, ParaPack.RecordParam.R_ExtendedControl2_Data, arrayb21.Length);
                byte[] lenb21 = ConvertHex(arrayb21.Length);//获取int型长度
                ParaPack.RecordParam.R_ExtendedControl2_Data_len = lenb21[0];   //取低位
                //22扩展3画面
                ParaPack.RecordParam.R_ExtendedControl3_Data = new byte[32];
                string mb22 = Regex.Replace(this.textBox178.Text.Trim(), @"\s", "");//正则去空格
                byte[] arrayb22 = strToHexByte(mb22);//转换为数值
                Array.Copy(arrayb22, ParaPack.RecordParam.R_ExtendedControl3_Data, arrayb22.Length);
                byte[] lenb22 = ConvertHex(arrayb22.Length);//获取int型长度
                ParaPack.RecordParam.R_ExtendedControl3_Data_len = lenb22[0];   //取低位

                //计算校验和
                ParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(ParaPack);
                ParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(ParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "写录播参数..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //读出录播参数按钮
        private void button97_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //读录播参数指令
                SendReadParaPack.Command = 0x03;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadRecordPara".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "读录播参数..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //保存录播参数按钮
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

                    //启用录播串口选项
                    if (checkBox27.Checked) { ts.R_RecordUartSwitch = 1; }
                    else { ts.R_RecordUartSwitch = 0; }
                    // 上课联动状态
                    if (checkBox29.Checked) { ts.R_ClassLinkage = 1; }
                    else { ts.R_ClassLinkage = 0; }
                    //联动秒数
                    ts.R_ClassLinkageSec = Convert.ToByte(textBox158.Text);
                    //下课联动选项
                    if (checkBox28.Checked) { ts.R_ClassfinishLinkage = 1; }
                    else { ts.R_ClassfinishLinkage = 0; }
                    //奇偶校验
                    if (comboBox30.Text == "奇校验") { ts.R_ParityCheck = 1; }
                    else if (comboBox30.Text == "偶校验") { ts.R_ParityCheck = 2; }
                    else if (comboBox30.Text == "无校验") { ts.R_ParityCheck = 0; }
                    else { ts.R_ParityCheck = 0; }
                    //波特率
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
                    //1录播开机数据
                    ts.R_PowON_Data = new byte[32];
                    string mb1 = Regex.Replace(this.textBox156.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb1 = strToHexByte(mb1);//转换为数值
                    Array.Copy(arrayb1, ts.R_PowON_Data, arrayb1.Length);
                    byte[] lenb1 = ConvertHex(arrayb1.Length);//获取int型长度
                    ts.R_PowON_Data_len = lenb1[0];   //取低位
                                                      //2录播关机数据
                    ts.R_PowOFF_Data = new byte[32];
                    string mb2 = Regex.Replace(this.textBox157.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb2 = strToHexByte(mb2);//转换为数值
                    Array.Copy(arrayb2, ts.R_PowOFF_Data, arrayb2.Length);
                    byte[] lenb2 = ConvertHex(arrayb2.Length);//获取int型长度
                    ts.R_PowOFF_Data_len = lenb2[0];   //取低位
                                                       //3开始录制数据
                    ts.R_Start_Data = new byte[32];
                    string mb3 = Regex.Replace(this.textBox159.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb3 = strToHexByte(mb3);//转换为数值
                    Array.Copy(arrayb3, ts.R_Start_Data, arrayb3.Length);
                    byte[] lenb3 = ConvertHex(arrayb3.Length);//获取int型长度
                    ts.R_Start_Data_len = lenb3[0];   //取低位
                                                      //4暂停录制
                    ts.R_Suspend_Data = new byte[32];
                    string mb4 = Regex.Replace(this.textBox160.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb4 = strToHexByte(mb4);//转换为数值
                    Array.Copy(arrayb4, ts.R_Suspend_Data, arrayb4.Length);
                    byte[] lenb4 = ConvertHex(arrayb4.Length);//获取int型长度
                    ts.R_Suspend_Data_len = lenb4[0];   //取低位
                                                        //5恢复录制
                    ts.R_Recovery_Data = new byte[32];
                    string mb5 = Regex.Replace(this.textBox161.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb5 = strToHexByte(mb5);//转换为数值
                    Array.Copy(arrayb5, ts.R_Recovery_Data, arrayb5.Length);
                    byte[] lenb5 = ConvertHex(arrayb5.Length);//获取int型长度
                    ts.R_Recovery_Data_len = lenb5[0];   //取低位
                                                         //6停止录制
                    ts.R_Stop_Data = new byte[32];
                    string mb6 = Regex.Replace(this.textBox162.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb6 = strToHexByte(mb6);//转换为数值
                    Array.Copy(arrayb6, ts.R_Stop_Data, arrayb6.Length);
                    byte[] lenb6 = ConvertHex(arrayb6.Length);//获取int型长度
                    ts.R_Stop_Data_len = lenb6[0];   //取低位
                                                     //7开始直播
                    ts.R_StartLive_Data = new byte[32];
                    string mb7 = Regex.Replace(this.textBox167.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb7 = strToHexByte(mb7);//转换为数值
                    Array.Copy(arrayb7, ts.R_StartLive_Data, arrayb7.Length);
                    byte[] lenb7 = ConvertHex(arrayb7.Length);//获取int型长度
                    ts.R_StartLive_Data_len = lenb7[0];   //取低位
                                                          //8停止直播
                    ts.R_StopLive_Data = new byte[32];
                    string mb8 = Regex.Replace(this.textBox168.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb8 = strToHexByte(mb8);//转换为数值
                    Array.Copy(arrayb8, ts.R_StopLive_Data, arrayb8.Length);
                    byte[] lenb8 = ConvertHex(arrayb8.Length);//获取int型长度
                    ts.R_StopLive_Data_len = lenb8[0];   //取低位
                                                         //9开始录制反馈
                    ts.R_StartFeedback_Data = new byte[32];
                    string mb9 = Regex.Replace(this.textBox165.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb9 = strToHexByte(mb9);//转换为数值
                    Array.Copy(arrayb9, ts.R_StartFeedback_Data, arrayb9.Length);
                    byte[] lenb9 = ConvertHex(arrayb9.Length);//获取int型长度
                    ts.R_StartFeedback_Data_len = lenb9[0];   //取低位
                                                              //10暂停录制反馈
                    ts.R_SuspendFeedback_Data = new byte[32];
                    string mb10 = Regex.Replace(this.textBox166.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb10 = strToHexByte(mb10);//转换为数值
                    Array.Copy(arrayb10, ts.R_SuspendFeedback_Data, arrayb10.Length);
                    byte[] lenb10 = ConvertHex(arrayb10.Length);//获取int型长度
                    ts.R_SuspendFeedback_Data_len = lenb10[0];   //取低位
                                                                 //11恢复录制反馈
                    ts.R_RecoveryFeedback_Data = new byte[32];
                    string mb11 = Regex.Replace(this.textBox164.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb11 = strToHexByte(mb11);//转换为数值
                    Array.Copy(arrayb11, ts.R_RecoveryFeedback_Data, arrayb11.Length);
                    byte[] lenb11 = ConvertHex(arrayb11.Length);//获取int型长度
                    ts.R_RecoveryFeedback_Data_len = lenb11[0];   //取低位
                                                                  //12停止录制反馈
                    ts.R_StopFeedback_Data = new byte[32];
                    string mb12 = Regex.Replace(this.textBox163.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb12 = strToHexByte(mb12);//转换为数值
                    Array.Copy(arrayb12, ts.R_StopFeedback_Data, arrayb12.Length);
                    byte[] lenb12 = ConvertHex(arrayb12.Length);//获取int型长度
                    ts.R_StopFeedback_Data_len = lenb12[0];   //取低位
                                                              //13开始直播反馈
                    ts.R_StartLiveFeedback_Data = new byte[32];
                    string mb13 = Regex.Replace(this.textBox170.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb13 = strToHexByte(mb13);//转换为数值
                    Array.Copy(arrayb13, ts.R_StartLiveFeedback_Data, arrayb13.Length);
                    byte[] lenb13 = ConvertHex(arrayb13.Length);//获取int型长度
                    ts.R_StartLiveFeedback_Data_len = lenb13[0];   //取低位
                                                                   //14停止直播反馈
                    ts.R_StopLiveFeedback_Data = new byte[32];
                    string mb14 = Regex.Replace(this.textBox169.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb14 = strToHexByte(mb14);//转换为数值
                    Array.Copy(arrayb14, ts.R_StopLiveFeedback_Data, arrayb14.Length);
                    byte[] lenb14 = ConvertHex(arrayb14.Length);//获取int型长度
                    ts.R_StopLiveFeedback_Data_len = lenb14[0];   //取低位
                                                                  //15自动录制模式
                    ts.R_AutoMode_Data = new byte[32];
                    string mb15 = Regex.Replace(this.textBox171.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb15 = strToHexByte(mb15);//转换为数值
                    Array.Copy(arrayb15, ts.R_AutoMode_Data, arrayb15.Length);
                    byte[] lenb15 = ConvertHex(arrayb15.Length);//获取int型长度
                    ts.R_AutoMode_Data_len = lenb15[0];   //取低位
                                                          //16手动录制模式
                    ts.R_ManualMode_Data = new byte[32];
                    string mb16 = Regex.Replace(this.textBox172.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb16 = strToHexByte(mb16);//转换为数值
                    Array.Copy(arrayb16, ts.R_ManualMode_Data, arrayb16.Length);
                    byte[] lenb16 = ConvertHex(arrayb16.Length);//获取int型长度
                    ts.R_ManualMode_Data_len = lenb16[0];   //取低位
                                                            //17教师画面
                    ts.R_TeacherPicture_Data = new byte[32];
                    string mb17 = Regex.Replace(this.textBox173.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb17 = strToHexByte(mb17);//转换为数值
                    Array.Copy(arrayb17, ts.R_TeacherPicture_Data, arrayb17.Length);
                    byte[] lenb17 = ConvertHex(arrayb17.Length);//获取int型长度
                    ts.R_TeacherPicture_Data_len = lenb17[0];   //取低位
                                                                //18学生画面
                    ts.R_StudentPicture_Data = new byte[32];
                    string mb18 = Regex.Replace(this.textBox174.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb18 = strToHexByte(mb18);//转换为数值
                    Array.Copy(arrayb18, ts.R_StudentPicture_Data, arrayb18.Length);
                    byte[] lenb18 = ConvertHex(arrayb18.Length);//获取int型长度
                    ts.R_StudentPicture_Data_len = lenb18[0];   //取低位
                                                                //19电脑画面
                    ts.R_ComputerPicture_Data = new byte[32];
                    string mb19 = Regex.Replace(this.textBox175.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb19 = strToHexByte(mb19);//转换为数值
                    Array.Copy(arrayb19, ts.R_ComputerPicture_Data, arrayb19.Length);
                    byte[] lenb19 = ConvertHex(arrayb19.Length);//获取int型长度
                    ts.R_ComputerPicture_Data_len = lenb19[0];   //取低位
                                                                 //20扩展1画面
                    ts.R_ExtendedControl1_Data = new byte[32];
                    string mb20 = Regex.Replace(this.textBox176.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb20 = strToHexByte(mb20);//转换为数值
                    Array.Copy(arrayb20, ts.R_ExtendedControl1_Data, arrayb20.Length);
                    byte[] lenb20 = ConvertHex(arrayb20.Length);//获取int型长度
                    ts.R_ExtendedControl1_Data_len = lenb20[0];   //取低位
                                                                  //21扩展2画面
                    ts.R_ExtendedControl2_Data = new byte[32];
                    string mb21 = Regex.Replace(this.textBox177.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb21 = strToHexByte(mb21);//转换为数值
                    Array.Copy(arrayb21, ts.R_ExtendedControl2_Data, arrayb21.Length);
                    byte[] lenb21 = ConvertHex(arrayb21.Length);//获取int型长度
                    ts.R_ExtendedControl2_Data_len = lenb21[0];   //取低位
                                                                  //22扩展3画面
                    ts.R_ExtendedControl3_Data = new byte[32];
                    string mb22 = Regex.Replace(this.textBox178.Text.Trim(), @"\s", "");//正则去空格
                    byte[] arrayb22 = strToHexByte(mb22);//转换为数值
                    Array.Copy(arrayb22, ts.R_ExtendedControl3_Data, arrayb22.Length);
                    byte[] lenb22 = ConvertHex(arrayb22.Length);//获取int型长度
                    ts.R_ExtendedControl3_Data_len = lenb22[0];   //取低位						
                    //写数据到rcs 文件
                    byte[] bytData = StructHelper.StuctToByte(ts);
                    fs.Write(bytData, 0, bytData.Length);
                    richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + "保存录播参数文件" + "\r\n";
                }
                catch
                {

                }
                fs.Close();
                MessageBox.Show("录播控制参数文件导出成功");
            }
        }
        //调取录播参数按钮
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
                    //更新UI
                    //启用录播串口选项
                    if (ts.R_RecordUartSwitch == 1)
                    {
                        checkBox27.Checked = true;
                    }
                    else
                    {
                        checkBox27.Checked = false;
                    }

                    //上课联动开录播选项
                    if (ts.R_ClassLinkage == 1)
                    {
                        checkBox29.Checked = true;
                    }
                    else
                    {
                        checkBox29.Checked = false;
                    }
                    //上课联动开录播延迟秒数
                    textBox158.Text = ts.R_ClassLinkageSec.ToString();
                    //下课联动关闭录播选项
                    if (ts.R_ClassfinishLinkage == 1)
                    {
                        checkBox28.Checked = true;
                    }
                    else
                    {
                        checkBox28.Checked = false;
                    }
                    //录播串口奇偶校验校验位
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
                    //录播串口波特率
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
                    //录播开机
                    this.textBox156.Text = "";
                    if (ts.R_PowON_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_PowON_Data_len; i++)
                        {
                            textBox156.Text += ts.R_PowON_Data[i].ToString("X2") + " ";
                        }
                    }
                    //录播关机
                    this.textBox157.Text = "";
                    if (ts.R_PowOFF_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_PowOFF_Data_len; i++)
                        {
                            textBox157.Text += ts.R_PowOFF_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始录制命令
                    this.textBox159.Text = "";
                    if (ts.R_Start_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Start_Data_len; i++)
                        {
                            textBox159.Text += ts.R_Start_Data[i].ToString("X2") + " ";
                        }
                    }
                    //暂停录制命令
                    this.textBox160.Text = "";
                    if (ts.R_Suspend_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Suspend_Data_len; i++)
                        {
                            textBox160.Text += ts.R_Suspend_Data[i].ToString("X2") + " ";
                        }
                    }
                    //恢复录制命令
                    this.textBox161.Text = "";
                    if (ts.R_Recovery_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Recovery_Data_len; i++)
                        {
                            textBox161.Text += ts.R_Recovery_Data[i].ToString("X2") + " ";
                        }
                    }
                    //停止复录制命令
                    this.textBox162.Text = "";
                    if (ts.R_Stop_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_Stop_Data_len; i++)
                        {
                            textBox162.Text += ts.R_Stop_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始直播命令
                    this.textBox167.Text = "";
                    if (ts.R_StartLive_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StartLive_Data_len; i++)
                        {
                            textBox167.Text += ts.R_StartLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    //停止直播命令
                    this.textBox168.Text = "";
                    if (ts.R_StopLive_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StopLive_Data_len; i++)
                        {
                            textBox168.Text += ts.R_StopLive_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始录制反馈命令
                    this.textBox165.Text = "";
                    if (ts.R_StartFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StartFeedback_Data_len; i++)
                        {
                            textBox165.Text += ts.R_StartFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //暂停录制反馈命令
                    this.textBox166.Text = "";
                    if (ts.R_SuspendFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_SuspendFeedback_Data_len; i++)
                        {
                            textBox166.Text += ts.R_SuspendFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //恢复录制反馈命令
                    this.textBox164.Text = "";
                    if (ts.R_RecoveryFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_RecoveryFeedback_Data_len; i++)
                        {
                            textBox164.Text += ts.R_RecoveryFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //停止录制反馈命令
                    this.textBox163.Text = "";
                    if (ts.R_StopFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StopFeedback_Data_len; i++)
                        {
                            textBox163.Text += ts.R_StopFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始直播反馈命令
                    this.textBox170.Text = "";
                    if (ts.R_StartLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StartLiveFeedback_Data_len; i++)
                        {
                            textBox170.Text += ts.R_StartLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }
                    //开始直播反馈命令
                    this.textBox169.Text = "";
                    if (ts.R_StopLiveFeedback_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StopLiveFeedback_Data_len; i++)
                        {
                            textBox169.Text += ts.R_StopLiveFeedback_Data[i].ToString("X2") + " ";
                        }
                    }

                    //自动导播
                    this.textBox171.Text = "";
                    if (ts.R_AutoMode_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_AutoMode_Data_len; i++)
                        {
                            textBox171.Text += ts.R_AutoMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    //手动导播
                    this.textBox172.Text = "";
                    if (ts.R_ManualMode_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ManualMode_Data_len; i++)
                        {
                            textBox172.Text += ts.R_ManualMode_Data[i].ToString("X2") + " ";
                        }
                    }
                    //教师画面
                    this.textBox173.Text = "";
                    if (ts.R_TeacherPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_TeacherPicture_Data_len; i++)
                        {
                            textBox173.Text += ts.R_TeacherPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    //学生画面
                    this.textBox174.Text = "";
                    if (ts.R_StudentPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_StudentPicture_Data_len; i++)
                        {
                            textBox174.Text += ts.R_StudentPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    //电脑画面
                    this.textBox175.Text = "";
                    if (ts.R_ComputerPicture_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ComputerPicture_Data_len; i++)
                        {
                            textBox175.Text += ts.R_ComputerPicture_Data[i].ToString("X2") + " ";
                        }
                    }
                    //扩展控制1
                    this.textBox176.Text = "";
                    if (ts.R_ExtendedControl1_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ExtendedControl1_Data_len; i++)
                        {
                            textBox176.Text += ts.R_ExtendedControl1_Data[i].ToString("X2") + " ";
                        }
                    }
                    //扩展控制2
                    this.textBox177.Text = "";
                    if (ts.R_ExtendedControl2_Data_len <= 32)
                    {
                        for (int i = 0; i < ts.R_ExtendedControl2_Data_len; i++)
                        {
                            textBox177.Text += ts.R_ExtendedControl2_Data[i].ToString("X2") + " ";
                        }
                    }
                    //扩展控制3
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
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  "  + "调入录播参数文件" + "\r\n";
            }
        }
        //测试开始录制
        private void button98_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordStat".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试开始录制..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试暂停录制
        private void button99_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordPaus".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试暂停录制..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试恢复录制
        private void button100_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordRega".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试恢复录制..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试停止录制
        private void button101_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordStop".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试停止录制..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试开始直播
        private void button105_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordLSta".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试开始直播..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试停止直播
        private void button104_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordLStp".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试停止直播..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试自动导播
        private void button103_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordAuto".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试自动导播..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试手动导播
        private void button102_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordManu".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试手动导播..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试教师画面
        private void button109_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordTech".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试教师画面..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试学生画面
        private void button108_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordStud".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试学生画面..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试电脑画面
        private void button107_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordComp".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试电脑画面..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试扩展控制1
        private void button106_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordExp1".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试录制扩展控制1..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试扩展控制2
        private void button110_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordExp2".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试录制扩展控制2..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试扩展控制3
        private void button111_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {

                ////配置访问的IP地址，端口     
                //IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                //SendReadParamPackType SendReadParaPack;
                ////包头赋值
                //SendReadParaPack.Head = new byte[4];
                //SendReadParaPack.Head[0] = 0xaa;
                //SendReadParaPack.Head[1] = 0xbb;
                //SendReadParaPack.Head[2] = 0xcc;
                //SendReadParaPack.Head[3] = 0xdd;
                ////指令值
                //SendReadParaPack.Command = 0xB0;
                ////MAC
                //SendReadParaPack.MacID = new byte[6];
                //string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                //byte[] macArray = strToHexByte(macStrProc);//转换为数值
                //Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                ////数据长度
                //SendReadParaPack.DataLen = new byte[2];
                //SendReadParaPack.CommandData = "TestRecordExp3".GetFixLengthChar(14);
                //SendReadParaPack.DataLen[0] = 0;
                //SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                ////计算校验和
                //SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                ////将参数结构反序列化为数组，方便计算校验和        
                //byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                //SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                ////再次反序列化为数组
                //bytes = StructHelper.StuctToByte(SendReadParaPack);
                ////广播发送数组
                //myUdpClient.Send(bytes, bytes.Length, local);
                //richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试录制扩展控制3..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试录播开机
        private void button113_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordTurn".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试录播开机..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //测试录播关机
        private void button112_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xB0;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "TestRecordRoff".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "测试录播关机..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }

        private void button61_Click(object sender, EventArgs e)
        {

        }
        //读本地协调器ID
        private void button9_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xC1;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadZgbLnetAdd".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "读协调器ID..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //读远端模块参数
        private void button10_Click(object sender, EventArgs e)
        {
            if ((textBox16.Text != "") && (textBox107.Text != ""))
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xC2;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = textBox107.Text .GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "读远端模块参数..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请填写正确的模块ID", "操作提示");
            }
        }
        //绑定模块到本地协调器
        private void button76_Click(object sender, EventArgs e)
        {
            if ((textBox16.Text != "")&&(textBox106.Text != ""))
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xC3;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = textBox107.Text.GetFixLengthChar(14);
                //数据长度
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "绑定模块到本地协调器..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请点击读协调器ID按钮", "操作提示");
            }
        }
        //复位远端模块
        private void button88_Click(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0xC4;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);

                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = textBox107.Text.GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "复位远端模块..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //读取网络唤醒PC MAC地址
        private void button36_Click_1(object sender, EventArgs e)
        {
            if (textBox16.Text != "")
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                SendReadParamPackType SendReadParaPack;

                //清空数据
                textBox109.Text = "";
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0x05;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
                //数据长度
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.CommandData = "ReadWOLMacPara".GetFixLengthChar(14);
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.CommandData.Length);
                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "读网络唤醒mac..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请双击左侧窗口中设备信息", "操作提示");
            }
        }
        //写入网络唤醒PC MAC地址
        private void button39_Click_1(object sender, EventArgs e)
        {
            if ((textBox16.Text != "") && (textBox109.Text != ""))
            {
                //配置访问的IP地址，端口     
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                WOLCInfoPackType SendReadParaPack;
                //包头赋值
                SendReadParaPack.Head = new byte[4];
                SendReadParaPack.Head[0] = 0xaa;
                SendReadParaPack.Head[1] = 0xbb;
                SendReadParaPack.Head[2] = 0xcc;
                SendReadParaPack.Head[3] = 0xdd;
                //指令值
                SendReadParaPack.Command = 0x06;
                //MAC
                SendReadParaPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");//去掉“：”
                byte[] macArray = strToHexByte(macStrProc);//转换为数值
                Array.Copy(macArray, SendReadParaPack.MacID, macArray.Length);
    
       
                SendReadParaPack.WolMACaddr = new byte[6];

                //string mb1 = Regex.Replace(this.textBox109.Text.Trim(), @"\s", "");//正则去 -

                string mb1 = Regex.Replace(this.textBox109.Text.Trim(), @"[^a-zA-Z0-9]", "");//正则去 -


                byte[] arrayb1 = strToHexByte(mb1);//转换为数值
                Array.Copy(arrayb1, SendReadParaPack.WolMACaddr, arrayb1.Length);




         
                //数据长度 
                SendReadParaPack.DataLen = new byte[2];
                SendReadParaPack.DataLen[0] = 0;
                SendReadParaPack.DataLen[1] = Convert.ToByte(SendReadParaPack.WolMACaddr.Length);




                //计算校验和
                SendReadParaPack.Checksum = 0x00;  //校验和先初始化
                //将参数结构反序列化为数组，方便计算校验和        
                byte[] bytes = StructHelper.StuctToByte(SendReadParaPack);
                SendReadParaPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1);
                //再次反序列化为数组
                bytes = StructHelper.StuctToByte(SendReadParaPack);
                //广播发送数组
                myUdpClient.Send(bytes, bytes.Length, local);
                richTextBox1.Text += DateTime.Now.ToString("HH:mm:ss") + ":  " + textBox1.Text + "写网络唤醒MAC..." + "\r\n";
            }
            else
            {
                MessageBox.Show("请填写正确MAC格式", "操作提示");
            }
        }
        //静态IP按钮
        private void radioButton6_CheckedChanged(object sender, EventArgs e)
        {

        }
        //动态IP选项
        private void radioButton5_CheckedChanged(object sender, EventArgs e)
        {

        }


        /// <summary>
        /// 从 CSV 文件读取数据到 DataTable （查重添加）
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        private DataTable ReadDataFromCSV(string filePath)
        {
            DataTable dataTable = new DataTable();

            try
            {
                // 读取 CSV 文件的所有行
                string[] csvLines = File.ReadAllLines(filePath);

                // 假设 CSV 文件的第一行是列名
                if (csvLines.Length > 0)
                {
                    // 使用逗号分隔符将第一行拆分成列名
                    string[] columnNames = csvLines[0].Split(',');

                    // 添加列到 DataTable
                    foreach (string columnName in columnNames)
                    {
                        dataTable.Columns.Add(columnName.Trim()); // 假设列名中可能有空格，使用 Trim 去除空格
                    }

                    // 遍历每行数据（从第二行开始）
                    for (int i = 1; i < csvLines.Length; i++)
                    {
                        // 使用逗号分隔符将行数据拆分成列数据
                        string[] values = csvLines[i].Split(',');

                        // 将新数据添加到 DataTable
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

        /// <summary>
        /// 导出数据到 CSV 文件
        /// </summary>
        /// <param name="data"></param>
        /// <param name="filePath"></param>
        private void ExportToCSV(DataTable data, string filePath)
        {
            // 确保 DataTable 包含最新的数据（如果需要同步的话）
            // 此处可能需要根据实际情况进行调整，以确保 DataTable 中的数据与 DataGridView 中一致

            // 使用 Encoding.UTF8 指定 UTF-8 编码
            using (StreamWriter writer = new StreamWriter(filePath, false, Encoding.ASCII))
            {
                // 添加CSV文件格式标识
                //writer.WriteLine("sep=,");

                // 写入表头
                writer.WriteLine(string.Join(",", data.Columns.Cast<DataColumn>().Select(column => column.ColumnName)));

                // 写入数据
                foreach (DataRow row in data.Rows)
                {
                    writer.WriteLine(string.Join(",", row.ItemArray.Select(value => value.ToString())));
                }
            }
        }

        //导入设备
        private void button50_Click(object sender, EventArgs e)
        {
            try
            {
                // 打开打开文件对话框
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "CSV Files (*.csv)|*.csv";
                openFileDialog.Title = "Import from CSV";
                openFileDialog.ShowDialog();

                // 如果用户选择了文件，则导入数据到 DataTable 并更新 DataGridView
                if (!string.IsNullOrEmpty(openFileDialog.FileName))
                {
                    dt = ReadDataFromCSV(openFileDialog.FileName);
                    dataTableToListview(dt, DEV_listView);
                    dev_cont= DEV_listView.Items.Count; //得出行数
                    toolStripStatusLabel3.Text = dev_cont.ToString(); //显示行数
                    MessageBox.Show("导入成功！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        //导出设备
        private void btnExport_Click(object sender, EventArgs e)
        {
            try
            {
                // 清空DataTable
                dt.Clear();

                // 将ListView的数据添加到DataTable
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

                // 打开保存文件对话框
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Filter = "CSV Files (*.csv)|*.csv";
                saveFileDialog.Title = "Export to CSV";
                saveFileDialog.ShowDialog();

                // 如果用户选择了文件，则导出数据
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
                // 配置访问的IP地址和端口
                IPEndPoint local = new IPEndPoint(IPAddress.Parse("255.255.255.255"), int.Parse("8015"));

                // 创建环境模块数据包
                EnvCInfoPackType SendEnvPack;

                // 包头赋值
                SendEnvPack.Head = new byte[4];
                SendEnvPack.Head[0] = 0xaa;
                SendEnvPack.Head[1] = 0xbb;
                SendEnvPack.Head[2] = 0xcc;
                SendEnvPack.Head[3] = 0xdd;

                // 指令值
                SendEnvPack.Command = 0xA0;

                // MAC 地址
                SendEnvPack.MacID = new byte[6];
                string macStrProc = textBox14.Text.Replace(":", "");
                byte[] macArray = strToHexByte(macStrProc);
                Array.Copy(macArray, SendEnvPack.MacID, macArray.Length);

                // 数据长度 
                SendEnvPack.DataLen = new byte[2];
                SendEnvPack.DataLen[0] = 0;
                SendEnvPack.DataLen[1] = 18;

                // 填充灯光ID和通道号，留空时使用默认值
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

                // 填充空调和窗帘部分代码（同理可以加上默认值）
                SendEnvPack.AC1_IDaddr = string.IsNullOrEmpty(AC1_ID.Text) ? new byte[4] : strToHexByte(AC1_ID.Text);
                SendEnvPack.AC1_Channel = string.IsNullOrEmpty(AC1_passage.Text) ? (byte)0 : Convert.ToByte(AC1_passage.Text);

                SendEnvPack.AC2_IDaddr = string.IsNullOrEmpty(AC2_ID.Text) ? new byte[4] : strToHexByte(AC2_ID.Text);
                SendEnvPack.AC2_Channel = string.IsNullOrEmpty(AC2_passage.Text) ? (byte)0 : Convert.ToByte(AC2_passage.Text);






                // 校验和
                SendEnvPack.Checksum = 0x00; // 初始化校验和

                byte[] bytes = StructHelper.StuctToByte(SendEnvPack); // 将结构体序列化为字节数组
                SendEnvPack.Checksum = GetByteArrayChecksum(bytes, bytes.Length - 1); // 计算校验和

                bytes = StructHelper.StuctToByte(SendEnvPack); // 重新序列化

                // 通过UDP广播发送数据
                myUdpClient.Send(bytes, bytes.Length, local);

                // 打印日志
                richTextBox1.AppendText(DateTime.Now.ToString("HH:mm:ss") + ": 发送环境模块映射命令...\r\n");
            }
            else
            {
                MessageBox.Show("请填写正确的MAC地址和指令值", "操作提示");
            }
        }
    }

}

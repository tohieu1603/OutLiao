using AF.Communicate;
using AF.Station;
using Autoframe;
using System;
using System.Collections.Generic;
using AF.Common;
using AF.Data;
using Foundation;
using System.Threading;
using System.Xml.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.VisualBasic.Devices;
using System.Web;

namespace Autoframe
{
    public class TcpCommu_Camera1 : TcpCommunicate
    {

        /// <summary>
        /// 初始化锁
        /// </summary>
        private readonly object m_InitLock = new object();

        /// <summary>
        /// 创建TCP连接
        /// </summary>
        public TcpClient tcpLink = null;

        /// <summary>
        /// 接收相机返回的数据(已分割)
        /// </summary>
        private string[] strReceive = null;

        /// <summary>
        /// 接收相机返回的数据(未分割)
        /// </summary>
        protected string strRcvOrg;

        /// <summary>
        /// 发送数据的命令头
        /// </summary>
        string strStartCmd;

        /// <summary>
        /// 结果
        /// </summary>
        public int result = 0;

        /// <summary>
        /// 视觉反馈X
        /// </summary>
        public double dX = 0;
        /// <summary>
        /// 视觉反馈Y
        /// </summary>
        public double dY = 0;
        /// <summary>
        /// 视觉反馈Z
        /// </summary>
        public double dZ = 0;
        /// <summary>
        /// 视觉反馈U
        /// </summary>
        public double dU = 0;
        /// <summary>
        /// 视觉反馈偏移值
        /// </summary>
        public double R = 0;
        /// <summary>
        /// 视觉反馈Y轴运动点位
        /// </summary>
        public double[] DW = new double[] { 0, 0, 0, 0, 0, 0, 0};


    // 命令枚举
    public enum Command
        {
            
            CCD1_Mark1左,
            CCD1_Mark2左,
            CCD1_Mark1示教左,
            CCD1_Mark2示教左,
            CCD1_Mark1右,
            CCD1_Mark2右,
            CCD1_Mark1示教右,
            CCD1_Mark2示教右,

            CCD1_左取料,
            CCD1_右取料,
            CCD1_左取料示教,
            CCD1_右取料示教,

            CCD1_三点标定1开始,
            CCD1_三点标定1过程,
            CCD1_三点标定1结束,

            CCD1_映射1开始,
            CCD1_映射1结束,

            CCD1_三点标定2开始,
            CCD1_三点标定2过程,
            CCD1_三点标定2结束,

            CCD1_映射2开始,
            CCD1_映射2结束,

            CCD1_12点标定开始左,
            CCD1_12点标定过程左,
            CCD1_12点标定结束左,

            CCD1_12点标定开始右,
            CCD1_12点标定过程右,
            CCD1_12点标定结束右,

            CCD1_动静态,
        }

        public TcpCommu_Camera1() : base()
        {
            //绑定网口
            this.tcplink = TcpClientMgr.GetTcpLink(1);
			this.typeCommand = typeof(Command);
        }
        public TcpCommu_Camera1(int nTcpIdx, string strStation) : base()
        {
        }

        /// <summary>
        /// 初始化相机连接
        /// </summary>
        /// <param name="nIpIndex">网口索引</param>
        /// <returns></returns>
        public bool Init(StationEx station, int nIpIndex)
        {
            lock (m_InitLock)
            {
                try
                {
                    this.station = station;
                    bool res = Parameter.GetBit("VisionEnable");
                    if (!res)
                    {
                        Logger.Process(station.Name, "相机未启用");
                        return true;
                    }

                    this.tcpLink = TcpClientMgr.GetTcpLink(nIpIndex);

                    this.tcpLink.Close();
                    for (int i = 0; i < 3; i++)
                    {
                        if (this.tcpLink.Open())
                            break;
                        Thread.Sleep(100);

                    }
                    if (!this.tcpLink.IsOpen)
                    {
                        EventMgr.Warn(ErrCommunicate.报警, this.tcpLink.m_strName, "连接失败".txtTrans(), this.station == null ? "" : this.station.Name);
                        return false;
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    EventMgr.Warn(ErrCommunicate.报警, this.tcpLink.m_strName, "连接失败".txtTrans(), this.station == null ? "" : this.station.Name);
                    return false;
                }
            }

        }


        /// <summary>
        /// 获取发送指令文本
        /// </summary>
        /// <param name="nCmdIdx">命令索引</param>
        /// <param name="param">命令参数</param>
        /// <returns></returns>
        public override string GetSendString(object nCmdIdx, params object[] param)
        {
            if (!(nCmdIdx is Command))
            {
                EventMgr.Error("参数类型错误".txtTrans(TransType.Mark));
                return "";
            }

            if (param.Length==0)
                param = new string[] { "", "", "", "", "", "", "", "", "", "", "", "", "", "" };
            

            switch ((Command)nCmdIdx)
            {
                //case Command.CCD1_定位拍照:
                    
                    //this.CmdSend = $"T1";
                    //if (param != null && param.Length >= 4)
                    //{
                    //    this.CmdSend = $"T1,1,A,{param[0]},{param[1]},{param[2]},{param[3]}";
                    //}
                    //else
                    //{
                    //    this.CmdSend = "T5,1,A,,,,,";
                    //}
                    //break;

                case Command.CCD1_Mark1左:
                case Command.CCD1_Mark2左:
                case Command.CCD1_Mark1右:
                case Command.CCD1_Mark2右:
                case Command.CCD1_左取料:
                case Command.CCD1_右取料:
                    if ((Command)nCmdIdx == Command.CCD1_Mark1左)
                        this.CmdSend = $"T11,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_Mark2左)
                        this.CmdSend = $"T12,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_Mark1右)
                        this.CmdSend = $"T13,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_Mark2右)
                        this.CmdSend = $"T14,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_左取料)
                        this.CmdSend = $"T15,0,0,0";
                    else
                        this.CmdSend = $"T16,0,0,0";
                    break;

                case Command.CCD1_Mark1示教左:
                case Command.CCD1_Mark2示教左:
                case Command.CCD1_Mark1示教右:
                case Command.CCD1_Mark2示教右:
                case Command.CCD1_左取料示教:
                case Command.CCD1_右取料示教:
                    if ((Command)nCmdIdx == Command.CCD1_Mark1示教左)
                        this.CmdSend = $"Teach11,{param[0]},{param[1]},0,{param[2]},{param[3]},0";
                    else if ((Command)nCmdIdx == Command.CCD1_Mark2示教左)
                        this.CmdSend = $"Teach12,{param[0]},{param[1]},0,{param[2]},{param[3]},0";
                    else if ((Command)nCmdIdx == Command.CCD1_Mark1示教右)
                        this.CmdSend = $"Teach13,{param[0]},{param[1]},0,{param[2]},{param[3]},0";
                    else if ((Command)nCmdIdx == Command.CCD1_Mark2示教右)
                        this.CmdSend = $"Teach14,{param[0]},{param[1]},0,{param[2]},{param[3]},0";
                    else if ((Command)nCmdIdx == Command.CCD1_左取料示教)
                        this.CmdSend = $"Teach15,{param[0]},{param[1]},0,{param[2]},{param[3]},0";
                    else
                        this.CmdSend = $"Teach16,{param[0]},{param[1]},0,{param[2]},{param[3]},0";
                    break;

                case Command.CCD1_动静态:
                    this.CmdSend = $"G1";
                    break;

                case Command.CCD1_三点标定1开始:
                case Command.CCD1_三点标定2开始:
                case Command.CCD1_12点标定开始左:
                case Command.CCD1_12点标定开始右:
                    if ((Command)nCmdIdx == Command.CCD1_三点标定1开始)
                        this.CmdSend = $"SC1,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_三点标定2开始)
                        this.CmdSend = $"SC4,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_12点标定开始右)
                        this.CmdSend = $"SC8,0,0,0";
                    else
                        this.CmdSend = $"SC7,0,0,0";
                    break;

                case Command.CCD1_三点标定1过程:
                case Command.CCD1_三点标定2过程:
                case Command.CCD1_12点标定过程左:
                case Command.CCD1_12点标定过程右:
                    if ((Command)nCmdIdx == Command.CCD1_三点标定1过程)
                        this.CmdSend = $"C1,{param[0]},{param[1]},0";
                    else if ((Command)nCmdIdx == Command.CCD1_三点标定2过程)
                        this.CmdSend = $"C4,{param[0]},{param[1]},0";
                    else if ((Command)nCmdIdx == Command.CCD1_12点标定过程右)
                        this.CmdSend = $"C8,{param[0]},{param[1]},{param[2]}";
                    else
                        this.CmdSend = $"C7,{param[0]},{param[1]},{param[2]}";
                    break;

                case Command.CCD1_三点标定1结束:    
                case Command.CCD1_三点标定2结束:
                case Command.CCD1_12点标定结束左:
                case Command.CCD1_12点标定结束右:
                    if ((Command)nCmdIdx == Command.CCD1_三点标定1结束)
                        this.CmdSend = $"EC1,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_三点标定2结束)
                        this.CmdSend = $"EC4,0,0,0";
                    else if ((Command)nCmdIdx == Command.CCD1_12点标定结束右)
                        this.CmdSend = $"EC8,0,0,0";
                    else
                        this.CmdSend = $"EC7,0,0,0";
                    break;
                    
                case Command.CCD1_映射1开始:
                    this.CmdSend = $"C2,{param[0]},{param[1]},0";
                    break;

                case Command.CCD1_映射1结束:
                    this.CmdSend = $"C3,{param[0]},{param[1]},0";
                    break;

                case Command.CCD1_映射2开始:
                    this.CmdSend = $"C5,{param[0]},{param[1]},0";
                    break;

                case Command.CCD1_映射2结束:
                    this.CmdSend = $"C6,{param[0]},{param[1]},0";
                    break;

                default:
                    this.CmdSend = "";
                    break;
            }

            return base.GetSendString(nCmdIdx, param); ;
        }


        /// <summary>
        /// 发送相机命令
        /// </summary>
        /// <param name="strRcv"></param>
        /// <param name="nCmdIdx"></param>
        /// <param name="param"></param>
        /// <returns></returns>
        public bool SendCmd(out string[] strRcv, int nCmdIdx, bool bWait, params string[] param)
        {
            strRcv = new string[] { "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" };
            if (!Parameter.GetBit("VisionEnable"))
            {
                return true;
            }

            if (!this.tcpLink.IsOpen)
                this.tcpLink.Open();
            this.tcpLink.ClearBuffer();

            string strSend = GetSendString(nCmdIdx, param);
            this.tcpLink.WriteLine(strSend);
            Logger.Process(this.station == null ? "" : this.station.Name, $"->[{this.tcpLink.m_strName}] {strSend}");
            switch ((Command)nCmdIdx)
            {
                case Command.CCD1_Mark1左:
                case Command.CCD1_Mark1示教左:
                case Command.CCD1_Mark2左:
                case Command.CCD1_Mark2示教左:
                case Command.CCD1_Mark1右:
                case Command.CCD1_Mark1示教右:
                case Command.CCD1_Mark2右:
                case Command.CCD1_Mark2示教右:
                case Command.CCD1_左取料:
                case Command.CCD1_左取料示教:
                case Command.CCD1_右取料:
                case Command.CCD1_右取料示教:
                case Command.CCD1_动静态:
                case Command.CCD1_三点标定1开始:
                case Command.CCD1_三点标定1过程:
                case Command.CCD1_三点标定1结束:
                case Command.CCD1_映射1开始:
                case Command.CCD1_映射1结束:
                case Command.CCD1_三点标定2开始:
                case Command.CCD1_三点标定2过程:
                case Command.CCD1_三点标定2结束:
                case Command.CCD1_映射2开始:
                case Command.CCD1_映射2结束:
                case Command.CCD1_12点标定开始左:
                case Command.CCD1_12点标定过程左:
                case Command.CCD1_12点标定结束左:
                case Command.CCD1_12点标定开始右:
                case Command.CCD1_12点标定过程右:
                case Command.CCD1_12点标定结束右:
                default:
                    this.CmdSend = "";
                    break;
            }
            Delay(100);
            if(!bWait)
                return true;

            bool bResult = WaitReplyAndProcess(out strRcv, nCmdIdx);

            if (!bResult)
                return false;
            return true;

        }

        /// <summary>
        /// 等待回复并处理
        /// </summary>
        /// <param name="strDatas"></param>
        /// <param name="nCmdIdx"></param>
        /// <param name="data"></param>
        /// <param name="bCheckRcv"></param>
        /// <param name="respond"></param>
        /// <returns></returns>
        public bool WaitReplyAndProcess(out string[] strDatas, int nCmdIdx)
        {
            strDatas = new string[] { };
            if (Parameter.GetBit("VisionEnable"))
            {
                strDatas = new string[] { "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" };
                return true;
            }

            if (!Recevie(out strDatas, strStartCmd))
                return false;

            AnalyzeRcvString(nCmdIdx);
            return true;

        }

        /// <summary>
        /// 接收回复
        /// </summary>
        /// <param name="strDatas"></param>
        /// <param name="strStartWith"></param>
        /// <param name="strEndWith"></param>
        /// <param name="nTimeOut"></param>
        /// <param name="nCmdIdx"></param>
        /// <returns></returns>
        private bool Recevie(out string[] strDatas, string strStartWith, string strEndWith = "", int nTimeOut = 0, int nCmdIdx = -1)
        {
            string strTemp = "";
            strReceive = null;
            strDatas = new string[] { };
            if (this.station.WaitTcp(tcpLink, out strTemp, strStartWith, "", nTimeOut, false))
            {
                strRcvOrg = strTemp;
                strReceive = strTemp.Split(',');
                for (int i = 0; i < strReceive.Length; ++i)
                    strReceive[i] = strReceive[i].Trim();
                strDatas = strReceive;
                return true;
            }
            else
            {
                for (int i = 0; i < strReceive.Length; ++i)
                    strReceive[i] = "";
                strDatas = strReceive;
                strRcvOrg = "";
                return false;
            }
        }


        /// <summary>
        /// 接受数据解析
        /// </summary>
        /// <param name="nCmdIdx">命令索引</param>
        public override bool AnalyzeRcvString(object nCmdIdx)
        {
            if (!(nCmdIdx is Command))
            {
                EventMgr.Error("参数类型错误".txtTrans(TransType.Mark));
                return false;
            }

            switch ((Command)nCmdIdx)
            {
                case Command.CCD1_Mark1示教左:
                case Command.CCD1_Mark1示教右:
                case Command.CCD1_Mark2示教左:
                case Command.CCD1_Mark2示教右:
                case Command.CCD1_左取料示教:
                case Command.CCD1_右取料示教:
                case Command.CCD1_三点标定1开始:
                case Command.CCD1_三点标定1过程:
                case Command.CCD1_三点标定1结束:
                case Command.CCD1_三点标定2开始:
                case Command.CCD1_三点标定2过程:
                case Command.CCD1_三点标定2结束:
                case Command.CCD1_映射1开始:
                case Command.CCD1_映射1结束:
                case Command.CCD1_映射2开始:
                case Command.CCD1_映射2结束:
                case Command.CCD1_12点标定开始左:
                case Command.CCD1_12点标定过程左:
                case Command.CCD1_12点标定结束左:
                case Command.CCD1_12点标定开始右:
                case Command.CCD1_12点标定过程右:
                case Command.CCD1_12点标定结束右:
                case Command.CCD1_左取料:
                case Command.CCD1_右取料:
                    result = GetRcvInt(1);                   
                    break;

                case Command.CCD1_Mark2左:
                case Command.CCD1_Mark2右:
                    result = GetRcvInt(1);
                    dX = GetRcvDouble(2);
                    dY = GetRcvDouble(3);
                    dU = GetRcvDouble(4);
                    break;

                case Command.CCD1_Mark1左:
                case Command.CCD1_Mark1右:
                    result = GetRcvInt(1);
                    //ushort j = 2;
                    //for (int i = 0; i < 14; i++)
                    //{
                    //    string str = GetRcvString(j);
                    //    char[] char1 = { '_' };
                    //    string[] ss = str.Split(char1);
                    //    DW[i] = Convert.ToDouble(ss[1]);
                    //    j++;
                    //}
                   
                    break;

                default:
                  
                    break;
            }
            return true;
        }
    }
}
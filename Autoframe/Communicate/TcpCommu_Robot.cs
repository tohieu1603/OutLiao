using AF.Common;
using AF.Communicate;
using AF.Data;
using AF.Station;
using Autoframe;
using System;
using System.Collections.Generic;

namespace Autoframe
{
    public class TcpCommu_Robot : TcpCommunicate
    {
        //通讯变量
        public double fX;
        public double fY;
        public double fZ;
        public double fU;
        public string strRobotRec;

        /// <summary>
        /// 结果
        /// </summary>
        public int result = 0;
        public string cmd = "";

        // 命令枚举
        public enum Command
        {

            运行模式,



            初始位,
            
            Home位,
            U轴过度位pick,
            U轴过度位put,
            左取料,
            右取料,
            左取玻璃,
            右取玻璃,
            左取料R翻转位,
            右取料R翻转位,
            取料NG抬升,
            放料1,
            放料2,
            放料3,
            拍照位,
            抛料,
            玻璃抛料,
            安全下降,


            下相机动态,
            下相机静态,
            模组上相机示教拍照位,
            模组上相机十二点标定中心拍照位左,
            模组上相机十二点标定中心拍照位右,


            机器人去放料位置1,
            机器人去放料位置2,
            机器人去放料位置3,
            机器人去下相机拍照位,
            机器人去左工位取料位置,
            机器人去右工位取料位置,
            单控IO,
            双控IO,
            获取取料位,
            获取拍照位,
            IO检测
        }

        public TcpCommu_Robot() : base()
        {
            //绑定网口
            this.tcplink = TcpClientMgr.GetTcpLink(0);
        }

        /// <summary>
        /// 获取发送指令文本
        /// </summary>
        /// <param name="nCmdIdx">命令索引</param>
        /// <param name="param">命令参数</param>
        /// <returns></returns>
        public override string GetSendString(object nCmdIdx, params object[] param)
        {

            if (param == null)
                param = new string[] { "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" };
          
            if (!(nCmdIdx is Command))
            {
                EventMgr.Error("参数类型错误".txtTrans(TransType.Mark));
                return "";
            }
            switch ((Command)nCmdIdx)
            {

                case Command.运行模式:
                    this.CmdSend = $"RunMode,{param[0]}";
                    break;

                case Command.初始位:
                    this.CmdSend = $"Home,{param[0]}";                   
                    break;

                
                case Command.Home位:
                    this.CmdSend = $"Initsafe,{param[0]}";
                    break;

                case Command.U轴过度位pick:
                    this.CmdSend = $"Transitionpick,{param[0]}";
                    break;

                case Command.U轴过度位put:
                    this.CmdSend = $"Transitionput,{param[0]}";
                    break;

                case Command.左取料:
                    this.CmdSend = $"Pick_L,{param[0]},{param[1]}";
                    break;

                case Command.右取料:
                    this.CmdSend = $"Pick_R,{param[0]},{param[1]}";
                    break;

                case Command.左取玻璃:
                    this.CmdSend = $"Pickglass_L,{param[0]}";
                    break;

                case Command.右取玻璃:
                    this.CmdSend = $"Pickglass_R,{param[0]}";
                    break;

                case Command.左取料R翻转位:
                    this.CmdSend = $"WaitPL,{param[0]}";
                    break;

                case Command.右取料R翻转位:
                    this.CmdSend = $"WaitPR,{param[0]}";
                    break;

                case Command.取料NG抬升:
                    this.CmdSend = $"PickNGUP,{param[0]}";
                    break;

                case Command.放料1:
                    this.CmdSend = $"Put_P1,{param[0]}";
                    break;

                case Command.放料2:
                    this.CmdSend = $"Put_P2,{param[0]}";
                    break;

                case Command.放料3:
                    this.CmdSend = $"Put_P3,{param[0]}";
                    break;

                case Command.拍照位:

                    this.CmdSend = $"Upsnap,{param[0]}";
                    break;

                case Command.抛料:
                    this.CmdSend = $"Throw,{param[0]}";
                    break;

                case Command.玻璃抛料:
                    this.CmdSend = $"Throw1,{param[0]}";
                    break;
                case Command.安全下降:
                    this.CmdSend = $"SafeZ,{param[0]}";
                    break;

                case Command.下相机动态:
                    this.CmdSend = $" DownCCDSnap_DT,{param[0]}";
                    break;

                case Command.下相机静态:
                    this.CmdSend = $" DownCCDSnap_JT,{param[0]}";
                    break;

                case Command.模组上相机示教拍照位:
                    this.CmdSend = $" UpSnapTeach,{param[0]}";
                    break;

                case Command.模组上相机十二点标定中心拍照位左:
                    this.CmdSend = $" UpSnap1Cali,{param[0]},{param[1]}";
                    break;

                case Command.模组上相机十二点标定中心拍照位右:
                    this.CmdSend = $" UpSnap2Cali,{param[0]},{param[1]}";
                    break;

                case Command.机器人去放料位置1:
                    this.CmdSend = "ReadAllGP,1";
                    break;

                case Command.机器人去放料位置2:
                    this.CmdSend = "ReadAllGP,2";
                    break;

                case Command.机器人去放料位置3:
                    this.CmdSend = "ReadAllGP,3";
                    break;

                case Command.机器人去下相机拍照位:
                    this.CmdSend = "ReadAllGP,4";
                    break;

                case Command.机器人去左工位取料位置:
                    this.CmdSend = "ReadAllGP,5";
                    break;

                case Command.机器人去右工位取料位置:
                    this.CmdSend = "ReadAllGP,6";
                    break;

                

                case Command.单控IO:
                    this.CmdSend = $" SingleIO,{param[0]},{param[1]}";
                    break;

                case Command.双控IO:
                    this.CmdSend = $" DualIO,{param[0]},{param[1]},{param[2]},{param[3]}";
                    break;

                case Command.获取取料位:
                    if (param != null && param.Length >= 0)
                        this.CmdSend = $"ReadAllGP,{param[0]}";
                    else
                        this.CmdSend = "Get_Pick";
                    break;

                case Command.获取拍照位:
                    if (param != null && param.Length >= 0)
                        this.CmdSend = $"Get_Snap";
                    else
                        this.CmdSend = "Get_Snap";
                    break;

                case Command.IO检测:
                    this.CmdSend = $" IoScan,{param[0]},{param[1]},{param[2]},{param[3]}";
                    break;

                default:
                    this.CmdSend = "";
                    break;
            }

            return base.GetSendString(nCmdIdx, param); 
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
                case Command.初始位:
                    cmd = GetRcvString(0);
                    result = GetRcvInt(1);

                    break;
                case Command.左取料:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
                case Command.右取料:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
                case Command.左取玻璃:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
                case Command.右取玻璃:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
                case Command.放料1:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
                case Command.放料2:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
                case Command.放料3:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
                case Command.抛料:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
               
                case Command.拍照位:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;

                case Command.安全下降:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;

                case Command.运行模式:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;

                case Command.单控IO:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;

                case Command.双控IO:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;

                case Command.机器人去放料位置1:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(3);
                    fY = GetRcvDouble(4);
                    fZ = GetRcvDouble(5);
                    fU = GetRcvDouble(6);
                    break;

                case Command.机器人去放料位置2:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(3);
                    fY = GetRcvDouble(4);
                    fZ = GetRcvDouble(5);
                    fU = GetRcvDouble(6);
                    break;

                case Command.机器人去放料位置3:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(3);
                    fY = GetRcvDouble(4);
                    fZ = GetRcvDouble(5);
                    fU = GetRcvDouble(6);
                    break;

                case Command.机器人去下相机拍照位:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(3);
                    fY = GetRcvDouble(4);
                    fZ = GetRcvDouble(5);
                    fU = GetRcvDouble(6);
                    break;

                case Command.机器人去左工位取料位置:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(3);
                    fY = GetRcvDouble(4);
                    fZ = GetRcvDouble(5);
                    fU = GetRcvDouble(6);
                    break;

                case Command.机器人去右工位取料位置:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(3);
                    fY = GetRcvDouble(4);
                    fZ = GetRcvDouble(5);
                    fU = GetRcvDouble(6);
                    break;

                case Command.下相机动态:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;

                case Command.下相机静态:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;
             

                case Command.模组上相机示教拍照位:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(2);
                    fY = GetRcvDouble(3);
                    fZ = GetRcvDouble(5);                  
                    break;

                case Command.模组上相机十二点标定中心拍照位左:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(2);
                    fY = GetRcvDouble(3);
                    fU = GetRcvDouble(4);
                    break;

                case Command.模组上相机十二点标定中心拍照位右:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)},{GetRcvString(2)}";
                    result = GetRcvInt(1);
                    fX = GetRcvDouble(2);
                    fY = GetRcvDouble(3);
                    fU = GetRcvDouble(4);
                    break;

                case Command.IO检测:
                    cmd = $"{GetRcvString(0)},{GetRcvInt(1)}";
                    result = GetRcvInt(1);
                    break;

            }
            return true;
        }

        /// <summary>
        /// 机械手发送指令接口
        /// </summary>
        /// <param name="strRcv">接收数据</param>
        /// <param name="nCmdIdx">机械手指令</param>
        /// <param name="bWait">是否等待接收数据</param>
        /// <param name="param">机械手参数</param>
        /// <returns></returns>
        public bool SendCmd(out string[] strRcv, int nCmdIdx, bool bWait, params object[] param)
        {
            strRcv = new string[] { "", "", "", "", "", "" };

            if (!this.tcplink.IsOpen)
            {
                this.tcplink.Open();
            }
            this.tcplink.ClearBuffer();

            string strSend = GetSendString((Command)nCmdIdx, param);
            this.tcplink.WriteLine(strSend);
            Logger.Process(this.station == null ? "" : this.station.Name, $"->[{this.tcplink.m_strName}] {strSend}");

            Delay(100);

            if (!bWait)
            {
                return true;
            }
            bool bResult = WaitReplyAndProcess(out strRcv, nCmdIdx);
            if (!bResult)
            {
                return false;
            }
            return true;

        }
        /// <summary>
        /// 等待机械手回复并解析
        /// </summary>
        /// <param name="strDatas"></param>
        /// <param name="nCmdIdx"></param>
        /// <returns></returns>
        private bool WaitReplyAndProcess(out string[] strDatas, int nCmdIdx)
        {
           // strDatas = new string[] { "", "", "", "", "", "" };
            if (!Recevie(out strDatas, ""))
            {
                return false;
            }
            AnalyzeRcvString((Command)nCmdIdx);
            return true;
        }
        /// <summary>
        /// TCP接收数据
        /// </summary>
        /// <param name="strDatas"></param>
        /// <param name="strStartWish"></param>
        /// <param name="strEndWish"></param>
        /// <param name="nTimeOut"></param>
        /// <returns></returns>
        private bool Recevie(out string[] strDatas, string strStartWish, string strEndWish = "", int nTimeOut = 0)
        {
            string strTemp = "";
            //strDatas = new string[] { };

            if (this.station.WaitTcp(tcplink, out strTemp, strStartWish, strEndWish, nTimeOut, false))
            {
                string strRcvOrg = strTemp;
                strRobotRec = strTemp;
                string[] strReceive = strTemp.Split(',');
                for (int i = 0; i < strReceive.Length; i++)
                {
                    strReceive[i] = strReceive[i].Trim();
                }
                strDatas = strReceive;
                return true;
            }
            else
            {
                strDatas = new string[] { "", "", "", "", "", "" };
                return false;
            }
        }

    }
}
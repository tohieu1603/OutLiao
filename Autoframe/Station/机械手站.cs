using AF.Card;
using AF.Common;
using AF.Data;
using AF.Station;
using Microsoft.VisualBasic.Logging;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using AF.Communicate;

namespace Autoframe
{
    public class 机械手站 : StationEx
    {

        TcpCommu_Robot Robot = new TcpCommu_Robot();
        TcpCommu_Robot Robot机械手=new TcpCommu_Robot();
        InoRobot LinkRobot = new InoRobot(TcpClientMgr.GetTcpLink(0).m_strIP);
        string[] RobotRcv = new string[] { };
        ProductData total = new ProductData();
        //string RoRcv = "";

        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 机械手站(string strName) : base(strName)
        {
            HardwareConfig();
            CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { };
            //配置站位界面显示输出
            arrayDO = new object[] {  };
            //配置站位界面显示气缸
            arrayCylinder = new object[] {  };
            //配置站位轴
            arrayAxis = new object[] { AXIS.机械手R轴 };
        }
        ProductData productData = new ProductData();
        //TcpCommu_Camera2 Cam_复检相机;
        public string strRet = "";
        public string strRcv = "";
        TcpCommu_Camera2 CCD2 = new TcpCommu_Camera2();
        string[] VisionRcv2 = new string[] { };

        /// <summary>
        /// 左右工位预料完成延时触发信号(1.左取料完成  2.右取料完成)
        /// </summary>
        public int ZY = 0;
        public int PickNG = 0;
        public int NG = 0;//再取次数，两次偏移距离不同
        /// <summary>
        /// 站位内的点位枚举
        /// </summary>
        public enum POINT
        {       
            取料位,
            放料位,
        }

        /// <summary>
        /// 产品穴位，与产品是一对一
        /// </summary>
        public enum NestEnum
        {
            结果,
        }

        public override void OnStop()
        {
            
           
            LinkRobot?.pause();
            LinkRobot.disConnect();
            Robot机械手?.DeInit();
        }
        public override void OnPause()
        {
            LinkRobot?.pause();
            //Delay(200);
        }
        public override void OnResume()
        {
           
            LinkRobot?.start();
           
        }

        /// <summary>
        /// 初始化时设置站位安全状态，用来设备初始化时各站位之间相互卡站，
        /// 控制各站位先后动作顺序用，比如流水线组装，肯定需要组装的Z轴升
        /// 起后，流水线才能动作这种情况
        /// </summary>
        public override void Preinit()
        {
            RegBit.机械手初始化回待机位完成.Set(false);
            RegBit.机械手初始化完成.Set(false);
            RegBit.机械手运动中.Set(false);
            RegBit.机械手右载台取料完成.Set(false);
            RegBit.机械手左载台取料完成.Set(false);
            RegBit.顶升1放料完成.Set(false);
            RegBit.顶升2放料完成.Set(false);
            RegBit.顶升3放料完成.Set(false);
            switch (Process)
            {
                case AutoProcess.生产:
                case AutoProcess.空跑:
                    this.InitEntry = "初始化流程开始";
                    this.AutoEntry = "生产流程开始";
                    break;
                case AutoProcess.CCD1_十二点标定左:
                case AutoProcess.CCD1_十二点标定右:
                case AutoProcess.左移载示教:
                case AutoProcess.右移载示教:
                    this.InitEntry = "初始化流程开始";
                    this.AutoEntry = StepEmpty;
                    break;
                case AutoProcess.复检上相机CCD2棋盘格标定:
                    this.InitEntry = "初始化流程开始";
                    this.AutoEntry = "相机标定开始";
                    break;
                default:
                    this.InitEntry = StepExit;
                    this.AutoEntry = StepEmpty;
                    break;
            }
        }



        protected override string InitRun(string strStep)
        {
            switch (strStep)
            {
                case "初始化流程开始":
                    Delay(3000);
                    Robot机械手.Init(this);
                    return "连接相机";

                case "连接相机":
                    CCD2 = new TcpCommu_Camera2();
                    if (!CCD2.Init(this))
                        return "连接相机";
                    else
                        Logger.Process(Name, "相机连接成功");
                    return "烤盘顶升吸真空关闭";

                case "烤盘顶升吸真空关闭":
                    烤盘顶升吸真空(false);
                    //return "机械手初始化";
                    return "等待搬运站初始化完成";

                case "等待搬运站初始化完成":
                    if (Process == AutoProcess.生产 || Process == AutoProcess.空跑)
                    {
                        WaitRegBit(RegBit.搬运模组站初始化完成, true);
                        return "通讯初始化";
                    }
                    else
                    {
                        return "通讯初始化";
                    }

                case "通讯初始化":
                    Delay(3000);
                    this.Robot.Init(this);
                    LinkRobot.Connect();
                    Delay(200);
                    LinkRobot.ResetError();
                    Delay(200);
                    LinkRobot.servoON();
                    Delay(200);
                    LinkRobot.switchAutoMode();
                    Delay(200);
                    LinkRobot.start();
                    Delay(2000);
                    return "点位校验";

                case "点位校验":
                    if (!IsDryRun)
                    {
                        //读取csv文件点位
                        List<RobotPosItem> csvPos = new List<RobotPosItem>();
                        csvPos = GetCsvPos(Program.csvRobotPos_Path);

                        //读取机械手点位
                        List<RobotPosItem> RotPos = new List<RobotPosItem>();
                        for (int i = 1; i < 10; i++)
                        {
                            
                                    //this.Robot.Communicate(TcpCommu_Robot.Command.获取取料位, ref strRcv, true);
                                    this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.获取取料位, true,i);
                                    RotPos.Add(new RobotPosItem(RobotRcv[2], Convert.ToDouble(RobotRcv[3]), Convert.ToDouble(RobotRcv[4]), Convert.ToDouble(RobotRcv[5]), Convert.ToDouble(RobotRcv[6])));
                        }
                        //比较点位
                        if (!compareRobotPos(RotPos, csvPos))
                        {
                            int Rotsel = ShowMessage("机械手点位与本地文件不一致，请检查", "报警提示", new string[] { "退出", "已经确认，重新写入本地文件" });
                            if (Rotsel == 0)
                            {
                                RegBit.机械手初始化完成.Set(false);
                                return StepEntry;
                            }
                            else
                            {
                                //重写文件
                                overWriteRotPos(RotPos, Program.csvRobotPos_Path);
                                return "机械手初始化";
                            }
                        }
                        else
                            return "机械手初始化";
                    }  //判断是不是空跑模式
                    else

                        return "机械手初始化";

                case "机械手初始化":
                    PickNG = 0;
                    NG = 0;
                    ZY = 0;
                    Robot机械手.Communicate(TcpCommu_Robot.Command.初始位, ref strRcv, AxisHandle.SpeedPercent);//U轴旋转位
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.初始位, true,AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) 
                    {
                        return "轴上使能";
                    }
                    else
                    { 
                        ShowMessage("机械手初始化异常，请检查！");
                        return "机械手初始化";
                    }
                case "轴上使能":
                    AXIS.机械手R轴.ServoOn(true);
                    Delay(200);
                    AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.机械手R轴);
                    Delay(200);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) ;
                   
                    return "机械手回待机位";

                case "机械手回待机位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.Home位, ref strRcv, AxisHandle.SpeedPercent);//初始安全位
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.待机位, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1)
                    {
                        RegBit.机械手初始化回待机位完成.Set(true);
                        return "判断机械手吸真空状态";
                    }
                    else
                    {
                        ShowMessage("机械手回待机位异常，请检查！");
                        return "机械手回待机位";
                    }
                case "判断机械手吸真空状态":
                    //Robot机械手.Communicate(TcpCommu_Robot.Command.双控IO, ref strRcv, "6",1,"8",1);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.IO检测, ref strRcv, "6", 1, "8", 1);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.双控IO, true,"1OUT6", 1, "1OUT8", 1);
                    if (Robot机械手.result == 0)
                    {
                        return "机械手抛料";

                    }
                    else
                    {
                        return "机械手吸真空关闭";
                    }
                 

               

                case "机械手抛料":
                    //Robot机械手.Communicate(TcpCommu_Robot.Command.抛料, ref strRcv, AxisHandle.SpeedPercent);
                    ////this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.抛料, true, AxisHandle.SpeedPercent);
                    //if (Robot机械手.result == 1)
                    //{
                    //    return "机械手回home点";
                    //}
                    //else
                    //{
                    //    ShowMessage("机械手抛料异常，请检查！");
                    //    return "机械手抛料";
                    //}
                    Robot机械手.Communicate(TcpCommu_Robot.Command.双控IO, ref strRcv, "6", 0, "8", 0);
                    ShowMessage("请取走机械手上物料！");
                    return "判断机械手吸真空状态";

                case "机械手吸真空关闭":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.双控IO, ref strRcv, "6", 0, "8", 0);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.双控IO, true, "1OUT6", 0, "1OUT8", 0);
                    return "机械手回home点";

                case "机械手回home点":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.Home位, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.Home位, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1)
                    {
                        return "初始化完成";
                    }
                    else
                    {
                        ShowMessage("机械手回待机位异常，请检查！");
                        return "机械手回home点";
                    }

                    
                case "初始化完成":
                    //if(DI.抛料位有无检测.Get() == true)
                    //{
                    //    ShowMessage("请取走抛料位物料！");
                    //    return "初始化完成";
                    //}
                    //else
                    //{
                        if (!IsDryRun)
                        {
                            Robot机械手.Communicate(TcpCommu_Robot.Command.运行模式, ref strRcv, 1);//
                                                                                             //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.运行模式, true, 1);
                        }
                        else
                        {
                            Robot机械手.Communicate(TcpCommu_Robot.Command.运行模式, ref strRcv, 0);//
                                                                                             //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.运行模式, true, 0);
                        }
                        RegBit.机械手初始化完成.Set(true);
                   // }
                    //结束初始化
                    return StepExit;
                default:
                    return null;
            }
        }

        protected override string ProduceRun(string strStep)
        {
           
            switch (strStep)
            {
                case "生产流程开始":
                    
                    return "等待搬运模组运动结束";


                case "等待搬运模组运动结束":
                    //WaitRegBit(RegBit.搬运模组运动中, false);
                    return "等待载台可取料信号";


                case "等待载台可取料信号":
                    #region
                    //RegBit[] bit = { RegBit.左载台可取料, RegBit.右载台可取料 };
                    //RegBit bit_等到的寄存器 = WaitRegBit(bit, true);
                    //switch (bit_等到的寄存器)
                    //{
                    //    case RegBit.左载台可取料:
                    //        RegBit.左载台可取料.Set(false);
                    //        return "机械手到左载台取料位";
                    //    case RegBit.右载台可取料:
                    //        RegBit.右载台可取料.Set(false);
                    //        return "机械手到右载台取料位";
                    //}
                    //return "等待载台可取料信号";
                    #endregion
                    if(RegBit.清料模式.Get() == true)
                    {
                        return StepEmpty;
                    }
                    if (RegBit.机械手左载台可取料.Get() == true)
                    {
                        
                        if (机械手_搬运模组派工("机械手") == true)
                        {
                            RegBit.机械手左载台可取料.Set(false);
                            RegBit.机械手运动中.Set(true);
                            return "机械手到左载台U轴过度位";
                        }
                        else
                        {
                            return "等待载台可取料信号";
                        }
                       
                    }
                    else if (RegBit.机械手右载台可取料.Get() == true)
                    {
                        
                        if (机械手_搬运模组派工("机械手") == true)
                        {
                            RegBit.机械手右载台可取料.Set(false);
                            RegBit.机械手运动中.Set(true);
                            return "机械手到右载台U轴过度位";
                        }
                        else
                        {
                            return "等待载台可取料信号";
                        }               
                    }
                    else
                        return "等待载台可取料信号";
                    //需要机械手增加Z轴上抬
                #region 机械手左取料

                case "机械手到左载台U轴过度位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位pick, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.U轴过度位pick, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) ;
                    return "机械手到左载台R翻转位";

                case "机械手到左载台R翻转位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.左取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.左取料R翻转位, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) ;
                    return "机械手到左载台R轴运动到翻转位";

                case "机械手到左载台R轴运动到翻转位":
                    AxisSingleTo(POINT.取料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.机械手R轴);
                    return "机械手到左载台取料位";

                case "机械手到左载台取料位":
                    ZY = 1;
                    if (Parameter.GetBit("Product_type"))//玻璃物料
                    {
                        if (PickNG == 1)
                        {
                            //if (Parameter.GetBit("Product_type"))//玻璃物料
                            Robot机械手.Communicate(TcpCommu_Robot.Command.左取玻璃, ref strRcv, 30);//速度30时，取料Y方向多偏移1.2mm
                            PickNG = 0;
                        }
                        else
                        {
                            if (AxisHandle.SpeedPercent == 30)
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.左取玻璃, ref strRcv, 31);
                            }
                            else
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.左取玻璃, ref strRcv, AxisHandle.SpeedPercent);
                            }
                        }
                    }
                    else
                    {
                        if (PickNG == 1)
                        {
                            if (RegInt.清洗篮穴位计数左.Get() == 1)
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, 30, 16);//速度30时，取料Y方向多偏移0.4mm
                            }
                            else
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, 30, 32);//速度30时，取料Y方向多偏移0.4mm                             
                            }  
                            PickNG = 0;                        
                        }
                        else if (PickNG == 2)
                        {
                            if (RegInt.清洗篮穴位计数左.Get() == 1)
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, 29, 16);//速度29时，取料Y方向多偏移0.6mm
                            }
                            else
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, 29, 32);//速度29时，取料Y方向多偏移0.6mm                             
                            }
                            PickNG = 0;
                        }
                        else
                        {
                            if (AxisHandle.SpeedPercent == 30 || AxisHandle.SpeedPercent == 29)
                            {
                                if (RegInt.清洗篮穴位计数左.Get() == 1)
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, 31, 16);
                                }
                                else
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, 31, 32);                          
                                }
                            }
                            else
                            {
                                if (RegInt.清洗篮穴位计数左.Get() == 1)
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, AxisHandle.SpeedPercent, 16);
                                }
                                else
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.左取料, ref strRcv, AxisHandle.SpeedPercent, 32);                            
                                }
                            }
                        }
                    }
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.左取料, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 0)
                    {

                        ShowMessage("机械手到左取料位异常，请检查！");
                        Robot机械手.Communicate(TcpCommu_Robot.Command.左取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                        AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                        WaitAxis(AXIS.机械手R轴);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                        if (ZY == 1)//局部变量，延迟给机械手取料完成信号，防止视觉和机械手干扰。
                        {
                            RegBit.机械手左载台取料完成.Set(true);
                        }
                        else if (ZY == 2)
                        {
                            RegBit.机械手右载台取料完成.Set(true);
                        }
                        ZY = 0;
                        return "机械手回待机位";
                    }
                    else if (Robot机械手.result == 2)
                    {
                        if (ShowMessage($"{this.Name}机械手吸真空1失败,请检查", "取料失败", new string[] { "再取一次", "取下一片" }) == 0)
                        {
                            NG++;
                            if(NG==1)
                            {
                                PickNG = 1;
                            }
                            else
                            {
                                PickNG = 2;
                                NG = 0;
                            }
                            return "机械手到左载台取料位";
                        }
                        else
                        {
                            Robot机械手.Communicate(TcpCommu_Robot.Command.取料NG抬升, ref strRcv, AxisHandle.SpeedPercent);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.左取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                            AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.机械手R轴);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                            if (ZY == 1)//局部变量，延迟给机械手取料完成信号，防止视觉和机械手干扰。
                            {
                                RegBit.机械手左载台取料完成.Set(true);
                            }
                            else if (ZY == 2)
                            {
                                RegBit.机械手右载台取料完成.Set(true);
                            }
                            ZY = 0;
                            return "机械手回待机位";
                        }
                    }
                    else if (Robot机械手.result == 3)
                    {
                        if (ShowMessage($"{this.Name}机械手吸真空2失败,请检查", "取料失败", new string[] { "再取一次", "取下一片" }) == 0)
                        {
                            PickNG = 1;
                            return "机械手到左载台取料位";
                        }
                        else
                        {
                            Robot机械手.Communicate(TcpCommu_Robot.Command.取料NG抬升, ref strRcv, AxisHandle.SpeedPercent);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.左取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                            AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.机械手R轴);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                            if (ZY == 1)//局部变量，延迟给机械手取料完成信号，防止视觉和机械手干扰。
                            {
                                RegBit.机械手左载台取料完成.Set(true);
                            }
                            else if (ZY == 2)
                            {
                                RegBit.机械手右载台取料完成.Set(true);
                            }
                            ZY = 0;
                            return "机械手回待机位";
                        }
                    }
                    else
                    {

                        return "机械手运动到左R翻转位";
                    }

                case "机械手运动到左R翻转位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.左取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                    AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.机械手R轴);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.左取料R翻转位, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) ;
           
                   // RegBit.机械手左载台取料完成.Set(true);
                    return "R轴运动到拍照位";

                #endregion
                    //需要机械手增加Z轴上抬
                #region 机械手右取料

                case "机械手到右载台U轴过度位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位pick, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.U轴过度位pick, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) ;
                    return "机械手到右载台R翻转位";

                case "机械手到右载台R翻转位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.右取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.右取料R翻转位, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) ;
                    return "机械手到右载台R轴运动到翻转位";

                case "机械手到右载台R轴运动到翻转位":
                    AxisSingleTo(POINT.取料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.机械手R轴);
                    return "机械手到右载台取料位";

                case "机械手到右载台取料位":
                    ZY = 2;
                    if (Parameter.GetBit("Product_type"))//玻璃物料
                    {
                        if (PickNG == 1)
                        {
                            Robot机械手.Communicate(TcpCommu_Robot.Command.右取玻璃, ref strRcv, 30);//速度30时，取料Y方向多偏移1.2mm
                            PickNG = 0;
                        }
                        else
                        {
                            if (AxisHandle.SpeedPercent == 30)
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.右取玻璃, ref strRcv, 31);
                            }
                            else
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.右取玻璃, ref strRcv, AxisHandle.SpeedPercent);
                            }
                        }
                    }
                    else
                    {
                        if (PickNG == 1)
                        {
                            if (RegInt.清洗篮穴位计数右.Get() == 1)
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, 30, 16);//速度30时，取料Y方向多偏移0.4mm
                            }
                            else
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, 30, 32);//速度30时，取料Y方向多偏移0.4mm                             
                            }
                            PickNG = 0;
                        }
                        else if (PickNG == 2)
                        {
                            if (RegInt.清洗篮穴位计数右.Get() == 1)
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, 29, 16);//速度29时，取料Y方向多偏移0.6mm
                            }
                            else
                            {
                                Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, 29, 32);//速度29时，取料Y方向多偏移0.6mm                             
                            }
                            PickNG = 0;
                        }
                        else
                        {
                            if (AxisHandle.SpeedPercent == 30 || AxisHandle.SpeedPercent == 29)
                            {
                                if (RegInt.清洗篮穴位计数右.Get() == 1)
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, 31, 16);
                                }
                                else
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, 31, 32);
                                }
                            }
                            else
                            {
                                if (RegInt.清洗篮穴位计数右.Get() == 1)
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, AxisHandle.SpeedPercent, 16);
                                }
                                else
                                {
                                    Robot机械手.Communicate(TcpCommu_Robot.Command.右取料, ref strRcv, AxisHandle.SpeedPercent, 32);
                                }
                            }
                        }
                    }
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.右取料, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 0)
                    {

                        ShowMessage("机械手到右取料位异常，请检查！");
                        Robot机械手.Communicate(TcpCommu_Robot.Command.右取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                        AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                        WaitAxis(AXIS.机械手R轴);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                        if (ZY == 1)//局部变量，延迟给机械手取料完成信号，防止视觉和机械手干扰。
                        {
                            RegBit.机械手左载台取料完成.Set(true);
                        }
                        else if (ZY == 2)
                        {
                            RegBit.机械手右载台取料完成.Set(true);
                        }
                        ZY = 0;
                        return "机械手回待机位";
                    }
                    else if (Robot机械手.result == 2)
                    {
                        if (ShowMessage($"{this.Name}机械手吸真空1失败,请检查", "取料失败", new string[] { "再取一次", "取下一片" }) == 0)
                        {
                            NG++;
                            if (NG == 1)
                            {
                                PickNG = 1;
                            }
                            else
                            {
                                PickNG = 2;
                                NG = 0;
                            }
                            return "机械手到右载台取料位";
                        }
                        else
                        {
                            Robot机械手.Communicate(TcpCommu_Robot.Command.取料NG抬升, ref strRcv, AxisHandle.SpeedPercent);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.右取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                            AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.机械手R轴);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                            if (ZY == 1)//局部变量，延迟给机械手取料完成信号，防止视觉和机械手干扰。
                            {
                                RegBit.机械手左载台取料完成.Set(true);
                            }
                            else if (ZY == 2)
                            {
                                RegBit.机械手右载台取料完成.Set(true);
                            }
                            ZY = 0;
                            return "机械手回待机位";
                        }
                    }
                    else if (Robot机械手.result == 3)
                    {
                        if (ShowMessage($"{this.Name}机械手吸真空2失败,请检查", "取料失败", new string[] { "再取一次", "取下一片" }) == 0)
                        {
                            PickNG = 1;
                            return "机械手到右载台取料位";
                        }
                        else
                        {
                            Robot机械手.Communicate(TcpCommu_Robot.Command.取料NG抬升, ref strRcv, AxisHandle.SpeedPercent);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.右取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                            AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.机械手R轴);
                            Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                            if (ZY == 1)//局部变量，延迟给机械手取料完成信号，防止视觉和机械手干扰。
                            {
                                RegBit.机械手左载台取料完成.Set(true);
                            }
                            else if (ZY == 2)
                            {
                                RegBit.机械手右载台取料完成.Set(true);
                            }
                            ZY = 0;
                            return "机械手回待机位";
                        }
                    }
                    else
                    {
                        return "机械手运动到右R翻转位";
                    }

                case "机械手运动到右R翻转位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.右取料R翻转位, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.右取料R翻转位, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1) ;                    
                   // RegBit.机械手右载台取料完成.Set(true);
                    return "R轴运动到拍照位";

                #endregion

                case "R轴运动到拍照位":
                    AxisSingleTo(POINT.放料位, AXIS.机械手R轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.机械手R轴);
                    return "机械手运动到U过渡位";

                case "机械手运动到U过渡位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.U轴过度位put, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1)
                    {
                        if (ZY == 1)//局部变量，延迟给机械手取料完成信号，防止视觉和机械手干扰。
                        {
                            RegBit.机械手左载台取料完成.Set(true);
                        }
                        else if (ZY == 2)
                        {
                            RegBit.机械手右载台取料完成.Set(true);
                        }
                        ZY = 0;
                        return "机械手运动到拍照位";
                    }
                    else
                    {
                        ShowMessage("机械手运动到U过渡位异常，请检查！");
                        return "机械手运动到U过渡位";
                    }

                case "机械手运动到拍照位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.拍照位, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.拍照位, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1)
                    {
                        RegBit.机械手运动中.Set(false);
                        return "向视觉发送拍照指令";
                    }
                    else
                    {
                        ShowMessage("机械手到拍照位异常，请检查！");
                        return "机械手运动到拍照位";
                    }
             

                case "向视觉发送拍照指令":
                    if (!Parameter.GetBit("Product_type"))//树脂物料
                    {
                        DO.机械手复检光源触发.Set(true);
                    }
                    if (!IsDryRun)
                    {                       
                        if (Parameter.GetBit("VisionEnable"))
                            //Cam_复检相机.Communicate((int)TcpCommu_Camera2.Command.CCD2_复检, ref strRet);
                            //CCD2.SendCmd(out VisionRcv2, (int)TcpCommu_Camera2.Command.CCD2_复检, true);
                            CCD2.Communicate(TcpCommu_Camera2.Command.CCD2_复检, ref strRet);
                        return "等待视觉反馈结果";
                    }
                     else
                    {
                        Delay(300);
                        DO.机械手复检光源触发.Set(false);
                        return "等待顶升位可放料";
                    }

                case "等待视觉反馈结果":
                    if (CCD2.result == 1|| Parameter.GetBit("Product_type"))
                    {
                        DO.机械手复检光源触发.Set(false);
                        return "等待顶升位可放料";
                    }
                    else
                    {
                        if (0 == ShowMessage("复检相机拍照失败，请人工检查，按复位继续拍照", "提示", new string[] { "再次拍照", "抛料" }, new object[] { (int)DI.复位 }))
                        {
                            return "向视觉发送拍照指令";
                        }
                        else
                        {
                            return "等待抛料";
                        }
                        
                    }              

                case "等待抛料":
                    DO.机械手复检光源触发.Set(false);
                    //WaitRegBit(RegBit.搬运模组运动中, false);
                    if (机械手_搬运模组派工("机械手") == true)
                    {
                        RegBit.机械手运动中.Set(true);
                        return "抛料";
                    }
                    else
                    {                      
                        return "等待抛料";
                    }

                case "抛料":
                    this[NestEnum.结果].Product = new ProductData();
                    this[NestEnum.结果].GetProductData().Result = false;
                    Statistics.UpdateMaterial(Material.Chassis, ThrowReason.Chassis_相机定位NG);
                   //((ProductData)this[NestEnum.结果].Product).ShowData();
                    this[NestEnum.结果].Product = null;
                    if (DI.抛料位有无检测.Get() == true)
                    {
                        DO.复位灯.Set(true);
                        if (0 == ShowMessage("请人工取走抛料位物料!!!", "提示", new string[] { "已取走" }, new object[] { (int)DI.复位 }))
                        {
                            if (DI.抛料位有无检测.Get() == false)
                            {
                                DO.复位灯.Set(false);
                            }
                        }
                    }
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.抛料, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.U轴过度位put, true, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.抛料, true, AxisHandle.SpeedPercent);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.Home位, ref strRcv, AxisHandle.SpeedPercent);
                    total.Result = false;
                    //total.ShowData();
                    return "抛料位物料检测";

                case "抛料位物料检测":
                    DO.复位灯.Set(true);
                    if (0 == ShowMessage("请人工取走抛料位物料!!!", "提示", new string[] { "已取走" }, new object[] { (int)DI.复位 }))
                    {
                        if (DI.抛料位有无检测.Get() == false)
                        {
                            DO.复位灯.Set(false);
                        }
                        else
                        {
                            return "抛料位物料检测";
                        }
                    }
                    return "生产流程开始";

                #region 机械手放料

                case "等待顶升位可放料":
                    RegBit[] Bit = { RegBit.顶升3可放料信号, RegBit.顶升2可放料信号, RegBit.顶升1可放料信号 };
                    RegBit Bit_等到的寄存器 = WaitRegBit(Bit, true);
                    switch (Bit_等到的寄存器)
                    {
                        case RegBit.顶升3可放料信号:

                            RegBit.顶升3可放料信号.Set(false);
                            return "机械手到顶升3放料位";
                        case RegBit.顶升2可放料信号:

                            RegBit.顶升2可放料信号.Set(false);
                            return "机械手到顶升2放料位";
                        case RegBit.顶升1可放料信号:

                            RegBit.顶升1可放料信号.Set(false);
                            return "机械手到顶升1放料位";
                    }
                    return "等待顶升位可放料";

                case "机械手到顶升1放料位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.放料1, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.放料1, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1)
                    {
                        return "顶升1与机械手握手";
                    }
                    else
                    {
                        ShowMessage("机械手到放料位1异常，请检查！");
                        return "机械手到顶升1放料位";
                    }
                case "机械手到顶升2放料位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.放料2, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.放料2, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1)
                    {
                        return "顶升2与机械手握手";
                    }
                    else
                    {
                        ShowMessage("机械手到放料位2异常，请检查！");
                        return "机械手到顶升2放料位";
                    }
                case "机械手到顶升3放料位":
                    Robot机械手.Communicate(TcpCommu_Robot.Command.放料3, ref strRcv, AxisHandle.SpeedPercent);
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.放料3, true, AxisHandle.SpeedPercent);
                    if (Robot机械手.result == 1)
                    {
                        return "顶升3与机械手握手";
                    }
                    else
                    {
                        ShowMessage("机械手到放料位3异常，请检查！");
                        return "机械手到顶升3放料位";
                    }
                case "顶升1与机械手握手":
                    if (!IsDryRun)
                    {
                        握手(1);
                        Delay(100);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.双控IO, ref strRcv, "6", 0, "8", 0);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.安全下降, ref strRcv, AxisHandle.SpeedPercent);
                        WaitDI(DI.烤盘接料顶升1吸真空到位, true);
                        //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.双控IO, true, "1OUT6", 0, "1OUT8", 0);
                        //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.安全下降, true, AxisHandle.SpeedPercent);
                    }
                    else
                    {
                        Delay(300);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.安全下降, ref strRcv, AxisHandle.SpeedPercent);
                    }
                    RegBit.顶升1放料完成.Set(true);
                    return "机械手安全下降";

                case "顶升2与机械手握手":
                    if (!IsDryRun)
                    {
                        握手(2);
                        Delay(100);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.双控IO, ref strRcv, "6", 0, "8", 0);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.安全下降, ref strRcv, AxisHandle.SpeedPercent);
                        WaitDI(DI.烤盘接料顶升2吸真空到位, true);
                        //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.双控IO, true, "1OUT6", 0, "1OUT8", 0);
                        //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.安全下降, true, AxisHandle.SpeedPercent);
                    }
                    else
                    {
                        Delay(300);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.安全下降, ref strRcv, AxisHandle.SpeedPercent);
                    }
                    RegBit.顶升2放料完成.Set(true);
                    return "机械手安全下降";

                case "顶升3与机械手握手":
                    if (!IsDryRun)
                    {
                        握手(3);
                        Delay(100);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.双控IO, ref strRcv, "6", 0, "8", 0);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.安全下降, ref strRcv, AxisHandle.SpeedPercent);
                        WaitDI(DI.烤盘接料顶升3吸真空到位, true);
                        //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.双控IO, true, "1OUT6", 0, "1OUT8", 0);
                        //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.安全下降, true, AxisHandle.SpeedPercent);
                    }
                    else
                    {
                        Delay(300);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.安全下降, ref strRcv, AxisHandle.SpeedPercent);
                    }
                    RegBit.顶升3放料完成.Set(true);
                    return "机械手安全下降";

                case "机械手安全下降":
                     this[NestEnum.结果].Product = new ProductData();
                     this[NestEnum.结果].GetProductData().Result = true;
                    Statistics.UpdateMaterial(Material.Chassis);
                    //((ProductData)this[NestEnum.结果].Product).ShowData();
                    this[NestEnum.结果].Product = null;
                    //total.ShowData();
                    // Robot机械手.Communicate(TcpCommu_Robot.Command.安全下降, ref strRcv, AxisHandle.SpeedPercent);              
                    return "机械手回待机位";

                #endregion

                case "机械手回待机位":
                    NG = 0;                  
                    Robot机械手.Communicate(TcpCommu_Robot.Command.Home位, ref strRcv, AxisHandle.SpeedPercent);
                    RegBit.机械手运动中.Set(false);//右工位取下一片时给相机拍照信号
                    //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.Home位, true, AxisHandle.SpeedPercent);
                    return "生产流程结束";

                case "生产流程结束":
                    return "生产流程开始";
            }
            return null;
        }



        protected override string CalibRun(string strStep)
        {
            switch (strStep)
            {
                case "相机标定开始":
                    Delay(10);
                    ShowMessage("相机标定开始，请人工放置标点片，确认后继续。", "提示", new string[] { "ok"});
                    return "标定流程选择";

                case "标定流程选择":
                    if (Process == AutoProcess.CCD1_十二点标定左 || Process == AutoProcess.CCD1_十二点标定右)
                    {
                        return "相机标定开始";
                    }                  
                    else
                    {
                        return "发送CCD1映射2开始";
                    }

                case "发送CCD1映射2开始":
                    DO.机械手复检光源触发.Set(true);
                    CCD2.Communicate((int)TcpCommu_Camera2.Command.CCD2_标定, ref strRet);
                   // CCD2.SendCmd(out VisionRcv2, (int)TcpCommu_Camera2.Command.CCD2_标定, true);
                    return "等待标定结果";

                case "等待标定结果":
                    DO.定位组装上光源触发.Set(false);
                    if (CCD2.result == 1)
                    {
                        return "标定结束";
                    }
                    else
                    {
                        ShowMessage("复检相机标定失败，请检查！");

                        if (0 == ShowMessage("复检相机定位拍照失败，请人工检查，按复位继续拍照", "提示", new string[] { "重新拍照", "结束" }, new object[] { (int)DI.复位 }))
                        {
                            return "发送标定指令";
                        }
                        else
                        {
                            return "标定结束";
                        }
                    }
                case "标定结束":
                    return null;
                default:
                    return null;
            }
        }

        protected override string GrrRun(string strStep)
        {
            switch (strStep)
            {
                default:
                    return null;
            }
        }

        protected override string OtherRun(string strStep)
        {
            switch (strStep)
            {
                default:
                    return null;
            }
        }

        /// <summary>
        /// 定义机械手点位数据格式
        /// </summary>
        public struct RobotPosItem
        {
            public string PosName;
            public double X;
            public double Y;
            public double Z;
            public double U;

            public RobotPosItem(string name, double x, double y, double z, double u)
            {
                PosName = name;
                X = x;
                Y = y;
                Z = z;
                U = u;
            }
        }
        /// <summary>
        /// 解析机械手初始化收到的点位数据
        /// </summary>
        /// <param name="RobotRcvStr">接收到的数据</param>
        /// <returns></returns>
        private List<RobotPosItem> ParseRobotPos(string RobotRcvStr)
        {
            if (string.IsNullOrWhiteSpace(RobotRcvStr))
            {
                ShowMessage("机械手返回点位数据为空，解析失败");
                return null;
            }
            string[] strAlls = RobotRcvStr.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            if (strAlls.Length <= 1)
            {
                ShowMessage("机械手数据无点位信息，格式异常");
                return null;
            }
            List<RobotPosItem> posList = new List<RobotPosItem>();
            for (int i = 1; i < strAlls.Length; i++)
            {
                string strTemp = strAlls[i].Trim();
                string[] strPos = strTemp.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (strPos.Length < 4)
                {
                    ShowMessage("点位信息不全，请检查！");
                    return null;
                }
                string posName = strPos[0].Trim();
                if (!double.TryParse(strPos[1], out double x) || !double.TryParse(strPos[2], out double y) || !double.TryParse(strPos[3], out double z) || !double.TryParse(strPos[4], out double u))
                {
                    ShowMessage($"点位{posName}包含非数字，请检查！");
                    return null;
                }
                posList.Add(new RobotPosItem(posName, x, y,z, u));
            }
            return posList;
        }

        /// <summary>
        /// 写入标准点位到csv文件
        /// </summary>
        /// <param name="robotPos">点位信息</param>
        /// <param name="csvPath">csv路径</param>
        private void overWriteRotPos(List<RobotPosItem> robotPos, string csvPath)
        {
            List<string> content = new List<string>();
            // 表头，和结构体字段对应
            content.Add("点位名称,X,Y,Z,U");
            foreach (var item in robotPos)
            {
                // 按顺序：名称,X,Y,U 拼接一行
                string line = $"{item.PosName},{item.X},{item.Y},{item.Z},{item.U}";
                content.Add(line);
            }
            // 一次性覆盖写入文件
            File.WriteAllLines(csvPath, content, Encoding.Default);
        }


        /// <summary>
        /// 比较机械手点位与保存的csv文件点位数据是否一致
        /// </summary>
        /// <param name="robotPos"></param>
        /// <param name="csvPos"></param>
        /// <returns></returns>
        private bool compareRobotPos(List<RobotPosItem> robotPos, List<RobotPosItem> csvPos)
        {
            if (robotPos.Count != csvPos.Count)
            {
                return false;
            }
            for (int i = 0; i < csvPos.Count; i++)
            {
                if (robotPos[i].PosName == csvPos[i].PosName)
                {
                    if (Math.Abs(robotPos[i].X - csvPos[i].X) > 0.1 || Math.Abs(robotPos[i].Y - csvPos[i].Y) > 0.1 || Math.Abs(robotPos[i].U - csvPos[i].U) > 0.1)
                    {
                        return false;
                    }
                }
                else
                {
                    return false;
                }

            }
            return true;
        }
        /// <summary>
        /// 获取csv文件里面的机械手点位并保存到list里面
        /// </summary>
        /// <param name="csvPath">标准点位文件路径</param>
        /// <returns></returns>
        private List<RobotPosItem> GetCsvPos(string csvPath)
        {
            List<RobotPosItem> csvPos = new List<RobotPosItem>();
            if (!File.Exists(csvPath))
            {
                ShowMessage("标准点位文件不存在");
                return null;
            }

            string[] allLines = File.ReadAllLines(csvPath, Encoding.Default);
            for (int i = 1; i < allLines.Length; i++)
            {
                string LineData = allLines[i].Trim();
                if (string.IsNullOrEmpty(LineData) || LineData.StartsWith("#"))
                    continue;

                string[] colData = LineData.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                if (colData.Length < 5)
                {
                    ShowMessage($"csv文件第{i + 1}行数据不全");
                    return null;
                }
                string name = colData[0].Trim();
                if (!double.TryParse(colData[1], out double sx) || !double.TryParse(colData[2], out double sy) || !double.TryParse(colData[3], out double sz) || !double.TryParse(colData[4], out double su))
                {
                    ShowMessage($"csv第{i + 1}行数据解析失败");
                    return null;
                }
                csvPos.Add(new RobotPosItem(name, sx, sy, sz,su));

            }
            return csvPos;

        }
    }
    public static partial class HandleEx
    {
        public static double GetPos(this 机械手站.POINT pt, AXIS axis, StationBase station)
        {
            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }

        public static double GetPos(this 机械手站.POINT pt, AXIS axis, string strStation)
        {
            StationBase station = StationMgr.GetStation(strStation);
            if (station == null)
                return 0;

            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }
    }


}

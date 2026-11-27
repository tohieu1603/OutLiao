using AF.Card;
using AF.Common;
using AF.Data;
using AF.Station;
using Autoframe;
using Microsoft.VisualBasic.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Autoframe
{
    public class 左移载平台 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 左移载平台(string strName) : base(strName)
        {
            HardwareConfig();
            CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.定位左载台组装有料光电, DI.定位右载台组装有料光电, DI.定位左载台组装侧推伸出位, DI.定位左载台组装侧推缩回位 };
            //配置站位界面显示输出
            arrayDO = new object[] {DO.定位组装上光源触发 };
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.定位左载台组装侧推};
            //配置站位轴
            arrayAxis = new object[] { AXIS.定位组装相机X, AXIS.相机定位Z轴, AXIS.定位载台组装Y1};
        }

        ProductData productData = new ProductData();
        //TcpCommu_Camera2 Cam_上相机;
        public string strRet = "";
        public string strRcv = "";
        public double MYPosX = 0;
        public double MYPosY = 0;
        public double MYPosZ = 0;
        public double MYPosU = 0;
        Dictionary<AutoProcess, TcpCommu_Camera2> d = new Dictionary<AutoProcess, TcpCommu_Camera2>();
        TcpCommu_Robot Robot = new TcpCommu_Robot();
        TcpCommu_Robot Robot机械手 = new TcpCommu_Robot();
        TcpCommu_Camera1 CCD1 = new TcpCommu_Camera1();
        string[] VisionRcv1 = new string[] { };
        public int n;
        /// <summary>
        /// 站位内的点位枚举
        /// </summary>
        public enum POINT
        {
            左Mark1,
            左Mark2,
            左拍照位,
            左取料位,
            左待机位,
            左上料位,
            左下料位,
        }

        /// <summary>
        /// 产品穴位，与产品是一对一
        /// </summary>
        public enum NestEnum
        {
        }

        public override void OnStop()
        {

        }
        public override void OnPause()
        {

        }
        public override void OnResume()
        {

        }

        /// <summary>
        /// 初始化时设置站位安全状态，用来设备初始化时各站位之间相互卡站，
        /// 控制各站位先后动作顺序用，比如流水线组装，肯定需要组装的Z轴升
        /// 起后，流水线才能动作这种情况
        /// </summary>
        public override void Preinit()
        {

            switch (Process)
            {
                case AutoProcess.生产:
                case AutoProcess.空跑:
                    this.InitEntry = "初始化流程开始";
                    this.AutoEntry = "生产流程开始";
                    break;
                case AutoProcess.CCD1三点标定_清洗篮一:
                case AutoProcess.CCD1映射_清洗篮一:              
                case AutoProcess.CCD1_十二点标定左:
                case AutoProcess.左移载示教:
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
                    if (Process == AutoProcess.生产 || Process == AutoProcess.空跑)
                    {
                       WaitRegBit(RegBit.移载平台初始化完成, true);
                    }                                
                    AXIS.定位载台组装Y1.ServoOn(true);
                    AXIS.定位组装相机X.ServoOn(true);
                    AXIS.相机定位Z轴.ServoOn(true);
                    n = 0;
                    return "初始化完成";

                case "初始化完成":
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
                    if (Parameter.GetBit("Enable_StationLeft"))
                    {
                        if (DI.定位左载台组装有料光电.Get())
                        {
                            return "检测清洗篮是否放到位";

                        }
                        else
                        {
                            return "载台要料";
                        }
                    }
                    else
                    {
                        return StepEmpty;
                    }
                case "载台要料":
                    AxisSingleTo(POINT.左上料位, AXIS.定位载台组装Y1, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.定位载台组装Y1);
                    RegBit.定位左载台要料.Set(true);
                    return "等待搬运模组放料完成";

                case "等待搬运模组放料完成":
                    WaitRegBit(RegBit.搬运模组向定位左载台放料完成, true);
                    return "检测清洗篮是否放到位";

                case "检测清洗篮是否放到位":
                    if (!IsDryRun)
                    {
                        if (!DI.定位左载台组装有料光电.Get())
                        {
                            ShowMessage("左移载未感应到清洗篮，请检查光电！");
                            return "检测清洗篮是否放到位";
                        }
                    }
                    RegBit.搬运模组向定位左载台放料完成.Set(false);
                    return "组装侧推伸出";

                case "组装侧推伸出":
                    CylinderOut(Cylinder.定位左载台组装侧推,IsDryRun? false:true);
                    return "定位载台组装运动到Mark1位置";

                case "定位载台组装运动到Mark1位置":
                    AxisSingleTo(POINT.左Mark1, AXIS.定位载台组装Y1, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.定位载台组装Y1);
                    return "派工判断";

                case "派工判断":
                    if (载台派工("左") == true)
                    {
                        RegBit.左载台工作中.Set(true);
                        return "相机移动到Mark1拍照位";
                    }
                    else
                    {                                               
                            Delay(500);
                            return "派工判断";                        
                    }

                #region  Mark流程
                case "相机移动到Mark1拍照位":
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    AxisGoto(POINT.左Mark1, new AXIS[] { AXIS.定位组装相机X, AXIS.相机定位Z轴 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    return "上相机拍Mark1";

                case "上相机拍Mark1":
                    WaitRegBit(RegBit.搬运模组运动中, false,-1);
                    if (IsDryRun)
                    {
                        DO.定位组装上光源触发.Set(true);
                        Delay(100);
                        if (Parameter.GetBit("VisionEnable"))
                        {
                            //Cam_上相机.Communicate((int)TcpCommu_Camera1.Command.CCD1_Mark1左, ref strRet);
                            //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_Mark1左, true, AXIS.定位组装相机X.GetPos().ToString(),AXIS.定位载台组装Y1.GetPos().ToString());
                            CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_Mark1左, ref strRet);
                        }
                        DO.定位组装上光源触发.Set(false);
                        return "定位载台组装运动到Mark2位置";
                    }
                    if (Parameter.GetBit("VisionEnable"))
                    {
                        DO.定位组装上光源触发.Set(true);
                        //Cam_上相机.Communicate((int)TcpCommu_Camera1.Command.CCD1_Mark1左, ref strRet);
                        //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_Mark1左, true, AXIS.定位组装相机X.GetPos().ToString(), AXIS.定位载台组装Y1.GetPos().ToString());
                        CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_Mark1左, ref strRet);
                        if (CCD1.result == 1)
                        {
                            DO.定位组装上光源触发.Set(false);
                            return "定位载台组装运动到Mark2位置";
                        }
                        else
                        {
                            if (0 == ShowMessage("上相机拍照失败，请人工检查，按复位继续拍照", "提示", new string[] { "再拍一次", "抛清洗篮" }, new object[] { (int)DI.复位 }))
                            {
                                return "上相机拍Mark1";
                            }
                            else
                            {
                                DO.定位组装上光源触发.Set(false);
                                return "人工处理";
                            }
                        }
                    }
                    else
                    {
                        if (0 == ShowMessage("未启用上相机，请检查，按复位继续，跳过则此载具NG", "提示", new string[] { "启用相机并再拍一次", "抛清洗篮" }, new object[] { (int)DI.复位 }))
                        {
                            Parameter.SetBit("VisionEnable", true);
                            return "上相机拍Mark1";
                        }
                        else
                        {
                            return "人工处理";
                        }
                    }

                case "定位载台组装运动到Mark2位置":
                    AxisSingleTo(POINT.左Mark2, AXIS.定位载台组装Y1, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.定位载台组装Y1);
                    return "上相机拍Mark2";

                case "上相机拍Mark2":
                    WaitRegBit(RegBit.搬运模组运动中, false);
                    if (IsDryRun)
                    {
                        DO.定位组装上光源触发.Set(true);
                        Delay(100);
                        if (Parameter.GetBit("VisionEnable"))
                        {
                            //Cam_上相机.Communicate((int)TcpCommu_Camera1.Command.CCD1_Mark2左, ref strRet);
                            //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_Mark2左, true, AXIS.定位组装相机X.GetPos().ToString(),AXIS.定位载台组装Y1.GetPos().ToString());
                            CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_Mark2左, ref strRet);
                        }
                        DO.定位组装上光源触发.Set(false);
                        return "相机运动到定位拍照位";
                    }
                    if (Parameter.GetBit("VisionEnable"))
                    {
                        DO.定位组装上光源触发.Set(true);
                        //Cam_上相机.Communicate((int)TcpCommu_Camera1.Command.CCD1_Mark2左, ref strRet);
                        //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_Mark2左, true, AXIS.定位组装相机X.GetPos().ToString(), AXIS.定位载台组装Y1.GetPos().ToString());
                        CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_Mark2左, ref strRet);
                        if (CCD1.result == 1)
                        {
                            DO.定位组装上光源触发.Set(false);
                            return "相机运动到定位拍照位";
                        }
                        else
                        {
                            if (0 == ShowMessage("上相机拍照失败，请人工检查，按复位继续拍照", "提示", new string[] { "再拍一次", "抛清洗篮" }, new object[] { (int)DI.复位 }))
                            {
                                return "上相机拍Mark2";
                            }
                            else
                            {
                                DO.定位组装上光源触发.Set(false);
                                return "人工处理";
                            }
                        }
                    }
                    else
                    {
                        if (0 == ShowMessage("未启用上相机，请检查，按复位继续，跳过则此载具NG", "提示", new string[] { "启用相机并再拍一次", "抛清洗篮" }, new object[] { (int)DI.复位 }))
                        {
                            Parameter.SetBit("VisionEnable", true);
                            return "上相机拍Mark2";
                        }
                        else
                        {
                            // Cam_上相机.dX =  ;
                            // Cam_上相机.dY =  ;
                            return "人工处理";
                        }
                    }

                #endregion

                case "人工处理":
                    ShowMessage("上相机拍照失败，请人工确认！！！！");//下料流程
                    return "定位载台运动到放料位";

                case "相机运动到定位拍照位":
                    AxisGoto(POINT.左拍照位, new AXIS[] { AXIS.定位组装相机X, AXIS.相机定位Z轴 }, AxisHandle.SpeedPercent, true);//
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    return "定位载台运动到定位拍照位";

                #region  取料流程
                case "定位载台运动到定位拍照位":
                    //点位计算
                    if (IsDryRun)
                    {
                        for (; n < 12;)
                        {
                            //MYPosY = 25+13.5 * n + POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this);
                            MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) - 13.5 * n);
                            AXIS.定位载台组装Y1.AbsMove(MYPosY);
                            WaitAxis(AXIS.定位载台组装Y1);
                            n++;
                            return "产品定位拍照";
                        }
                        n = 0;
                        return "定位载台运动到放料位";
                    }
                    else
                    {
                        for (; n < 12;)
                        {
                            if (CCD1.dY > 5&&CCD1.dY < -5)//(CCD1.DW[n] > 25 + 13.5 * n)
                            {
                                if (0 == ShowMessage("视觉回复左清洗篮偏移超限，按复位继续移动", "提示", new string[] { "再拍一次", "抛清洗篮" }, new object[] { (int)DI.复位 }))
                                {
                                    return "定位载台组装运动到Mark1位置";
                                }
                                else
                                {
                                    return "人工处理";
                                }
                            }
                            //MYPosY = Cam_上相机.DW[n];
                            //    25：初始偏移距离
                            //   3.5：物料间隔
                            //CCD1.R：视觉返回清洗篮位置误差
                            //MYPosY = 25+13.5*n+CCD1.R + POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this);
                            if (Parameter.GetBit("Product_type"))//玻璃物料
                            {
                                if (n < 9)
                                {
                                    MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) + CCD1.dY - 16 * n);
                                }
                                else
                                {
                                    if(n==9)
                                    {
                                        MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) + CCD1.dY - 16 * n - 0.4);
                                    }
                                    else if (n == 10)
                                    {
                                        MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) + CCD1.dY - 16 * n - 0.9);
                                    }
                                    else
                                    {
                                        MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) + CCD1.dY - 16 * n - 1.3);
                                    }
                                }
                            }
                            else//树脂物料
                            {
                                MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) + CCD1.dY - 16 * n);
                                //if (n<10)
                                //{
                                //MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) + CCD1.dY - 16 * n);
                                //}
                                //else
                                //{
                                //MYPosY = (POINT.左取料位.GetPos(AXIS.定位载台组装Y1, this) + CCD1.dY - 16.1 * n);
                                //}
                            }
                            AxisSingleTo(MYPosY, AXIS.定位载台组装Y1, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.定位载台组装Y1);
                            n++;
                            RegInt.清洗篮穴位计数左.Set(n);//后续不用该参数，将 n 改成 1 。
                            Delay(300);
                            return "产品定位拍照";
                        }
                        n = 0;
                        DO.定位组装上光源触发.Set(false);
                        return "定位载台运动到放料位";
                    }
                    

                case "产品定位拍照":
                    DO.定位组装上光源触发.Set(true);
                    if (Parameter.GetBit("VisionEnable"))
                        //Cam_上相机.Communicate((int)TcpCommu_Camera1.Command.CCD1_左取料, ref strRet);
                        //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_左取料, true, AXIS.定位组装相机X.GetPos().ToString(),AXIS.定位载台组装Y1.GetPos().ToString());
                        CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_左取料, ref strRet);
                    return "拍照结果处理";

                case "拍照结果处理":
                    
                    if (!IsDryRun)
                    {
                        if (CCD1.result == 1)
                        {
                            //MYPosX = POINT.取料位.GetPos(AXIS.定位组装相机X, this);
                            //MYPosY = POINT.取料位.GetPos(AXIS.定位载台组装Y1, this);
                            //MYPosZ = POINT.取料位.GetPos(AXIS.相机定位Z轴, this);
                            //MYPosU = POINT.取料位.GetPos(AXIS.机械手R轴, this);
                            //RegDouble.机械手取料点位X.Set(CCD1.dX + MYPosX);
                            //RegDouble.机械手取料点位Y.Set(CCD1.dY + MYPosY);
                            //RegDouble.机械手取料点位Z.Set(CCD1.dZ + MYPosZ);
                            //RegDouble.机械手取料点位U.Set(CCD1.dU + MYPosU);
                            return "机械手取料";
                        }
                        else
                        {
                            if (0 == ShowMessage("上相机定位拍照失败，请人工检查，按复位继续拍照", "提示", new string[] { "再拍一次", "下一个穴位" }, new object[] { (int)DI.复位 }))
                            {
                                return "产品定位拍照";
                            }
                            else
                            {
                                return "定位载台运动到定位拍照位";
                            }
                        }
                    }
                    else
                    {
                        Delay(1000);
                        return "机械手取料";
                    }

                case "机械手取料":
                    DO.定位组装上光源触发.Set(false);
                    if (Parameter.GetInt("Product_type")==0)
                    {
                        if (!(RegInt.清洗篮穴位计数左.Get() == 1))
                        {
                            MYPosY = AXIS.定位载台组装Y1.GetPos() + 16;
                            AxisSingleTo(MYPosY, AXIS.定位载台组装Y1, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.定位载台组装Y1);
                        }

                    }                                      
                    RegBit.机械手左载台可取料.Set(true);
                    return "等待机械手取料完成";

                case "等待机械手取料完成":
                    WaitRegBit(RegBit.机械手左载台取料完成, true);
                    RegBit.机械手左载台取料完成.Set(false);
                    return "清洗篮做料计数";

                case "清洗篮做料计数":
                    // double a = RegDouble.机械手取料点位Y.Get();//当前位
                    // double b = POINT.左Mark2.GetPos(AXIS.定位载台组装Y1, this);//Mark2位
                    //if (a >= b)
                    //{
                    return "定位载台运动到定位拍照位";
                    //}

                     //else
                     //{
                     //    return "定位载台运动到放料位";
                     //}

                #endregion


                case "定位载台运动到放料位":
                    RegBit.左载台工作中.Set(false);
                    AxisSingleTo(POINT.左Mark1, AXIS.相机定位Z轴, AxisHandle.SpeedPercent, 0, 0, true);

                    if (Parameter.GetBit("Enable_StationRight"))
                    {
                        AxisSingleTo(POINT.左待机位, AXIS.定位组装相机X, AxisHandle.SpeedPercent, 0, 0, true);//左待机位：右拍照位
                    }
                    AxisSingleTo(POINT.左下料位, AXIS.定位载台组装Y1, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.定位载台组装Y1);
                    return "载台组装侧推缩回";

                case "载台组装侧推缩回":
                    CylinderBack(Cylinder.定位左载台组装侧推,IsDryRun? false:true);
                    RegBit.定位左载台可取料.Set(true);
                    return "等搬运站取走清洗篮";

                case "等搬运站取走清洗篮":
                    WaitRegBit(RegBit.搬运模组向定位左载台取料完成, true);
                    return "检测清洗篮是否已取走";

                case "检测清洗篮是否已取走":
                    if (!IsDryRun)
                    {
                        if (DI.定位左载台组装有料光电.Get())
                        {
                            ShowMessage("左移载仍感应到清洗篮，请检查光电！");
                            return "检测清洗篮是否已取走";
                        }
                        else
                        {
                            RegBit.搬运模组向定位左载台取料完成.Set(false);
                            return "生产流程结束";
                        }
                        
                    }
                    else
                    {
                        RegBit.搬运模组向定位左载台取料完成.Set(false);
                        return "生产流程结束";
                    }
                case "生产流程结束":
                    return "生产流程开始";
            }
            return null;
        }

       
        protected override string CalibRun(string strStep)
        {
            double X轴偏移 = 0;
            double Y轴偏移 = 0;
            double U轴偏移 = 0;
            int BD_JL = Parameter.GetInt("BD_JL");
            int BD_JD = Parameter.GetInt("BD_JD");
            switch (strStep)
            {
                case "相机标定开始":
                    Delay(10);
                    ShowMessage("相机标定开始，请人工放置标点片，确认后继续。", "提示", new string[] { "ok" });
                    return "轴运动到标定拍照位";

                case "轴运动到标定拍照位":
                    AxisGoto(POINT.左Mark1, new AXIS[] { AXIS.定位组装相机X, AXIS.相机定位Z轴, AXIS.定位载台组装Y1 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    WaitAxis(AXIS.定位载台组装Y1);
                    return "标定流程选择";

                case "标定流程选择":
                    if (Process == AutoProcess.CCD1_十二点标定左)
                    {
                        return "发送12点标定开始";
                    }
                    else if (Process == AutoProcess.CCD1三点标定_清洗篮一)
                    {
                        return "发送CCD1三点标定1开始";
                    }
                    else if (Process == AutoProcess.CCD1映射_清洗篮一)
                    {
                        return "发送CCD1映射1开始";
                    }
                    else
                    {
                        return "发送CCD1左移载示教开始";
                    }


                #region 12点标定

                case "发送12点标定开始":
                    AxisGoto(POINT.左拍照位, new AXIS[] { AXIS.定位组装相机X, AXIS.相机定位Z轴, AXIS.定位载台组装Y1 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    WaitAxis(AXIS.定位载台组装Y1);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_12点标定开始左, ref strRet);
                    if (CCD1.result == 1)
                    {
                        return "发送标定12点标定过程";
                    }
                    ShowMessage("上相机标定失败，请检查！");
                    return "NG流程";

                case "发送标定12点标定过程":
                    DO.定位组装上光源触发.Set(true);
                    for (int i = 1; i < 13; i++)
                    {
                        //Robot机械手.Communicate(TcpCommu_Robot.Command.模组上相机十二点标定中心拍照位, ref strRcv, AxisHandle.SpeedPercent, i);
                        //this.Robot.SendCmd(out RobotRcv, (int)TcpCommu_Robot.Command.模组上相机十二点标定中心拍照位, true, AxisHandle.SpeedPercent, i);
                        Robot机械手.Communicate(TcpCommu_Robot.Command.模组上相机十二点标定中心拍照位左, ref strRcv, AxisHandle.SpeedPercent, i);
                        if (Robot机械手.result == 1)
                        {
                            Delay(500);
                            CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_12点标定过程左, ref strRcv, Robot机械手.fX.ToString(), Robot机械手.fY.ToString(), Robot机械手.fU.ToString());
                        }
                        else
                        {
                            ShowMessage("机械手运动失败，请检查！");
                            return "NG流程";
                        }
                        if (CCD1.result == 0)
                        {
                            ShowMessage("上相机标定失败，请检查！");
                            return "NG流程";
                        }
                        Delay(500);
                    }
                    DO.定位组装上光源触发.Set(false);
                    return "发送12点标定结束指令";

                case "发送12点标定结束指令":
                    // Cam_上相机.Communicate((int)TcpCommu_Camera1.Command.CCD1_12点标定结束, ref strRet, 0, 0, 0);
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_12点标定结束左, ref strRet);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.U轴过度位put, ref strRcv, AxisHandle.SpeedPercent);
                    Robot机械手.Communicate(TcpCommu_Robot.Command.Home位, ref strRcv, AxisHandle.SpeedPercent);
                    if (CCD1.result == 0)
                    {
                        ShowMessage("上相机标定失败，请检查！");
                        return "NG流程";
                    }
                    return "相机标定开始";

                #endregion



                #region CCD1三点标定1

                case "发送CCD1三点标定1开始":
                    MYPosX = POINT.左Mark1.GetPos(AXIS.定位组装相机X, this);
                    MYPosY = POINT.左Mark1.GetPos(AXIS.定位载台组装Y1, this);
                    DO.定位组装上光源触发.Set(true);
                    //CCD1.Communicate((int)TcpCommu_Camera1.Command.CCD1_三点标定1开始, ref strRet);
                    //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_三点标定1开始, true);
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_三点标定1开始, ref strRet);
                    if (CCD1.result == 0)
                    {
                        ShowMessage("上相机标定开始返回失败，请检查！");
                        return "NG流程";
                    }
                    return "发送CCD1三点标定1过程";

                case "发送CCD1三点标定1过程":

                    for (int i = 1; i < 4; i++)
                    {
                        switch (i)
                        {

                            case 1:
                                X轴偏移 = 0;
                                Y轴偏移 = 0;
                                break;
                            case 2:
                                X轴偏移 = 0;
                                Y轴偏移 = BD_JL;
                                break;
                            case 3:
                                X轴偏移 = 0;
                                Y轴偏移 = BD_JL * 2;
                                break;
                            default:
                                X轴偏移 = 0;
                                Y轴偏移 = 0;
                                break;
                        }  
                       // AXIS.定位组装相机X.AbsMove(MYPosX + X轴偏移);
                        AXIS.定位载台组装Y1.AbsMove(MYPosY + Y轴偏移);
                        Delay(500);
                        
                        CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_三点标定1过程, ref strRet, AXIS.定位组装相机X.GetPos().ToString(), AXIS.定位载台组装Y1.GetPos().ToString());
                        if (CCD1.result == 0)
                        {
                            ShowMessage("上相机标定过程返回失败，请检查！");
                            return "NG流程";
                        }
                        Delay(500);
                    }
                    DO.定位组装上光源触发.Set(false);
                    return "发送CCD1三点标定1结束";

                case "发送CCD1三点标定1结束":
                    //CCD1.Communicate((int)TcpCommu_Camera1.Command.CCD1_三点标定1结束, ref strRet, 0, 0, 0);
                    //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_三点标定1结束, true);
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_三点标定1结束, ref strRet);
                    if (CCD1.result == 0)
                    {
                        ShowMessage("上相机标定结束返回失败，请检查！");
                        return "NG流程";
                    }
                    return "相机标定开始";

                #endregion

                #region CCD1映射1

                case "发送CCD1映射1开始":
                    MYPosX = POINT.左Mark1.GetPos(AXIS.定位组装相机X, this);
                    MYPosY = POINT.左Mark1.GetPos(AXIS.定位载台组装Y1, this);
                    DO.定位组装上光源触发.Set(true);
                    //CCD1.Communicate((int)TcpCommu_Camera1.Command.CCD1_映射1开始, ref strRet, MYPosX, MYPosY, 0);
                    //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_映射1开始, true, MYPosX.ToString(), AXIS.定位载台组装Y1.GetPos().ToString());
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_映射1开始, ref strRet,MYPosX.ToString(), AXIS.定位载台组装Y1.GetPos().ToString());
                    if (CCD1.result == 0)
                    {
                        ShowMessage("上相机标定开始返回失败，请检查！");
                        return "NG流程";
                    }
                    return "发送CCD1映射1结束";

                case "发送CCD1映射1结束":
                    AxisGoto(POINT.左Mark2, new AXIS[] { AXIS.定位组装相机X, AXIS.相机定位Z轴, AXIS.定位载台组装Y1 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    WaitAxis(AXIS.定位载台组装Y1);
                    //CCD1.Communicate((int)TcpCommu_Camera1.Command.CCD1_映射1结束, ref strRet, MYPosX, MYPosY, 0);
                    //CCD1.SendCmd(out VisionRcv1, (int)TcpCommu_Camera1.Command.CCD1_映射1结束, true, MYPosX.ToString(), AXIS.定位载台组装Y1.GetPos().ToString());
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_映射1结束, ref strRet, MYPosX.ToString(), AXIS.定位载台组装Y1.GetPos().ToString());
                    DO.定位组装上光源触发.Set(false);
                    if (CCD1.result == 0)
                    {
                        ShowMessage("上相机标定结束返回失败，请检查！");
                        return "NG流程";
                    }
                    return "相机标定开始";

                #endregion

                #region CCD1左移载示教
                case "发送CCD1左移载示教开始":
                   
                    DO.定位组装上光源触发.Set(true);
                    AxisGoto(POINT.左上料位, new AXIS[] {AXIS.定位载台组装Y1 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位载台组装Y1);
                    CylinderBack(Cylinder.定位左载台组装侧推, true);
                    return "提示放置清洗篮";

                case "提示放置清洗篮":
                    ShowMessage("请在左移载放清洗篮！");
                    CylinderOut(Cylinder.定位左载台组装侧推, true);
                    return "运动到Mark1位";

                case "运动到Mark1位":
                    AxisGoto(POINT.左Mark1, new AXIS[] { AXIS.定位组装相机X, AXIS.相机定位Z轴, AXIS.定位载台组装Y1 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    WaitAxis(AXIS.定位载台组装Y1);
                    Delay(500);
                    return "触发mark1";

                case "触发mark1":
                    MYPosX = POINT.左Mark1.GetPos(AXIS.定位组装相机X, this);
                    MYPosY = POINT.左Mark1.GetPos(AXIS.定位载台组装Y1, this);
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_Mark1示教左, ref strRet, MYPosX.ToString(), MYPosY.ToString(), MYPosX.ToString(), MYPosY.ToString());
                    return "运动到Mark2位";

                case "运动到Mark2位":
                    AxisGoto(POINT.左Mark2, new AXIS[] { AXIS.定位组装相机X, AXIS.相机定位Z轴, AXIS.定位载台组装Y1 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位组装相机X);
                    WaitAxis(AXIS.相机定位Z轴);
                    WaitAxis(AXIS.定位载台组装Y1);
                    Delay(500);
                    return "触发mark2";

                case "触发mark2":
                    MYPosX = POINT.左Mark2.GetPos(AXIS.定位组装相机X, this);
                    MYPosY = POINT.左Mark2.GetPos(AXIS.定位载台组装Y1, this);
                    CCD1.Communicate(TcpCommu_Camera1.Command.CCD1_Mark2示教左, ref strRet, MYPosX.ToString(), MYPosY.ToString(), MYPosX.ToString(), MYPosY.ToString());
                    return "返回上料位";

                case "返回上料位":
                    DO.定位组装上光源触发.Set(false);
                    AxisGoto(POINT.左上料位, new AXIS[] { AXIS.定位载台组装Y1 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.定位载台组装Y1);
                    CylinderBack(Cylinder.定位左载台组装侧推, true);
                    return "相机标定开始";
                #endregion

                case "NG流程":
                    DO.定位组装上光源触发.Set(false);
                    return "相机标定开始";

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
    }
    public static partial class HandleEx
    {
        public static double GetPos(this 左移载平台.POINT pt, AXIS axis, StationBase station)
        {
            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }

        public static double GetPos(this 左移载平台.POINT pt, AXIS axis, string strStation)
        {
            StationBase station = StationMgr.GetStation(strStation);
            if (station == null)
                return 0;

            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }
    }
}

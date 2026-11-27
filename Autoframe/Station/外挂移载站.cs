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
    public class 外挂移载站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 外挂移载站(string strName) : base(strName)
        {
            HardwareConfig();
            CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.移载入料感应光电, DI.移载到位光电, DI.移载阻挡伸出位, DI.移载阻挡缩回位,
                                     DI.移载流线人工启动1,DI.移载流线人工启动2 };
            //配置站位界面显示输出
            arrayDO = new object[] { DO.移载模组启动灯1, DO.移载模组启动灯2, DO.移载流线启动 };
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.移载阻挡};
            //配置站位轴
            arrayAxis = new object[] { AXIS.移载Y轴 };
        }

        ProductData productData = new ProductData();

        
        /// <summary>
        /// 站位内的点位枚举
        /// </summary>
        public enum POINT
        {

            接料位,
            出料位,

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
 
            RegBit.外挂移载初始化完成.Set(false);       
            RegBit.外挂移载站要料.Set(false);
            DO.本站有料信号.Set(false);
            switch (Process)
            {
                case AutoProcess.生产:
                case AutoProcess.空跑:
                    this.InitEntry = "初始化流程开始";
                    this.AutoEntry = "生产流程开始";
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
                    Delay(10);
                    DO.本站有料信号.Set(false);
                    return "移载流线关闭";

                case "移载流线关闭":
                    DO.移载流线启动.Set(false);
                    return "轴上使能";

                case "轴上使能":
                    AXIS.移载Y轴.ServoOn(true);
                    Delay(1000);
                    return "感应光电检测";

                case "感应光电检测":
                    if (DI.移载入料感应光电.Get() &&
                        DI.移载到位光电.Get())//料到位
                    {
                        return "到位状态移载阻挡气缸伸出";
                    }
                    else if ((DI.移载入料感应光电.Get() == false) &&
                        (DI.移载到位光电.Get() == false))//无料状态
                    {
                        return "无料状态移载阻挡气缸伸出";
                    }
                    else if (DI.移载入料感应光电.Get() &&
                        (DI.移载到位光电.Get() == false))//料流入状态
                    {
                        return "流入状态移载阻挡气缸伸出";
                    }
                    //出料过程中
                    return "提示人工操作";

                #region 无料情况下的初始流程
                case "无料状态移载阻挡气缸伸出":
                    CylinderOut(Cylinder.移载阻挡, IsDryRun ? false : true);
                    return "移载Y轴运动到接料位";
             
                case "移载Y轴运动到接料位":
                    AxisSingleTo(POINT.接料位, AXIS.移载Y轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.移载Y轴);
                    return "初始化完成";
                #endregion

                #region 流入情况下的初始流程
                case "流入状态移载阻挡气缸伸出":
                    CylinderOut(Cylinder.移载阻挡, IsDryRun ? false : true);
                    return "流线启动";

                case "流线启动":
                    DO.移载流线启动.Set(true);
                    DO.烤盘下料流线启动.Set(true);
                    return "等待移载到位光电信号";

                case "等待移载到位光电信号":
                    if(!DI.移载到位光电.Get())
                    {
                        return "等待移载到位光电信号";
                    }
                    return "流线关闭";

                case "流线关闭":
                    DO.移载流线启动.Set(false);
                    DO.烤盘下料流线启动.Set(false);
                    return "感应光电检测";

                #endregion

                #region 到位情况下的初始流程
                case "到位状态移载阻挡气缸伸出":
                    CylinderOut(Cylinder.移载阻挡, IsDryRun ? false : true);
                    return "移载Y轴运动到出料位";
                #endregion

                #region 人工提示的初始流程
                case "提示人工操作":
                    ShowMessage("请人工将物料移到阻挡气缸以内!!!", "提示");
                    return "感应光电检测";

                #endregion
                case "移载Y轴运动到出料位":
                    AxisSingleTo(POINT.出料位, AXIS.移载Y轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.移载Y轴);
                    return "初始化完成";

                case "初始化完成":
                    RegBit.外挂移载初始化完成.Set(true);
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
                    Delay(20);
                    return "检测移载到位感应光电信号";

                case "检测移载到位感应光电信号":

                    if (DI.移载到位光电.Get())
                    {
                        return "移载Y轴运动到出料位";
                    }
                    else
                    {
                        return "移载Y轴运动到接料位";
                    }

                case "移载Y轴运动到接料位":
                    AxisSingleTo(POINT.接料位, AXIS.移载Y轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.移载Y轴);
                    return "等待烤盘出料流线有料信号";

                case "等待烤盘出料流线有料信号":
                    WaitRegBit(RegBit.烤盘出料流线有料, true);
                    return "烤盘出料流线有料信号置假";

                case "烤盘出料流线有料信号置假":
                    RegBit.烤盘出料流线有料.Set(false);
                    return "移载阻挡气缸伸出";

                case "移载阻挡气缸伸出":
                    CylinderOut(Cylinder.移载阻挡, IsDryRun ? false : true);
                    return "移载流线启动";

                case "移载流线启动":
                    DO.移载流线启动.Set(true);
                    return "发送外挂移载站要料信号";

                case "发送外挂移载站要料信号":
                    RegBit.外挂移载站要料.Set(true);
                    return "等待移载到位光电";

                case "等待移载到位光电":
                    if (!IsDryRun)
                    {
                        //WaitDI(DI.移载到位光电, true);
                        if(!DI.移载到位光电.Get())
                        {
                            return "等待移载到位光电";
                        }
                    }
                    else
                    {
                        Delay(2000);
                    }
                    return "移载流线关闭";

                case "移载流线关闭":
                    Delay(1000);
                    DO.移载流线启动.Set(false);
                    return "移载Y轴运动到出料位";

                case "移载Y轴运动到出料位":
                    AxisSingleTo(POINT.出料位, AXIS.移载Y轴, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.移载Y轴);
                    return "向后站发送有料信号";

                case "向后站发送有料信号":
                    DO.本站有料信号.Set(true);
                    return "等待后站要料信号";

                case "等待后站要料信号":
                    if (!IsDryRun)
                    {
                        if ((!DI.后站要料信号.Get())&& Parameter.GetBit("Enable_StationBack"))
                        {
                            
                            return "等待后站要料信号";
                        }
                        else
                        {
                            DO.本站有料信号.Set(false);
                        }
                    }
                    else
                    {
                        Delay(1000);
                    }
                    return "移载阻挡缩回";

                case "移载阻挡缩回":
                    CylinderBack(Cylinder.移载阻挡, IsDryRun ? false : true);
                    return "流线开启";

                case "流线开启":
                    DO.移载流线启动.Set(true);
                    return "等待后站要料信号关闭";

                case "等待后站要料信号关闭":
                    if (!IsDryRun)
                    {
                        if (Parameter.GetBit("Enable_StationBack"))
                        {
                            if (DI.后站要料信号.Get()|| DI.移载入料感应光电.Get() ||DI.移载到位光电.Get())
                            {
                                return "等待后站要料信号关闭";
                            }
                        }
                        else
                        {
                            if(DI.移载入料感应光电.Get()&& DI.移载到位光电.Get())//等待人工拿走烤盘
                            {
                                return "等待后站要料信号关闭";
                            }
                            else
                            {
                                DO.复位灯.Set(true);
                                Delay(5000);
                                if (0 == ShowMessage("请人工取走烤盘!!!", "提示", new string[] { "已取走" }, new object[] { (int)DI.复位 }))
                                {

                                    DO.复位灯.Set(false);
                                    return "阻挡气缸伸出";
                                }
                                else
                                {
                                    return "等待后站要料信号关闭";
                                }
                                
                            }
                        }
                    }
                    else
                    {
                        Delay(2000);
                    }
                    return "阻挡气缸伸出";

                case "阻挡气缸伸出":
                    CylinderOut(Cylinder.移载阻挡, IsDryRun ? false : true);
                    DO.移载流线启动.Set(false);
                    return "生产流程结束";

                

                case "生产流程结束":
                    return "生产流程开始";
            }
            return null;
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
        public static double GetPos(this 外挂移载站.POINT pt, AXIS axis, StationBase station)
        {
            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }

        public static double GetPos(this 外挂移载站.POINT pt, AXIS axis, string strStation)
        {
            StationBase station = StationMgr.GetStation(strStation);
            if (station == null)
                return 0;

            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }
    }
}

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
    public class 烤盘料仓站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 烤盘料仓站(string strName) : base(strName)
        {
            HardwareConfig();
            CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.烤盘料仓满料感应光电, DI.烤盘料仓抬升到位光电,DI.烤盘入料到位光电,
                                     DI.烤盘料仓流线有料光电,DI.烤盘料仓分料伸出位,DI.烤盘料仓分料缩回位 };
            //配置站位界面显示输出
            arrayDO = new object[] { DO.烤盘上料流线启动 };
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.烤盘料仓分料气缸};
            //配置站位轴
            arrayAxis = new object[] { AXIS.烤盘料仓抬升Z };
        }

        ProductData productData = new ProductData();

        /// <summary>
        /// 站位内的点位枚举
        /// </summary>
        public enum POINT
        {
            接料位,
            分离位,
            放料位,
            待机位,
            避让位,
        }

        /// <summary>
        /// 产品穴位，与产品是一对一
        /// </summary>
        public enum NestEnum
        {
        }

        bool step1;
     
        public override void OnStop()
        {
            
        }
        public override void OnPause()
        {
            
            step1 = DO.烤盘上料流线启动.Get();          
            DO.烤盘上料流线启动.Set(false); ;
         

        }
        public override void OnResume()
        {
            DO.烤盘上料流线启动.Set(step1);         
           
        }

        /// <summary>
        /// 初始化时设置站位安全状态，用来设备初始化时各站位之间相互卡站，
        /// 控制各站位先后动作顺序用，比如流水线组装，肯定需要组装的Z轴升
        /// 起后，流水线才能动作这种情况
        /// </summary>
        public override void Preinit()
        {
            RegBit.烤盘料仓放料完成.Set(false);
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
                    WaitRegBit(RegBit.烤盘流线初始化完成, true);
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
                    if (!IsDryRun)
                    { if (DI.烤盘料仓抬升到位光电.Get() == true)
                        {
                            return "烤盘料仓满料感应判断";
                        }
                        else
                        {
                            return "提示料仓缺料";
                        }
                    }
                    else
                    {
                        return "烤盘料仓满料感应判断";
                    }
                   

                case "提示料仓缺料":
                    ShowMessage("烤盘料仓缺料，请人工上料!!!");
                    return "生产流程开始";

                case "烤盘料仓满料感应判断":
                    if (!IsDryRun)
                    {
                        if (DI.烤盘料仓满料感应光电.Get() == true)
                        {
                            return "提示料仓满料";
                        }
                        else
                        {
                            return "等待后站要料";
                        }
                    }
                    else
                    {
                        Delay(200);
                        return "等待后站要料";
                    }

                case "提示料仓满料":
                    ShowMessage("料仓太满，请拿走一部分!!!");
                    return "生产流程开始";

                case "等待后站要料":
                    WaitRegBit(RegBit.烤盘入料流线要料,true);
                    RegBit.烤盘入料流线要料.Set(false);
                    return "烤盘Z轴上升";


                case "烤盘Z轴上升":                
                    AxisSingleTo(POINT.接料位,AXIS.烤盘料仓抬升Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.烤盘料仓抬升Z);
                   
                    return "判断烤盘Z轴上升是否到位";

                case "判断烤盘Z轴上升是否到位":
                   
                        return "烤盘料仓分料气缸缩回";                   
                   
                case "烤盘料仓分料气缸缩回":
                    CylinderBack(Cylinder.烤盘料仓分料气缸,IsDryRun? false:true);
                    return "烤盘Z轴下降";

                case "烤盘Z轴下降":
                    AxisSingleTo(POINT.分离位, AXIS.烤盘料仓抬升Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.烤盘料仓抬升Z);
                    return "烤盘料仓流线有料光电判断";

                case "烤盘料仓流线有料光电判断":
                    if (!IsDryRun)
                    {
                        if (DI.烤盘料仓流线有料光电.Get() == true)
                        {
                            return "烤盘料仓分料伸出";
                        }
                        else
                        {
                            return "烤盘Z轴下降";
                        }
                    }
                    else
                    {
                        Delay(200);
                        return "烤盘料仓分料伸出";
                    }

                case "烤盘料仓分料伸出":
                    CylinderOut(Cylinder.烤盘料仓分料气缸,IsDryRun? false:true);
                    Delay(1000);
                    return "烤盘Z轴下降到放料位";

                case "烤盘Z轴下降到放料位":
                    AxisSingleTo(POINT.放料位, AXIS.烤盘料仓抬升Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.烤盘料仓抬升Z);
                    return "烤盘Z轴回原点";

                case "烤盘Z轴回原点":
                    //AxisSingleTo(POINT.待机位, AXIS.烤盘料仓抬升Z, AxisHandle.SpeedPercent);
                    // AXIS.烤盘料仓抬升Z.Home();
                    RegBit.烤盘料仓放料完成.Set(true);
                    return "烤盘Z轴回待机位";

                case "烤盘Z轴回待机位":
                    AxisSingleTo(POINT.待机位, AXIS.烤盘料仓抬升Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.烤盘料仓抬升Z);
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
    
}

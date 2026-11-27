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
    public class 清洗篮流线出料站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 清洗篮流线出料站(string strName) : base(strName)
        {
            HardwareConfig();
            //CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.清洗篮出料人工启动,DI.清洗篮出料感应光电,DI.清洗篮出料到位光电,                                   
                                     DI.清洗篮出料缓存到位光电,DI.清洗篮出料缓存出料光电,DI.清洗篮出料缓存阻挡伸出位,DI.清洗篮出料缓存阻挡缩回位};
            //配置站位界面显示输出
            arrayDO = new object[] { DO.清洗篮流线放料开启, DO.清洗篮流线出料开启 };
            //配置站位界面显示气缸
            arrayCylinder = new object[] {  Cylinder.清洗篮出料缓存阻挡};
            //配置站位轴
            arrayAxis = new object[] {  };
        }

        /// <summary>
        /// 站位内的点位枚举
        /// </summary>
        public enum POINT
        {
           
        }

        /// <summary>
        /// 产品穴位，与产品是一对一
        /// </summary>
        public enum NestEnum
        {
        }
        bool step2;
        bool step3;

        public override void OnStop()
        {
            
        }
        public override void OnPause()
        {
            
            step2 = DO.清洗篮流线放料开启.Get();
            step3 = DO.清洗篮流线出料开启.Get();
            DO.清洗篮流线放料开启.Set(false);
            DO.清洗篮流线出料开启.Set(false);
        }
        public override void OnResume()
        {
            DO.清洗篮流线放料开启.Set(step2);
            DO.清洗篮流线出料开启.Set(step3);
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
                    WaitRegBit(RegBit.清洗篮流线初始化完成, true);
                    DO.清洗篮出料人工启动灯.Set(false);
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
                    if (!IsDryRun)//正常跑
                    {
                        if (DI.清洗篮出料感应光电.Get() == false)
                        {
                            return "等待前站有料";
                        }
                        else
                        {
                            return "提示人工取料";
                        }
                    }
                    else
                    {
                        Delay(2000);
                        return "等待前站有料";
                    }

                case "提示人工取料":
                    DO.清洗篮出料人工启动灯.Set(true);
                    //ShowMessage("清洗篮出料口检测有物料，请人工取走!!!");
                    //WaitDI(DI.清洗篮出料人工启动, true);
                    if (0 == ShowMessage("清洗篮出料口检测有物料，请人工取走!!!", "提示", new string[] { "已取走"}, new object[] { (int)DI.清洗篮出料人工启动 }))
                    {
                        if (DI.清洗篮出料到位光电.Get() == false&& DI.清洗篮出料感应光电.Get() == false)
                        {
                            DO.清洗篮出料人工启动灯.Set(false);
                            DO.清洗篮流线出料开启.Set(false);
                            return "生产流程开始";
                        }
                        else
                        {
                            DO.清洗篮流线出料开启.Set(true);
                            if (DI.清洗篮出料到位光电.Get() == true)
                            {
                                DO.清洗篮流线出料开启.Set(false);
                            }
                            return "提示人工取料";
                        }
                    }
                    else
                    {
                        return "提示人工取料";
                    }                                     

                case "等待前站有料":
                    WaitRegBit(RegBit.流线缓存站有料, true);
                    RegBit.流线缓存站有料.Set(false);
                    return "本站要料";

                case "本站要料":
                    RegBit.流线出料站要料.Set(true);
                    return "流线电机转动_要料";

                case "流线电机转动_要料":
                    DO.清洗篮流线出料开启.Set(true);
                    return "等待载具流入";


                case "等待载具流入":
                    int t = 0;
                    while (true)
                    {
                        if (!IsDryRun)
                        {
                            Thread.Sleep(50);
                            t++;
                            if (t >= (Parameter.GetInt("出料流线开启时间") * 20))
                            {
                                return "等待载具流入";
                            }
                            else
                            {                               
                                if ( DI.清洗篮出料感应光电.Get() == true)
                                {
                                    return "流线电机停止转动";
                                }                              
                            }
                        }
                        else
                        {
                            Delay(1500);
                            return "流线电机停止转动";
                        }
                    }

                case "流线电机停止转动":
                    Delay(1500);
                    DO.清洗篮流线出料开启.Set(false);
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
    public static partial class HandleEx
    {
        public static double GetPos(this 清洗篮流线出料站.POINT pt, AXIS axis, StationBase station)
        {
            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }

        public static double GetPos(this 清洗篮流线出料站.POINT pt, AXIS axis, string strStation)
        {
            StationBase station = StationMgr.GetStation(strStation);
            if (station == null)
                return 0;

            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }
    }
}

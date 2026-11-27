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
    public class 清洗篮流线缓存站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 清洗篮流线缓存站(string strName) : base(strName)
        {
            HardwareConfig();
            //CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.清洗篮取料到位光电, DI.清洗篮取料出料光电, DI.清洗篮取料阻挡伸出位, DI.清洗篮取料阻挡缩回位,
                                     DI.清洗篮放料出料光电, DI.清洗篮放料到位光电, DI.清洗篮放料阻挡伸出位, DI.清洗篮放料阻挡缩回位, DI.清洗篮放料顶升伸出位, DI.清洗篮放料顶升缩回位,
                                     DI.清洗篮出料缓存到位光电,DI.清洗篮出料缓存出料光电,DI.清洗篮出料缓存阻挡伸出位,DI.清洗篮出料缓存阻挡缩回位};
            //配置站位界面显示输出
            arrayDO = new object[] { DO.清洗篮流线取料开启, DO.清洗篮流线放料开启, DO.清洗篮流线出料开启 };
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.清洗篮放料阻挡, Cylinder.清洗篮放料顶升, Cylinder.清洗篮出料缓存阻挡};
            //配置站位轴
            arrayAxis = new object[] { };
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


        bool step1;
        bool step2;
        bool step3;

        public override void OnStop()
        {
        }
        public override void OnPause()
        {

            step1 = DO.清洗篮流线取料开启.Get();
            step2 = DO.清洗篮流线放料开启.Get();
            step3 = DO.清洗篮流线出料开启.Get();
            DO.清洗篮流线取料开启.Set(false); ;
            DO.清洗篮流线放料开启.Set(false);
            DO.清洗篮流线出料开启.Set(false);
        }
        public override void OnResume()
        {
            DO.清洗篮流线取料开启.Set(step1);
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
                    return "等待前站有料";

                case "等待前站有料":
                    WaitRegBit(RegBit.流线放料站有料, true);
                    RegBit.流线放料站有料.Set(false);
                    return "本站要料";

                case "本站要料":
                    RegBit.流线缓存站要料.Set(true);
                    return "等待清洗篮流到缓存位";

               
                case "等待清洗篮流到缓存位":
                    if (!IsDryRun)
                    {
                        //WaitDI(DI.清洗篮放料出料光电, true);
                        //WaitDI(DI.清洗篮放料出料光电, false);
                        WaitDI(DI.清洗篮出料缓存到位光电, true);
                    }
                    else
                    {
                        Delay(2000);
                    }
                    return "本站有料->出料站";

              
                case "本站有料->出料站":
                    RegBit.流线缓存站有料.Set(true);
                    CylinderOut(Cylinder.清洗篮出料缓存阻挡, IsDryRun ? false : true);
                    return "等待后站要料";

                case "等待后站要料":
                    WaitRegBit(RegBit.流线出料站要料, true);
                    return "缓存阻挡气缸下降";

                case "缓存阻挡气缸下降":
                    RegBit.流线出料站要料.Set(false);
                    CylinderBack(Cylinder.清洗篮出料缓存阻挡, IsDryRun ? false : true);
                    return "出料流线电机转动";

                case "出料流线电机转动":                  
                    DO.清洗篮流线放料开启.Set(true);
                    return "等待清洗篮流出";

                case "等待清洗篮流出":
                    if (!IsDryRun)
                    {
                        WaitDI(DI.清洗篮出料缓存出料光电, true);
                        WaitDI(DI.清洗篮出料缓存出料光电, false);
                    }
                    else
                    {
                        Delay(2000);
                    }
                    return "缓存阻挡气缸上升";


                case "缓存阻挡气缸上升":
                    CylinderOut(Cylinder.清洗篮出料缓存阻挡, IsDryRun ? false : true);
                    return "流线电机停止转动";

                case "流线电机停止转动":
                    DO.清洗篮流线放料开启.Set(false);
                    return "生产流程结束";

                case "生产流程结束":
                    return "生产流程开始";
            }
            return null;
        }


        /// <summary>
        /// 物料判断
        /// </summary>
        public void 工位物料情况判断()
        {
            if (DI.放料站清洗篮有无光电.Get() == true)
            {
                if (DI.放料站盖子有无光电.Get() == true)
                {
                    RegInt.放料工位物料.Set(1);
                }
                else
                {
                    RegInt.放料工位物料.Set(2);
                }
            }
            else
            {
                RegInt.放料工位物料.Set(3);
            }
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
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
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Autoframe
{ 
    public class 清洗篮流线入料站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 清洗篮流线入料站(string strName) : base(strName)
        {
            HardwareConfig();
            //CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.清洗篮入料感应光电, DI.清洗篮入料到位光电, DI.清洗篮入料阻挡伸出位, DI.清洗篮入料阻挡缩回位, 
                                     DI.清洗篮取料到位光电, DI.清洗篮取料出料光电, DI.清洗篮取料阻挡伸出位, DI.清洗篮取料阻挡缩回位,DI.清洗篮取料顶升伸出位, DI.清洗篮取料顶升缩回位, };
            //配置站位界面显示输出
            arrayDO = new object[] { DO.清洗篮流线入料开启, DO.清洗篮流线取料开启};
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.清洗篮入料阻挡, Cylinder.清洗篮取料阻挡};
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
        bool step3;

        public override void OnStop()
        {
            DO.本站向前站要料信号.Set(false);
        }
        public override void OnPause()
        {
            step1 = DO.清洗篮流线取料开启.Get();           
            step3 = DO.清洗篮流线入料开启.Get();
            DO.清洗篮流线取料开启.Set(false);         
            DO.清洗篮流线入料开启.Set(false);
        }
        public override void OnResume()
        {
            DO.清洗篮流线取料开启.Set(step1);
            DO.清洗篮流线入料开启.Set(step3);
        }

        /// <summary>
        /// 初始化时设置站位安全状态，用来设备初始化时各站位之间相互卡站，
        /// 控制各站位先后动作顺序用，比如流水线组装，肯定需要组装的Z轴升
        /// 起后，流水线才能动作这种情况
        /// </summary>
        public override void Preinit()
        {
            RegBit.清洗篮流线初始化完成.Set(false);
           
            RegBit.流线入料站有料.Set(false);
            RegBit.流线入料站出料完成.Set(false);
            RegBit.流线取料站要料.Set(false);
            RegBit.流线盖子可取料.Set(false);
            RegBit.流线清洗篮可取料.Set(false);
            RegBit.流线取料站有料.Set(false);
            RegBit.流线放料站要料.Set(false);
            RegBit.流线放料站有料.Set(false);
            RegBit.流线清洗篮可放料.Set(false);
            RegBit.流线盖子可放料.Set(false);
            RegBit.流线出料站要料.Set(false);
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


        /// <summary>
        ///  初始化流程
        /// </summary>

        protected override string InitRun(string strStep)
        {
            switch (strStep)
            {
                case "初始化流程开始":
                    DO.本站向前站要料信号.Set(false);
                    return "等待搬运站初始化";

                case "等待搬运站初始化":
                    WaitRegBit(RegBit.搬运模组站初始化完成, true);
                    return "清洗篮出料口光电判断";

                case "清洗篮出料口光电判断":
                    if (DI.清洗篮出料到位光电.Get() == true)
                    {
                        return "提示人工取走物料";

                    }
                    else
                    {
                        return "清洗篮流线出料开启";
                    }
                   
                case "提示人工取走物料":
                    ShowMessage("清洗篮出料口检测有物料，请人工取走!!!");
                    WaitDI(DI.清洗篮出料人工启动, true);
                    return "清洗篮出料口光电判断 ";

                case "清洗篮流线出料开启":
                    DO.清洗篮流线出料开启.Set(true);
                    // WaitDI(DI.清洗篮出料到位光电, true);
                    int t = 0;
                    while (true)
                    {
                        Thread.Sleep(50);
                        t++;
                        if (t >= (Parameter.GetInt("出料流线开启时间") * 5))
                        {
                            return "清洗篮流线出料关闭";
                        }
                        else
                        { 
                          if(DI.清洗篮出料到位光电.Get() == true)
                          {

                            return "清洗篮出料口光电判断";
                          }
                        }                                                 
                    }                  
                    

                case "清洗篮流线出料关闭":
                    DO.清洗篮流线出料开启.Set(false);
                    if (DI.清洗篮出料感应光电.Get() == true)
                    {
                        return "清洗篮流线出料开启";

                    }
                    else
                    {
                        if (DI.清洗篮出料缓存阻挡缩回位.Get() == true && DI.清洗篮出料缓存出料光电.Get() == true)
                        {
                            DO.清洗篮流线放料开启.Set(true);
                            DO.清洗篮流线出料开启.Set(true); 
                            Thread.Sleep(3000);
                            DO.清洗篮流线放料开启.Set(false);
                            DO.清洗篮流线出料开启.Set(false);
                            return "清洗篮出料口光电判断";
                        }
                        else
                        {
                            DO.清洗篮出料缓存阻挡伸出.Set(true);
                            return "清洗篮入料口气缸判断";
                        }
                    } 
                    
                case "清洗篮入料口气缸判断":
                    if (DI.清洗篮入料阻挡缩回位.Get() == true)
                    {
                        return "清洗篮入料光电判断";
                    }
                    else
                    {
                        return "初始化完成";
                    }
                    
                case "清洗篮入料光电判断":
                    if (DI.清洗篮入料到位光电.Get() == true)
                    {
                        return "清洗篮取料光电判断";
                    }
                    else
                    {
                        return "清洗篮入料阻挡伸出";
                    }

                case "清洗篮取料光电判断":
                    if (DI.清洗篮取料到位光电.Get() == true)
                    {
                        return "提示人工移动物料";
                    }
                    else
                    {
                        DO.清洗篮流线入料开启.Set(true);
                        DO.清洗篮流线取料开启.Set(true);
                        //WaitDI(DI.清洗篮取料到位光电, true);
                        if(!DI.清洗篮取料到位光电.Get())
                        {
                            return "清洗篮取料光电判断";
                        }
                        DO.清洗篮流线入料开启.Set(false);
                        DO.清洗篮流线取料开启.Set(false);
                        return "清洗篮入料阻挡伸出";
                    }
                case "提示人工移动物料":
                    ShowMessage("清洗篮入料口物料位置异常，请人工处理!!!");
                    return "清洗篮入料光电判断 ";

                case "清洗篮入料阻挡伸出":
                    CylinderOut(Cylinder.清洗篮入料阻挡, IsDryRun ? false : true);
                    return "初始化完成";

                case "初始化完成":
                    if (IsDryRun)//空跑
                    {
                        CylinderBack(Cylinder.清洗篮取料顶升, IsDryRun ? false : true);
                        CylinderBack(Cylinder.清洗篮放料顶升, IsDryRun ? false : true);
                    }
                        RegBit.清洗篮流线初始化完成.Set(true);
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
                    {
                        return "等待前站有料";
                    }
                    else
                    {
                        return "清洗篮入料到位光电判断";
                    }
                   

                case "清洗篮入料到位光电判断":
                    if (DI.清洗篮入料到位光电.Get() == false)
                    {
                        return "等待前站有料";
                    }
                    else
                    {
                        return "发送本站有料信号";
                    }
           

                case "等待前站有料":
                    //WaitDI(DI.前站有料信号, true);
                    //if((!DI.前站有料信号.Get())&& Parameter.GetBit("Enable_StationFront"))
                    //if(!Parameter.GetBit("Enable_StationFront"))//前站无有料信号，本站要料后前站就会放料
                    //{
                    //    return "等待前站有料";
                    //}
                    return "本站要料";

                case "本站要料":
                    DO.清洗篮流线入料开启.Set(true);
                    CylinderOut(Cylinder.清洗篮入料阻挡, IsDryRun ? false : true);
                    if(Parameter.GetBit("Enable_StationFront"))
                    {
                        DO.本站向前站要料信号.Set(IsDryRun ? false : true);
                    }
                  
                    return "流线电机转动_要料";

                case "流线电机转动_要料":                  
                    int t1 = 0;
                    int t2 = 0;
                    while (true)
                    {
                        if (!IsDryRun)
                        {
                            Thread.Sleep(50);
                            t1++;
                            if (t1 >= (Parameter.GetInt("出料流线开启时间") * 20))
                            {
                                DO.清洗篮流线入料开启.Set(false);
                                return "流线电机转动_要料";
                            }
                            else
                            {
                                if (DI.清洗篮入料感应光电.Get() == true)
                                {
                                    while (true)
                                    {
                                        DO.清洗篮流线入料开启.Set(true);
                                        Thread.Sleep(50);
                                        t2++;
                                        if (t2 >= (Parameter.GetInt("出料流线开启时间") * 20))
                                        {
                                            DO.清洗篮流线入料开启.Set(false);
                                            return "流线电机转动_要料";
                                        }
                                        else
                                        {
                                            if (DI.清洗篮入料到位光电.Get() == true)
                                            {
                                                return "等待清洗篮流入";
                                            }                                        
                                        }
                                    }
                                }
                               
                            }
                        }
                        else
                        {                          
                            Delay(1500);
                            return "等待清洗篮流入";
                        }
                    }                   

                case "等待清洗篮流入":
                    if (!IsDryRun)//正常跑
                    {
                        if(Parameter.GetBit("Enable_StationFront"))
                        {                          
                            WaitDI(DI.清洗篮入料到位光电, true,-1);
                        }
                        else//前站屏蔽
                        {
                            //WaitDI(DI.清洗篮入料感应光电, true,-1);
                            //WaitDI(DI.清洗篮入料感应光电, false,-1);
                            WaitDI(DI.清洗篮入料到位光电, true,-1);
                        }
                       
                    }
                    else
                    {
                        Delay(1000);
                    }
                    return "关闭本站要料信号";

                case "关闭本站要料信号":
                    DO.本站向前站要料信号.Set(false);
                    return "流线电机停止转动_要料";

                case "流线电机停止转动_要料":
                    DO.清洗篮流线入料开启.Set(false);
                    return "发送本站有料";

                case "发送本站有料":
                  RegBit.流线入料站有料.Set(true);
                    return "等待后站要料";

                case "等待后站要料":
                    WaitRegBit(RegBit.流线取料站要料, true);
                    RegBit.流线取料站要料.Set(false);
                    CylinderBack(Cylinder.清洗篮入料阻挡, IsDryRun ? false : true);
                    return "流线电机转动_出料";

                case "流线电机转动_出料":
                    DO.清洗篮流线入料开启.Set(true);
                    DO.清洗篮流线取料开启.Set(true);
                    return "等待清洗篮流出";

                case "等待清洗篮流出":
                    if (!IsDryRun)//正常跑
                    {
                        WaitDI(DI.清洗篮入料到位光电, true);
                        WaitDI(DI.清洗篮入料到位光电, false);
                        WaitDI(DI.清洗篮取料到位光电, true);
                    }
                    else
                    {
                        Delay(1000);
                    }                   
                    return "流线电机停止转动_出料";

                case "流线电机停止转动_出料":
                    DO.清洗篮流线入料开启.Set(false);
                    DO.清洗篮流线取料开启.Set(false);
                    return "生产流程结束";
            
                //case "本站出料完成":
                //    RegBit.流线入料站出料完成.Set(false);
                //    return "生产流程结束";

                case "生产流程结束":
                    CylinderOut(Cylinder.清洗篮入料阻挡, IsDryRun ? false : true);
                    return "生产流程开始";
            }
            return null;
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
        public static double GetPos(this 清洗篮流线放料站.POINT pt, AXIS axis, StationBase station)
        {
            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }

        public static double GetPos(this 清洗篮流线取料站.POINT pt, AXIS axis, string strStation)
        {
            StationBase station = StationMgr.GetStation(strStation);
            if (station == null)
                return 0;

            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }
    }
}

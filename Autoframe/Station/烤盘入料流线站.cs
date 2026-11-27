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
    public class 烤盘入料流线站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 烤盘入料流线站(string strName) : base(strName)
        {
            HardwareConfig();
            CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.烤盘入料到位光电, DI.烤盘入料阻挡伸出位, DI.烤盘入料阻挡缩回位,
                                     DI.烤盘放料1到位光电,DI.烤盘放料1阻挡伸出位, DI.烤盘放料1阻挡缩回位, 
                                     DI.烤盘放料2到位光电,DI.烤盘放料2阻挡伸出位, DI.烤盘放料2阻挡缩回位,
                                     DI.烤盘放料3到位光电,DI.烤盘放料3阻挡伸出位, DI.烤盘放料3阻挡缩回位,
                                     DI.烤盘放料4到位光电,DI.烤盘放料4阻挡伸出位, DI.烤盘放料4阻挡缩回位,
                                     DI.烤盘出料到位光电,DI.烤盘出料阻挡伸出位, DI.烤盘出料阻挡缩回位,
                       };
            //配置站位界面显示输出
            arrayDO = new object[] { DO.烤盘下料流线启动, DO.烤盘上料流线启动 };
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.烤盘入料阻挡, Cylinder.烤盘放料阻挡1, Cylinder.烤盘放料阻挡2,
                                           Cylinder.烤盘放料阻挡3, Cylinder.烤盘放料阻挡4, Cylinder.烤盘出料阻挡};
            //配置站位轴
            arrayAxis = new object[] { AXIS.接料顶升Z1, AXIS.接料顶升Z2, AXIS.接料顶升Z3 };
        }
        ProductData productData = new ProductData();
        public string strRcv = "";
        public string strRet = "";
        /// <summary>
        /// 站位内的点位枚举
        /// </summary>
        public enum POINT
        {
           接料位,
           分离位,
           放料位,
           避让位,
           待机位,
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

            RegBit.烤盘流线初始化完成.Set(false);
            RegBit.烤盘入料流线有料.Set(false);
            RegBit.烤盘入料流线要料.Set(false);
            RegBit.顶升1可放料信号.Set(false);
            RegBit.顶升2可放料信号.Set(false);
            RegBit.顶升3可放料信号.Set(false);
            RegBit.清料模式.Set(false);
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
                    DO.烤盘上料流线启动.Set(false);
                    DO.烤盘下料流线启动.Set(false);
                    return "等待其他工站初始化完成";

                case "等待其他工站初始化完成":
                    WaitRegBit(RegBit.机械手初始化完成, true);
                    WaitRegBit(RegBit.外挂移载初始化完成, true);
                    AXIS.接料顶升Z1.ServoOn(true);
                    AXIS.接料顶升Z2.ServoOn(true);
                    AXIS.接料顶升Z3.ServoOn(true);
                    AXIS.烤盘料仓抬升Z.ServoOn(true);
                    Delay(200);
                    return "烤盘出料到位光电判断";

                case "烤盘出料到位光电判断":
                    if (DI.烤盘出料到位光电.Get())
                    {
                        return "烤盘出料阻挡位置判断";
                    }
                    else
                    {
                        return "烤盘出料阻挡伸出";
                    }
           
                case "烤盘出料阻挡位置判断":
                    if (DI.烤盘出料阻挡缩回位.Get())
                    {
                        return "人工提示";
                    }
                    else
                    {
                        return "烤盘出料阻挡伸出";
                    }

                case "人工提示":
                    ShowMessage("烤盘出料阻挡位置物料异常，请人工处理!!!");
                    return "烤盘出料阻挡伸出";

                case "烤盘出料阻挡伸出":
                    CylinderOut(Cylinder.烤盘出料阻挡,IsDryRun? false:true);                
                    return "烤盘接料顶升真空开";

                case "烤盘接料顶升真空开":
                    烤盘顶升吸真空(true);
                    return "顶升轴运动到放料位";

                case "顶升轴运动到放料位":
                    AxisGoto(POINT.放料位, new AXIS[] { AXIS.接料顶升Z1, AXIS.接料顶升Z2, AXIS.接料顶升Z3 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.接料顶升Z1);
                    WaitAxis(AXIS.接料顶升Z2);
                    WaitAxis(AXIS.接料顶升Z3);
                    return "烤盘接料顶升真空关";

                case "烤盘接料顶升真空关":
                    烤盘顶升吸真空(false);
                    return "顶升轴运动到待机位";


                case "顶升轴运动到待机位":
                    AxisGoto(POINT.待机位, new AXIS[] { AXIS.接料顶升Z1, AXIS.接料顶升Z2, AXIS.接料顶升Z3 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.接料顶升Z1);
                    WaitAxis(AXIS.接料顶升Z2);
                    WaitAxis(AXIS.接料顶升Z3);
                    return "烤盘光电判断";


                case "烤盘光电判断":
                    if (DI.烤盘放料1到位光电.Get() == true|| DI.烤盘放料2到位光电.Get() == true || DI.烤盘放料3到位光电.Get() == true || DI.烤盘放料4到位光电.Get() == true )
                    {
                        return "提示人工取走烤盘";
                    }
                    else
                    {
                        return "烤盘放料阻挡缩回";
                    }

                case "提示人工取走烤盘":
                    CylinderBack(Cylinder.烤盘放料阻挡1, IsDryRun ? false : true);
                    CylinderBack(Cylinder.烤盘放料阻挡2, IsDryRun ? false : true);
                    CylinderBack(Cylinder.烤盘放料阻挡3, IsDryRun ? false : true);
                    CylinderBack(Cylinder.烤盘放料阻挡4, IsDryRun ? false : true);
                    ShowMessage("请人工取走烤盘!!!");
                    return "烤盘光电判断";

                case "烤盘放料阻挡缩回":
                    CylinderBack(Cylinder.烤盘放料阻挡1, IsDryRun ? false : true);
                    CylinderBack(Cylinder.烤盘放料阻挡2, IsDryRun ? false : true);
                    CylinderBack(Cylinder.烤盘放料阻挡3, IsDryRun ? false : true);
                    CylinderBack(Cylinder.烤盘放料阻挡4, IsDryRun ? false : true);
                    return "烤盘料仓分料气缸检测";

                case "烤盘料仓分料气缸检测":
                    if (DI.烤盘料仓分料伸出位.Get())
                    {
                        return "烤盘料仓抬升Z轴回原点";
                    }
                    else
                    {
                        return "烤盘料仓抬升Z轴抬升";
                    }

               case "烤盘料仓抬升Z轴抬升":
                    //AxisSingleTo(POINT.避让位, AXIS.烤盘料仓抬升Z, AxisHandle.SpeedPercent, 0, 0, true);
                    //WaitAxis(AXIS.烤盘料仓抬升Z);
                    CylinderOut(Cylinder.烤盘料仓分料气缸,IsDryRun? false:true);
                    return "烤盘料仓抬升Z轴回原点"; 

                case "烤盘料仓抬升Z轴回原点":
                    AXIS.烤盘料仓抬升Z.Home();
                    //WaitAxisHome(AXIS.烤盘料仓抬升Z);
                    WaitAxis(AXIS.烤盘料仓抬升Z);
                    return "初始化完成";

                case "初始化完成":
                    RegBit.烤盘流线初始化完成.Set(true);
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
                    if(!IsDryRun)
                    {
                        return "流线是否有烤盘判断";
                    }
                    else
                    {
                        Delay(100);
                        return "本站要料";
                    }

                #region 流线是否有烤盘判断

                case "流线是否有烤盘判断":
                    检测入料流线料盘位置();
                    if (!(RegInt.放料流线烤盘位置判断.Get() == 0) || DI.烤盘入料到位光电.Get() == true || DI.烤盘料仓流线有料光电.Get() == true)
                    {
                        return "流线烤盘位置判断";
                    }
                    else
                    { 
                      return "本站要料";
                    }

                case "流线烤盘位置判断":
                    if (RegInt.放料流线烤盘位置判断.Get() == 0 && (DI.烤盘入料到位光电.Get() == true || DI.烤盘料仓流线有料光电.Get() == true))
                    {
                        return "烤盘入料阻挡缩回";
                    }
                    else
                    {
                        return "烤盘是否在放料位1";
                    }


                case "烤盘是否在放料位1":
                        if (RegInt.放料流线烤盘位置判断.Get() == 1)
                    {
                        return "烤盘在放料位1";
                    }
                    else
                    {
                        return "烤盘是否在放料位2";
                    }    

                case "烤盘是否在放料位2":
                    if (RegInt.放料流线烤盘位置判断.Get() == 2)
                    {
                        return "烤盘在放料位2";
                    }
                    else
                    {
                        return "烤盘是否在放料位3";
                    }

                case "烤盘是否在放料位3":
                    if (RegInt.放料流线烤盘位置判断.Get() == 3)
                    {
                        return "烤盘在放料位3";
                    }
                    else
                    {
                        return "烤盘在放料位4";
                    }

                #endregion

                #region 烤盘在放料位1

                case "烤盘在放料位1"://烤盘放料阻挡2伸出
                    CylinderOut(Cylinder.烤盘放料阻挡2, IsDryRun ? false : true);
                    return "烤盘放料阻挡1缩回";

                case "烤盘放料阻挡1缩回":
                    CylinderBack(Cylinder.烤盘放料阻挡1, IsDryRun ? false : true);
                    DO.烤盘上料流线启动.Set(true);
                    return "等待烤盘流入到放料位2";

                case "等待烤盘流入到放料位2":
                    if(!IsDryRun)
                    {
                        DO.烤盘上料流线启动.Set(true);
                        if (DI.烤盘放料2到位光电.Get() == true) 
                        {
                            Delay(500);
                            return "烤盘上料流线暂停";
                        }
                        else
                        {
                            return "等待烤盘流入到放料位2";
                        }
                    }
                    else
                    {
                        Delay(500);
                        return "烤盘上料流线暂停";
                    }
                   

                #endregion

                #region 烤盘在放料位2

                case "烤盘在放料位2"://烤盘放料阻挡3伸出
                    CylinderOut(Cylinder.烤盘放料阻挡3, IsDryRun ? false : true);
                    return "烤盘放料阻挡2缩回";

                case "烤盘放料阻挡2缩回":
                    CylinderBack(Cylinder.烤盘放料阻挡2, IsDryRun ? false : true);
                    DO.烤盘上料流线启动.Set(true);
                    return "等待烤盘流入到放料位3";

                case "等待烤盘流入到放料位3":
                    if (!IsDryRun)
                    {
                        DO.烤盘上料流线启动.Set(true);
                        if (DI.烤盘放料3到位光电.Get() == true)
                        {
                            Delay(500);
                            return "烤盘上料流线暂停";
                        }
                        else
                        {
                            return "等待烤盘流入到放料位3";
                        }
                            
                    }
                    else
                    {
                        Delay(500);
                        return "烤盘上料流线暂停";
                    }
                   

                #endregion

                #region 烤盘在放料位3

                case "烤盘在放料位3"://烤盘放料阻挡4伸出
                    CylinderOut(Cylinder.烤盘放料阻挡4, IsDryRun ? false : true);
                    return "烤盘放料阻挡3缩回";

                case "烤盘放料阻挡3缩回":
                    CylinderBack(Cylinder.烤盘放料阻挡3, IsDryRun ? false : true);
                    DO.烤盘上料流线启动.Set(true);
                    return "等待烤盘流入到放料位4";

                case "等待烤盘流入到放料位4":
                    if (!IsDryRun)
                    {
                        DO.烤盘上料流线启动.Set(true);
                        if (DI.烤盘放料4到位光电.Get() == true) 
                        {
                            Delay(500);
                            return "烤盘上料流线暂停";
                        }
                        else
                        {
                            return "等待烤盘流入到放料位4";
                        }
                    }
                    else
                    {
                        Delay(500);
                        return "烤盘上料流线暂停";
                    }
                  

                #endregion

                #region 烤盘在放料位4

                case "烤盘在放料位4"://烤盘放料阻挡4缩回
                    CylinderBack(Cylinder.烤盘放料阻挡4, IsDryRun ? false : true);
                    return "本站有料";

                case "本站有料":
                    RegBit.烤盘入料流线有料.Set(true);
                    return "等待后站要料";

                case "等待后站要料":
                    WaitRegBit(RegBit.烤盘出料流线要料, true);
                    RegBit.烤盘出料流线要料.Set(false);
                    return "等待烤盘流出放料位4";

                case "等待烤盘流出放料位4":
                    DO.烤盘上料流线启动.Set(true);
                    if (!IsDryRun)
                    {
                        if (DI.烤盘出料到位光电.Get() == true&& DI.烤盘放料4到位光电.Get() == false) 
                        {
                            Delay(500);
                            DO.烤盘上料流线启动.Set(false);
                            if (RegBit.清料模式.Get() == true)
                            {
                                return StepEmpty;
                            }
                                return "本站要料";
                        }
                        else
                        {
                            return "等待烤盘流出放料位4";
                        }
                    }
                    else
                    {
                        Delay(500);  
                        return "生产流程开始";                  
                    }
                   
                #endregion

                case "本站要料":
                    RegBit.烤盘入料流线要料.Set(true);
                    return "等待前站放料完成";

                case "等待前站放料完成":
                    WaitRegBit(RegBit.烤盘料仓放料完成, true);    
                    return "烤盘料仓流线有料光电判断";


                case "烤盘料仓流线有料光电判断":
                    if (!IsDryRun)
                    {
                        if (DI.烤盘料仓流线有料光电.Get() == true)
                        {
                            return "烤盘入料阻挡缩回";
                        }
                        else
                        {
                            return "报警提示";
                        }

                    }
                    else
                    {
                        return "烤盘入料阻挡缩回";
                    }

                case "报警提示":
                    ShowMessage("烤盘料仓入料异常，请人工检查处理,确认无异常后按复位继续!!!", "提示", null, new object[] { DI.复位 });
                    return "本站要料";                  
                  
                case "烤盘入料阻挡缩回":
                    RegBit.烤盘料仓放料完成.Set(false);
                    CylinderBack(Cylinder.烤盘入料阻挡);
                    return "烤盘放料阻挡1伸出";

                case "烤盘放料阻挡1伸出":
                    CylinderOut(Cylinder.烤盘放料阻挡1, IsDryRun ? false : true);
                    return "等待烤盘流入到放料位1";

                case "等待烤盘流入到放料位1":
                    DO.烤盘上料流线启动.Set(true);
                    if (!IsDryRun)//正常跑
                    {
                        WaitDI(DI.烤盘料仓流线有料光电, true);
                        WaitDI(DI.烤盘放料1到位光电, true);
                        Delay(500);
                    }
                    else
                    {
                        Delay(500);
                    }
                    return "烤盘上料流线暂停";

                case "烤盘上料流线暂停":
                    DO.烤盘上料流线启动.Set(false);
                    return "接料顶升运动到接料位";
             
                case "接料顶升运动到接料位":
                    AxisGoto(POINT.接料位, new AXIS[] { AXIS.接料顶升Z1, AXIS.接料顶升Z2, AXIS.接料顶升Z3 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.接料顶升Z1);
                    WaitAxis(AXIS.接料顶升Z2);
                    WaitAxis(AXIS.接料顶升Z3);
                    return "本站要料_机械手";

                case "本站要料_机械手":
                    RegBit.顶升1可放料信号.Set(true);
                    RegBit.顶升2可放料信号.Set(true);
                    RegBit.顶升3可放料信号.Set(true);
                    return "等待机械手放料完成";

                case "等待机械手放料完成":
                    RegBit[] Bit = { RegBit.顶升3放料完成, RegBit.顶升2放料完成, RegBit.顶升1放料完成, RegBit.清料模式 };
                    RegBit Bit_等到的寄存器 = WaitRegBit(Bit, true);
                    switch (Bit_等到的寄存器)
                    {
                        case RegBit.顶升3放料完成:
                            RegBit.顶升3放料完成.Set(false);
                            return "接料顶升3运动到放料位";

                        case RegBit.顶升2放料完成:
                            RegBit.顶升2放料完成.Set(false);
                            return "接料顶升2运动到放料位";

                        case RegBit.顶升1放料完成:
                            RegBit.顶升1放料完成.Set(false);
                            return "接料顶升1运动到放料位";

                        case RegBit.清料模式:
                            AxisSingleTo(POINT.放料位, AXIS.接料顶升Z1, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.接料顶升Z1);
                            AxisSingleTo(POINT.放料位, AXIS.接料顶升Z2, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.接料顶升Z2);
                            AxisSingleTo(POINT.放料位, AXIS.接料顶升Z3, AxisHandle.SpeedPercent, 0, 0, true);
                            WaitAxis(AXIS.接料顶升Z3);
                            return "关闭吸真空";
                    }
                    return "等待机械手放料完成";
                   
                case "接料顶升1运动到放料位":
                    AxisSingleTo(POINT.放料位, AXIS.接料顶升Z1, AxisHandle.SpeedPercent,0,0,true);
                    WaitAxis(AXIS.接料顶升Z1);
                    return "判断机械手放料完成";

                case "接料顶升2运动到放料位":
                    AxisSingleTo(POINT.放料位, AXIS.接料顶升Z2, AxisHandle.SpeedPercent, 0, 0, true);                  
                    WaitAxis(AXIS.接料顶升Z2);
                    return "等待机械手放料完成";

                case "接料顶升3运动到放料位":
                    AxisSingleTo(POINT.放料位, AXIS.接料顶升Z3, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.接料顶升Z3);
                    return "等待机械手放料完成";

                case "判断机械手放料完成":
                    if ((RegBit.顶升1可放料信号.Get() == true) && (RegBit.顶升2可放料信号.Get() == true) && (RegBit.顶升3可放料信号.Get() == true))
                    {
                        return "等待机械手放料完成";
                    }
                    else
                    {
                        Delay(100);
                        return "关闭吸真空";
                    }


                case "关闭吸真空":
                    烤盘顶升吸真空(false);
                    return "接料顶升运动到待机位";

                case "接料顶升运动到待机位":
                    AxisGoto(POINT.待机位, new AXIS[] { AXIS.接料顶升Z1, AXIS.接料顶升Z2, AXIS.接料顶升Z3 }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.接料顶升Z1);
                    WaitAxis(AXIS.接料顶升Z2);
                    WaitAxis(AXIS.接料顶升Z3);
                    return "生产流程结束";
                     
                case "生产流程结束":
                    if (RegBit.清料模式.Get() == true)
                    {
                        CylinderBack(Cylinder.烤盘放料阻挡1, IsDryRun ? false : true);
                        CylinderBack(Cylinder.烤盘放料阻挡2, IsDryRun ? false : true);
                        CylinderBack(Cylinder.烤盘放料阻挡3, IsDryRun ? false : true);
                        return "烤盘在放料位4";
                    }
                    return "生产流程开始";
               
            }
            return null;
        }

        

        public void 检测入料流线料盘位置()
        {
            if (DI.烤盘放料4到位光电.Get())
            {
                RegInt.放料流线烤盘位置判断.Set(4);
            }
            else
            {
                if (DI.烤盘放料3到位光电.Get()&& DI.烤盘放料4到位光电.Get() == false)
                {
                    RegInt.放料流线烤盘位置判断.Set(3);
                }
                else
                {
                    if (DI.烤盘放料2到位光电.Get()&& DI.烤盘放料3到位光电.Get() == false)
                    {
                        RegInt.放料流线烤盘位置判断.Set(2);
                    }
                    else
                    {
                        if (DI.烤盘放料1到位光电.Get()&& DI.烤盘放料2到位光电.Get() == false)
                        {
                            RegInt.放料流线烤盘位置判断.Set(1);
                        }
                        else
                        {
                            RegInt.放料流线烤盘位置判断.Set(0);
                        }                       
                    }
                }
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
        public static double GetPos(this 烤盘入料流线站.POINT pt, AXIS axis, StationBase station)
        {
            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }

        public static double GetPos(this 烤盘入料流线站.POINT pt, AXIS axis, string strStation)
        {
            StationBase station = StationMgr.GetStation(strStation);
            if (station == null)
                return 0;

            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }
    }
}

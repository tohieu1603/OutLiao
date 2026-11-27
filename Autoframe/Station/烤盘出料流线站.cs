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
    public class 烤盘出料流线站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 烤盘出料流线站(string strName) : base(strName)
        {
            HardwareConfig();
            //CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.烤盘出料到位光电, DI.烤盘出料阻挡伸出位, DI.烤盘出料阻挡缩回位 };
            //配置站位界面显示输出
            arrayDO = new object[] { DO.烤盘下料流线启动, DO.烤盘上料流线启动 };
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.烤盘出料阻挡};
            //配置站位轴
            arrayAxis = new object[] {  };
        }

        ProductData productData = new ProductData();

        TcpCommu_Camera2 camera = new TcpCommu_Camera2();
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

        public override void OnStop()
        {
            
        }
        public override void OnPause()
        {
           

            step1 = DO.烤盘上料流线启动.Get();
            step2 = DO.烤盘下料流线启动.Get();
            DO.烤盘上料流线启动.Set(false); ;
            DO.烤盘下料流线启动.Set(false);

        }
        public override void OnResume()
        {
            DO.烤盘上料流线启动.Set(step1);
            DO.烤盘下料流线启动.Set(step2);
            
        }

        /// <summary>
        /// 初始化时设置站位安全状态，用来设备初始化时各站位之间相互卡站，
        /// 控制各站位先后动作顺序用，比如流水线组装，肯定需要组装的Z轴升
        /// 起后，流水线才能动作这种情况
        /// </summary>
        public override void Preinit()
        {
            RegBit.烤盘出料流线要料.Set(false);
            RegBit.烤盘出料流线有料.Set(false);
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
        /// 为不同的流程设置起始步
        /// </summary>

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
                    if (DI.烤盘出料到位光电.Get() == true)
                    {

                        return "发送烤盘出料流线有料信号";

                    }
                    else
                    {
                        return "等待烤盘入料流线有料信号";
                    }


                case "等待烤盘入料流线有料信号":
                    WaitRegBit(RegBit.烤盘入料流线有料, true);
                    RegBit.烤盘入料流线有料.Set(false);
                    return "阻挡气缸伸出";
                    
                case "阻挡气缸伸出":
                    CylinderOut(Cylinder.烤盘出料阻挡,IsDryRun? false:true);
                    return "开启流线";

                case "开启流线":
                    DO.烤盘下料流线启动.Set(true);
                    return "发送本站要料信号";

                case "发送本站要料信号":
                    RegBit.烤盘出料流线要料.Set(true);
                    return "等待烤盘流入";
                    
                case "等待烤盘流入":
                    //WaitDI(DI.烤盘出料到位光电, true);
                    if (!IsDryRun)
                    {
                        if (!DI.烤盘出料到位光电.Get())
                        {
                            return "等待烤盘流入";
                        }
                        else
                        {
                            return "关闭流线";
                        }
                    }
                    else
                    {
                        Delay(300);
                        return "关闭流线";
                    }                                    
                case "关闭流线":
                    DO.烤盘下料流线启动.Set(false);
                    return "发送本站有料信号";

                case "发送本站有料信号":
                    RegBit.烤盘出料流线有料.Set(true);
                    return "等待后站要料";

                case "等待后站要料":
                    WaitRegBit(RegBit.外挂移载站要料, true);
                    RegBit.外挂移载站要料.Set(false);
                    return "阻挡气缸缩回";

                case "阻挡气缸缩回":
                    CylinderBack(Cylinder.烤盘出料阻挡,IsDryRun? false:true);
                    return "开流线";

                case "开流线":
                    DO.烤盘下料流线启动.Set(true);
                    if(!IsDryRun)
                    {
                        return "等待流出完成";
                    }
                    else
                    {
                        Delay(300);
                        return "流线停止";
                    }
                  

                case "等待流出完成":
                    if(DI.烤盘出料到位光电.Get() == false && DI.移载入料感应光电.Get() && DI.移载到位光电.Get())
                    {
                        return "流线停止";
                    }
                    else
                    {
                        return "等待流出完成";
                    }
                    
                case "流线停止":
                    DO.烤盘下料流线启动.Set(false);
                    CylinderOut(Cylinder.烤盘出料阻挡,IsDryRun? false:true);
                    return "生产流程结束";

                case "生产流程结束":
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
   

}

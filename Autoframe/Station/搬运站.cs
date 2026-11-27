using AF.Card;
using AF.Common;
using AF.Data;
using AF.Station;
using Autoframe;
using Microsoft.VisualBasic.Logging;
using System;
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

namespace Autoframe
{
    public class 搬运站 : StationEx
    {
        /// <summary>
        /// 构造函数，需要设置站位当前的IO输入，IO输出，轴方向及轴名称，以显示在手动页面方便操作
        /// </summary>
        /// <param name="strName"></param>
        public 搬运站(string strName) : base(strName)
        {
            HardwareConfig();
            CheckPoint(typeof(POINT));
            LoadNestInfo(typeof(NestEnum));
        }

        void HardwareConfig()
        {
            //配置站位界面显示输入
            arrayDI = new object[] { DI.搬运模组夹爪夹紧位, DI.搬运模组夹爪松开位, DI.盖子放置左平台有料光电, DI.盖子放置右平台有料光电, DI.定位左载台组装有料光电, DI.定位右载台组装有料光电,
                                     DI.定位左载台组装侧推伸出位, DI.定位左载台组装侧推缩回位, DI.定位右载台组装侧推伸出位, DI.定位右载台组装侧推缩回位,};
            //配置站位界面显示输出
            arrayDO = new object[] { null };
            //配置站位界面显示气缸
            arrayCylinder = new object[] { Cylinder.搬运模组夹爪, Cylinder.定位左载台组装侧推, Cylinder.定位右载台组装侧推};
            //配置站位轴
            arrayAxis = new object[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y, AXIS.搬运清洗篮Z };
        }

        ProductData productData = new ProductData();

        TcpCommu_Camera1 camera = new TcpCommu_Camera1();
        /// <summary>
        /// 站位内的点位枚举
        /// </summary>
        public enum POINT
        {
            待机位,
            取盖子位,
            取篮子位,
            放盖子位,
            放篮子位,
            左移载平台取放位,
            右移载平台取放位,
            盖子放置左平台位,
            盖子放置右平台位,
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
            RegBit.搬运模组站初始化完成.Set(false);
            RegBit.搬运模组运动中.Set(false); 
            RegBit.搬运模组向流线取盖子完成.Set(false); 
            RegBit.搬运模组向流线取清洗篮完成.Set(false);
            RegBit.搬运模组向流线放盖子完成.Set(false);
            RegBit.搬运模组向流线放清洗篮完成.Set(false);
            RegBit.搬运模组向定位左载台取料完成.Set(false);
            RegBit.搬运模组向定位右载台取料完成.Set(false);
            RegBit.搬运模组向定位左载台放料完成.Set(false);
            RegBit.搬运模组向定位右载台放料完成.Set(false);
            switch (Process)
            {
                case AutoProcess.生产:
                case AutoProcess.空跑:
                    this.InitEntry = "初始化流程开始";
                    this.AutoEntry = "等待机械手运动结束";
                    break;
                case AutoProcess.复检上相机CCD2棋盘格标定:
                case AutoProcess.CCD1_十二点标定左:
                case AutoProcess.CCD1_十二点标定右:
                case AutoProcess.左移载示教:
                case AutoProcess.右移载示教:
                    this.InitEntry = "初始化流程开始";
                    this.AutoEntry = StepEmpty;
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
                    DO.本站向前站要料信号.Set(false);
                    DO.清洗篮流线入料开启.Set(false);
                    DO.清洗篮流线取料开启.Set(false);
                    DO.清洗篮流线放料开启.Set(false);
                    DO.清洗篮流线出料开启.Set(false);
                    return "轴上使能";

                //case "等待机械手回待机位":
                //    WaitRegBit(RegBit.机械手初始化回待机位完成, true);
                //    return "轴上使能";

                case "轴上使能":
                    AXIS.搬运清洗篮X.ServoOn(true);
                    AXIS.搬运清洗篮Y.ServoOn(true);
                    AXIS.搬运清洗篮Z.ServoOn(true);
                    // AXIS.定位载台组装Y1.ServoOn(true);
                    // AXIS.定位载台组装Y2.ServoOn(true);
                    Delay(1000);
                    return "判断搬运模组夹爪状态";

                case "判断搬运模组夹爪状态":
                    if (DI.搬运模组夹爪松开位.Get()||IsDryRun)
                    {
                        return "搬运模组夹爪松开";
                    }
                    else
                    {
                        return "搬运模组位置判断";
                    }
                 
                case "搬运模组位置判断":
                    电机位置判断();
                    if (RegString.电机位置.Get()== "右载台" || RegString.电机位置.Get() == "左载台" || RegString.电机位置.Get() == "右盖子" || RegString.电机位置.Get() == "左盖子")
                    {
                        return "搬运模组夹爪松开";

                    }
                    else
                    {
                        return "搬运模组夹爪夹紧";
                    }

                case "搬运模组夹爪夹紧":
                    //CylinderOut(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    CylinderOut(Cylinder.搬运模组夹爪, false);//防止空夹爪情况
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    return "夹爪物料判断";

                case "夹爪物料判断":
                    夹爪物料判断("顶升气缸缩回");
                    if (RegInt.夹爪物料.Get() == 2)
                    {
                        return "搬运模组去盖子平台放料";
                    }
                    else if(RegInt.夹爪物料.Get() == 1)
                    { 
                        return "搬运模组去清洗篮平台放料";
                    }
                    else
                    {
                        if (ShowMessage($"搬运夹爪处于夹紧状态,请确认夹爪上是否为空", "取料失败", new string[] { "为空", "有料" }) == 0)
                        {
                            CylinderBack(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                            return "判断搬运模组夹爪状态";
                        }
                        else
                        {
                            return StepEmpty;
                        }
                    }
                   
                case "搬运模组去盖子平台放料":
                    if (DI.盖子放置右平台有料光电.Get() == false)
                    {
                        AxisGoto(POINT.盖子放置右平台位, new AXIS[] {AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisGoto(POINT.盖子放置右平台位, new AXIS[] { AXIS.搬运清洗篮X}, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        AxisSingleTo(POINT.盖子放置右平台位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                        WaitAxis(AXIS.搬运清洗篮Z);
                        return "搬运模组夹爪松开";
                    }
                    else if (DI.盖子放置左平台有料光电.Get() == false)
                    {
                        AxisGoto(POINT.盖子放置左平台位, new AXIS[] { AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisGoto(POINT.盖子放置左平台位, new AXIS[] { AXIS.搬运清洗篮X}, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        AxisSingleTo(POINT.盖子放置左平台位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                        WaitAxis(AXIS.搬运清洗篮Z);
                        return "搬运模组夹爪松开";
                    }
                    else
                    { 
                        return "NG流程";
                    }
                case "搬运模组去清洗篮平台放料":
                    if (DI.定位右载台组装有料光电.Get() == false)
                    {
                        CylinderBack(Cylinder.定位右载台组装侧推, IsDryRun ? false : true);
                        //AxisSingleTo(POINT.右上料位, AXIS.定位载台组装Y2, AxisHandle.SpeedPercent, 0, 0, true);
                        //WaitAxis(AXIS.定位载台组装Y2);
                        AxisGoto(POINT.右移载平台取放位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisSingleTo(POINT.右移载平台取放位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                        WaitAxis(AXIS.搬运清洗篮Z);
                        Delay(150);
                        CylinderOut(Cylinder.定位右载台组装侧推,IsDryRun? false:true);
                        return "搬运模组夹爪松开";
                    }
                    else if(DI.定位左载台组装有料光电.Get() == false)
                    {
                        CylinderBack(Cylinder.定位左载台组装侧推, IsDryRun ? false : true);
                        //AxisSingleTo(POINT.左上料位, AXIS.定位载台组装Y1, AxisHandle.SpeedPercent, 0, 0, true);
                        //WaitAxis(AXIS.定位载台组装Y1);
                        AxisGoto(POINT.左移载平台取放位, new AXIS[] {AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);//XY同时动会和流线取料位篮子干涉
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisGoto(POINT.左移载平台取放位, new AXIS[] { AXIS.搬运清洗篮X }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        AxisSingleTo(POINT.左移载平台取放位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                        WaitAxis(AXIS.搬运清洗篮Z);
                        Delay(150);
                        CylinderOut(Cylinder.定位左载台组装侧推,IsDryRun? false:true);
                        return "搬运模组夹爪松开";
                    }
                    else
                    {
                        return "NG流程";
                    }

                case "搬运模组夹爪松开":
                    CylinderBack(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "各个轴回待机位";

                case "各个轴回待机位":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    AxisGoto(POINT.待机位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.搬运清洗篮X);
                    WaitAxis(AXIS.搬运清洗篮Y);
                    return "初始化完成";

                case "NG流程":
                    ShowMessage("搬运模组信号异常，请人工处理！！！");
                    return "各个轴回待机位";

                case "初始化完成":
                    RegBit.搬运模组站初始化完成.Set(true);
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
                case "等待机械手运动结束":
                    if (RegBit.机械手运动中.Get() == false)
                    {
                        //return "等待清洗篮可放料信号";
                        #region
                        //case "等待清洗篮可放料信号":
                        //    if (RegBit.流线清洗篮可放料.Get()&&(RegBit.定位左载台可取料.Get()|| RegBit.定位右载台可取料.Get()))
                        //    {
                        //        if (机械手_搬运模组派工("搬运模组") == true)
                        //        {
                        //            RegBit.搬运模组运动中.Set(true);
                        //            return "放清洗篮_搬运模组运动到载台取放位";
                        //        }
                        //        else
                        //        {
                        //            return "等待清洗篮可放料信号";
                        //        }

                        //    }
                        //    else
                        //    {
                        //        Delay(200);
                        //        return "等待流线盖子可放料信号";
                        //    }

                        //case "等待流线盖子可放料信号":
                        //    if (RegBit.流线盖子可放料.Get())
                        //    {
                        //        if (机械手_搬运模组派工("搬运模组") == true)
                        //        {
                        //            RegBit.搬运模组运动中.Set(true);
                        //            return "放盖子_搬运模组运动到盖子放料位";
                        //        }
                        //        else
                        //        {
                        //            return "等待流线盖子可放料信号";
                        //        }                      
                        //    }
                        //    else
                        //    {
                        //        Delay(200);
                        //        return "等待流线盖子可取料信号";
                        //    }
                        //case "等待流线盖子可取料信号":
                        //    if (RegBit.流线盖子可取料.Get())
                        //    {
                        //        if (机械手_搬运模组派工("搬运模组") == true)
                        //        {
                        //            RegBit.搬运模组运动中.Set(true);
                        //            return "取盖子_搬运模组运动到流线取盖子位";
                        //        }
                        //        else
                        //        {
                        //            return "等待流线盖子可取料信号";
                        //        }                       
                        //    }
                        //    else
                        //    {
                        //        Delay(200);
                        //        return "等待流线清洗篮可取料信号";
                        //    }
                        //case "等待流线清洗篮可取料信号":
                        //    if (RegBit.流线清洗篮可取料.Get()&& (RegBit.定位左载台要料.Get()|| RegBit.定位右载台要料.Get()))
                        //    {
                        //        if (机械手_搬运模组派工("搬运模组") == true)
                        //        {
                        //            RegBit.搬运模组运动中.Set(true);
                        //            return "取清洗篮_搬运模组运动到流线取篮子位";
                        //        }
                        //        else
                        //        {
                        //            return "等待流线清洗篮可取料信号";
                        //        }                    
                        //    }
                        //    else
                        //    {
                        //        Delay(200);
                        //        return "等待机械手运动结束";
                        //    }
                        #endregion

                        #region 
                        //if (RegBit.清料模式.Get() == true)
                        //{
                        //    return StepEmpty;
                        //}
                        if (RegBit.流线清洗篮可放料.Get() == true && (RegBit.定位左载台可取料.Get() == true || RegBit.定位右载台可取料.Get() == true))
                        {
                            if (机械手_搬运模组派工("搬运模组") == true)
                            {
                                RegBit.搬运模组运动中.Set(true);
                                return "放清洗篮_搬运模组运动到载台取放位";
                            }
                        }
                        else if (RegBit.流线盖子可放料.Get() == true)
                        {
                            if (机械手_搬运模组派工("搬运模组") == true)
                            {
                                RegBit.搬运模组运动中.Set(true);
                                return "放盖子_搬运模组运动到盖子放料位";
                            }
                        }
                        else if (RegBit.流线盖子可取料.Get() == true)
                        {
                            if (机械手_搬运模组派工("搬运模组") == true)
                            {
                                RegBit.搬运模组运动中.Set(true);
                                return "取盖子_搬运模组运动到流线取盖子位";
                            }
                        }
                        else if (RegBit.流线清洗篮可取料.Get() == true && (RegBit.定位左载台要料.Get() == true || RegBit.定位右载台要料.Get() == true))
                        {
                            if (机械手_搬运模组派工("搬运模组") == true)
                            {
                                RegBit.搬运模组运动中.Set(true);
                                return "取清洗篮_搬运模组运动到流线取篮子位";
                            }
                        }
                        else
                        {
                            return "等待机械手运动结束";
                        }
                    }
                    return "等待机械手运动结束";
                #endregion



                #region  取盖子流程
                case "取盖子_搬运模组运动到流线取盖子位":
                    AxisGoto(POINT.取盖子位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.搬运清洗篮X);
                    WaitAxis(AXIS.搬运清洗篮Y);
                    AxisSingleTo(POINT.取盖子位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderOut(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "取盖子_取盖子后Z轴上升到待机位";

                case "取盖子_取盖子后Z轴上升到待机位":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    return "取盖子_发送流线取盖子完成信号";

                case "取盖子_发送流线取盖子完成信号":
                    RegBit.流线盖子可取料.Set(false);
                    RegBit.搬运模组向流线取盖子完成.Set(true);
                    return "取盖子_搬运模组运动到盖子放料位";

                case "取盖子_搬运模组运动到盖子放料位":
                    if (DI.盖子放置左平台有料光电.Get() == false)
                    {
                        AxisGoto(POINT.盖子放置左平台位, new AXIS[] { AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisGoto(POINT.盖子放置左平台位, new AXIS[] { AXIS.搬运清洗篮X}, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        AxisSingleTo(POINT.盖子放置左平台位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    else if (DI.盖子放置右平台有料光电.Get() == false)
                    {
                        AxisGoto(POINT.盖子放置右平台位, new AXIS[] { AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisGoto(POINT.盖子放置右平台位, new AXIS[] { AXIS.搬运清洗篮X }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        AxisSingleTo(POINT.盖子放置右平台位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    else
                    {
                        ShowMessage("盖子放料平台信号异常，请人工处理！！！");
                        return "取盖子_搬运模组运动到盖子放料位";
                    }
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderBack(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "取盖子_搬运模组放盖子完成回待机位";

                case "取盖子_搬运模组放盖子完成回待机位":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    return "取清洗篮_搬运模组运动到流线取篮子位";
                //return "搬运模组XY运动到待机位";
                #endregion

                #region  取清洗篮流程
                case "取清洗篮_搬运模组运动到流线取篮子位":
                    AxisGoto(POINT.取篮子位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.搬运清洗篮X);
                    WaitAxis(AXIS.搬运清洗篮Y);
                    AxisSingleTo(POINT.取篮子位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderOut(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "取清洗篮_取料完成Z轴上升到待机位";

                case "取清洗篮_取料完成Z轴上升到待机位":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    return "取清洗篮_发送流线取清洗篮完成信号";

                case "取清洗篮_发送流线取清洗篮完成信号":
                    RegBit.流线清洗篮可取料.Set(false);
                    RegBit.搬运模组向流线取清洗篮完成.Set(true);
                    return "取清洗篮_搬运模组运动到载台放料位";

                case "取清洗篮_搬运模组运动到载台放料位":
                    if (RegBit.定位左载台要料.Get())
                    {
                        AxisGoto(POINT.左移载平台取放位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisSingleTo(POINT.左移载平台取放位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    else
                    {
                        AxisGoto(POINT.右移载平台取放位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisSingleTo(POINT.右移载平台取放位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderBack(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "取清洗篮_搬运站发送放料完成信号";

                case "取清洗篮_搬运站发送放料完成信号":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    if (RegBit.定位左载台要料.Get())
                    {
                        RegBit.定位左载台要料.Set(false);
                        RegBit.搬运模组向定位左载台放料完成.Set(true);
                    }
                    else
                    {
                        RegBit.定位右载台要料.Set(false);
                        RegBit.搬运模组向定位右载台放料完成.Set(true);
                    }
                        return "搬运模组XY运动到待机位";
                #endregion

                #region  放清洗篮流程

                case "放清洗篮_搬运模组运动到载台取放位":
                    if (RegBit.定位左载台可取料.Get())
                    {
                        AxisGoto(POINT.左移载平台取放位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisSingleTo(POINT.左移载平台取放位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    else 
                    {
                        AxisGoto(POINT.右移载平台取放位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisSingleTo(POINT.右移载平台取放位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderOut(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "放清洗篮_载台取料Z轴上升到待机位";

                case "放清洗篮_载台取料Z轴上升到待机位":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    if (RegBit.定位左载台可取料.Get())
                    {
                        RegBit.定位左载台可取料.Set(false);
                        RegBit.搬运模组向定位左载台取料完成.Set(true);
                    }
                    else
                    {
                        RegBit.定位右载台可取料.Set(false);
                        RegBit.搬运模组向定位右载台取料完成.Set(true);
                    }
                    return "放清洗篮_搬运模组运动到流线放料位";

                case "放清洗篮_搬运模组运动到流线放料位":
                    AxisGoto(POINT.放篮子位, new AXIS[] { AXIS.搬运清洗篮X}, AxisHandle.SpeedPercent, true);//XY同时动会跟流线取料位盖子干涉
                    WaitAxis(AXIS.搬运清洗篮X);
                    AxisGoto(POINT.放篮子位, new AXIS[] { AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.搬运清洗篮Y);
                    AxisSingleTo(POINT.放篮子位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderBack(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "放清洗篮_搬运模组发送放清洗篮完成信号";

                case "放清洗篮_搬运模组发送放清洗篮完成信号":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    RegBit.流线清洗篮可放料.Set(false);
                    RegBit.搬运模组向流线放清洗篮完成.Set(true);
                    return "放盖子_搬运模组运动到盖子放料位";
                    //return "搬运模组XY运动到待机位";

                #endregion

                #region  放盖子流程

                case "放盖子_搬运模组运动到盖子放料位":
                    if (DI.盖子放置左平台有料光电.Get())
                    {
                        // AxisGoto(POINT.盖子放置左平台位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        AxisGoto(POINT.盖子放置左平台位, new AXIS[] { AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisGoto(POINT.盖子放置左平台位, new AXIS[] { AXIS.搬运清洗篮X }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);
                        AxisSingleTo(POINT.盖子放置左平台位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    else
                    {
                        //AxisGoto(POINT.盖子放置右平台位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);                      
                        AxisGoto(POINT.盖子放置右平台位, new AXIS[] { AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮Y);
                        AxisGoto(POINT.盖子放置右平台位, new AXIS[] { AXIS.搬运清洗篮X }, AxisHandle.SpeedPercent, true);
                        WaitAxis(AXIS.搬运清洗篮X);                    
                        AxisSingleTo(POINT.盖子放置右平台位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    }
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderOut(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "放盖子_载台取料Z轴上升到待机位";

                case "放盖子_载台取料Z轴上升到待机位":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    return "放盖子_搬运模组运动到流线放料位";

                case "放盖子_搬运模组运动到流线放料位":
                    AxisGoto(POINT.放盖子位, new AXIS[] { AXIS.搬运清洗篮X}, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.搬运清洗篮X);
                    AxisGoto(POINT.放盖子位, new AXIS[] {AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                    WaitAxis(AXIS.搬运清洗篮Y);
                    AxisSingleTo(POINT.放盖子位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    CylinderBack(Cylinder.搬运模组夹爪,IsDryRun? false:true);
                    return "放盖子_搬运模组发送放料完成信号";

                case "放盖子_搬运模组发送放料完成信号":
                    AxisSingleTo(POINT.待机位, AXIS.搬运清洗篮Z, AxisHandle.SpeedPercent, 0, 0, true);
                    WaitAxis(AXIS.搬运清洗篮Z);
                    RegBit.流线盖子可放料.Set(false);
                    RegBit.搬运模组向流线放盖子完成.Set(true);
                    return "搬运模组XY运动到待机位";

                #endregion

                case "搬运模组XY运动到待机位":
                            AxisGoto(POINT.待机位, new AXIS[] { AXIS.搬运清洗篮X, AXIS.搬运清洗篮Y }, AxisHandle.SpeedPercent, true);
                            WaitAxis(AXIS.搬运清洗篮X);
                            WaitAxis(AXIS.搬运清洗篮Y);
                            return "关闭搬运运动信号";

                case "关闭搬运运动信号":
                    RegBit.搬运模组运动中.Set(false);
                    return "等待机械手运动结束";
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

        public void 电机位置判断()
        {
            AXIS.搬运清洗篮X.GetPos();
            AXIS.搬运清洗篮Y.GetPos();
            AXIS.搬运清洗篮Z.GetPos();
            if ((AXIS.搬运清洗篮X.GetPos() == POINT.右移载平台取放位.GetPos(AXIS.搬运清洗篮X, this)) && (AXIS.搬运清洗篮Y.GetPos() == POINT.右移载平台取放位.GetPos(AXIS.搬运清洗篮Y, this)) && (AXIS.搬运清洗篮Z.GetPos() == POINT.右移载平台取放位.GetPos(AXIS.搬运清洗篮Z, this)))
            {
                RegString.电机位置.Set("右载台");
            }
            else if ((AXIS.搬运清洗篮X.GetPos() == POINT.左移载平台取放位.GetPos(AXIS.搬运清洗篮X, this)) && (AXIS.搬运清洗篮Y.GetPos() == POINT.左移载平台取放位.GetPos(AXIS.搬运清洗篮Y, this)) && (AXIS.搬运清洗篮Z.GetPos() == POINT.左移载平台取放位.GetPos(AXIS.搬运清洗篮Z, this)))
            {
                RegString.电机位置.Set("左载台");
            }
            else if ((AXIS.搬运清洗篮X.GetPos() == POINT.盖子放置右平台位.GetPos(AXIS.搬运清洗篮X, this)) && (AXIS.搬运清洗篮Y.GetPos() == POINT.盖子放置右平台位.GetPos(AXIS.搬运清洗篮Y, this)) && (AXIS.搬运清洗篮Z.GetPos() == POINT.盖子放置右平台位.GetPos(AXIS.搬运清洗篮Z, this)))
            {              
                RegString.电机位置.Set("右盖子");
            }
            else if ((AXIS.搬运清洗篮X.GetPos() == POINT.盖子放置左平台位.GetPos(AXIS.搬运清洗篮X, this)) && (AXIS.搬运清洗篮Y.GetPos() == POINT.盖子放置左平台位.GetPos(AXIS.搬运清洗篮Y, this)) && (AXIS.搬运清洗篮Z.GetPos() == POINT.盖子放置左平台位.GetPos(AXIS.搬运清洗篮Z, this)))
            {              
                RegString.电机位置.Set("左盖子");
            }
            else
            {
                RegString.电机位置.Set("其他");
            }
        }


        public string 夹爪物料判断(string objStep)
        {
            int BasketCount = 0;
            int CoverCount = 0;
            while (true)
            {
                switch (objStep)
                {
                    case "顶升气缸缩回":
                        CylinderBack(Cylinder.清洗篮取料顶升, IsDryRun ? false : true);
                        CylinderBack(Cylinder.清洗篮放料顶升, IsDryRun ? false : true);
                        objStep = "清洗篮取料阻挡位置判断";
                        break;

                    case "清洗篮取料阻挡位置判断":
                        if (DI.清洗篮取料阻挡缩回位.Get())
                        {
                            objStep = "清洗篮取料出料光电判断";
                            break;
                        }
                        else
                        {
                            objStep = "清洗篮取料到位光电判断";
                            break;
                        }

                    case "清洗篮取料出料光电判断":
                        if (DI.清洗篮取料出料光电.Get())
                        {
                            objStep = "人工处理取料位";
                            break;
                        }
                        else
                        {
                            CylinderOut(Cylinder.清洗篮取料阻挡, IsDryRun ? false : true);
                            objStep = "清洗篮取料到位光电判断";
                            break;
                        }

                    case "人工处理取料位":
                        ShowMessage("清洗篮取料口物料位置异常，请人工处理!!!");
                        objStep = "清洗篮取料出料光电判断";
                        break;
                    case "清洗篮取料到位光电判断":

                        if (DI.清洗篮取料到位光电.Get())
                        {
                            if (DI.取料站清洗篮有无光电.Get())
                            {
                                BasketCount++;
                            }
                            else
                            {
                                objStep = "清洗篮放料阻挡位置判断";
                                break;
                            }
                            if (DI.取料站盖子有无光电.Get())
                            {
                                CoverCount++;
                            }
                        }
                        objStep = "清洗篮放料阻挡位置判断";
                        break;
                    case "清洗篮放料阻挡位置判断":
                        if (DI.清洗篮放料阻挡缩回位.Get())
                        {
                            objStep = "清洗篮放料出料光电判断";
                            break;
                        }
                        else
                        {
                            objStep = "清洗篮放料到位光电判断";
                            break;
                        }

                    case "清洗篮放料出料光电判断":
                        if (DI.清洗篮放料出料光电.Get())
                        {
                            objStep = "人工处理放料位";
                            break;
                        }
                        else
                        {
                            CylinderOut(Cylinder.清洗篮放料阻挡, IsDryRun ? false : true);
                            objStep = "清洗篮放料到位光电判断";
                            break;
                        }

                    case "人工处理放料位":
                        ShowMessage("清洗篮放料口物料位置异常，请人工处理!!!");
                        objStep = "清洗篮放料出料光电判断";
                        break;
                    case "清洗篮放料到位光电判断":
                        if (DI.清洗篮放料到位光电.Get())
                        {
                            if (DI.放料站清洗篮有无光电.Get())
                            {
                                BasketCount++;
                            }
                            else
                            {
                                objStep = "定位载台有无料判断";
                                break;
                            }

                            if (DI.放料站盖子有无光电.Get())
                            {
                                CoverCount++;
                            }
                        }
                        objStep = "定位载台有无料判断";
                        break;
                    case "定位载台有无料判断":
                        if (DI.定位右载台组装有料光电.Get())
                        {
                            BasketCount++;
                        }

                        if (DI.定位左载台组装有料光电.Get())
                        {
                            BasketCount++;
                        }
                        objStep = "盖子平台有无料感应";
                        break;
                    case "盖子平台有无料感应":
                        if (DI.盖子放置右平台有料光电.Get())
                        {
                            CoverCount++;
                        }

                        if (DI.盖子放置左平台有料光电.Get())
                        {
                            CoverCount++;
                        }

                        objStep = "夹爪物料判断1";
                        break;
                    case "夹爪物料判断1":
                        if (BasketCount < CoverCount)
                        {
                            objStep = "清洗篮";
                            break;
                        }
                        else if (BasketCount > CoverCount)
                        {
                            objStep = "盖子";
                            break;
                        }
                        else
                        {
                            objStep = "异常报警";
                            break;
                        }

                    case "异常报警":
                        ShowMessage("各工位物料数量异常，请人工确认光电是否有问题!!!");
                        CoverCount = 0;
                        BasketCount = 0;
                        objStep = "顶升气缸缩回";
                        break;
                    case "清洗篮":
                        RegInt.夹爪物料.Set(1);
                        return null;

                    case "盖子":
                        RegInt.夹爪物料.Set(2);
                        return null;

                    default:
                        return null;

                }              
            }
        }
    }

    public static partial class HandleEx
    {
        public static double GetPos(this 搬运站.POINT pt, AXIS axis, StationBase station)
        {
            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }

        public static double GetPos(this 搬运站.POINT pt, AXIS axis, string strStation)
        {
            StationBase station = StationMgr.GetStation(strStation);
            if (station == null)
                return 0;

            return station.dictPoint[(int)pt][$"a{(int)axis}"];
        }
    }







}





   
   


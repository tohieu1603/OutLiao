using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.IO;
using AF.Card;
using System.Threading;
using System.Diagnostics;
using AF.Station;
using AF.Station.UI;
using AF.Common;
using AF.Common.UI;
using static System.Collections.Specialized.BitVector32;
using ClosedXML;
using AF.Data;
using System.Text.Json.Serialization;
using AF.File;
using Newtonsoft.Json.Linq;
using AF.Card.UI;
using Autoframe.UI;

namespace Autoframe
{
    #region IO、Cylinder、Axis

    public enum DI
    {
        启动,
        暂停,
        复位,
        急停,
        安全门,
        烤盘料仓安全门,
        DI006,
        DI007,
        DI008,
        DI009,
        DI010,
        DI011,
        DI012,
        DI013,
        DI014,
        前站有料信号,
        后站要料信号,
        DI017,
        DI018,
        DI019,
        DI020,
        DI021,
        DI022,
        DI023,
        DI024,
        DI025,
        DI026,
        DI027,
        机械手启动完成,
        机械手停止,
        机械手运行,
        机械手报警,
        清洗篮入料感应光电,
        清洗篮入料到位光电,
        清洗篮入料阻挡伸出位,
        清洗篮入料阻挡缩回位,
        DI036,
        DI037,
        DI038,
        DI039,
        清洗篮取料到位光电,
        清洗篮取料出料光电,
        清洗篮取料阻挡伸出位,
        清洗篮取料阻挡缩回位,
        DI044,
        DI045,
        清洗篮取料顶升伸出位,
        清洗篮取料顶升缩回位,
        取料站清洗篮有无光电,
        取料站盖子有无光电,
        DI050,
        DI051,
        清洗篮放料到位光电,
        清洗篮放料出料光电,
        清洗篮放料阻挡伸出位,
        清洗篮放料阻挡缩回位,
        DI056,
        DI057,
        清洗篮放料顶升伸出位,
        清洗篮放料顶升缩回位,
        清洗篮出料人工启动,
        放料站清洗篮有无光电,
        放料站盖子有无光电,
        抛料位有无检测,
        DI064,
        清洗篮出料缓存到位光电,
        清洗篮出料缓存出料光电,
        清洗篮出料缓存阻挡伸出位,
        清洗篮出料缓存阻挡缩回位,
        DI069,
        DI070,
        清洗篮出料感应光电,
        清洗篮出料到位光电,
        DI073,
        DI074,
        DI075,
        搬运模组夹爪夹紧位,
        搬运模组夹爪松开位,
        DI078,
        DI079,
        盖子放置左平台有料光电,
        盖子放置右平台有料光电,
        DI082,
        DI083,
        定位左载台组装有料光电,
        定位左载台组装侧推伸出位,
        定位左载台组装侧推缩回位,
        定位右载台组装有料光电,
        定位右载台组装侧推伸出位,
        定位右载台组装侧推缩回位,
        DI090,
        DI091,
        DI092,
        DI093,
        DI094,
        DI095,
        烤盘料仓满料感应光电,
        烤盘料仓抬升到位光电,
        烤盘料仓流线有料光电,
        烤盘料仓分料伸出位,
        烤盘料仓分料缩回位,
        DI101,
        DI102,
        DI103,
        DI104,
        烤盘入料到位光电,
        烤盘入料阻挡伸出位,
        烤盘入料阻挡缩回位,
        DI108,
        DI109,
        DI110,
        DI111,
        烤盘接料顶升1吸真空到位,
        DI113,
        烤盘接料顶升2吸真空到位,
        DI115,
        烤盘接料顶升3吸真空到位,
        DI117,
        DI118,
        DI119,
        DI120,
        DI121,
        DI122,
        DI123,
        DI124,
        DI125,
        DI126,
        DI127,
        烤盘放料1到位光电,
        烤盘放料1阻挡伸出位,
        烤盘放料1阻挡缩回位,
        DI131,
        DI132,
        烤盘放料2到位光电,
        烤盘放料2阻挡伸出位,
        烤盘放料2阻挡缩回位,
        DI136,
        DI137,
        DI138,
        DI139,
        烤盘放料3到位光电,
        烤盘放料3阻挡伸出位,
        烤盘放料3阻挡缩回位,
        DI143,
        DI144,
        烤盘放料4到位光电,
        烤盘放料4阻挡伸出位,
        烤盘放料4阻挡缩回位,
        DI148,
        DI149,
        DI150,
        DI151,
        烤盘出料到位光电,
        烤盘出料阻挡伸出位,
        烤盘出料阻挡缩回位,
        DI155,
        DI156,
        DI157,
        DI158,
        DI159,
        移载流线人工启动1,
        移载流线人工启动2,
        移载入料感应光电,
        移载到位光电,
        移载阻挡伸出位,
        移载阻挡缩回位,
        DI166,
        DI167,
        DI168,
        DI169,
        DI170,
        DI171,
        DI172,
        DI173,
        DI174,
        DI175,

    }


    public enum DO
    {
        清洗篮入料阻挡伸出,
        清洗篮入料阻挡缩回,
        清洗篮取料阻挡伸出,
        清洗篮取料阻挡缩回,
        清洗篮放料阻挡伸出,
        清洗篮放料阻挡缩回,
        清洗篮取料顶升伸出,
        清洗篮取料顶升缩回,
        清洗篮放料顶升伸出,
        清洗篮放料顶升缩回,
        清洗篮出料缓存阻挡伸出,
        清洗篮出料缓存阻挡缩回,
        DO012,
        DO013,
        定位左载台组装侧推伸出,
        定位左载台组装侧推缩回,
        定位右载台组装侧推伸出,
        定位右载台组装侧推缩回,
        DO018,
        DO019,
        DO020,
        DO021,
        DO022,
        DO023,
        烤盘料仓分料气缸伸出,
        烤盘料仓分料气缸缩回,
        烤盘入料阻挡伸出,
        烤盘入料阻挡缩回,
        烤盘放料阻挡1伸出,
        烤盘放料阻挡1缩回,
        烤盘放料阻挡2伸出,
        烤盘放料阻挡2缩回,
        烤盘放料阻挡3伸出,
        烤盘放料阻挡3缩回,
        烤盘放料阻挡4伸出,
        烤盘放料阻挡4缩回,
        烤盘出料阻挡伸出,
        烤盘出料阻挡缩回,
        DO038,
        DO039,
        DO040,
        DO041,
        DO042,
        DO043,
        DO044,
        DO045,
        DO046,
        DO047,
        绿灯,
        黄灯,
        红灯,
        蜂鸣器,
        启动灯,
        复位灯,
        暂停灯,
        上机架日光灯,
        DO056,
        DO057,
        前安全门左门锁,
        前安全门右门锁,
        烤盘料仓安全门锁,
        后安全门右门锁,
        DO062,
        本站向前站要料信号,
        本站有料信号,
        DO065,
        DO066,
        DO067,
        DO068,
        DO069,
        DO070,
        DO071,
        搬运模组夹爪夹紧,
        搬运模组夹爪松开,
        DO074,
        DO075,
        机械手启动,
        机械手停止,
        机械手复位,
        机械手清除报警,
        DO080,
        DO081,
        DO082,
        DO083,
        DO084,
        DO085,
        清洗篮流线入料开启,
        清洗篮流线取料开启,
        清洗篮流线放料开启,
        清洗篮流线出料开启,
        DO090,
        DO091,
        DO092,
        DO093,
        DO094,
        DO095,
        DO096,
        DO097,
        DO098,
        DO099,
        DO100,
        DO101,
        DO102,
        DO103,
        DO104,
        DO105,
        DO106,
        DO107,
        清洗篮出料人工启动灯,
        DO109,
        DO110,
        DO111,
        烤盘接料顶升1吸真空,
        烤盘接料顶升1破真空,
        烤盘接料顶升2吸真空,
        烤盘接料顶升2破真空,
        烤盘接料顶升3吸真空,
        烤盘接料顶升3破真空,
        DO118,
        烤盘上料流线启动,
        烤盘下料流线启动,
        DO121,
        定位组装上光源触发,
        机械手复检光源触发,
        DO124,
        DO125,
        DO126,
        DO127,
        DO128,
        DO129,
        DO130,
        DO131,
        DO132,
        DO133,
        DO134,
        DO135,
        DO136,
        DO137,
        DO138,
        DO139,
        DO140,
        DO141,
        DO142,
        DO143,
        移载模组启动灯1,
        移载模组启动灯2,
        移载流线启动,
        移载阻挡伸出,
        移载阻挡缩回,
        DO149,
        DO150,
        DO151,
        DO152,
        DO153,
        DO154,
        DO155,
        DO156,
        DO157,
        DO158,
        DO159,
        

    }
    public enum AI
    {
        //温度,
        //气压,
    }
    public enum Cylinder
    {
        清洗篮入料阻挡,
        清洗篮取料阻挡,
        清洗篮放料阻挡,
        清洗篮取料顶升,
        清洗篮放料顶升,
        清洗篮出料缓存阻挡,
        搬运模组夹爪,
        定位左载台组装侧推,
        定位右载台组装侧推,
        烤盘料仓分料气缸,
        烤盘入料阻挡,
        烤盘放料阻挡1,
        烤盘放料阻挡2,
        烤盘放料阻挡3,
        烤盘放料阻挡4,
        烤盘出料阻挡,
        移载阻挡,

    }

    public enum AXIS
    {
        搬运清洗篮X=0,
        搬运清洗篮Y,
        搬运清洗篮Z,
        定位载台组装Y1,
        定位载台组装Y2,
        定位组装相机X,
        相机定位Z轴,
        机械手R轴,
        接料顶升Z1,
        接料顶升Z2,
        接料顶升Z3,
        烤盘料仓抬升Z,
        移载Y轴,
    }

    #endregion

    #region 物料、事件
    //生产主料枚举
    public enum Material
    {
        //主料，固定为0，不能更改
        Chassis = 0,

        //辅料
        Screw1,
        Screw2,
    }

    public enum ThrowReason
    {
        //抛料原因固定格式为：物料名_抛料原因
        Chassis_螺孔定位NG,
        Chassis_相机定位NG,

        Screw1_相机定位NG,
        Screw1_吸嘴真空NG,

        Screw2_相机定位NG,
        Screw2_吸嘴真空NG,
    }

    //计划停机枚举
    public enum PlannedDown
    {
        吃饭,
        维护保养,
        换胶水,
    }

    //非计划停机枚举
    public enum ErrCustom
    {
        自定义错误1,
        自定义错误2,
        自定义错误3,
    }
    #endregion

    #region 寄存器
    /// <summary>
    /// bit
    /// </summary>
    public enum RegBit
    {


        //各工站初始化信号

        机械手初始化完成,
        机械手初始化回待机位完成,
        外挂移载初始化完成,
        烤盘流线初始化完成,
        移载平台初始化完成,
        搬运模组站初始化完成,
        清洗篮流线初始化完成,


        //烤盘料仓站信号
        
        烤盘料仓放料完成,
       
       
        //烤盘入料流线站信号

        烤盘入料流线有料,
        烤盘入料流线要料,
        顶升1可放料信号,
        顶升2可放料信号,
        顶升3可放料信号,
        //烤盘出料流线站信号

        烤盘出料流线要料,
        烤盘出料流线有料,
        

        //外挂移载站站信号

         外挂移载站要料,

        //清洗篮流线入料站信号

        流线入料站有料,
        流线入料站出料完成,

        //清洗篮流线取料站信号

        流线取料站要料,
        流线盖子可取料,
        流线清洗篮可取料,   
        流线取料站有料,

        //搬运站信号

        搬运模组运动中,
        搬运模组向流线取盖子完成,
        搬运模组向流线取清洗篮完成,
        搬运模组向流线放盖子完成,
        搬运模组向流线放清洗篮完成,
        搬运模组向定位左载台取料完成,
        搬运模组向定位右载台取料完成,
        搬运模组向定位左载台放料完成,
        搬运模组向定位右载台放料完成,

        //清洗篮流线放料站信号

        流线放料站要料,
        流线清洗篮可放料,
        流线盖子可放料,
        流线放料站有料,

        //清洗篮流线出料站信号

        流线出料站要料,
        流线缓存站要料,
        流线缓存站有料,

        //左右移载平台信号

        定位左载台可取料,//与搬运站交互
        定位右载台可取料,//与搬运站交互
        定位左载台要料,//与搬运站交互
        定位右载台要料,//与搬运站交互
        左载台工作中,
        右载台工作中,


        机械手右载台可取料,//与机械手交互
        机械手左载台可取料,//与机械手交互

        //机械手站

        机械手运动中,
        顶升1放料完成,
        顶升2放料完成,
        顶升3放料完成,
        机械手右载台取料完成,
        机械手左载台取料完成,

        清料模式
    }
    /// <summary>
    /// 系统整型寄存器索引枚举声明
    /// </summary>
    public enum RegInt
    {
        /// <summary>
        /// 取，放料工位物料判断 （1：清洗篮+盖子  2：清洗篮  3:底座）  
        /// </summary>
        清洗篮穴位计数左,
        清洗篮穴位计数右,
        取料工位物料,
        放料工位物料,

        /// <summary>
        /// 流线烤盘位置判断 （0:不在放料位  1:放料位1  2:放料位2  3:放料位3  4:放料位4）  
        /// </summary>

        放料流线烤盘位置判断,

        /// <summary>
        /// 夹爪物料判断 （1：清洗篮  2：盖子  3:异常）  
        /// </summary>

        夹爪物料,

        /// <summary>
        /// 站位运行进度百分比，用于界面显示进度条      
        /// </summary>
        Int_Process_Step,
        SelectMaintenanceState,
        BufferBin,
        LoadingBin,
        UnLoadingBin,

        Int_ReworkCount,
        
    }
    /// <summary>
    /// 浮点型整型寄存器索引枚举声明
    /// </summary>
    public enum RegDouble
    {
        CT,
        清洗篮流线计时,
        烤盘流线计时,

        机械手取料点位X,
        机械手取料点位Y,
        机械手取料点位Z,
        机械手取料点位U,

        载台拍照点X,
        载台拍照点Y,
        载台拍照点Z,



    };

    /// <summary>
    /// 系统字符串寄存器索引枚举声明
    /// </summary>
    public enum RegString
    {
        /// <summary>
        /// 电机位置判断  （左载台，右载台，左盖子，右盖子，其他）
        /// </summary>
        /// 
        电机位置,


        Platform2ProductGUID,
        str_WorkMode,//返工模式
        OrderSN,
        OrderCreatTime
    }

    #endregion

    public enum AutoProcess
    {
        //0--1：生产、空跑
        生产 = 0,
        空跑,

        //100--199：标定类型
        CCD1三点标定_清洗篮一 = 100,
        CCD1映射_清洗篮一,
        CCD1三点标定_清洗篮二,
        CCD1映射_清洗篮二,
        CCD1_十二点标定左,
        CCD1_十二点标定右,
        复检上相机CCD2棋盘格标定,
        左移载示教,
        右移载示教,


        //200--299：GRR类型
        相机动态 = 200,
        相机静态,

        //300--......：自定义测试项
        测试1 = 300,
        
    }

    static class Global
    {
        //设置不允许OP更改，不同项目可能需要更改的参数               
        public const int g_WaitMotionTime = 100; //S
        public const int g_WaitRegTime = 10;//S 
        public const int g_WaitDiTime = 10;//S 
        public const int g_WaitCommuTime = 15;//S 
        //标准CT：多长时间出一片物料，单位s
        public const int g_StandardCT = 5;
        //数据保留天数
        public const int g_DataRetentionDays = 30;

        /// <summary>
        ///向站位管理器添加自定义的站位,同时为站位类关联手动调试窗口界面类 
        /// </summary>
        public static void AddStation()
        {
            //若需要使用共享内存可设置为true
            MemoryMap.Enable = false;
            //修改手动操作IO界面的字体大小
            Form_DI.g_FontSize = 10;
            //增加自定义页
            // Form_Manual.AddPage(new Form_Test(), new Form_Test());
            //Form_Data.AddPage(new Form_Test(), new Form_Test());
            //Form_Setting.AddPage(new Form_Test(), new Form_Test());

            //绑定安全门，安全门无法通过Hardware配置 来逻辑取反
            //SystemIO.BindSafetyDoor
            //    (
            //    new object[] { DI.安全门 }, new object[] { DI.安全门, DI.安全门 }, null, null, null,
            //    new object[] { DO.后安全门右门锁 }, new object[] { DO.前安全门左门锁, DO.前安全门右门锁 }, null, null
            //    );
            //绑定系统IO
            SystemIO.BindDI(DI.急停, DI.暂停, DI.复位, DI.启动, new object[] { });
            SystemIO.BindDO(DO.红灯, DO.绿灯, DO.黄灯, DO.蜂鸣器, 10);
            //添加安全光栅
            // SystemIO.AddSafetyCurtain(DI.安全光栅, new object[] { AXIS.料仓升降Z轴, AXIS.OK下料Y轴, AXIS.NG下料Y轴 }, null, DI.启动);

            StationMgr.AddStation(new 搬运站("搬运站") { Enable = true/*, AdjustButton = (int)DI.启动*/ }, 1);
            StationMgr.AddStation(new 烤盘料仓站("烤盘料仓站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 1) ;
            StationMgr.AddStation(new 烤盘入料流线站("烤盘入料流线站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 1);
            StationMgr.AddStation(new 烤盘出料流线站("烤盘出料流线站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 1);
            StationMgr.AddStation(new 清洗篮流线入料站("清洗篮流线入料站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 2);
            StationMgr.AddStation(new 清洗篮流线取料站("清洗篮流线取料站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 2);
            StationMgr.AddStation(new 清洗篮流线放料站("清洗篮流线放料站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 2);
            StationMgr.AddStation(new 清洗篮流线缓存站("清洗篮流线缓存站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 2);
            StationMgr.AddStation(new 清洗篮流线出料站("清洗篮流线出料站") { Enable = true /*, AdjustButton = (int)DI.启动*/ },2);
            StationMgr.AddStation(new 外挂移载站("外挂移载站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 1);
            StationMgr.AddStation(new 右移载平台("右移载平台") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 1);
            StationMgr.AddStation(new 左移载平台("左移载平台") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 1);
            StationMgr.AddStation(new 机械手站("机械手站") { Enable = true /*, AdjustButton = (int)DI.启动*/ }, 1);
            //StationMgr.AddStation(new StationUnLoad("下料站") { Enable = true/*, AdjustButton = (int)DI.启动*/ }, 1, true, new Form_Test(), new Form_Test());


            foreach (var item in StationMgr.listStation)
            {
                //所有站位初始化完后进入Ready状态，可以按下“启动”按钮再进入Auto状态。如果不需要可以屏蔽下面内容。
                item.WaitBegin = () => { ((StationEx)item).WaitDI(DI.启动, true, -1); };
            }
        }
        /// <summary>
        /// 单轴运动安全
        /// </summary>
        /// <param name="nAxis">轴号</param>
        /// <param name="dbTargetPos">目标位置，回原、Jog会传null</param>
        /// <param name="strMsg">危险操作信息</param>
        /// <returns></returns>
        public static bool IsAxisActionSafe(int nAxis, double? dbTargetPos, ref string strMsg)
        {
            switch ((AXIS)nAxis)
            {
                //case AXIS.复检X轴:
                //    break;
                //case AXIS.复检Y轴:
                //    double aa = 定位组装模组.POINT.拍照点2.GetPos(AXIS.复检Y轴, "复检站");
                //    break;
                //case AXIS.下料Y轴:
                //    //if (DI.取MCH气缸伸出位.Get() || !DI.取MCH气缸缩回位.Get())
                //    //{
                //    //    strMsg = "取MCH气缸有碰撞风险";
                //    //    return false;
                //    //}
                //    break;
                default:
                    break;
            }
            return true;
        }

        /// <summary>
        /// DO操作安全
        /// </summary>
        /// <param name="nIndex">DO序号</param>
        /// <param name="strMsg">危险操作信息</param>
        /// <returns></returns>
        public static bool IsDoActionSafe(int nIndex, ref string strMsg)
        {
            switch ((DO)nIndex)
            {
                //case DO.复检阻挡上:
                //case DO.复检阻挡下:
                //    break;
                //case DO.复检顶升上:
                //case DO.复检顶升下:
                //    break;
                default:
                    break;
            }
            return true;
        }

        /// <summary>
        /// 设置生产配方，能快按生产场景切参数
        /// </summary>
        public static void ConfigRecipe()
        {
            Parameter.AddRecipe("标准生产", () =>
            {
                //Parameter.SetBit("VisionEnable", true);
            });
            Parameter.AddRecipe("场景1", () =>
            {
            });
            Parameter.AddRecipe("场景2", () =>
            {
            });
        }

        /// <summary>
        /// 添加文件监控
        /// </summary>
        public static void AddFileMonitor()
        {
            //配置文件路径
            ProductData.g_ProductDataPath = @"D:\exe\ProductData";//生产数据路径

            //添加自定义log
            //Logger.AddLogger("自定义1");

            //添加文件监控
            FileMonitor.AddMonitor(@"D:\exe\Log", "csv", g_DataRetentionDays);
            FileMonitor.AddMonitor(@"D:\exe\Data", "csv", g_DataRetentionDays);
            FileMonitor.AddMonitor(@"D:\exe\Alarm", "xlsx", g_DataRetentionDays);
        }

        /// <summary>
        /// 自定义回原模式
        /// </summary>
        public static void AddHomeMode()
        {
            /*CardMgr.AddHomeMode("InoEcat", -1, "111-222", "音圈电机回原")*/;
        }
    }

    /// <summary>
    /// 产品数据，可添加定制化属性
    /// </summary>
    public class ProductData : ProductDataBase
    {
        public string SN { get; set; } = DateTime.Now.ToString("yyyyMMddHHmmss");

        public string Station { get; set; } = "";
        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime DtStartTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime DtEndTime { get; set; } = DateTime.Now;


        /// <summary>
        /// 结果
        /// </summary>
        public bool Result { get; set; } = true;

        /// <summary>
        /// NG原因
        /// </summary>
        //public string NGReason { get; set; } = "";
        public int OK;

        public int NG;

        
        /// <summary>
        /// 暂存
        /// </summary>
        public string Temp { get; set; } = "";

        //public string[] strings { get; set; } = { "", "" };
    }
}

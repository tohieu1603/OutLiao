using AF.Card;
using AF.Common;
using AF.Common.UI;
using AF.Communicate;
using AF.Data;
using AF.Data.Language;
using AF.Data.Permission;
using AF.Station.UI;
using System;
using System.Reflection;
using System.Windows.Forms;
using AF.Station;
using AF.File;
using Autoframe.UI;

namespace Autoframe
{
    static class Program
    {
        public static Form_Main fm;
        //Ini文件路径
        public static string g_IniFile = AppDomain.CurrentDomain.BaseDirectory + "Config" + "\\" + "Autoframe.ini";
        public static string csvRobotPos_Path = AppDomain.CurrentDomain.BaseDirectory + "Config" + "\\" + "csvRobotPos.csv";

        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]

        static void Main(string[] args)
        {
            Security.ChangeEngMode("secote789");//主要用来检测软件是否注册，不会切换模式
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (ProgramTool.IsProcessOpenAgain())
            {
                MessageBox.Show("Autoframe is already running.", "Exiting");
                return;
            }

            LanguageMgr.Instance.init();
            PermissionMgr.Instance.init();
            Logger.Init();
            if (args.Length > 0)
            {
                Logger.Manual("使用VS调试运行AutoFarme程序");
                PermissionMgr.Instance.setUser(eRoles.Administrator);
            }
            else
            {
                Logger.Manual("使用exe运行AutoFarme程序");
                PermissionMgr.Instance.setUser(eRoles.Operator);
            }

            if (ConfigAll())
            {
                InitSystem();
                Application.Run(new Form_Main());
                DeinitSystem();
            }
            GC.Collect();
            GC.WaitForFullGCComplete();
        }


        public static bool ConfigAll()
        {
            try
            {
                Form_Splash.UpdateUI("注册事件".txtTrans(TransType.Trans), 1);
                EventMgr.Init();
                EventMgr.RegisterWaitMaterial<Material>();
                EventMgr.RegisterEvent<PlannedDown>(EventType.PlannedDown);
                EventMgr.RegisterEvent<ErrCustom>(EventType.UnplannedDown);               

                Form_Splash.UpdateUI("加载参数".txtTrans(TransType.Trans), 10);
                Parameter.Init();
                Form_Splash.UpdateUI("加载数据组".txtTrans(TransType.Trans), 20);
                DataGroup.Init();
                Form_Splash.UpdateUI("加载寄存器".txtTrans(TransType.Trans), 30);
                Register.Init<RegBit, RegInt,RegDouble,RegString>();
                MemoryMap.Init<MemoryMapBit, MemoryMapInt, MemoryMapDouble, MemoryMapString>();

                Form_Splash.UpdateUI("加载硬件配置".txtTrans(TransType.Trans), 50);
                TcpClientMgr.Init();
                TcpServerMgr.Init();
                ComMgr.Init();
                CardMgr.InitIO<DI,DO,AI>();
                Global.AddHomeMode();//此函数一定要在CardMgr.InitAxis()上方
                CardMgr.InitAxis<AXIS>();
                CylinderMgr.Init<Cylinder>();
                Statistics.Init<Material, ThrowReason>(Global.g_StandardCT,Global.g_DataRetentionDays,Ini.GetStringValue(Program.g_IniFile, "Info", "ShiftStartTime", ""));
                return true;
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "系统初始化错误".txtTrans(TransType.Trans), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return false;
        }

        /// <summary>
        /// 初始化硬件
        /// </summary>
        public static void InitSystem()
        {
            Form_Splash.UpdateUI("初始化板卡".txtTrans(TransType.Trans), 60);
            CardMgr.InitAllCard();
            Form_Splash.UpdateUI("加载站位".txtTrans(TransType.Trans), 80);
            Global.AddStation();
            EventMgr.RegisterEvent<AxisHandle.ErrAxis>(EventType.UnplannedDown, Enum.GetNames(typeof(AXIS)));
            SystemIO.RegisterDiEvent();

            DoHandle.IsSafeEvent += Global.IsDoActionSafe;
            AxisHandle.IsSafeEvent += Global.IsAxisActionSafe;

            Global.ConfigRecipe();
            Global.AddFileMonitor();
            FileMonitor.Init(10);
            TcpCommunicate.Init();

            EventMgr.SaveEventCode();
            Form_Splash.UpdateUI("程序初始化完成".txtTrans(TransType.Trans), 100);
        }

        public static void DeinitSystem()
        {
            SystemIO.Deinit();
            CardMgr.DeinitAllCard();
            FileMonitor.Deinit();
            Logger.Deinit();
            StationMgr.Deinit();
            AF.Data.Register.Deinit();
			Statistics.DeInit();
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using AF.Common;
using System.Threading;
using System.Diagnostics;
using AF.Card;
using AF.CardEx;
using AF.Data;
using Autoframe;
using AF.Station;
using AF.File;

namespace Autoframe.UI
{
    public partial class Form_Test: Form
    {
        public Form_Test()
        {
            InitializeComponent();
        }

        private void frm_test_Load(object sender, EventArgs e)
        {
            
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            ProductData pd = new ProductData();
            pd.ShowData();

            //SdoData sdo = new SdoData(1,1, new byte[] { 0x40,0x07,0x40,0x27 });
            //sdo.Reverse();
            //string str = sdo.Get<string>();


            //ServoAlarm_Servotronix servo = new ServoAlarm_Servotronix();
            //var sss= servo.AlarmCode;

            //StationMgr.GetStation("下料站").LoadPoint(@"D:\exe\Point2.xml");
            //return;
            ////EventMgr.Warn("SSSSSS");

            //short n = 0;
            //CardMgr.Card[0].ReadAI(0, ref n);
        }

    

        private void button3_Click(object sender, EventArgs e)
        {
            RegBit.清料模式.Set(true);
        }
    }
}

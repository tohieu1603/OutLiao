using AF.Common;
using AF.Common.UI;
using AF.Data;
using AF.Data.Language;
using AF.Data.Permission;
using AF.Station;
using AF.Station.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices.ComTypes;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using static AF.Station.StationBase;
using AF.File;
using Autoframe;

namespace Autoframe.UI
{
    public partial class Form_Auto : AF.Data.Language.BaseForm
    {
        public Form_Auto()
        {
            InitializeComponent();
            //InitCtrlAnchor();
        }

        private void Form_Auto_Load(object sender, EventArgs e)
        {
            this.TabControl_Auto.TabPages.Remove(this.tabPage_Stations);
            StationMgr.Stop();
            this.logGroup1.Init();

            Register.BitChangedEvent += OnRegBitChanged;
            Register.IntChangedEvent += OnRegIntChanged;
            Register.DoubleChangedEvent += OnRegDoubleChanged;
            Register.StringChangedEvent += OnRegStringChanged;

            ProgramTool.StationStateChangedEvent += OnStationStateChanged;
            OnStationStateChanged(StationState.Manual, StationMgr.State);

            ProductData.StoreDataChangedEvent += InitProductDataGridViewHead;
            ProductData.LoadData();
            InitProductDataGridViewHead();
            ProductData.ShowProductDataEvent += AppendProductData;
            loadMachineView();

            DataGroup.UpdateDataGroupEvent += OnUpdateDataGroup;
            OnUpdateDataGroup();

            ProductData.LoadCounterValues();
            UpdateCounterDisplay();

            panel_IoSummary.ContextMenu = new ContextMenu();
            MenuItem clearItem = new MenuItem("数据清空");
            clearItem.Click += button_clear_Click;
            panel_IoSummary.ContextMenu.MenuItems.Add(clearItem);

            this.label_MachineName.Text = Ini.GetStringValue(Program.g_IniFile, "Info", "Machine", "");
            this.lb_SiteValue.Text = Ini.GetStringValue(Program.g_IniFile, "Info", "Site", "");
            this.lb_SWVersionValue.Text = Form_Main.SoftwareVersion;
            this.lb_MSPathValue.Text = Assembly.GetExecutingAssembly().Location;
            string hashCode = ProgramTool.GetFileHash(Assembly.GetExecutingAssembly().Location);
            if (!string.IsNullOrEmpty(hashCode) && hashCode.Length > 6)
                this.lb_MSHashValue.Text = hashCode/*.Substring(0, 6)*/;

            LanguageMgr.Instance.eventChangeLanguage += OnChangeLanguage;
        }

        private void OnUpdateDataGroup()
        {
            this.dataGridView_CriticalParam.Rows.Clear();

            foreach (var item in Parameter.GetKeyParameters())
            {
                this.dataGridView_CriticalParam.Rows.Add(item.m_strDescribe.txtTrans(TransType.Trans), item.m_strValue, item.m_strMin, item.m_strMax);
            }
        }

        private void OnChangeLanguage()
        {
            OnUpdateDataGroup();
            this.logGroup1.OnChangeLanguage();
            foreach (KeyValuePair<string, ProductData.ProductDataStatus> keyValuePair in ProductData.Dict_StoreData)
            {
                if (keyValuePair.Value.bShow)
                    dataGridViewProductDataShow.Columns[keyValuePair.Key].HeaderText = keyValuePair.Key.txtTrans(TransType.Trans);
            }
        }


        private void OnStationStateChanged(StationState OldState, StationState NewState)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;
            this.BeginInvoke((Action)delegate
            {
                if (OldState == StationState.Manual && NewState == StationState.Init)
                {
                    this.logGroup1.Clear();
                }
            });
        }

        /// <summary>
        /// 响应Bit寄存器变化
        /// </summary>
        /// <param name="nIndex">寄存器索引</param>
        /// <param name="bBit">状态</param>
        private void OnRegBitChanged(int nIndex, bool bBit)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;
            this.BeginInvoke((Action)delegate
            {
                //
            });
        }

        /// <summary>
        /// 响应Int寄存器变化
        /// </summary>
        /// <param name="nIndex">寄存器索引</param>
        /// <param name="nData">数值</param>
        private void OnRegIntChanged(int nIndex, int nData)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;
            this.BeginInvoke((Action)delegate
            {
                //
            });
        }

        /// <summary>
        /// 响应Double寄存器变化
        /// </summary>
        /// <param name="nIndex">寄存器索引</param>
        /// <param name="fData">数值</param>
        private void OnRegDoubleChanged(int nIndex, double fData)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;
            this.BeginInvoke((Action)delegate
            {
                //
            });
        }

        /// <summary>
        /// 响应String寄存器变化
        /// </summary>
        /// <param name="nIndex">寄存器索引</param>
        /// <param name="sData">数据</param>
        private void OnRegStringChanged(int nIndex, string sData)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;
            this.BeginInvoke((Action)delegate
            {
                //
            });
        }

        /// <summary>
        /// 初始化界面生产数据表
        /// </summary>
        private void InitProductDataGridViewHead()
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;
            this.BeginInvoke((Action)delegate
            {
                dataGridViewProductDataShow.Rows.Clear();
                dataGridViewProductDataShow.Columns.Clear();
                dataGridViewProductDataShow.RowsDefaultCellStyle.BackColor = Color.Ivory;
                dataGridViewProductDataShow.AlternatingRowsDefaultCellStyle.BackColor = Color.PaleTurquoise;

                if (ProductData.Dict_StoreData != null && ProductData.Dict_StoreData.Count > 0)
                {
                    foreach (KeyValuePair<string, ProductData.ProductDataStatus> keyValuePair in ProductData.Dict_StoreData)
                    {
                        if (keyValuePair.Value.bShow)
                        {
                            dataGridViewProductDataShow.Columns.Add(keyValuePair.Key, keyValuePair.Key.txtTrans(TransType.Trans));
                        }
                    }
                    foreach (DataGridViewColumn column in dataGridViewProductDataShow.Columns)
                    {
                        column.SortMode = DataGridViewColumnSortMode.NotSortable;
                        column.Width = 100;
                    }
                }
            });
        }

        /// <summary>
        /// 生产数据展示
        /// </summary>
        /// <param name="dicProduct"></param>
        private void AppendProductData(Dictionary<string, string> dicProduct)
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;

            this.BeginInvoke((Action)delegate
            {
                // 更新计数器
                UpdateCounterDisplay();
                if (dicProduct.Count < 1)
                    return;

                DataGridViewRow row = new DataGridViewRow();
                row.CreateCells(dataGridViewProductDataShow, dicProduct.Values.ToArray());
                if (dicProduct.ContainsKey("结果"))
                {
                    bool result;
                    string resultValue = dicProduct["结果"];
                    if (bool.TryParse(resultValue, out result) && !result)
                    {
                        row.DefaultCellStyle.ForeColor = Color.Red;
                    }
                }
                dataGridViewProductDataShow.Rows.Insert(0, row);
                if (dataGridViewProductDataShow.Rows.Count > ProductData.ShowCount)
                    dataGridViewProductDataShow.Rows.RemoveAt(dataGridViewProductDataShow.Rows.Count - 1);
                dataGridViewProductDataShow.Refresh();
            });
        }



        /// <summary>
        /// 更新计数器显示
        /// </summary>
        private void UpdateCounterDisplay()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateCounterDisplay));
                return;
            }
            lb_TotalValue.Text = ProductData.TotalCount.ToString();
            lb_PassValue.Text = ProductData.PassCount.ToString();
            lb_FailValue.Text = ProductData.FailCount.ToString();

            if (ProductData.TotalCount > 0)
            {
                double yield = (double)ProductData.PassCount / ProductData.TotalCount * 100;
                lb_YieldValue.Text = yield.ToString("F2") + "%";
            }
            else
            {
                lb_YieldValue.Text = "0.00%";
            }
        }




        private void button_clear_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("是否清空统计数据？".txtTrans(TransType.Trans), "提示".txtTrans(TransType.Trans),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                ProductData.ClearCounters();
                UpdateCounterDisplay();
            }
        }


        private void loadMachineView()
        {
            flowLayoutPanelWorkSpace.Width = tabPage_Stations.Width - 10;
            foreach (StationBase station in StationMgr.AllStations)
            {
                UserControl_StationSpace userControl_StationSpace = new UserControl_StationSpace(station);
                flowLayoutPanelWorkSpace.Controls.Add(userControl_StationSpace);
            }
        }


        private void lb_MSPathValue_Click(object sender, EventArgs e)
        {
            //Process.Start(lb_MSPathValue.Text);
        }
    }
}

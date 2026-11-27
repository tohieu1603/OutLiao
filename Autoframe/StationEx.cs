using AF.Card;
using AF.Common;
using AF.Communicate;
using AF.Data;
using AF.Station;
using Microsoft.VisualBasic.Devices;
using System;
using System.Linq;
using System.Threading;

namespace Autoframe
{
    public class StationEx : StationBase
    {
        private const int nScanTime = 10;//ms
        private static AutoProcess autoProcess = AutoProcess.生产;
        /// <summary>
        /// 自动流程改变
        /// </summary>
        public static event Action StationProcessChanged = null;
        /// <summary>
        /// 是否空跑流程
        /// </summary>
        public bool IsDryRun { get { return autoProcess == AutoProcess.空跑; } }

        /// <summary>
        /// 自动流程
        /// </summary>
        public static AutoProcess Process
        {
            get { return autoProcess; }
            set
            {
                autoProcess = value;
                if (StationProcessChanged != null)
                    StationProcessChanged();
            }
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="strName"></param>
        public StationEx(string strName) : base(strName)
        {

        }

        /// <summary>
        /// 响应流程步改变
        /// </summary>
        /// <param name="strStep"></param>
        protected override void OnStepChanged(string strStep)
        {
            base.OnStepChanged($"{StationEx.Process}>{strStep}");
        }

        /// <summary>
        /// 流程步运行
        /// </summary>
        /// <param name="strStep"></param>
        /// <returns></returns>
        protected override string StepRun(string strStep)
        {
            if (CurrentState == StationState.Init)
                return InitRun(strStep);

            int nProcess = (int)Process;
            if (nProcess < 100)
            {
                WorkSpace.ProduceRunStep = strStep.ToString();
                return ProduceRun(strStep);
            }                
            else if (nProcess >= 100 && nProcess < 200)
                return CalibRun(strStep);
            else if (nProcess >= 200 && nProcess < 300)
                return GrrRun(strStep);
            else
                return OtherRun(strStep);
        }

        /// <summary>
        /// 初始化流程运行
        /// </summary>
        /// <param name="strStep"></param>
        /// <returns></returns>
        protected virtual string InitRun(string strStep)
        {
            return null;
        }
        /// <summary>
        /// 生产流程运行
        /// </summary>
        /// <param name="strStep"></param>
        /// <returns></returns>
        protected virtual string ProduceRun(string strStep)
        {
            return null;
        }
        /// <summary>
        /// 标定流程运行
        /// </summary>
        /// <param name="strStep"></param>
        /// <returns></returns>
        protected virtual string CalibRun(string strStep)
        {
            return null;
        }
        /// <summary>
        /// GRR流程运行
        /// </summary>
        /// <param name="strStep"></param>
        /// <returns></returns>
        protected virtual string GrrRun(string strStep)
        {
            return null;
        }
        /// <summary>
        /// 其他流程运行
        /// </summary>
        /// <param name="strStep"></param>
        /// <returns></returns>
        protected virtual string OtherRun(string strStep)
        {
            return null;
        }

        #region 寄存器
        /// <summary>
        /// 等待Bit寄存器有效
        /// </summary>
        /// <param name="regBit">Bit寄存器枚举</param>
        /// <param name="bValue">有效值</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        public void WaitRegBit(RegBit regBit, bool bValue, int nTimeOutS = -1)
        {
            string str1 = $"等待 寄存器[{regBit}] = {bValue}";
            Logger.Process(this.Name, str1, 1);

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitRegTime;

            while (true)
            {
                CheckContinue();
                bool bBit = Register.GetBit((int)regBit);
                if (bBit == bValue)//到位
                    return;

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(Register.ErrReg.超时, regBit.ToString(), $"{"等待".txtTrans(TransType.Mark)} {"寄存器".txtTrans(TransType.Mark)}[{regBit.ToString().txtTrans(TransType.Mark)}] = {bValue} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }

        /// <summary>
        /// 等待任意Bit寄存器值有效
        /// </summary>
        /// <param name="regBit">Bit寄存器枚举数组</param>
        /// <param name="bValue">有效值</param>
        /// <returns>有效的寄存器</returns>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        public RegBit WaitRegBit(RegBit[] regBit, bool bValue, int nTimeOutS = -1)
        {
            string str1 = "";
            for (int i = 0; i < regBit.Length; i++)
            {
                str1 += regBit[i];
                if (i < regBit.Length - 1)
                    str1 += ",";
            }
            Logger.Process(this.Name, $"等待任意 寄存器[{str1}] = {bValue}", 1);

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitRegTime;

            while (true)
            {
                CheckContinue();
                //只要任意一个系统位寄存器满足条件就跳出
                foreach (var index in regBit)
                {
                    if (Register.GetBit((int)index) == bValue)
                    {
                        Logger.Process(this.Name, $"等到寄存器[{index}]={bValue}", 1);
                        return index;
                    }
                }

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(Register.ErrReg.超时, regBit[0].ToString(), $"{"等待任意".txtTrans(TransType.Mark)} {"寄存器".txtTrans(TransType.Mark)}[{str1.txtTrans(TransType.Mark)}] = {bValue} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }

        /// <summary>
        /// 等待所有Bit寄存器值有效
        /// </summary>
        /// <param name="regBit">Bit寄存器枚举数组</param>
        /// <param name="bValue">有效值</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        /// <returns></returns>
        public void WaitRegBitAll(RegBit[] regBit, bool bValue, int nTimeOutS = 0)
        {
            string str1 = "";
            for (int i = 0; i < regBit.Length; i++)
            {
                str1 += regBit[i];
                if (i < regBit.Length - 1)
                    str1 += ",";
            }
            Logger.Process(this.Name, $"等待所有 寄存器[{str1}] = {bValue}", 1);

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitRegTime;

            while (true)
            {
                CheckContinue();

                bool b = true;
                foreach (var item in regBit)
                    b = b && AF.Data.Register.GetBit((int)item) == bValue;
                if (b)
                    return;

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(Register.ErrReg.超时, regBit[0].ToString(), $"{"等待所有".txtTrans(TransType.Mark)} {"寄存器".txtTrans(TransType.Mark)}[{str1.txtTrans(TransType.Mark)}] = {bValue} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }
        #endregion

        #region DI
        /// <summary>
        /// 等待IO输入点有效
        /// </summary>
        /// <param name="enumDI">DI枚举</param>
        /// <param name="bValue">有效值</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        /// <param name="bTimeOutReturn">设置为true 超时返回，跳出循环；设置为false 超时不返回，卡在循环里</param>
        /// <returns>true:未超时  false:超时  </returns>
        public bool WaitDI(DI enumDI, bool bValue, int nTimeOutS = 0, bool bTimeOutReturn = false)
        {
            string str1 = $"等待 DI[{enumDI}] = {bValue}";
            Logger.Process(this.Name, str1, 1);

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitDiTime;

            while (true)
            {
                CheckContinue();
                bool bBit = CardMgr.DI[(int)enumDI].Value;
                if (bBit == bValue)
                    return true;

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(DiHandle.ErrDI.超时, enumDI.ToString(), $"{"等待".txtTrans(TransType.Mark)} DI[{enumDI.ToString().txtTrans(TransType.Mark)}] = {bValue} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                    if (bTimeOutReturn)
                        return false;
                }
            }
        }


        /// <summary>
        /// 等待任意DI有效
        /// </summary>
        /// <param name="enumDI">DI枚举数组</param>
        /// <param name="bValue">有效值</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        /// <returns>有效的DI</returns>
        public DI WaitDI(DI[] enumDI, bool bValue, int nTimeOutS = 0)
        {
            string str1 = "";
            for (int i = 0; i < enumDI.Length; i++)
            {
                str1 += enumDI[i];
                if (i < enumDI.Length - 1)
                    str1 += ",";
            }
            Logger.Process(this.Name, $"等待任意 DI[{str1}] = {bValue}", 1);

            DI? diRtn = null;
            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitDiTime;//待确认

            while (true)
            {
                CheckContinue();
                //只要任意一个DI信号满足条件就跳出
                foreach (DI name in enumDI)
                {
                    if (CardMgr.DI[(int)name].Value == bValue)
                    {
                        diRtn = name;
                        break;
                    }
                }
                if (diRtn != null)
                    return (DI)diRtn;

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(DiHandle.ErrDI.超时, enumDI[0].ToString(), $"{"等待任意".txtTrans(TransType.Mark)} DI[{str1.ToString().txtTrans(TransType.Mark)}] = {bValue} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }


        /// <summary>
        /// 等待所有DI有效
        /// </summary>
        /// <param name="enumDI">DI枚举数组</param>
        /// <param name="bValue">有效值</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        /// <returns></returns>
        public void WaitDiAll(DI[] enumDI, bool bValue, int nTimeOutS = 0)
        {
            string str1 = "";
            for (int i = 0; i < enumDI.Length; i++)
            {
                str1 += enumDI[i];
                if (i < enumDI.Length - 1)
                    str1 += ",";
            }
            Logger.Process(this.Name, $"等待所有 DI[{str1}] = {bValue}", 1);

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitDiTime;

            while (true)
            {
                CheckContinue();
                if (enumDI.Where(n => CardMgr.DI[(int)n].Value == bValue).Count() == enumDI.Count())
                    return;

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(DiHandle.ErrDI.超时, enumDI[0].ToString(), $"{"等待所有".txtTrans(TransType.Mark)} DI[{str1.ToString().txtTrans(TransType.Mark)}] = {bValue} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }

        #endregion

        #region 气缸
        /// <summary>
        /// 气缸伸出
        /// </summary>
        /// <param name="strName">气缸枚举</param>
        /// <param name="wait">是否等待气缸到位信号</param>
        /// <param name="nTimeOutS">等待到位超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        public void CylinderOut(Cylinder cylinder, bool wait = true, int nTimeOutS = 0)
        {
            var cyl = CylinderMgr.GetCyLinder((int)cylinder);
            if (cyl == null)
                throw new Exception("未获取到气缸".txtTrans(TransType.Mark) + $"{cylinder}");

            if (cyl.DI_SafetyCurtain != null)
                WaitDI((DI)cyl.DI_SafetyCurtain.nTotalIndex, true, -1);

            cyl.Out();
            if (wait)
                WaitCylOut(cylinder, nTimeOutS);
        }

        /// <summary>
        /// 气缸缩回
        /// </summary>
        /// <param name="cylinder">气缸枚举</param>
        /// <param name="wait">是否等待气缸到位信号</param>
        /// <param name="nTimeOutS">等待到位超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        public void CylinderBack(Cylinder cylinder, bool wait = true, int nTimeOutS = 0)
        {
            var cyl = CylinderMgr.GetCyLinder((int)cylinder);
            if (cyl == null)
                throw new Exception("未获取到气缸".txtTrans(TransType.Mark) + $"{cylinder}");

            if (cyl.DI_SafetyCurtain != null)
                WaitDI((DI)cyl.DI_SafetyCurtain.nTotalIndex, true, -1);

            cyl.Back();
            if (wait)
                WaitCylBack(cylinder, nTimeOutS);
        }

        /// <summary>
        /// 等待气缸伸出到位
        /// </summary>
        /// <param name="cylinder">气缸枚举</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        public void WaitCylOut(Cylinder cylinder, int nTimeOutS = 0)
        {
            string str1 = $"等待 气缸[{cylinder}] 伸出";
            Logger.Process(this.Name, str1, 1);

            var cyl = CylinderMgr.GetCyLinder((int)cylinder);
            if (cyl == null)
                throw new Exception("未获取到气缸".txtTrans(TransType.Mark) + $"{cylinder}");

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitDiTime;

            while (true)
            {
                CheckContinue();
                if (cyl.State == CylinderState.Out)
                    return;

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(CylinderHandle.ErrCylinder.超时, cylinder.ToString(), $"{"等待".txtTrans(TransType.Mark)} {"气缸".txtTrans(TransType.Mark)}[{cylinder.ToString().txtTrans(TransType.Mark)}] {"伸出".txtTrans(TransType.Mark)} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }

        /// <summary>
        /// 等待气缸缩回到位
        /// </summary>
        /// <param name="cylinder">气缸枚举</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        public void WaitCylBack(Cylinder cylinder, int nTimeOutS = 0)
        {
            string str1 = $"等待 气缸[{cylinder}] 缩回";
            Logger.Process(this.Name, str1, 1);

            var cyl = CylinderMgr.GetCyLinder((int)cylinder);
            if (cyl == null)
                throw new Exception("未获取到气缸".txtTrans(TransType.Mark) + $"{cylinder}");

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitDiTime;

            while (true)
            {
                CheckContinue();
                if (cyl.State == CylinderState.Back)
                    return;

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Notice(CylinderHandle.ErrCylinder.超时, cylinder.ToString(), $"{"等待".txtTrans(TransType.Mark)} {"气缸".txtTrans(TransType.Mark)}[{cylinder.ToString().txtTrans(TransType.Mark)}] {"缩回".txtTrans(TransType.Mark)} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }
        #endregion


        #region 轴
        /// <summary>
        /// 单轴跑点位
        /// </summary>
        /// <param name="enumAxis">轴枚举</param>
        /// <param name="enumPoint">点位枚举</param>
        /// <param name="nSpeedPercent">速度百分比</param>
        /// <param name="dbAcc">加速度：s，设为0 使用配置文档</param>
        /// <param name="dbDec">减速度：s，设为0 使用配置文档</param>
        /// <param name="bPause">是否响应暂停</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public bool AxisSingleTo<T>( T enumPoint, AXIS enumAxis, int nSpeedPercent = 100, double dbAcc = 0, double dbDec = 0,bool bPause = false) where T : Enum
        {
            int nPointIdx = Convert.ToInt32(enumPoint);
            if (!this.dictPoint.ContainsKey(nPointIdx))
                throw new Exception("点位获取错误".txtTrans(TransType.Mark) + $"：{enumPoint}");
            if (nSpeedPercent > 100 || nSpeedPercent < 1)
                throw new Exception("速度百分比超限".txtTrans(TransType.Mark));

            AxisHandle axisHandle = CardMgr.GetAxis((int)enumAxis);
            if (axisHandle == null)
                throw new Exception("未获取到轴".txtTrans(TransType.Mark) + $"：{enumAxis}");
            if (!this.dictPoint[nPointIdx].HasAxis(axisHandle.TotalIndex))
                throw new Exception("点位获取错误".txtTrans(TransType.Mark) + $"：{enumPoint}");
            return axisHandle.AbsMove(this.dictPoint[nPointIdx][axisHandle.Alias], nSpeedPercent, dbAcc, dbDec, bPause);
        }

        /// <summary>
        /// 单轴跑位置
        /// </summary>
        /// <param name="enumAxis">轴枚举</param>
        /// <param name="fPos">目标位置</param>
        /// <param name="nSpeedPercent">速度百分比</param>
        /// <param name="dbAcc">加速度：s，设为0 使用配置文档</param>
        /// <param name="dbDec">减速度：s，设为0 使用配置文档</param>
        /// <param name="bPause">是否响应暂停</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public bool AxisSingleTo( double fPos, AXIS enumAxis, int nSpeedPercent = 100, double dbAcc = 0, double dbDec = 0, bool bPause = false)
        {
            if (nSpeedPercent > 100 || nSpeedPercent < 1)
                throw new Exception("速度百分比超限".txtTrans(TransType.Mark));

            AxisHandle axisHandle = CardMgr.GetAxis((int)enumAxis);
            if (axisHandle == null)
                throw new Exception("未获取到轴".txtTrans(TransType.Mark) + $"：{enumAxis}");
            return axisHandle.AbsMove(fPos, nSpeedPercent, dbAcc, dbDec, bPause);
        }


        /// <summary>
        /// 多轴跑点位
        /// </summary>
        /// <param name="enumAxis">要参与运动的轴 数组，如果为 null 所有轴一起跑</param>
        /// <param name="enumPoint">点位枚举</param>
        /// <param name="nSpeedPercent">速度百分比</param>
        /// <param name="bPause">是否响应暂停</param>
        /// <returns></returns>
        public bool AxisGoto<T>( T enumPoint, AXIS[] enumAxis, int nSpeedPercent = 100, bool bPause = false) where T : Enum
        {
            bool bRtn = true;
            if (enumAxis == null)
            {
                foreach (var item in this.arrayAxis)
                    bRtn = bRtn && AxisSingleTo(enumPoint, (AXIS)item,  nSpeedPercent, 0, 0, bPause);
            }
            else
            {
                foreach (var item in enumAxis)
                    bRtn = bRtn && AxisSingleTo(enumPoint, item,  nSpeedPercent, 0, 0, bPause);
            }
            return bRtn;
        }

        /// <summary>
        /// 多轴跑位置
        /// </summary>
        /// <param name="enumAxis">要参与运动的轴 数组，如果为 null 所有轴一起跑</param>
        /// <param name="fPos">目标位置数组</param>
        /// <param name="nSpeedPercent">速度百分比</param>
        /// <param name="bPause">是否响应暂停</param>
        /// <returns></returns>
        public bool AxisGoto(double[] fPos, AXIS[] enumAxis, int nSpeedPercent = 100, bool bPause = false)
        {
            int n = enumAxis == null ? this.arrayAxis.Length : enumAxis.Length;
            if (n != fPos.Length)
                throw new Exception("点位长度不匹配".txtTrans(TransType.Mark));

            bool bRtn = true;
            int i = 0;
            if (enumAxis == null)
            {
                foreach (var item in this.arrayAxis)
                    bRtn = bRtn && AxisSingleTo(fPos[i++], (AXIS)item,  nSpeedPercent, 0, 0, bPause);
            }
            else
            {
                foreach (var item in enumAxis)
                    bRtn = bRtn && AxisSingleTo(fPos[i++], item,  nSpeedPercent, 0, 0, bPause);
            }
            return bRtn;
        }

       
        /// <summary>
        /// 等轴待运动完成
        /// </summary>
        /// <param name="enumAxis">轴枚举</param>
        /// <param name="nInPosError"> 到位误差[脉冲值]：小于0 使用系统配置，大于0 实际误差值</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        public void WaitAxis(AXIS enumAxis, int nInPosError = -1, int nTimeOutS = 0)
        {
            AxisHandle axisHandle = CardMgr.GetAxis((int)enumAxis);
            if (axisHandle == null)
                throw new Exception("未获取到轴".txtTrans(TransType.Mark) + $"：{enumAxis}");

            if(axisHandle.IsHoming)
                Logger.Process(this.Name, $"等待 轴[{axisHandle.Name}] 回原", 1);
            else
                Logger.Process(this.Name, $"等待 轴[{axisHandle.Name}] 到位", 1);

            if (nInPosError < 0)
                nInPosError = axisHandle.config.nInPosError;

            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitMotionTime;

            while (true)
            {
                CheckContinue();
                if (axisHandle.IsInPos(nInPosError))
                    return;

                //未到位
                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                {
                    EventMgr.Warn(AxisHandle.ErrAxis.到位超时, axisHandle.Name, "到位超时".txtTrans(TransType.Mark));
                    nTimeCount = 0;
                }
            }
        }

        /// <summary>
        /// 等待插补运动完成
        /// </summary>
        /// <param name="nCardIndex">卡号</param>
        /// <param name="nPointTableIndex">插补缓存表序号</param>
        /// <param name="nTimeOutS">超时时间(以秒为单位)，-1:一直等待， 0：使用系统参数设置时间， 其它：特定时间</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public void WaitAxisInterpolation(int nCardIndex, int nPointTableIndex, int nTimeOutS = 0)
        {
            string str1 = "等待插补到位";
            Logger.Process(this.Name, str1, 1);
            int nTimeCount = 0;
            if (nTimeOutS == 0)
                nTimeOutS = Global.g_WaitMotionTime;

            while (true)
            {
                CheckContinue();
                int nRtn = CardMgr.PointTable_IsStop(nCardIndex, nPointTableIndex);
                if (nRtn == -1)//未停止
                {
                    Thread.Sleep(nScanTime);
                    nTimeCount += nScanTime;

                    if (nTimeOutS != -1 && nTimeCount > nTimeOutS * 1000)
                    {
                        EventMgr.Warn($"{str1.txtTrans(TransType.Mark)} {"超时".txtTrans(TransType.Mark)}", Name);
                        nTimeCount = 0;
                    }
                }
                else if (nRtn == 0) //已完成插补运动
                {
                    return;
                }
                else //异常停止
                {
                    string[] strError = { "急停".txtTrans(TransType.Mark), "报警".txtTrans(TransType.Mark), "未励磁".txtTrans(TransType.Mark), "正限位".txtTrans(TransType.Mark), "负限位".txtTrans(TransType.Mark), "停止位置超限".txtTrans(TransType.Mark) };
                    if (nRtn < 7)
                        str1 = "插补运动异常".txtTrans(TransType.Mark) + $"：{strError[nRtn - 1]}";
                    else
                        str1 = "插补运动异常，代码".txtTrans(TransType.Mark) + $"：{nRtn - 10}";
                    if (StationMgr.State != StationState.Emg &&
                        StationMgr.State != StationState.Manual)
                        throw new Exception(str1);
                }
            }
        }
        #endregion


        #region 通讯

        /// <summary>
        /// 等待网络回复以某字符串开头和某字符串结尾的字符串数据
        /// </summary>
        /// <param name="tcplink">TCP对象</param>
        /// <param name="strReceive">接收到的数据</param>
        /// <param name="strStartWith">开头字符串</param>
        /// <param name="strEndWith">结尾字符串</param>
        /// <param name="nTimeOutS">超时时间，单位秒 0:系统时间 -1:一直等待 其他:其他时间</param>
        /// <param name="bTimeOutReturn">设置为true 超时返回，跳出循环；设置为false 超时不返回，卡在循环里</param>
        /// <returns>true:未超时  false:超时</returns>
        public override bool WaitTcp(TcpClient tcplink, out string strReceive, string strStartWith = "", string strEndWith = "", int nTimeOutS = 0, bool bTimeOutReturn = true)
        {
            strReceive = "";

            if (strStartWith.Length > 0 || strEndWith.Length > 0)
                Logger.Process(this.Name, $"等待 TCP[{tcplink.m_strName}] 回复，格式“{strStartWith}...{strEndWith}”", 1);
            else
                Logger.Process(this.Name, $"等待 TCP[{tcplink.m_strName}] 回复", 1);

            string sRead = "", sTemp = "";
            int nTimeCount = 0;
            while (true)
            {
                CheckContinue(false);
                tcplink.ReadLine(out sRead);

                sTemp += sRead;
                if (strStartWith.Length > 0 && strEndWith.Length > 0
                    && sTemp.StartsWith(strStartWith)
                    && sTemp.EndsWith(strEndWith))
                {
                    //等待开头和结尾
                    Logger.Process(this.Name, $"{tcplink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }
                else if (strStartWith.Length == 0 && strEndWith.Length > 0
                    && sTemp.EndsWith(strEndWith))
                {
                    //等待结尾
                    Logger.Process(this.Name, $"{tcplink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }
                else if (strStartWith.Length > 0 && strEndWith.Length == 0
                    && sTemp.StartsWith(strStartWith))
                {
                    //等待开头
                    Logger.Process(this.Name, $"{tcplink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }
                else if (sTemp.Length > 0)
                {
                    Logger.Process(this.Name, $"{tcplink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeCount > Global.g_WaitCommuTime * 1000)
                {
                    if (bTimeOutReturn)
                        return false;
                    EventMgr.Notice(ErrCommunicate.超时, tcplink.m_strName, $"{"等待".txtTrans(TransType.Mark)} TCP[{tcplink.m_strName.txtTrans(TransType.Mark)}] {"回复".txtTrans(TransType.Mark)} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }

        /// <summary>
        /// 等待串口回复以某字符串开头和某字符串结尾的字符串数据
        /// </summary>
        /// <param name="comLink">TCP对象</param>
        /// <param name="strReceive">接收到的数据</param>
        /// <param name="strStartWith">开头字符串</param>
        /// <param name="strEndWith">结尾字符串</param>
        /// <param name="nTimeOutS">超时时间，单位秒 0:系统时间 -1:一直等待 其他:其他时间</param>
        /// <param name="bTimeOutReturn">设置为true 超时返回，跳出循环；设置为false 超时不返回，卡在循环里</param>
        /// <returns>true:未超时  false:超时  </returns>
        public bool WaitCom(ComLink comLink, out string strReceive, string strStartWith = "", string strEndWith = "", int nTimeOutS = 0, bool bTimeOutReturn = false)
        {
            strReceive = "";

            if (strStartWith.Length > 0 || strEndWith.Length > 0)
                Logger.Process(this.Name, $"等待 COM[{comLink.m_strName}] 回复，格式“{strStartWith}...{strEndWith}”", 1);
            else
                Logger.Process(this.Name, $"等待 COM[{comLink.m_strName}] 回复", 1);

            string sRead = "", sTemp = "";
            int nTimeCount = 0;
            while (true)
            {
                CheckContinue(false);
                comLink.ReadLine(out sRead);

                sTemp += sRead;
                if (strStartWith.Length > 0 && strEndWith.Length > 0
                    && sTemp.StartsWith(strStartWith)
                    && sTemp.EndsWith(strEndWith))
                {
                    //等待开头和结尾
                    Logger.Process(this.Name, $"{comLink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }
                else if (strStartWith.Length == 0 && strEndWith.Length > 0
                    && sTemp.EndsWith(strEndWith))
                {
                    //等待结尾
                    Logger.Process(this.Name, $"{comLink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }
                else if (strStartWith.Length > 0 && strEndWith.Length == 0
                    && sTemp.StartsWith(strStartWith))
                {
                    //等待开头
                    Logger.Process(this.Name, $"{comLink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }
                else if (sTemp.Length > 0)
                {
                    Logger.Process(this.Name, $"{comLink.m_strName} <- {sTemp}", 1);
                    strReceive = sTemp;
                    return true;
                }

                Thread.Sleep(nScanTime);
                nTimeCount += nScanTime;
                if (nTimeCount > Global.g_WaitCommuTime * 1000)
                {
                    if (bTimeOutReturn)
                        return false;
                    EventMgr.Notice(ErrCommunicate.超时, comLink.m_strName, $"{"等待".txtTrans(TransType.Mark)} COM[{comLink.m_strName.txtTrans(TransType.Mark)}] {"回复".txtTrans(TransType.Mark)} {"超时".txtTrans(TransType.Mark)}", this.Name);
                    nTimeCount = 0;
                }
            }
        }

        #endregion


        public void WaitMaterial(Material material, string strMsg = null,DI? di = null)
        {
            EventMgr.WaitMaterial(material, true);
            object[] nBindDI = null;
            if (di != null)
                nBindDI = new object[] { di };
            ShowMessage(strMsg, "缺料".txtTrans(TransType.Mark), new string[] { "确认".txtTrans(TransType.Mark) }, nBindDI);
            EventMgr.WaitMaterial(material, false);
        }

        private object m_lock = new object();
        public bool 载台派工(string a)
        {
            lock (m_lock)
            {               
                while (true)
                {
                    Delay(50);
                    if (a == "右")
                    {
                        if (RegBit.左载台工作中.Get() == false)
                        {
                            if (DI.定位右载台组装有料光电.Get() == true||IsDryRun|| (!Parameter.GetBit("Enable_StationLeft")))
                            {
                                return true;                               
                            }
                        }
                        return false;
                    }
                    else
                    {
                        if (RegBit.右载台工作中.Get() == false)
                        {
                            if (DI.定位左载台组装有料光电.Get() == true|| IsDryRun || (!Parameter.GetBit("Enable_StationRight")))
                            {
                                return true;
                            }
                        }
                        return false;
                    }
                }
            }
            
        }
        
        public bool 机械手_搬运模组派工(string a)
        {
            lock (m_lock)
            {
                while (true)
                {
                    Delay(50);
                    if (a == "机械手")
                    {
                        if (RegBit.搬运模组运动中.Get() == false)
                        {
                            Delay(200);
                            if(RegBit.搬运模组运动中.Get() == false)
                            {
                                return true;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        return false;
                    }
                    else
                    {
                        if (RegBit.机械手运动中.Get() == false)
                        {
                            Delay(200);
                            if (RegBit.机械手运动中.Get() == false)
                            {
                                return true;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        return false;
                    }
                }
            }

        }

        public void 烤盘顶升吸真空(bool bl,int a1 = 0)
        {
            if (bl == true)
            {
                if (a1 == 1)
                {
                    DO.烤盘接料顶升1破真空.Set(false);
                    DO.烤盘接料顶升1吸真空.Set(true);
                }
                else if (a1 == 2)
                {
                    DO.烤盘接料顶升2破真空.Set(false);
                    DO.烤盘接料顶升2吸真空.Set(true);
                }
                else if (a1 == 3)
                {
                    DO.烤盘接料顶升3破真空.Set(false);
                    DO.烤盘接料顶升3吸真空.Set(true);
                }
                else
                {
                    DO.烤盘接料顶升1破真空.Set(false);
                    DO.烤盘接料顶升2破真空.Set(false);
                    DO.烤盘接料顶升3破真空.Set(false);
                    DO.烤盘接料顶升1吸真空.Set(true);
                    DO.烤盘接料顶升2吸真空.Set(true);
                    DO.烤盘接料顶升3吸真空.Set(true);
                }
            }
            else
            {
                if (a1 == 1)
                {
                    DO.烤盘接料顶升1吸真空.Set(false);
                    Delay(20);
                    DO.烤盘接料顶升1破真空.Set(true);
                    Delay(100);
                    DO.烤盘接料顶升1破真空.Set(false);
                }
                else if (a1 == 2)
                {
                    DO.烤盘接料顶升2吸真空.Set(false);
                    Delay(20);
                    DO.烤盘接料顶升2破真空.Set(true);
                    Delay(200);
                    DO.烤盘接料顶升2破真空.Set(false);
                }
                else if (a1 == 3)
                {
                    DO.烤盘接料顶升3吸真空.Set(false);
                    Delay(20);
                    DO.烤盘接料顶升3破真空.Set(true);
                    Delay(100);
                    DO.烤盘接料顶升3破真空.Set(false);
                }
                else
                {
                    DO.烤盘接料顶升1吸真空.Set(false);
                    DO.烤盘接料顶升2吸真空.Set(false);
                    DO.烤盘接料顶升3吸真空.Set(false);
                    Delay(20);
                    DO.烤盘接料顶升1破真空.Set(true);
                    DO.烤盘接料顶升2破真空.Set(true);
                    DO.烤盘接料顶升3破真空.Set(true);
                    Delay(100);
                    DO.烤盘接料顶升1破真空.Set(false);
                    DO.烤盘接料顶升2破真空.Set(false);
                    DO.烤盘接料顶升3破真空.Set(false);
                }
            }
        }

        public void 握手(int a)
        {
            if (a == 1)
            {
                烤盘顶升吸真空(true, 1);
                //WaitDI(DI.烤盘接料顶升1吸真空到位, true);
            }
            else if (a == 2)
            {
                烤盘顶升吸真空(true, 2);
                //WaitDI(DI.烤盘接料顶升2吸真空到位, true);
            }
            else
            {
                烤盘顶升吸真空(true, 3);
                //WaitDI(DI.烤盘接料顶升3吸真空到位, true);
            }
        }




    }
}
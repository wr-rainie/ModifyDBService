using SNEC_AutoCutHole_ServiceHandler;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

namespace SNEC_AutoCutHole_Service
{
    public partial class CutHoleService : ServiceBase
    {
        private ServiceHandler _ServiceHandler; 
        public CutHoleService()
        {
            InitializeComponent();
            _ServiceHandler=new ServiceHandler();
        }

        protected override void OnStart(string[] args)
        {
            //服务开始
            _ServiceHandler.ServiceStart();
        }

        protected override void OnStop()
        {
            //服务停止
            _ServiceHandler.ServiceStop();
        }

        protected override void OnPause()
        {
            base.OnPause();
            //服务暂停时
            _ServiceHandler.ServiceStop();
        }

        protected override void OnContinue()
        {
            base.OnContinue();
            //暂停后恢复运行
            _ServiceHandler.ServiceStart();
        }

        protected override void OnShutdown()
        {
            base.OnShutdown();
            //系统关闭
            _ServiceHandler.ServiceStop();
        }
    }
}

using Ingr.SP3D.Common.Middle.Services;
using Ingr.SP3D.PrjMgmt.Services.SMOUtils;
using Ingr.SP3D.ProjectMgmt.Middle;
using ModifyDB.Models;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Xml.Serialization;
using static Ingr.SP3D.Common.Middle.Services.SiteManager;

namespace ModifyDB.ViewModels
{

    internal class MainWindowViewModel : BindableBase
    {
        #region Binding Members
        private bool _ShowModifyDB;
        public bool ShowModifyDB
        {
            get { return _ShowModifyDB; }
            set { SetProperty(ref _ShowModifyDB, value); }
        }

        private string _CurrentStatus;
        public string CurrentStatus
        {
            get { return _CurrentStatus; }
            set { SetProperty(ref _CurrentStatus, value); }
        }

        private ObservableCollection<SiteManager.eDBProviderTypes> _DBProviderTypes = new ObservableCollection<SiteManager.eDBProviderTypes>();
        public ObservableCollection<SiteManager.eDBProviderTypes> DBProviderTypes
        {
            get { return _DBProviderTypes; }
            set { SetProperty(ref _DBProviderTypes, value); }
        }

        private SiteManager.eDBProviderTypes _DBProviderType;
        public SiteManager.eDBProviderTypes DBProviderType
        {
            get { return _DBProviderType; }
            set
            {
                SetProperty(ref _DBProviderType, value);

                try
                {
                    //Get the registered servers or services.
                    SiteDBServers = new ObservableCollection<string>(S3DdbCnvUtility.GetRegisteredServersOrServices(_DBProviderType));
                    if (!(SiteDBServers.Count > 0))
                    {
                        UpdateControlsData();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                }
            }
        }

        private ObservableCollection<string> _SiteDBServers = new ObservableCollection<string>();
        public ObservableCollection<string> SiteDBServers
        {
            get { return _SiteDBServers; }
            set { SetProperty(ref _SiteDBServers, value); }
        }

        private string _SiteDBServer = string.Empty;
        public string SiteDBServer
        {
            get { return _SiteDBServer; }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    UpdateControlsData();
                    return;
                }
                SetProperty(ref _SiteDBServer, value);


                try
                {
                    //Get the site databases on the server.
                    SiteDBNames = GetSiteDatabaseNames(_SiteDBServer);
                    if (!(SiteDBNames.Count > 0))
                    {
                        UpdateControlsData();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                }
            }
        }

        private ObservableCollection<string> _SiteDBNames = new ObservableCollection<string>();
        public ObservableCollection<string> SiteDBNames
        {
            get { return _SiteDBNames; }
            set { SetProperty(ref _SiteDBNames, value); }
        }

        private string _SiteDBName = string.Empty;
        public string SiteDBName
        {
            get { return _SiteDBName; }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    UpdateControlsData();
                    return;
                }

                try
                {
                    SetProperty(ref _SiteDBName, value);

                    if (string.IsNullOrEmpty(_SiteDBName))
                    {
                        return;
                    }
                    //var mysite = MiddleServiceProvider.SiteMgr.Sites.FirstOrDefault(t => t.Name == _SiteDBName);

                    //if (mysite != null)
                    //{
                    //    if (mysite.Plants.Count > 0)
                    //    {
                    //        CatalogDBNames = new ObservableCollection<Catalog>(mysite.Plants.Select(plant => plant.PlantCatalog).Distinct().ToList());
                    //    }
                    //}

                    // Check whether connect site has previously been called.If it is called cleanup the active site otherwise connect site will return previous site only.
                    Site activeSite = MiddleServiceProvider.SiteMgr.ActiveSite;
                    if (activeSite != null)
                    {
                        MiddleServiceProvider.Cleanup();
                    }

                    //Connect to new site.
                    activeSite = MiddleServiceProvider.SiteMgr.ConnectSite(_SiteDBServer, _SiteDBName, DBProviderType, $"{_SiteDBName}_SCHEMA");
                    if (activeSite != null)
                    {
                        if (activeSite.Plants.Count > 0)
                        {
                            CatalogDBNames = new ObservableCollection<Catalog>(activeSite.Plants.Select(plant => plant.PlantCatalog).Distinct().ToList());
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                }
            }
        }

        private ObservableCollection<Catalog> _CatalogDBNames = new ObservableCollection<Catalog>();
        public ObservableCollection<Catalog> CatalogDBNames
        {
            get { return _CatalogDBNames; }
            set { SetProperty(ref _CatalogDBNames, value); }
        }

        private Catalog _CatalogDBName;
        public Catalog CatalogDBName
        {
            get { return _CatalogDBName; }
            set
            {

                if (value == null)
                {
                    UpdateControlsData();
                    return;
                }

                try
                {
                    SetProperty(ref _CatalogDBName, value);

                    if (_CatalogDBName == null)
                    {
                        return;
                    }

                    Site activeSite = MiddleServiceProvider.SiteMgr.ActiveSite;
                    if (activeSite != null)
                    {
                        activeSite.OpenPlant(_CatalogDBName.ParentPlant);
                        if (activeSite.Plants.Count > 0)
                        {
                            ModelDBNames = new ObservableCollection<Model>(activeSite.Plants.Select(plant => plant.PlantModel).Where(t => t.SchemaName == $"{_CatalogDBName.Name}_SCHEMA").Distinct().ToList());
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                }
            }
        }

        private ObservableCollection<Model> _ModelDBNames = new ObservableCollection<Model>();
        public ObservableCollection<Model> ModelDBNames
        {
            get { return _ModelDBNames; }
            set { SetProperty(ref _ModelDBNames, value); }
        }

        private Model _ModelDBName;
        public Model ModelDBName
        {
            get { return _ModelDBName; }
            set
            {
                if (value == null)
                {
                    UpdateControlsData();
                    return;
                }

                try
                {
                    SetProperty(ref _ModelDBName, value);

                    if (_CatalogDBName == null)
                    {
                        return;
                    }

                    _ModelDBName.PermissionGroups.Select(x => x.Name);

                    PermissionGroups = new ObservableCollection<string>(_ModelDBName.PermissionGroups.Select(x => x.Name).Distinct().ToList());
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                }
            }
        }

        private ObservableCollection<string> _PermissionGroups = new ObservableCollection<string>();
        public ObservableCollection<string> PermissionGroups
        {
            get { return _PermissionGroups; }
            set { SetProperty(ref _PermissionGroups, value); }
        }

        private string _MyPermissionGroup;
        public string MyPermissionGroup
        {
            get { return _MyPermissionGroup; }
            set { SetProperty(ref _MyPermissionGroup, value); }
        }

        #endregion
        #region Binding Commands
        public DelegateCommand OKCommand { get; set; }
        public DelegateCommand CmdStartSvc { get; set; }
        public DelegateCommand CmdStopSvc { get; set; }
        public DelegateCommand CmdOpenLog { get; set; }
        #endregion

        private IEventAggregator _ea;
        private string m_FilePath;
        private Config m_Config;
        private const string m_SvcName = "CutHoleService";
        private System.Timers.Timer oTimer; //定时器监控服务运行状态
        public MainWindowViewModel(IEventAggregator ea)
        {
            try
            {
                _ea = ea;

                OKCommand = new DelegateCommand(OnOKCommand);
                CmdStartSvc = new DelegateCommand(OnCmdStartSvc);
                CmdStopSvc = new DelegateCommand(OnCmdStopSvc);
                CmdOpenLog= new DelegateCommand(OnCmdOpenLog);

                IEnumerable<SiteManager.eDBProviderTypes> dbProviderTypes = Enum.GetValues(typeof(SiteManager.eDBProviderTypes)).Cast<SiteManager.eDBProviderTypes>();
                DBProviderTypes = new ObservableCollection<SiteManager.eDBProviderTypes>(dbProviderTypes);

                DBProviderType = eDBProviderTypes.MSSQL;

                //读取配置文件
                var dllPath = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                var filePath = dllPath.Last() == '\\' ? dllPath : dllPath + "\\";
                m_FilePath = Path.Combine(filePath, @"ModifyDatabase.xml");

                m_Config = DeserializeFromXml<Config>(m_FilePath);

                if (string.IsNullOrEmpty(m_Config.DBType.Value) == false)
                {
                    DBProviderType = (eDBProviderTypes)Enum.Parse(typeof(eDBProviderTypes), m_Config.DBType.Value);
                }

                if (string.IsNullOrEmpty(m_Config.DBServerName.Value) == false)
                {
                    SiteDBServer = m_Config.DBServerName.Value;
                }

                if (string.IsNullOrEmpty(m_Config.SiteDBName.Value) == false)
                {
                    SiteDBName = m_Config.SiteDBName.Value;
                }

                if (string.IsNullOrEmpty(m_Config.CatalogDBName.Value) == false)
                {
                    CatalogDBName = CatalogDBNames.FirstOrDefault(t => t.Name == m_Config.CatalogDBName.Value);
                }

                if (string.IsNullOrEmpty(m_Config.ModelDBName.Value) == false)
                {
                    ModelDBName = ModelDBNames.FirstOrDefault(t => t.Name == m_Config.ModelDBName.Value);
                }

                if (string.IsNullOrEmpty(m_Config.PGName.Value) == false)
                {
                    MyPermissionGroup = PermissionGroups.FirstOrDefault(t => t == m_Config.PGName.Value);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"出现错误:{ex.Message}", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
            }

            ShowModifyDB = (ModelDBName == null);

            UpdateStatus();

            oTimer = new System.Timers.Timer();
            oTimer.Interval = 5 * 1000; //设置计时器时间间隔
            oTimer.Elapsed += new System.Timers.ElapsedEventHandler(TimerEvent); //定时器事件
            oTimer.Enabled = true; //启动定时器
        }

        private void OnCmdOpenLog()
        {
            try
            {
                var dllPath = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                var filePath = dllPath.Last() == '\\' ? dllPath : dllPath + "\\";
                filePath = Path.Combine(filePath, @"Logs\");
                Process.Start( filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开日志文件夹失败。{ex.Message}", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
            }
        }

        private void TimerEvent(object sender, ElapsedEventArgs e)
        {
            UpdateStatus();
        }

        private void OnCmdStartSvc()
        {
            StartSvc();
        }

        private void OnCmdStopSvc()
        {
            StopSvc();
        }

        private bool StartSvc(bool showDialog = true)
        {
            //启动服务
            bool isbn = false;
            try
            {
                var star_service = new ServiceController(m_SvcName);
                if (star_service.Status != ServiceControllerStatus.Running &&
                star_service.Status != ServiceControllerStatus.StartPending)
                {
                    star_service.Start();

                    for (int i = 0; i < 20; i++)
                    {
                        star_service.Refresh();
                        System.Threading.Thread.Sleep(1000);
                        if (star_service.Status == ServiceControllerStatus.Running)
                        {
                            isbn = true;
                            break;
                        }
                        if (i == 19)
                        {
                            isbn = false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
            }

            UpdateStatus();

            if (IsServiceStarted())
            {
                if (showDialog) MessageBox.Show($"服务已启动", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return true;
            }
            else
            {
                if (showDialog) MessageBox.Show($"服务未启动", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return false;
            }
        }

        private bool StopSvc(bool showDialog = true)
        {
            //停止服务
            try
            {
                var star_service = new ServiceController(m_SvcName);
                if (star_service.Status == ServiceControllerStatus.Running)
                {
                    star_service.Stop();
                }
                for (int i = 0; i < 60; i++)
                {
                    star_service.Refresh();
                    System.Threading.Thread.Sleep(1000);
                    if (star_service.Status != ServiceControllerStatus.Running)
                    {
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
            }

            UpdateStatus();

            if (IsServiceStarted())
            {
                if (showDialog) MessageBox.Show($"服务未停止", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return false;
            }
            else
            {
                if (showDialog) MessageBox.Show($"服务已停止", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return true;
            }
        }

        private void UpdateStatus()
        {
            //CurrentStatus
            if (IsServiceStarted())
            {
                CurrentStatus = "服务已启动";
            }
            else
            {
                CurrentStatus = "服务已停止";
            }
        }

        private bool IsServiceStarted()
        {
            try
            {
                var star_service = new ServiceController(m_SvcName);
                return (star_service.Status == ServiceControllerStatus.Running);
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal T DeserializeFromXml<T>(string filePath)
        {
            try
            {
                using (StreamReader sm = new StreamReader(filePath))
                {
                    XmlSerializer xs = new XmlSerializer(typeof(T));
                    T ret = (T)xs.Deserialize(sm);
                    sm.Close();
                    return ret;
                }
            }
            catch (Exception ex)
            {
                return default(T);
            }
        }
        /// <summary>
        /// XML序列化某一类型到指定的文件
        /// </summary>
        /// <param name="filePath"></param>
        /// <param name="obj"></param>
        /// <param name="type"></param>
        public void SerializeToXml<T>(string filePath, T obj)
        {
            try
            {
                using (System.IO.StreamWriter writer = new System.IO.StreamWriter(filePath))
                {
                    System.Xml.Serialization.XmlSerializer xs = new System.Xml.Serialization.XmlSerializer(typeof(T));
                    xs.Serialize(writer, obj);
                }
            }
            catch (Exception ex)
            {
            }
        }
        private void UpdateControlsData()
        {
            if (DBProviderTypes.Count == 0)
            {
                SiteDBServers.Clear();
                SiteDBNames.Clear();
                CatalogDBNames.Clear();
                ModelDBNames.Clear();
                PermissionGroups.Clear();
            }
            else if (SiteDBServers.Count == 0 || SiteDBServer == null)
            {
                SiteDBNames.Clear();
                CatalogDBNames.Clear();
                ModelDBNames.Clear();
                PermissionGroups.Clear();
            }
            else if (SiteDBNames.Count == 0 || SiteDBName == null)
            {
                CatalogDBNames.Clear();
                ModelDBNames.Clear();
                PermissionGroups.Clear();
            }
            else if (CatalogDBNames.Count == 0 || CatalogDBName == null)
            {
                ModelDBNames.Clear();
                PermissionGroups.Clear();
            }
            else if (ModelDBNames.Count == 0 || ModelDBName == null)
            {
                PermissionGroups.Clear();
            }
        }

        private void OnOKCommand()
        {
            if (string.IsNullOrEmpty(SiteDBServer))
            {
                MessageBox.Show("未选择", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return;
            }

            if (string.IsNullOrEmpty(SiteDBName))
            {
                MessageBox.Show("未选择", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return;
            }

            if (CatalogDBName == null)
            {
                MessageBox.Show("未选择", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return;
            }

            if (ModelDBName == null)
            {
                MessageBox.Show("未选择", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return;
            }

            if (string.IsNullOrEmpty(MyPermissionGroup))
            {
                MessageBox.Show("未选择", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                return;
            }

            try
            {
                bool bChanged = (m_Config.ModelDBName.Value != ModelDBName.Name);
                if (bChanged == false)
                {
                    bChanged = (m_Config.PGName.Value != MyPermissionGroup);
                }
                //保存到配置文件
                m_Config.DBType.Value = DBProviderType.ToString();
                m_Config.DBServerName.Value = SiteDBServer;
                m_Config.SiteDBName.Value = SiteDBName;
                m_Config.CatalogDBName.Value = CatalogDBName.Name;
                m_Config.ModelDBName.Value = ModelDBName.Name;
                m_Config.PGName.Value = MyPermissionGroup;

                SerializeToXml<Config>(m_FilePath, m_Config);

                if (bChanged)
                {
                    //如果更改，检查服务是否在运行。如果在运行，需要先停止
                    bool bSvcStarted = IsServiceStarted();
                    if (bSvcStarted)
                    {
                        StopSvc(false);
                        bool result = StartSvc(false);
                        if (result == false)
                        {
                            MessageBox.Show($"配置完成。自动重启服务失败", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                            return;
                        }
                    }
                }

                MessageBox.Show($"完成", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"出现错误。{ex.Message}", "", MessageBoxButton.OK, MessageBoxImage.Exclamation);
            }
        }

        private ObservableCollection<string> GetSiteDatabaseNames(string siteDatabaseServer)
        {
            SP3DSMOUtils sp3dSMOUtils = new SP3DSMOUtils();
            ObservableCollection<string> siteDBNames = new ObservableCollection<string>();
            try
            {
                if (string.IsNullOrEmpty(siteDatabaseServer))
                {
                    throw new ArgumentException("siteDataBaseServer");
                }

                //Get the all the databases on server.
                string[] databases = sp3dSMOUtils.GetDatabases(siteDatabaseServer);
                foreach (string db in databases)
                {
                    //Check whether the database is Site or not.
                    if (sp3dSMOUtils.IsSiteDatabase(siteDatabaseServer, db))
                    {
                        siteDBNames.Add(db);
                    }
                }


            }
            catch (Exception ex)
            {
            }
            finally
            {
                sp3dSMOUtils = null;
            }

            return siteDBNames;
        }
    }
}

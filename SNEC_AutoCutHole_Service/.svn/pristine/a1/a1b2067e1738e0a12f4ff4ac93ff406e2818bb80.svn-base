using Ingr.SP3D.Common.Middle;
using Ingr.SP3D.Common.Middle.Services;
using Ingr.SP3D.HoleManagement.Middle;
using Ingr.SP3D.ReferenceData.Middle;
using Ingr.SP3D.ReferenceData.Middle.Services;
using Ingr.SP3D.Route.Middle;
using Ingr.SP3D.Structure.Middle;
using Ingr.SP3D.Systems.Middle;
using log4net.Config;
using SNEC_AutoCutHole_ServiceHandler.Models;
using SNEC_AutoCutHole_ServiceHandler.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using static Ingr.SP3D.Common.Middle.Services.SiteManager;

namespace SNEC_AutoCutHole_ServiceHandler
{
    public class ServiceHandler
    {
        private static readonly log4net.ILog logger = log4net.LogManager.GetLogger("rollingAppender");
        private DBService _DBService;

        public ServiceHandler()
        {
            try
            {
                _DBService = new DBService();
                //初始化log4net对象
                //配置文件
                var logCfg = new FileInfo(AppDomain.CurrentDomain.BaseDirectory + "/log4net.config");
                //加载配置
                XmlConfigurator.ConfigureAndWatch(logCfg);
            }
            catch (Exception ex)
            {
                try
                {
                    logger.Error("启动服务出现错误", ex);
                }
                catch (Exception)
                {
                }
            }


        }

        private CancellationTokenSource _cancellationTokenSource;
        private Thread othread;
        private Config m_Config;
        public void ServiceStart()
        {
            AppDomain.CurrentDomain.AssemblyResolve -= new ResolveEventHandler(MyResolveEventHandler);
            AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(MyResolveEventHandler);
            logger.Info("**************************服务启动**************************");

            //连接到当前配置的模型数据库
            CheckConfigFile(out var errmsg);

            if (string.IsNullOrEmpty(errmsg) == false)
            {
                logger.Warn(errmsg);
                logger.Info("**************************停止开孔**************************");
                return;
            }

            //启动新线程实现业务逻辑
            try
            {
                if (othread != null)
                {
                    try
                    {
                        _cancellationTokenSource.Cancel();
                        othread.Join();
                    }
                    catch (Exception)
                    {
                    }
                }

                _cancellationTokenSource = new CancellationTokenSource();
                othread = new Thread(() => AutoCutHole(_cancellationTokenSource.Token)) ;
                othread.IsBackground = true;
                othread.SetApartmentState(ApartmentState.STA);
                othread.Start();
            }
            catch (Exception ex)
            {
                logger.Error("启动服务出现错误", ex);
                logger.Info("**************************服务停止**************************");
                return;
            }
        }

        private void AutoCutHole(CancellationToken cancellationToken)
        {
            try
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                //连接到site
                Site activeSite = null;

                try
                {
                    activeSite = MiddleServiceProvider.SiteMgr.ActiveSite;
                    if (activeSite != null)
                    {
                        MiddleServiceProvider.Cleanup();
                    }

                    //Connect to new site.
                    activeSite = MiddleServiceProvider.SiteMgr.ConnectSite(m_Config.DBServerName.Value, m_Config.SiteDBName.Value, (eDBProviderTypes)Enum.Parse(typeof(eDBProviderTypes), m_Config.DBType.Value), $"{m_Config.SiteDBName.Value}_SCHEMA");
                }
                catch (Exception ex)
                {
                    logger.Error("连接Site数据库出错。", ex);
                }

                if (activeSite == null)
                {
                    logger.Error("连接Site数据库失败");
                    logger.Info("停止开孔");
                    return;
                }

                //Open plant
                try
                {
                    var plant = activeSite.Plants.FirstOrDefault(t => t.PlantCatalog.Name == m_Config.CatalogDBName.Value);
                    activeSite.OpenPlant(plant);
                }
                catch (Exception ex)
                {
                    logger.Error("打开Plant出错。", ex);
                    logger.Info("停止开孔");
                    return;
                }

                try
                {
                    var model = activeSite.ActivePlant.PlantModel;
                    if (model.ActivePermissionGroup == null || model.ActivePermissionGroup.Name != m_Config.PGName.Value)
                    {
                        var myPG = model.PermissionGroups.First(t => t.Name == m_Config.PGName.Value);
                        model.ActivePermissionGroup = myPG;
                        MiddleServiceProvider.TransactionMgr.Commit("ChangePG");
                    }
                }
                catch (Exception ex)
                {
                    logger.Error("设置权限组出错。", ex);
                    logger.Info("停止开孔");
                    return;
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                //从sharedcontent获取配置的clearance rule name
                var filename = GetConfigFileName();

                if (File.Exists(filename) == false)
                {
                    logger.Error($"未找到配置文件：{filename}");
                    logger.Info("停止开孔");
                    return;
                }

                //得到默认配置的rule
                string pipedefaultRule = "";
                string ductdefaultRule = "";
                string cabledefaultRule = "";
                RuleDefinition pipeclearanceRule;
                RuleDefinition ductclearanceRule;
                RuleDefinition cableclearanceRule;
                try
                {
                    var xmldoc = new XmlDocument();
                    xmldoc.Load(filename);
                    XmlNodeList xmlNodeList = xmldoc.SelectNodes(@"Rules/PipeRules/RuleName");
                    if (xmlNodeList != null)
                    {
                        if (xmlNodeList.Count > 0)
                        {
                            pipedefaultRule = xmlNodeList[0].Attributes["Name"].Value;
                        }

                        if (string.IsNullOrEmpty(pipedefaultRule) == false)
                        {
                            pipeclearanceRule = GetRule(pipedefaultRule);
                            if (pipeclearanceRule == null)
                            {
                                logger.Error($"数据库中不存在ClearanceRule:{pipedefaultRule}。请检查配置文件{filename}");
                                logger.Info("停止开孔");
                                return;
                            }
                        }
                    }

                    xmlNodeList = xmldoc.SelectNodes(@"Rules/DuctRules/RuleName");
                    if (xmlNodeList != null)
                    {
                        if (xmlNodeList.Count > 0)
                        {
                            ductdefaultRule = xmlNodeList[0].Attributes["Name"].Value;
                        }

                        if (string.IsNullOrEmpty(ductdefaultRule) == false)
                        {
                            ductclearanceRule = GetRule(ductdefaultRule);
                            if (ductclearanceRule == null)
                            {
                                logger.Error($"数据库中不存在ClearanceRule:{ductdefaultRule}。请检查配置文件{filename}");
                                logger.Info("停止开孔");
                                return;
                            }
                        }
                    }

                    xmlNodeList = xmldoc.SelectNodes(@"Rules/CableRules/RuleName");
                    if (xmlNodeList != null)
                    {
                        if (xmlNodeList.Count > 0)
                        {
                            cabledefaultRule = xmlNodeList[0].Attributes["Name"].Value;
                        }

                        if (string.IsNullOrEmpty(cabledefaultRule) == false)
                        {
                            cableclearanceRule = GetRule(cabledefaultRule);
                            if (cableclearanceRule == null)
                            {
                                logger.Error($"数据库中不存在ClearanceRule:{cabledefaultRule}。请检查配置文件{filename}");
                                logger.Info("停止开孔");
                                return;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.Error($"读取配置文件：{filename} 失败：{ex.Message}");
                    logger.Info("停止开孔");
                    return;
                }

                if (string.IsNullOrEmpty(pipedefaultRule))
                {
                    logger.Error($"配置文件：{filename}中未得到默认PipeClearanceRuleName。请检查配置文件是否未配置RuleName");
                    logger.Info("停止开孔");
                    return;
                }

                if (string.IsNullOrEmpty(ductdefaultRule))
                {
                    logger.Error($"配置文件：{filename}中未得到默认DuctClearanceRuleName。请检查配置文件是否未配置RuleName");
                    logger.Info("停止开孔");
                    return;
                }

                if (string.IsNullOrEmpty(cabledefaultRule))
                {
                    logger.Error($"配置文件：{filename}中未得到默认CableClearanceRuleName。请检查配置文件是否未配置RuleName");
                    logger.Info("停止开孔");
                    return;
                }

                logger.Info("-------------------开始遍历。查找所有Slab/Wall-------------------");
                do
                {
                    //循环查找模型
                    if (cancellationToken.IsCancellationRequested)
                    {
                        logger.Info("***进程停止***");
                        return;
                    }

                    //查询数据库，得到所有slab
                    pipeclearanceRule = GetRule(pipedefaultRule);
                    ductclearanceRule = GetRule(ductdefaultRule);
                    cableclearanceRule = GetRule(cabledefaultRule);
                    var plateOids = _DBService.FindAllSlab();
                    foreach (var plateOid in plateOids)
                    {
                        ProceedPenetrated(plateOid, pipeclearanceRule,ductclearanceRule, cableclearanceRule);
                        if (cancellationToken.IsCancellationRequested)
                        {
                            return;
                        }
                    }
                    plateOids = _DBService.FindAllWall();
                    foreach (var plateOid in plateOids)
                    {
                        ProceedPenetrated(plateOid, pipeclearanceRule, ductclearanceRule, cableclearanceRule);
                        if (cancellationToken.IsCancellationRequested)
                        {
                            return;
                        }
                    }
                    //logger.Info("-------------------结束遍历-------------------");

                } while (!cancellationToken.IsCancellationRequested);
            }
            catch (Exception ex)
            {
                logger.Error("运行服务出现错误", ex);
                logger.Info("服务停止");
                return;
            }
        }

        public string GetConfigFileName()
        {
            try
            {
                string symbolShare = GetSymbolShare();
                if (symbolShare.EndsWith("\\") == false)
                {
                    symbolShare = symbolShare + "\\";
                }

                symbolShare = symbolShare + "Xml\\HoleManagement\\ConfigHMClearanceRule.xml";
                return symbolShare;
            }
            catch (Exception ex)
            {
                return "";
            }
        }
        internal string GetSymbolShare()
        {
            var catalog = MiddleServiceProvider.SiteMgr.ActiveSite.ActivePlant.PlantCatalog;
            var path = catalog.SymbolShare;
            if (path.EndsWith("\\") == false)
            {
                path = path + "\\";
            }

            catalog = null;
            return path;
        }

        private void ProceedPenetrated(string plateOid, RuleDefinition pipeclearanceRule, RuleDefinition ductclearanceRule, RuleDefinition cableclearanceRule)
        {
            string penetratedName = "";
            try
            {
                var plateBo = GetBusinessObjectFromObjectID(plateOid);
                if (plateBo == null)
                {
                    return;
                }

                penetratedName = plateBo.ToString();

                //得到所有run
                //得到穿过的板
                var featureBos = GetPenetratingsByPenetrated(plateBo);
                if (featureBos.Count == 0)
                {
                    return;
                }

                foreach (var featBo in featureBos)
                {
                    //检查是否已经创建过孔了
                    GetPlacedHole(featBo, plateBo, out var holeTraceBo, out var holeFeatureBo);

                    if (holeTraceBo == null)
                    {
                        try
                        {
                            var pipelinebo = GetPipelineFromFeature(featBo);

                            if (pipelinebo == null)
                            {
                                continue;
                            }

                            Collection<BusinessObject> penetratingObjects = new Collection<BusinessObject>() { featBo };

                            if (((RouteFeature)featBo).SystemParent is PipeRun)
                            {
                                holeTraceBo = new HoleTrace(pipelinebo, plateBo, penetratingObjects, pipeclearanceRule, "RootHole");
                            }
                            else if (((RouteFeature)featBo).SystemParent is DuctRun)
                            {
                                holeTraceBo = new HoleTrace(pipelinebo, plateBo, penetratingObjects, ductclearanceRule, "RootHole");
                            }
                            else
                            {
                                holeTraceBo = new HoleTrace(pipelinebo, plateBo, penetratingObjects, cableclearanceRule, "RootHole");
                            }

                            MiddleServiceProvider.TransactionMgr.Commit("PlaceTempHoleTrace");

                            var holeFeature = new HoleFeature((HoleTrace)holeTraceBo);
                            MiddleServiceProvider.TransactionMgr.Commit("PlaceHoleFeature");
                            logger.Info($"创建开孔成功。 Feature:{featBo.ObjectID}。板：{plateBo.ObjectID}");
                        }
                        catch (Exception ex)
                        {
                            logger.Error($"创建开孔失败。{ex.Message}。 Feature:{featBo.ObjectID}。板：{plateBo.ObjectID}", ex);
                        }
                    }
                    else if (holeFeatureBo == null)
                    {
                        try
                        {
                            var holeFeature = new HoleFeature((HoleTrace)holeTraceBo);
                            MiddleServiceProvider.TransactionMgr.Commit("PlaceHoleFeature");
                            logger.Info($"Holetrace已存在。创建HoleFeature成功。 Feature:{featBo.ObjectID}。板：{plateBo.ObjectID}");
                        }
                        catch (Exception ex)
                        {
                            logger.Error($"Holetrace已存在。创建HoleFeature失败。{ex.Message}。 Feature:{featBo.ObjectID}。板：{plateBo.ObjectID}", ex);
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                logger.Error($"处理penetrated {penetratedName}时出错。 oid:{plateOid}", ex);
                logger.Info("继续开孔");
            }
        }

        private ISystem GetPipelineFromFeature(BusinessObject featBo)
        {
            try
            {
                var systemchild = featBo as ISystemChild;
                var runbo = systemchild.SystemParent;
                systemchild = runbo as ISystemChild;
                return systemchild.SystemParent;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private List<BusinessObject> GetPenetratingsByPenetrated(BusinessObject plateBo)
        {
            var returnList = new List<BusinessObject>();

            IRange range = plateBo as IRange;
            var oids = _DBService.FindObjByRange(range.Range.Low, range.Range.High, "JRtePathFeature");//"JRtePartSelectionBasis");

            //校验是否相交
            //是否已经创建过孔？
            foreach (var myoid in oids)
            {
                var bo = GetBusinessObjectFromObjectID(myoid);
                bool isValid = CheckIsPenetrating(bo, plateBo);
                if (isValid)
                {
                    returnList.Add(bo);
                }
            }

            return returnList;
        }

        internal RuleDefinition GetRule(string ruleName)
        {
            CatalogBaseHelper baseHelper = new CatalogBaseHelper();
            return baseHelper.GetRuleDefinition(ruleName)[0];
        }

        private void GetPlacedHole(BusinessObject featureBo, BusinessObject penetratedBO, out BusinessObject holetrace, out BusinessObject holefeature)
        {
            holetrace = null;
            holefeature = null;

            bool bFound = false;

            //从feature relation找holetraceAE
            var rel = featureBo.GetRelationship("HoleOutfitting", "HoleOutfitting_Hole");
            if (rel != null && rel.TargetObjects != null)
            {
                foreach (var holetraceAE in rel.TargetObjects)
                {
                    var rel2 = holetraceAE.GetRelationship("HoleStructurePart", "HoleStructurePart_Part");
                    if (rel2 != null && rel2.TargetObjects != null)
                    {
                        foreach (var platebo in rel2.TargetObjects)
                        {
                            if (platebo == penetratedBO)
                            {
                                //得到
                                bFound = true;
                                holetrace = holetraceAE as HoleTrace;
                                holefeature = ((HoleTrace)holetrace).HoleFeature;
                                break;
                            }
                        }
                    }

                    if (bFound)
                    {
                        break;
                    }
                }
            }
        }

        private List<BusinessObject> GetPenetratedByPenetratings(BusinessObject featureBo)
        {
            var returnList = new List<BusinessObject>();

            IRange range = featureBo as IRange;
            var oids = _DBService.FindObjByRange(range.Range.Low, range.Range.High, "SPSSlabEntity");
            var oids2 = _DBService.FindObjByRange(range.Range.Low, range.Range.High, "STRUCTSPSWallPartV");
            oids.AddRange(oids2);

            //校验是否相交
            //是否已经创建过孔？
            foreach (var myoid in oids)
            {
                var bo = GetBusinessObjectFromObjectID(myoid);
                bool isValid = CheckIsPenetrating(featureBo, bo);
                if (isValid)
                {
                    returnList.Add(bo);
                }
            }

            return returnList;
        }

        private bool CheckIsPenetrating(BusinessObject featBo, BusinessObject plateBo)
        {
            bool bValid = false;

            if (featBo == null || plateBo == null)
            {
                return bValid;
            }

            RouteFeature featureBo = featBo as RouteFeature;

            if (featureBo == null)
            {
                return bValid;
            }

            if (featureBo.StartLocation.DistanceToPoint(featureBo.EndLocation) < 0.001)
            {
                return bValid;
            }

            TopologyPort facePort;
            if (plateBo is Slab)
            {
                facePort = ((Slab)plateBo).GetPorts(TopologyGeometryType.Face, GeometryStage.Current).FirstOrDefault(t => (int)t.ContextId == 138);
            }
            else //if (plateBo is WallPart)
            {
                facePort = ((WallPart)plateBo).GetPorts(TopologyGeometryType.Face, GeometryStage.Current).FirstOrDefault(t => (int)t.OperatorId == 257);
            }

            if (facePort != null)
            {
                var vector1 = (facePort.ProjectPoint(featureBo.StartLocation)).Subtract(featureBo.StartLocation);
                var vector2 = (facePort.ProjectPoint(featureBo.EndLocation)).Subtract(featureBo.EndLocation);

                if (vector1.Dot(vector2) < 0)
                {
                    bValid = true;
                }
            }

            if (bValid)
            {
                //如果hole trace不存在，则放一个holetrace试验一下能不能放
                GetPlacedHole(featBo, plateBo, out var holetraceBo, out var holefeatureBo);
                if (holetraceBo == null)
                {
                    try
                    {
                        var holeTrace = new HoleTrace(MiddleServiceProvider.SiteMgr.ActiveSite.ActivePlant.PlantModel.RootSystem, plateBo, new Collection<BusinessObject>() { featBo }, GetRule("AccomBestFit"), "RootHole");
                    }
                    catch (Exception)
                    {
                        bValid = false;
                    }
                    finally
                    {
                        MiddleServiceProvider.TransactionMgr.Abort();
                    }
                }
            }

            return bValid;
        }

        public BusinessObject GetBusinessObjectFromObjectID(string oid)
        {
            if (string.IsNullOrEmpty(oid))
            {
                return null;
            }

            if (oid.StartsWith("{") == false)
            {
                oid = "{" + oid;
            }

            if (oid.EndsWith("}") == false)
            {
                oid = oid + "}";
            }

            BusinessObject val = null;
            try
            {
                Model plantModel = MiddleServiceProvider.SiteMgr.ActiveSite.ActivePlant.PlantModel;
                BOMoniker bOMonikerFromDbIdentifier = ((SP3DConnection)plantModel).GetBOMonikerFromDbIdentifier(oid);

                val = ((SP3DConnection)plantModel).WrapSP3DBO(bOMonikerFromDbIdentifier);

                plantModel = null;
                bOMonikerFromDbIdentifier = null;

                return val;
            }
            catch (Exception e)
            {
                return val;
            }
        }

        private void CheckConfigFile(out string errmsg)
        {
            errmsg = "";
            try
            {
                //读取配置文件
                var dllPath = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                var filePath = dllPath.Last() == '\\' ? dllPath : dllPath + "\\";
                var m_FilePath = Path.Combine(filePath, @"ModifyDatabase.xml");

                m_Config = DeserializeFromXml<Config>(m_FilePath);
                if (string.IsNullOrEmpty(m_Config.PGName.Value))
                {
                    errmsg = "未配置模型数据库";
                }
            }
            catch (Exception ex)
            {
                errmsg = $"读取配置文件ModifyDatabase.xml失败。{ex.Message}";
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

        public void ServiceStop()
        {
            try
            {
                _cancellationTokenSource.Cancel();
                othread.Join();
            }
            catch (Exception)
            {
            }

            logger.Info("**************************服务停止**************************");
        }

        public static Assembly MyResolveEventHandler(object sender, ResolveEventArgs args)
        {
            Assembly objExecutingAssembly;
            AssemblyName[] arrReferencedAssmbNames;
            Assembly MyAssembly = null;

            try
            {
                const string ProductInstallationKey = "\\Software\\Intergraph\\SP3D\\Installation";
                const string ProductInstallationKeyFor64Bit = "\\Software\\Wow6432Node\\Intergraph\\SP3D\\Installation";
                const string InstallDirKey = "INSTALLDIR";

                System.Text.StringBuilder sb = new System.Text.StringBuilder();

                //For retrieving the list of assemblies in an array of Assembly Name.


                objExecutingAssembly = Assembly.GetExecutingAssembly();

                arrReferencedAssmbNames = objExecutingAssembly.GetReferencedAssemblies();

                foreach (AssemblyName strAssmbName in arrReferencedAssmbNames)
                {
                    if (strAssmbName.FullName.Substring(0, strAssmbName.FullName.IndexOf(",")) == args.Name.Substring(0, args.Name.IndexOf(",")))
                    {
                        string strTempAssmbPath;

                        //Check CurrentUser for 32 bit
                        string sAssembliesInstallPath = Convert.ToString(Microsoft.Win32.Registry.GetValue(Microsoft.Win32.Registry.CurrentUser.ToString() + ProductInstallationKey, InstallDirKey, ""));
                        //check LocalMachine for 32 bit
                        if (sAssembliesInstallPath == "")
                        {
                            sAssembliesInstallPath = Convert.ToString(Microsoft.Win32.Registry.GetValue(Microsoft.Win32.Registry.LocalMachine.ToString() + ProductInstallationKey, InstallDirKey, ""));
                        }
                        //Check CurrentUser for 64 bit
                        if (sAssembliesInstallPath == "")
                        {
                            sAssembliesInstallPath = Convert.ToString(Microsoft.Win32.Registry.GetValue(Microsoft.Win32.Registry.CurrentUser.ToString() + ProductInstallationKeyFor64Bit, InstallDirKey, ""));
                        }
                        //check LocalMachine for 64 bit
                        if (sAssembliesInstallPath == "")
                        {
                            sAssembliesInstallPath = Convert.ToString(Microsoft.Win32.Registry.GetValue(Microsoft.Win32.Registry.LocalMachine.ToString() + ProductInstallationKeyFor64Bit, InstallDirKey, ""));
                        }

                        if ((sAssembliesInstallPath != "") & (sAssembliesInstallPath.Trim() != ""))
                        {
                            if (sAssembliesInstallPath.EndsWith("\\") == false)
                            {

                                sAssembliesInstallPath = sAssembliesInstallPath + "\\";
                            }
                            sAssembliesInstallPath = sAssembliesInstallPath + "Core\\Container\\Bin\\Assemblies\\Release\\";
                        }

                        if (sAssembliesInstallPath == "")
                        {
                            sAssembliesInstallPath = "C:\\Program Files (x86)\\Smart3D\\Core\\Container\\Bin\\Assemblies\\Release\\";
                        }

                        strTempAssmbPath = sAssembliesInstallPath + args.Name.Substring(0, args.Name.IndexOf(",")) + ".dll";

                        //Load the assembly from specified path
                        MyAssembly = Assembly.LoadFrom(strTempAssmbPath);
                    }
                }
            }
            catch (Exception ex)
            {
            }

            return MyAssembly;
        }

    }
}

using Microsoft.Win32;
using ModifyDB.Views;
using Prism.Ioc;
using Prism.Unity;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;

namespace ModifyDB
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : PrismApplication
    {
        protected override Window CreateShell()
        {
            AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(MyResolveEventHandler);
            return Container.Resolve<MainWindow>();
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            //containerRegistry.RegisterForNavigation<ConfigureWindow>();
            //containerRegistry.RegisterForNavigation<ConfigureWindow>();
            //containerRegistry.RegisterDialog<AskDialogWindow, AskDialogWindowViewModel>("AskDialog");
            //containerRegistry.RegisterSingleton<S3Dservice>();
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

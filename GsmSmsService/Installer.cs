using System.ComponentModel;
using System.ServiceProcess;

namespace ACECRSMSService
{
    [RunInstaller(true)]
    public partial class Installer : System.Configuration.Install.Installer
    {
        public Installer()
        {
            // Create a auto service installer,
            // So we don't need to create service manually
            var processInstaller = new ServiceProcessInstaller();
            var serviceInstaller = new ServiceInstaller();
            processInstaller.Account = ServiceAccount.LocalSystem;
            serviceInstaller.ServiceName = "GsmSmsService";
            serviceInstaller.DisplayName = "GSM SMS Service";
            serviceInstaller.Description = "By Hossein Masroor (https://github.com/hmasroor)";
            serviceInstaller.StartType = ServiceStartMode.Automatic;
            Installers.Add(processInstaller);
            Installers.Add(serviceInstaller);
            InitializeComponent();
        }
    }
}

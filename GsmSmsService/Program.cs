using System.ServiceProcess;

namespace GsmSmsService
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static void Main()
        {
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new SMSService()
            };
            ServiceBase.Run(ServicesToRun);
        }
    }
}

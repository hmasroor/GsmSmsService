using System;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Timers;
using System.Configuration;
using System.ServiceProcess;
using System.Web.Script.Serialization;

/*
 * GSM SMS Service with simple queue system and Persian/Unicode text support
 * By Hossein Masroor (https://github.com/hmasroor)
 * Manual:
 * Simply add your SMS files to queue folder as .json files with this format:
 * {
 *   "Mobile": "9199190305"
 *   "Message": "پیام تست"
 * }
 * Service checks for .json files in queue folder and send all of them.
 */

namespace GsmSmsService
{
    internal class SMSObject
    {
        public string Mobile { get; set; }
        public string Message { get; set; }
    }
    public partial class SMSService : ServiceBase
    {
        // Read configurations from App.config file (GsmSmsService.exe.config)
        private static readonly string GSMCOMPort = ConfigurationManager.AppSettings["GSMCOMPort"];
        private static readonly string GSMTimeout = ConfigurationManager.AppSettings["GSMTimeout"];
        private static readonly string GSMBaudRate = ConfigurationManager.AppSettings["GSMBaudRate"];
        private static readonly string GSMNewLine = ConfigurationManager.AppSettings["GSMNewLine"];
        private static readonly string ServiceQueuePath = ConfigurationManager.AppSettings["ServiceQueuePath"];
        private static readonly string ServiceLogPath = ConfigurationManager.AppSettings["ServiceLogPath"];
        private static readonly string ServiceInterval = ConfigurationManager.AppSettings["ServiceInterval"];

        // Create an instance of System.Timers.Timer for running with an interval
        private Timer _timer;

        // A variable to check if timer tick is currently running or not.
        private volatile bool _isRunning = false;

        public SMSService()
        {
            InitializeComponent();
        }

        protected override void OnStart(string[] args)
        {
            // Create a new System.Timers.Timer when Windows service is started
            _timer = new Timer();
            try
            {
                _timer.Interval = Convert.ToInt32(ServiceInterval);
            }
            catch
            {
                _timer.Interval = 10000;
            }
            _timer.Elapsed += OnElapsedTime;
            _timer.AutoReset = true;
            _timer.Start();
        }

        protected override void OnStop()
        {
            // Calls when Windows service is stopped
            _timer.Stop();
        }

        private void OnElapsedTime(object sender, ElapsedEventArgs e)
        {
            // Skipping running timer ticks when still previous proccess is running
            if (_isRunning)
            {
                return;
            }

            // Set is running to true to prevent next tick
            _isRunning = true;

            // Create QueuePath directory if it is not exists.
            if (!Directory.Exists(ServiceQueuePath))
            {
                try
                {
                    Directory.CreateDirectory(ServiceQueuePath);
                }
                catch {}
            }

            // Create LogPath directory if it is not exists.
            if (!Directory.Exists(ServiceLogPath))
            {
                try
                {
                    Directory.CreateDirectory(ServiceLogPath);
                }
                catch {}
            }

            // Get all json files sort by last write time ascending (old to new)
            string[] files = Directory.GetFiles(ServiceQueuePath, "*.json").OrderBy(f => File.GetLastWriteTime(f)).ToArray();

            // Generate log files based on today date
            string logFile = Path.Combine(ServiceLogPath, "SMSLog_" + DateTime.Now.ToString("yyyyMMdd") + ".log");

            foreach (string file in files)
            {
                SMSObject sms = null;
                string fileName = Path.GetFileName(file);

                try
                {
                    string content = File.ReadAllText(file);
                    sms = new JavaScriptSerializer().Deserialize<SMSObject>(content);

                    // Remove + and 00 prefixes from phone number
                    string phoneNumber = sms.Mobile.Trim();
                    if (phoneNumber.StartsWith("+"))
                    {
                        phoneNumber = phoneNumber.Substring(1);
                    }
                    if (phoneNumber.StartsWith("00"))
                    {
                        phoneNumber = phoneNumber.Substring(2);
                    }

                    // Get only 10 digits from right (because mobile numbers in Iran has 10 digits)
                    phoneNumber = phoneNumber.Substring(phoneNumber.Length - 10);

                    // Add 98 before that 10 digit
                    phoneNumber = $"98{phoneNumber}";

                    // Add empty F character if phone number length is an odd number
                    // You can find more about GSM modem formats in this link:
                    // https://smstools3.kekekasvi.com/topic.php?id=288
                    if (phoneNumber.Length % 2 != 0)
                    {
                        phoneNumber += "F";
                    }

                    string responseLog = "";

                    int timeOut = 10000;
                    try
                    {
                        timeOut = Convert.ToInt32(GSMTimeout);
                    }
                    catch {}

                    int baudRate = 115200;
                    try
                    {
                        baudRate = Convert.ToInt32(GSMBaudRate);
                    }
                    catch {}

                    using (SerialPort port = new SerialPort())
                    {
                        try
                        {
                            // Open GSM COM Port
                            port.PortName = GSMCOMPort;
                            port.BaudRate = baudRate;
                            port.Parity = Parity.None;
                            port.DataBits = 8;
                            port.StopBits = StopBits.One;
                            port.Handshake = Handshake.None;
                            port.NewLine = String.IsNullOrWhiteSpace(GSMNewLine) ? "\r" : GSMNewLine;
                            port.ReadTimeout = timeOut;
                            port.WriteTimeout = timeOut;
                            port.Open();

                            // Start writing welcome commands to it
                            port.WriteLine("AT");
                            responseLog += COMReadPromt(port);

                            // Set mode to 1
                            port.WriteLine("AT+CMGF=1");
                            responseLog += COMReadPromt(port);

                            // Again set mode to 0
                            // This is for safety preparing some devices
                            port.WriteLine("AT+CMGF=0");
                            responseLog += COMReadPromt(port);


                            // Generate phone number that GSM Modem can understand
                            // You can test different phone numbers here:
                            // https://smstools3.kekekasvi.com/topic.php?id=288
                            string swappedPhoneNumber = "";
                            for (int i = 0; i < phoneNumber.Length; i += 2)
                            {
                                swappedPhoneNumber += phoneNumber[i + 1];
                                swappedPhoneNumber += phoneNumber[i];
                            }

                            // Convert message encoding so we can have Persian/Farsi and Unicode messages.
                            byte[] msgBytes = Encoding.BigEndianUnicode.GetBytes(sms.Message);

                            // Convert message to hexadecimal
                            string hexMessage = BitConverter.ToString(msgBytes).Replace("-", "");

                            // Send GSM PDU command with phone number, message length and hexadecimal message data
                            string pdu = "0001000C91" + swappedPhoneNumber + "0008" + msgBytes.Length.ToString("X2") + hexMessage;

                            // Now that we have GSM PDU command, send its length first
                            int pduLength = (pdu.Length - 2) / 2;
                            port.WriteLine($"AT+CMGS={pduLength}");
                            responseLog += COMReadPromt(port);

                            // Finally send entire PDU string to GSM modem
                            port.Write(pdu + char.ConvertFromUtf32(26));
                            responseLog += COMReadPromt(port);

                            // Log the GSM modem response to service log file
                            File.AppendAllText(logFile,
                                Environment.NewLine +
                                $"Time: {DateTime.Now}" + Environment.NewLine +
                                $"Mobile: {sms.Mobile}" + Environment.NewLine +
                                $"Message: {sms.Message}" + Environment.NewLine +
                                $"Response:{responseLog}" + Environment.NewLine
                            );

                            try
                            {
                                // Delete SMS file from queue, so we don't proccess it again
                                File.Delete(file);
                            }
                            catch
                            {
                                try
                                {
                                    // If for some reason we can't delete SMS file from queue
                                    // Try to rename it to .completed so we don't get it as .json file again
                                    File.Move(file, file + ".completed");
                                }
                                catch { }
                            }
                        }
                        catch (Exception ex)
                        {
                            // Log any exception that occuring to service log file
                            File.AppendAllText(logFile,
                                Environment.NewLine +
                                $"Time: {DateTime.Now}\r\n" +
                                $"Mobile: {sms.Mobile}\r\n" +
                                $"Message: {sms.Message}\r\n" +
                                $"Error: {ex.ToString()}");

                            try
                            {
                                File.Move(file, file + ".error");
                            }
                            catch {}
                        }
                        finally
                        {
                            // Close GSM COM port if it is open
                            // It is very important to close any connection to GSM Modem
                            // Because GSM Modems support only a single connection at a time 
                            if (port.IsOpen)
                            {
                                port.Close();
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log any exception that occuring before opening GSM COM port
                    File.AppendAllText(logFile,
                        $"Time: {DateTime.Now}\r\nError processing file: {fileName}\r\nError: {ex}\r\n");
                    try
                    {
                        File.Move(file, file + ".error");
                    }
                    catch { }
                }
            }
            _isRunning = false;
        }

        private static string COMReadPromt(SerialPort port, int timeoutMs = 10000)
        {
            StringWriter response = new StringWriter();
            DateTime start = DateTime.Now;

            // Wait for GSM Modem for replying with a specified timeout miliseconds
            while ((DateTime.Now - start).TotalMilliseconds < timeoutMs)
            {
                try
                {
                    // Try to read a line fomr GSM COM port
                    string data = port.ReadLine();
                    if (!string.IsNullOrWhiteSpace(data))
                    {
                        data = data.ToUpper();
                        response.Write(data);
                        if (data.Contains("OK") || data.Contains("ERROR") || data.Contains("CMGS"))
                        {
                            // Break while loop if response data has words OK, ERROR or CMGS in it
                            break;
                        }
                    }

                    // Sleep for 200 miliseconds so we're not overwhelming GSM COM port
                    System.Threading.Thread.Sleep(200);
                }
                catch (Exception)
                {
                    break;
                }
            }

            // Finally return respone StringWriter
            return response.ToString();
        }
    }
}

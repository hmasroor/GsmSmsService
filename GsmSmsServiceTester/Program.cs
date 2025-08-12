using System;
using System.Configuration;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace GsmSmsServiceTester
{
    class Program
    {
        static void Main(string[] args)
        {
            string serviceQueuePath = ConfigurationManager.AppSettings["ServiceQueuePath"];

            if (string.IsNullOrWhiteSpace(serviceQueuePath))
            {
                WriteLineInColor("Error: ServiceQueuePath is not configured in app.config.", ConsoleColor.Red);
                return;
            }

            try
            {
                if (!Directory.Exists(serviceQueuePath))
                {
                    Directory.CreateDirectory(serviceQueuePath);
                    WriteLineInColor($"Directory created: {serviceQueuePath}", ConsoleColor.Yellow);
                }
            }
            catch (Exception ex)
            {
                WriteLineInColor($"Error creating directory: {ex.Message}", ConsoleColor.Red);
                return;
            }

            while (true)
            {
                string mobile = "";
                string message = "";

                while (true)
                {
                    Console.Write("Enter Mobile Phone Number: ");
                    mobile = Console.ReadLine()?.Trim();

                    if (string.IsNullOrWhiteSpace(mobile))
                    {
                        WriteLineInColor("Error: Mobile phone number cannot be empty.\n", ConsoleColor.Red);
                        continue;
                    }
                    break;
                }

                while (true)
                {
                    Console.Write("Enter SMS Text Message: ");
                    message = Console.ReadLine()?.Trim();

                    if (string.IsNullOrWhiteSpace(message))
                    {
                        WriteLineInColor("Error: SMS message cannot be empty.\n", ConsoleColor.Red);
                        continue;
                    }
                    break;
                }

                try
                {
                    var smsData = new
                    {
                        Mobile = mobile,
                        Message = message
                    };

                    string jsonContent = JsonConvert.SerializeObject(smsData, Formatting.Indented);

                    string fileName = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".json";
                    string fullPath = Path.Combine(serviceQueuePath, fileName);

                    File.WriteAllText(fullPath, jsonContent, Encoding.UTF8);
                    WriteLineInColor($"JSON file created: {fullPath}\n", ConsoleColor.Green);
                }
                catch (Exception ex)
                {
                    WriteLineInColor($"Error saving JSON file: {ex.Message}\n", ConsoleColor.Red);
                }
            }
        }

        static void WriteLineInColor(string text, ConsoleColor color)
        {
            ConsoleColor prevColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ForegroundColor = prevColor;
        }
    }
}

# **GSM SMS Service**

A .Net Framework 4.8 Windows Service app that can connect to a GSM Modem through COM port and send Persian/Unicode SMS text messages.

It also has a simple queue system, so you can use it as a SMS panel API for sending group and concurrent messages because normally GSM Modems can't support sending messages simultaneously, so we save those messages in a queue and proccess them one by one.

I used this online tool to figure out how GSM PDU text format works:

https://smstools3.kekekasvi.com/topic.php?id=288

## **How to setup GSM SMS Service:**
After building the project in Visual Studio, Edit GsmSmsService.exe.config file from bin folder to change GSM Modem COM port, Queue and Logs directory and any other settings based on your needs.
```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="GSMCOMPort" value="COM3" />
	<add key="GSMTimeout" value="10000" />
	<add key="GSMBaudRate" value="115200" />
	<add key="GSMNewLine" value="\r" />
    <add key="ServiceInterval" value="10000" />
    <add key="ServiceQueuePath" value="C:\GSMSMS\Queue" />
    <add key="ServiceLogPath" value="C:\GSMSMS\Logs" />
    <add key="ClientSettingsProvider.ServiceUri" value="" />
  </appSettings>
</configuration>
```
Then open a **Windows Terminal as Administrator** and install GSM SMS Service with this command:
```bash
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\InstallUtil.exe GsmSmsService.exe
```
Alternatively you can use SC CREATE command to create a Windows Service if for whatever reason InstallUtil.exe is not working:
```bash
SC CREATE "GSMSMS" binpath= "C:\Users\Hossein\repos\GsmSmsService\bin\Debug\GsmSmsService.exe"
```
Then start installed service from services.msc app:

![GSM SMS Service in services.msc](services.msc.png "GSM SMS Service in services.msc")

Finally add your SMS files to queue folder as .json files with this format:
```json
{
  "Mobile": "9199190305"
  "Message": "پیام تست"
}
```
Service should check for all .json files in queue folder and send each of them one by one.

There is also a GsmSmsServiceTester Console Application that you can use for testing purposes.

![GSM SMS Service Tester](GsmSmsServiceTester.png "GSM SMS Service Tester")
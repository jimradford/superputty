using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using SuperPutty.Data;
using log4net;

namespace SuperPutty.Utils
{
    public class SingleInstanceHelper
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(SingleInstanceHelper));

        public const string ChannelName = "SuperPuTTY";

        public static void RegisterSingleInstanceService()
        {
            try
            {
                PipeSecurity pipeSecurity = new PipeSecurity();
                pipeSecurity.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.ReadWrite, AccessControlType.Allow));

                Thread thread = new Thread(delegate()
                {
                    while (true)
                    {
                        try
                        {
                            using (NamedPipeServerStream pipe = new NamedPipeServerStream(ChannelName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, pipeSecurity))
                            {
                                pipe.WaitForConnection();
                                using (StreamReader reader = new StreamReader(pipe, Encoding.UTF8))
                                {
                                    List<string> args = new List<string>();
                                    string line;
                                    while (args.Count < 100 && (line = reader.ReadLine()) != null)
                                    {
                                        args.Add(line);
                                    }
                                    new SingleInstanceHelper().Run(args.ToArray());
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Warn("Error processing single instance command", ex);
                        }
                    }
                });
                thread.IsBackground = true;
                thread.Start();
                Log.InfoFormat("Registered IPC pipe server: [{0}]", ChannelName);
            }
            catch (Exception ex)
            {
                Log.Warn("Unable to register ipc pipe for single instance support, feature will be unavailable", ex);
            }
        }

        public static void LaunchInExistingInstance(string[] args)
        {
            try
            {
                using (NamedPipeClientStream pipe = new NamedPipeClientStream(".", ChannelName, PipeDirection.Out))
                {
                    pipe.Connect(1000);
                    using (StreamWriter writer = new StreamWriter(pipe, Encoding.UTF8))
                    {
                        foreach (string arg in args)
                        {
                            writer.WriteLine(arg);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("Unable to send command to existing instance", ex);
            }
        }

        public void Run(String[] args)
        {
            Log.InfoFormat("Received remote Run command: [{0}]", String.Join(" ", args));
            CommandLineOptions cmd = new CommandLineOptions(args);
            SessionDataStartInfo ssi = cmd.ToSessionStartInfo();
            SuperPuTTY.OpenSession(ssi);
        }
    }
}

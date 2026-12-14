/*
 * Copyright (c) 2009 - 2015 Jim Radford http://www.jimradford.com
 * Permission is hereby granted, free of charge, to any person obtaining a copy
 * of this software and associated documentation files (the "Software"), to deal
 * in the Software without restriction, including without limitation the rights
 * to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
 * copies of the Software, and to permit persons to whom the Software is
 * furnished to do so, subject to the following conditions:
 *
 * The above copyright notice and this permission notice shall be included in
 * all copies or substantial portions of the Software.
 *
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
 * IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
 * FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
 * AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
 * LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
 * OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
 * THE SOFTWARE.
 */

using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using log4net;
using SuperPutty.Data;

namespace SuperPutty.Utils
{
    /// <summary>Single instance helper using a named pipe with a per-user ACL</summary>
    public class SingleInstanceHelper
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(SingleInstanceHelper));

        public const string ChannelName = "SuperPuTTY";
        public const string SingleInstanceServiceName = "SingleInstance";

        private const int MaxMessageBytes = 65536;
        private const int MaxArgumentCount = 256;

        private static Thread serverThread;
        private static volatile bool serverRunning;

        private static string PipeName
        {
            get
            {
                // use the user's SID so different logged on users don't share a pipe
                string suffix;
                try
                {
                    suffix = WindowsIdentity.GetCurrent().User.Value;
                }
                catch
                {
                    suffix = Environment.UserName;
                }
                foreach (char c in Path.GetInvalidFileNameChars())
                {
                    suffix = suffix.Replace(c, '_');
                }
                return "SuperPutty." + suffix + ".SingleInstance";
            }
        }

        private static PipeSecurity CreatePipeSecurity()
        {
            // only the current user and local system can connect
            PipeSecurity security = new PipeSecurity();
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                security.AddAccessRule(new PipeAccessRule(
                    identity.User, PipeAccessRights.FullControl, AccessControlType.Allow));
            }
            security.AddAccessRule(new PipeAccessRule(
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                PipeAccessRights.FullControl,
                AccessControlType.Allow));
            return security;
        }

        public static void RegisterRemotingService()
        {
            try
            {
                if (serverRunning)
                {
                    return;
                }
                serverRunning = true;
                serverThread = new Thread(ServerLoop)
                {
                    IsBackground = true,
                    Name = "SuperPuTTY SingleInstance Pipe"
                };
                serverThread.Start();
                Log.InfoFormat("Registered single instance named pipe: [{0}]", PipeName);
            }
            catch (Exception ex)
            {
                Log.Warn("Unable to register named pipe for single instance support, feature will be unavailable", ex);
            }
        }

        private static void ServerLoop()
        {
            // keep recreating the pipe while the app is running
            while (serverRunning)
            {
                try
                {
                    using (NamedPipeServerStream pipe = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.In,
                        1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.None,
                        4096,
                        4096,
                        CreatePipeSecurity()))
                    {
                        pipe.WaitForConnection();
                        string[] args = ReadMessage(pipe);
                        if (args != null)
                        {
                            new SingleInstanceHelper().Run(args);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (serverRunning)
                    {
                        Log.Warn("Single instance pipe error", ex);
                    }
                    Thread.Sleep(100);
                }
            }
        }

        public static void LaunchInExistingInstance(string[] args)
        {
            try
            {
                string pipeName = PipeName;
                // server recreates the pipe after every client, so retry a few times
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    try
                    {
                        using (NamedPipeClientStream client = new NamedPipeClientStream(
                            ".", pipeName, PipeDirection.Out, PipeOptions.None))
                        {
                            client.Connect(250);
                            WriteMessage(client, args);
                            return;
                        }
                    }
                    catch (TimeoutException)
                    {
                        Thread.Sleep(100);
                    }
                    catch (IOException)
                    {
                        Thread.Sleep(100);
                    }
                }
                Log.Warn("Could not connect to existing instance named pipe");
            }
            catch (Exception ex)
            {
                Log.Warn("Error launching in existing instance", ex);
            }
        }

        private static void WriteMessage(Stream stream, string[] args)
        {
            // 4 byte length followed by the args separated by NUL
            string joined = String.Join("\0", args ?? new string[0]);
            byte[] payload = Encoding.UTF8.GetBytes(joined);
            if (payload.Length > MaxMessageBytes)
            {
                throw new InvalidDataException("Message too large");
            }
            byte[] length = BitConverter.GetBytes(payload.Length);
            stream.Write(length, 0, length.Length);
            stream.Write(payload, 0, payload.Length);
            stream.Flush();
        }

        private static string[] ReadMessage(Stream stream)
        {
            byte[] lengthBytes = ReadExactly(stream, 4);
            if (lengthBytes == null)
            {
                return null;
            }
            int length = BitConverter.ToInt32(lengthBytes, 0);
            if (length < 0 || length > MaxMessageBytes)
            {
                return null;
            }
            byte[] payload = ReadExactly(stream, length);
            if (payload == null)
            {
                return null;
            }
            string joined = Encoding.UTF8.GetString(payload);
            if (joined.Length == 0)
            {
                return new string[0];
            }
            return joined.Split('\0');
        }

        private static byte[] ReadExactly(Stream stream, int count)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0)
                {
                    return null;
                }
                offset += read;
            }
            return buffer;
        }

        public void Run(String[] args)
        {
            if (args == null || args.Length > MaxArgumentCount)
            {
                Log.Warn("Rejected invalid single instance command");
                return;
            }
            Log.InfoFormat("Received remote Run command: [{0}]", CommandLineOptions.RedactSecrets(String.Join(" ", args)));
            CommandLineOptions cmd = new CommandLineOptions(args);
            SessionDataStartInfo ssi = cmd.ToSessionStartInfo();
            if (ssi != null)
            {
                SuperPuTTY.OpenSession(ssi);
            }
        }
    }
}

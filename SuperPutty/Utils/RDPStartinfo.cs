/*
 * Copyright (c) 2017 Anish Sane https://stackoverflow.com/users/793796/anishsane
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
using log4net;
using SuperPutty.Data;
using System.Text.RegularExpressions;
using System.IO;

namespace SuperPutty.Utils
{

    /// <summary>
    /// Helper class for RDP support
    /// </summary>
    public class RDPStartInfo
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(RDPStartInfo));

        private SessionData session;

        public RDPStartInfo(SessionData session, String binName)
        {
            this.session = session;
            string host = SecurityHelper.ValidateHost(session.Host);
            if (!String.IsNullOrEmpty(session.ExtraArgs))
            {
                SecurityHelper.EnsureNoControlCharacters(session.ExtraArgs, "ExtraArgs");
            }
            string extraArgs = String.IsNullOrEmpty(session.ExtraArgs)
                ? ""
                : PuttyStartInfo.TryParseEnvVars(session.ExtraArgs);

            if (binName.EndsWith("\\wfreerdp.exe"))
            {
                // don't disable certificate validation with /cert-ignore
                this.Args = "/size:1920x1080 +window-drag /disp /workarea /network:wan +auto-reconnect /auto-reconnect-max-retries:0 +bitmap-cache /v:" + host;

                if (session.Port != 0)
                    this.Args += ":" + session.Port.ToString() + " ";

                if (!String.IsNullOrEmpty(session.Username))
                    this.Args += "/u:" + SecurityHelper.ValidateUsername(session.Username);

                if (!String.IsNullOrEmpty(extraArgs))
                    this.Args += " " + extraArgs + " ";
            }
            else
            {
                this.Args = "-v:" + host;

                if (session.Port != 0)
                    this.Args += ":" + session.Port.ToString() + " ";

                if (!String.IsNullOrEmpty(extraArgs))
                    this.Args += extraArgs + " ";

                this.Args += "/span";
            }

            this.StartingDir = "%userprofile%\\Desktop";
        }

        public string Args { get; set; }
        public string StartingDir { get; set; }

    }
}

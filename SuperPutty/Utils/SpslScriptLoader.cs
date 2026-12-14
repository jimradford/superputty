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
using System.Windows.Forms;
using log4net;

namespace SuperPutty.Utils
{
    /// <summary>Loads SPSL scripts for sessions, blocking remote paths and asking the user before running</summary>
    public static class SpslScriptLoader
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(SpslScriptLoader));

        public const long MaxScriptBytes = 1024 * 1024; // 1 MB
        private const int PreviewMaxChars = 2000;

        private static void ShowBlocked(string message)
        {
            MessageBox.Show(message, "SPSL Script Blocked", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>Load a local script and ask the user before returning it, null if cancelled or blocked</summary>
        public static string LoadAndConfirm(string location)
        {
            if (string.IsNullOrWhiteSpace(location))
            {
                return null;
            }

            string fileName = location.Trim();

            // no remote scripts
            if (SecurityHelper.IsHttpUrl(fileName))
            {
                Log.WarnFormat("Refusing to load remote SPSL script: {0}", fileName);
                ShowBlocked("This session references a remote SPSL script:\n\n" + fileName +
                    "\n\nRemote scripts are not executed automatically for security reasons.");
                return null;
            }

            if (fileName.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                fileName = fileName.Substring("file://".Length);
            }

            // don't touch network shares either (can leak credentials or hit attacker hosts)
            if (SecurityHelper.IsUncPath(fileName))
            {
                Log.WarnFormat("Refusing to load SPSL script from UNC path: {0}", fileName);
                ShowBlocked("This session references an SPSL script on a network (UNC) path:\n\n" + fileName +
                    "\n\nNetwork script paths are not allowed for security reasons.");
                return null;
            }

            try
            {
                if (!File.Exists(fileName))
                {
                    Log.WarnFormat("SPSL script file does not exist: {0}", fileName);
                    return null;
                }

                FileInfo info = new FileInfo(fileName);
                // keep script files to a sane size
                if (info.Length > MaxScriptBytes)
                {
                    Log.WarnFormat("Refusing to load oversized SPSL script ({0} bytes): {1}", info.Length, fileName);
                    ShowBlocked("The SPSL script file is too large to execute:\n\n" + fileName);
                    return null;
                }

                string script = File.ReadAllText(fileName);
                // must be an SPSL script
                if (string.IsNullOrEmpty(script) || !script.StartsWith("#!/bin/spsl", StringComparison.Ordinal))
                {
                    Log.WarnFormat("SPSL script does not start with the SPSL shebang: {0}", fileName);
                    return null;
                }

                string preview = script.Length > PreviewMaxChars
                    ? script.Substring(0, PreviewMaxChars) + "\n...[truncated]..."
                    : script;

                DialogResult result = MessageBox.Show(
                    "This session is configured to run the following SPSL script when it opens:\n\n" +
                    Path.GetFullPath(fileName) + "\n\n" + preview +
                    "\n\nDo you want to execute this script? It can send commands to your session.",
                    "Confirm SPSL Script Execution",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);

                if (result != DialogResult.Yes)
                {
                    Log.InfoFormat("User declined SPSL script execution: {0}", fileName);
                    return null;
                }

                Log.InfoFormat("User approved SPSL script execution: {0}", fileName);
                return script;
            }
            catch (Exception ex)
            {
                Log.WarnFormat("Could not load SPSL script: {0}, error={1}", fileName, ex.Message);
                return null;
            }
        }
    }
}

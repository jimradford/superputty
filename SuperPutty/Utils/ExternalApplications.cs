using System;
using log4net;
using SuperPutty.Data;
using System.Diagnostics;
using System.Text;

namespace SuperPutty.Utils
{
    public static class ExternalApplications
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(ExternalApplications));

        /// <summary>
        /// Open the filezilla program with the sesion data, for sftp connection. 
        /// </summary>
        /// <param name="session"></param>
        public static void openFileZilla(SessionData session)
        {
            if (!String.IsNullOrEmpty(session.Password) && !SuperPuTTY.Settings.AllowPlainTextPuttyPasswordArg)
                Log.Warn("SuperPuTTY is set to NOT allow the use of the -pw <password> argument, this can be overriden in Tools -> Options -> GUI");

            // open filezilla with the session info (https://wiki.filezilla-project.org/Command-line_arguments_%28Client%29)
            String host = SecurityHelper.ValidateHost(session.Host);
            String pw = String.IsNullOrEmpty(session.Password) ? "" : Uri.EscapeDataString(session.Password);
            String user = Uri.EscapeDataString(SecurityHelper.ValidateUsername(session.Username));
            bool usePassword = !String.IsNullOrEmpty(pw) && SuperPuTTY.Settings.AllowPlainTextPuttyPasswordArg;
            String userPw = !String.IsNullOrEmpty(user) ? (usePassword ? user + ":" + pw + "@" : user + "@") : "";
            String userPwLog = !String.IsNullOrEmpty(user) ? (usePassword ? user + ":" + "XXXXX" + "@" : user + "@") : "";
            String rp = EscapeRemotePath(session.RemotePath);
            String lp = String.IsNullOrEmpty(session.LocalPath) ? "" :
                " --local=" + SecurityHelper.QuoteChecked(session.LocalPath, "LocalPath") + " ";
            String param = "sftp://" + userPw + host + ":" + session.Port + rp + lp;
            
            Log.Debug("Send to FileZilla:" + SuperPuTTY.Settings.FileZillaExe + " params="+ "sftp://" + userPwLog + host + ":" + session.Port + rp + lp);
            Process.Start(SuperPuTTY.Settings.FileZillaExe, param);
        }

        /// <summary>
        /// Open the WinSCP program with the sesion data, for sftp connection. 
        /// </summary>
        /// <param name="session"></param>
        public static void openWinSCP(SessionData session)
        {
            if (!String.IsNullOrEmpty(session.Password) && !SuperPuTTY.Settings.AllowPlainTextPuttyPasswordArg)
                Log.Warn("SuperPuTTY is set to NOT allow the use of the -pw <password> argument, this can be overriden in Tools -> Options -> GUI");

            // open WinSCP with the session info (https://winscp.net/eng/docs/commandline)           
            String host = SecurityHelper.ValidateHost(session.Host);
            String pw = String.IsNullOrEmpty(session.Password) ? "" : Uri.EscapeDataString(session.Password);
            String user = Uri.EscapeDataString(SecurityHelper.ValidateUsername(session.Username));
            bool usePassword = !String.IsNullOrEmpty(pw) && SuperPuTTY.Settings.AllowPlainTextPuttyPasswordArg;
            String userPw = !String.IsNullOrEmpty(user) ? (usePassword ? user + ":" + pw + "@" : user + "@") : "";
            String userPwLog = !String.IsNullOrEmpty(user) ? (usePassword ? user + ":" + "XXXXX" + "@" : user + "@") : "";
            String rp = EscapeRemotePath(session.RemotePath);
            if (!rp.EndsWith("/"))
            {
                rp += "/";
            }
            String lp = String.IsNullOrEmpty(session.LocalPath) ? "" :
                " -rawsettings localDirectory=" + SecurityHelper.QuoteChecked(session.LocalPath, "LocalPath") + " ";
            String param = "sftp://" + userPw + host + ":" + session.Port + rp + lp;
            Log.Debug("Send to WinSCP:" + SuperPuTTY.Settings.WinSCPExe + " params="+ "sftp://" + userPwLog + host + ":" + session.Port + rp + lp);
            Process.Start(SuperPuTTY.Settings.WinSCPExe, param);
        }

        /// <summary>Escape a remote path for use in the sftp:// URI</summary>
        private static String EscapeRemotePath(String remotePath)
        {
            if (String.IsNullOrEmpty(remotePath))
            {
                return "";
            }
            SecurityHelper.EnsureNoControlCharacters(remotePath, "RemotePath");
            // keep the path separators, escape the rest
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < remotePath.Length; i++)
            {
                char c = remotePath[i];
                if (c == '/' || c == '\\' || c == '-' || c == '.' || c == '_' || c == '~')
                {
                    sb.Append(c);
                }
                else if (Char.IsHighSurrogate(c) && i + 1 < remotePath.Length && Char.IsLowSurrogate(remotePath[i + 1]))
                {
                    sb.Append(Uri.EscapeDataString(remotePath.Substring(i, 2)));
                    i++;
                }
                else
                {
                    sb.Append(Uri.EscapeDataString(c.ToString()));
                }
            }
            return sb.ToString();
        }

    }
}

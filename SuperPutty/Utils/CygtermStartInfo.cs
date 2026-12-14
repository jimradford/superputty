using System;
using System.Text.RegularExpressions;
using System.IO;
using log4net;
using SuperPutty.Data;

namespace SuperPutty.Utils
{
    /// <summary>
    /// Helper class for cygterm support
    /// </summary>
    public class CygtermStartInfo
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(CygtermStartInfo));

        public const string LocalHost = "localhost";
        private SessionData session;

        public CygtermStartInfo(SessionData session)
        {
            this.session = session;

            // parse host args and starting dir
            Match m = Regex.Match(session.Host, LocalHost + ":(.*)");
            String dir = m.Success ? m.Groups[1].Value : null;
            bool exists = false;
            if (dir != null)
            {
                exists = Directory.Exists(dir);
                Log.DebugFormat("Parsed dir from host. Host={0}, Dir={1}, Exists={2}", session.Host, dir, exists);
            }
            string puttySession = String.IsNullOrEmpty(session.PuttySession)
                ? ""
                : " -load " + SecurityHelper.QuoteChecked(session.PuttySession, "PuttySession");
            if (dir != null && exists)
            {
                // start bash...will start in process start dir
                this.Args = puttySession + " -cygterm bash -i ";
                this.StartingDir = dir;
            }
            else 
            {
                // login shell
                // http://code.google.com/p/puttycyg/wiki/FAQ
                this.Args = puttySession + " -cygterm - ";
            }
            if (!String.IsNullOrEmpty(session.ExtraArgs))
            {
                SecurityHelper.EnsureNoControlCharacters(session.ExtraArgs, "ExtraArgs");
                this.Args += PuttyStartInfo.TryParseEnvVars(session.ExtraArgs);
            }
        }

        public string Args { get; set; }
        public string StartingDir { get; set; }

    }

}

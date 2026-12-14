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
using System.Collections.Generic;
using Microsoft.Win32;
using WeifenLuo.WinFormsUI.Docking;
using log4net;
using System.Xml.Serialization;
using System.IO;
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Drawing.Design;
using System.Drawing;
using SuperPutty.Utils;
using System.Web;
using System.Text.RegularExpressions;
using System.Net;
using System.Text;
using System.Xml;
using System.Windows.Forms;

namespace SuperPutty.Data
{
    public enum ConnectionProtocol
    {
        SSH,
        SSH2,
        Telnet,
        Rlogin,
        Raw,
        Serial,
        Cygterm,
        Mintty,
        VNC,
        RDP,
        WINCMD,
        PS,
        SSHNet
    }

    /// <summary>The main class containing configuration settings for a session</summary>
    public class SessionData : IComparable, ICloneable
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(SessionData));
        public delegate void OnPropertyChangedHandler(SessionData Session, String AttributeName);
        public delegate void OnPropertyChangingHandler(SessionData Session, String AttributeName, Object NewValue, ref bool CancelChange);

        [XmlIgnore]
        public OnPropertyChangedHandler OnPropertyChanged;
        [XmlIgnore]
        public OnPropertyChangingHandler OnPropertyChanging;

        /// <summary>Full session id (includes path for session tree)e.g. FolderName/SessionName</summary>
        private string _SessionId;
        [XmlAttribute]
        [Browsable(false)]
        public string SessionId
        {
            get { return this._SessionId; }
            set
            {
                if (_SessionId != value)
                {
                    this.OldSessionId = SessionId;

                    UpdateField(ref _SessionId, value, "SessionId");
                }
            }
        }
        internal string OldSessionId { get; set; }

        /// <summary>Manual position of the session among its siblings in the session tree. 0 means not manually ordered.</summary>
        [XmlAttribute]
        [DefaultValue(0)]
        [Browsable(false)]
        public int SortOrder { get; set; }

        private string _OldName;
        [XmlIgnore]
        [Browsable(false)]
        public string OldName
        {
            get { return _OldName; }
            set 
            {
                UpdateField(ref _OldName, value, "OldName");
            }
        }

        private string _SessionName;
        [XmlAttribute]
        [DisplayName("Session Name")]
        [Description("This is the name of the session.")]
        public string SessionName
        {
            get { return _SessionName; }
            set 
            { 
                if (_SessionName != value)
                {
                    OldName = _SessionName;
                    UpdateField(ref _SessionName, value, "SessionName");

                    if (SessionId == null)
                    {
                        SessionId = value;
                    }
                }
            }
        }

        private string _ImageKey;
        /// <summary>A string containing the key of the image associated with this session</summary>
        [XmlAttribute]
        [DisplayName("Image")]
        [Description("This is the image associated to the session.")]
        [Editor(typeof(ImageKeyEditor), typeof(UITypeEditor))]
        [TypeConverter(typeof(ImageKeyConverter))]
        public string ImageKey
        {
            get { return _ImageKey; }
            set 
            {
                UpdateField(ref _ImageKey, value, "ImageKey");
            }
        }

        private string _Host;
        [XmlAttribute]
        [DisplayName("Host Name/Ip")]
        [Description("This is the host name or the IP address of the destination.")]
        public string Host
        {
            get { return _Host; }
            set
            {
                UpdateField(ref _Host, value, "Host");
            }
        }

        private string _Note;
        [XmlAttribute]
        [DisplayName("Note")]
        [Description("This is a note.")]
        public string Note
        {
            get
            {
                return _Note;
            }
            set 
            {
                UpdateField(ref _Note, value, "Note");
            }
        }

        private int _Port;
        [XmlAttribute]
        [DisplayName("Port")]
        [Description("This is the port that will be used to connect to the destination.")]
        public int Port
        {
            get { return _Port; }
            set 
            {
                UpdateField(ref _Port, value, "Port");
            }
        }

        private ConnectionProtocol _Proto;
        [XmlAttribute]
        [DisplayName("Connection Type")]
        [Description("This is the login protocol.")]
        public ConnectionProtocol Proto
        {
            get { return _Proto; }
            set 
            {
                UpdateField(ref _Proto, value, "Proto");
            }
        }

        private string _PuttySession;
        [XmlAttribute]
        [TypeConverter(typeof(PuttySessionConverter))]
        [DisplayName("Putty Profile")]
        [Description("This is the PuTTY session profile associated to this session.")]
        public string PuttySession
        {
            get { return _PuttySession; }
            set 
            {
                UpdateField(ref _PuttySession, value, "PuttySession");
            }
        }

        private string _Username;
        [XmlAttribute]
        [DisplayName("Username")]
        [Description("This is the username that will be used to login.")]
        public string Username
        {
            get { return _Username; }
            set 
            {
                UpdateField(ref _Username, value, "Username");
            }
        }

        private string _Password;
        [XmlIgnore]
        [Browsable(false)]
        public string Password
        {
            get {
                
                 if (String.IsNullOrEmpty(_Password)){
                    // search if ExtraArgs contains the password
                    UpdateField(ref _Password, CommandLineOptions.getcommand(this.ExtraArgs, "-pw"), "Password");
                }
                return _Password;
            }
            set 
            {
                UpdateField(ref _Password, value, "Password");
            }
        }

        private string _ExtraArgs;
        [XmlAttribute]
        [DisplayName("Extra Arguments")]
        [Description("Extra PuTTY arguments.")]
        public string ExtraArgs
        {
            get { return _ExtraArgs; }
            set 
            {
                UpdateField(ref _ExtraArgs, value, "ExtraArgs");
            }
        }

        private DockState m_LastDockstate = DockState.Document;
        [XmlIgnore]
        [Browsable(false)]
        public DockState LastDockstate
        {
            get { return m_LastDockstate; }
            set 
            {
                UpdateField(ref m_LastDockstate, value, "LastDockstate");
            }
        }

        private bool m_AutoStartSession = false;
        [XmlIgnore]
        [Browsable(false)]
        public bool AutoStartSession
        {
            get { return m_AutoStartSession; }
            set 
            {
                UpdateField(ref m_AutoStartSession, value, "AutoStartSession");
            }
        }

        private string m_SPSLFileName = string.Empty;
        [XmlAttribute]
        [DisplayName("SPSL File")]
        [Description("SPSL Script Filename")]
        public string SPSLFileName
        {
            get { return m_SPSLFileName; }
            set
            {
                UpdateField(ref m_SPSLFileName, value, "SPSLFileName");
            }
        }

        private string m_CollectionID = string.Empty;

        /// <summary>
        /// The ID of the collection. Includes path for session tree. e.g. FolderName/{{CollectionItemID}}/SessionName
        /// </summary>
        [XmlAttribute]
        [DisplayName("Collection ID")]
        [Description("The id of the collection to import")]
        public string CollectionID
        {
            get { return m_CollectionID; }
            set
            {
                UpdateField(ref m_CollectionID, value, "CollectionID");
            }
        }

        private string m_CollectionLocation = string.Empty;

        /// <summary>
        /// The URL or FilePath of the collection. Will read in the file at this location, and insert the
        /// SessionData included in that file.
        /// </summary>
        [XmlAttribute]
        [DisplayName("Collection Location")]
        [Description("The URL or File Path of the session XML file to import")]
        public string CollectionLocation
        {
            get { return m_CollectionLocation; }
            set
            {
                UpdateField(ref m_CollectionLocation, value, "CollectionLocation");
            }
        }


        [XmlAttribute]
        [DisplayName("Remote Path")]
        [Description("Remote Path used in file transfer")]
        public string RemotePath { get; set; }

        [XmlAttribute]
        [DisplayName("Local Path")]
        [Description("Local path used in file transfer")]
        public string LocalPath { get; set; }


        /// <summary>Construct a new session data object</summary>
        /// <param name="sessionName">A string representing the name of the session</param>
        /// <param name="hostName">The hostname or ip address of the remote host</param>
        /// <param name="port">The port on the remote host</param>
        /// <param name="protocol">The protocol to use when connecting to the remote host</param>
        /// <param name="sessionConfig">the name of the saved configuration settings from putty to use</param>
        public SessionData(string sessionName, string hostName, int port, ConnectionProtocol protocol, string sessionConfig)
        {
            SessionName = sessionName;
            Host = hostName;
            Port = port;
            Proto = protocol;
            PuttySession = sessionConfig;
        }
        
        /// <summary>Default constructor, instantiate a new <seealso cref="SessionData"/> object</summary>
        public SessionData()
        {

        }

        private void UpdateField<T>(ref T Field, T NewValue, string PropertyName)
        {
            if (!EqualityComparer<T>.Default.Equals(Field, NewValue))
            {
                Object NewValueObj = NewValue;
                bool CancelChange = false;
                if (OnPropertyChanging != null)
                    OnPropertyChanging(this, PropertyName, NewValueObj, ref CancelChange);
                if (!CancelChange)
                {
                    Field = NewValue;
                    if (OnPropertyChanged != null)
                        OnPropertyChanged(this, PropertyName);
                }
            }
        }

        /// <summary>Read any existing saved sessions from the registry, decode and populate a list containing the data</summary>
        /// <returns>A list containing the configuration entries retrieved from the registry</returns>
        public static List<SessionData> LoadSessionsFromRegistry()
        {
            Log.Info("LoadSessionsFromRegistry...");
            List<SessionData> sessionList = new List<SessionData>();
            RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Jim Radford\SuperPuTTY\Sessions");
            if (key != null)
            {
                string[] sessionKeys = key.GetSubKeyNames();
                foreach (string session in sessionKeys)
                {
                    SessionData sessionData = new SessionData();
                    RegistryKey itemKey = key.OpenSubKey(session);
                    if (itemKey != null)
                    {
                        sessionData.Host = (string)itemKey.GetValue("Host", "");
                        sessionData.Port = (int)itemKey.GetValue("Port", 22);
                        sessionData.Proto = (ConnectionProtocol)Enum.Parse(typeof(ConnectionProtocol), (string)itemKey.GetValue("Proto", "SSH"));
                        sessionData.PuttySession = (string)itemKey.GetValue("PuttySession", "Default Session");
                        sessionData.SessionName = session;
                        sessionData.SessionId = (string)itemKey.GetValue("SessionId", session);
                        sessionData.Username = (string)itemKey.GetValue("Login", "");
                        sessionData.LastDockstate = (DockState)itemKey.GetValue("Last Dock", DockState.Document);
                        sessionData.AutoStartSession = bool.Parse((string)itemKey.GetValue("Auto Start", "False"));
                        sessionData.RemotePath = (string)itemKey.GetValue("RemotePath", "");
                        sessionData.LocalPath = (string)itemKey.GetValue("LocalPath", "");
                        sessionData.Note = (string)itemKey.GetValue("Note", "");
                        sessionList.Add(sessionData);
                    }
                }
            }
            return sessionList;
        }

        private const int MaxCollectionDepth = 5;
        private const long MaxSessionFileBytes = 4 * 1024 * 1024; // 4 MB

        /// <summary>Load session configuration data from the specified XML file</summary>
        /// <param name="location">The filename or URL containing the settings</param>
        public static List<SessionData> LoadSessionsFromFile(string location)
        {
            return LoadSessionsFromFile(location, 0, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        private static List<SessionData> LoadSessionsFromFile(string location, int depth, HashSet<string> visited)
        {
            List<SessionData> sessions = new List<SessionData>();

            if (string.IsNullOrEmpty(location))
            {
                return sessions;
            }

            if (depth > MaxCollectionDepth)
            {
                Log.WarnFormat("Could not load sessions, maximum collection nesting depth exceeded. file={0}", location);
                return sessions;
            }

            // track the current collection path so only true cycles are rejected
            // (the key is removed again on return, so shared/diamond references still load)
            string visitKey = location.Trim();
            if (!visited.Add(visitKey))
            {
                Log.WarnFormat("Could not load sessions, collection cycle detected. file={0}", location);
                return sessions;
            }
            try
            {
                return LoadSessionsFromFileChecked(location, depth, visited, visitKey, sessions);
            }
            finally
            {
                visited.Remove(visitKey);
            }
        }

        private static List<SessionData> LoadSessionsFromFileChecked(
            string location, int depth, HashSet<string> visited, string visitKey, List<SessionData> sessions)
        {
            WorkaroundCygwinBug();
            XmlSerializer s = new XmlSerializer(sessions.GetType());
            // session files don't need DTDs
            XmlReaderSettings xmlSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxSessionFileBytes
            };

            if (SecurityHelper.IsHttpUrl(location))
            {
                if (!ConfirmRemoteCollection(location))
                {
                    Log.WarnFormat("User declined loading remote session collection: {0}", location);
                    return sessions;
                }
                try
                {
                    var uri = new Uri(location);
                    HttpWebRequest req = WebRequest.CreateHttp(uri);
                    req.Timeout = 10000;
                    req.ReadWriteTimeout = 10000;
                    // follow redirects (e.g. http -> https); size/time limits still apply
                    using (var response = req.GetResponse())
                    using (Stream stream = response.GetResponseStream())
                    using (StreamReader r = new StreamReader(ReadLimited(stream, MaxSessionFileBytes)))
                    using (XmlReader xr = XmlReader.Create(r, xmlSettings))
                    {
                        sessions = (List<SessionData>)s.Deserialize(xr);
                    }
                    Log.InfoFormat("Loaded {0} sessions from {1}", sessions.Count, location);

                    //convert any relative paths to absolute paths based on the URL of the parent file
                    foreach(var session in sessions)
                    {
                        if(!string.IsNullOrEmpty(session.SPSLFileName))
                        {
                            session.SPSLFileName = new Uri(uri, session.SPSLFileName).ToString();
                        }
                        
                        if(!string.IsNullOrEmpty(session.CollectionLocation))
                        {
                            session.CollectionLocation = new Uri(uri, session.CollectionLocation).ToString();
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.WarnFormat("Could not load sessions, URL did not return a success status code. file={0}, error={1}",
                        location, ex.Message);
                }
            }
            else
            {
                if (location.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    location = location.Substring("file://".Length);
                }

                if (SecurityHelper.IsUncPath(location))
                {
                    Log.WarnFormat("Could not load sessions, UNC/network paths are not allowed. file={0}", location);
                    return sessions;
                }

                if (File.Exists(location))
                {
                    try
                    {
                        FileInfo info = new FileInfo(location);
                        if (info.Length > MaxSessionFileBytes)
                        {
                            Log.WarnFormat("Could not load sessions, file is too large ({0} bytes). file={1}",
                                info.Length, location);
                            return sessions;
                        }
                        using (StreamReader r = new StreamReader(location))
                        using (XmlReader xr = XmlReader.Create(r, xmlSettings))
                        {
                            sessions = (List<SessionData>)s.Deserialize(xr);
                        }
                        Log.InfoFormat("Loaded {0} sessions from {1}", sessions.Count, location);
                    }
                    catch (Exception ex)
                    {
                        Log.WarnFormat("Could not load sessions from file. file={0}, error={1}", location, ex.Message);
                        sessions = new List<SessionData>();
                    }
                }
                else
                {
                    Log.WarnFormat("Could not load sessions, file doesn't exist.  file={0}", location);
                }
            }

            //If there are any collections specified, then load those in now
            for(var i = 0; i < sessions.Count; i++)
            {
                if(!string.IsNullOrEmpty(sessions[i].CollectionLocation))
                {
                    var collectionLocation = sessions[i].CollectionLocation;
                    var collectionName = sessions[i].CollectionID;

                    if(!string.IsNullOrEmpty(collectionName))
                    {
                        collectionName = collectionName.Trim('/');
                    }

                    var sessionsToAdd = LoadSessionsFromFile(collectionLocation, depth + 1,
                        visited);

                    sessions.RemoveAt(i);

                    foreach (var session in sessionsToAdd)
                    {
                        if(!string.IsNullOrEmpty(collectionName))
                        {
                            session.SessionId = collectionName + "/" + session.SessionId.TrimStart('/');
                        }

                        sessions.Insert(i++, session);
                    }

                    i--;
                }
            }

            return sessions;
        }

        private static bool ConfirmRemoteCollection(string location)
        {
            // ask before loading a collection over the network
            DialogResult result = MessageBox.Show(
                "SuperPuTTY is loading a session collection from a remote location:\n\n" + location +
                "\n\nDo you want to allow this network request? Only continue if you trust this source.",
                "Confirm Remote Session Collection",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            return result == DialogResult.Yes;
        }

        private static Stream ReadLimited(Stream source, long maxBytes)
        {
            // read the stream but stop if it gets bigger than maxBytes
            MemoryStream buffer = new MemoryStream();
            byte[] chunk = new byte[8192];
            long total = 0;
            int read;
            while ((read = source.Read(chunk, 0, chunk.Length)) > 0)
            {
                total += read;
                if (total > maxBytes)
                {
                    throw new InvalidDataException("Response exceeded maximum allowed size.");
                }
                buffer.Write(chunk, 0, read);
            }
            buffer.Position = 0;
            return buffer;
        }

        /// <summary>Load session configuration data from files located in a specified folder</summary>
        /// <param name="folderName">The folder containing the settings files</param>
        public static List<SessionData> LoadSessionsFromFolder(string folderName)
        {
            List<SessionData> sessions = new List<SessionData>();
            if (Directory.Exists(folderName))
            {
				var sessionFiles = Directory.EnumerateFiles(folderName, "*");
                foreach (string sessionFile in sessionFiles)
                {
                    string sessionName = HttpUtility.UrlDecode(Path.GetFileName(sessionFile));
                    SessionData sessionData = new SessionData();
                    Hashtable sessionInfoKv = new Hashtable();
                    foreach (string cfgLine in File.ReadLines(sessionFile))
                    {
                        char[] sep = new char[] {'\\'};
                        string[] cfgData = cfgLine.Split(sep, 2);
                        if (cfgData.Length == 2)
                            sessionInfoKv[cfgData[0]] = cfgData[1].TrimEnd(sep);
                    }

                    try
                    {
                        sessionData.Host = sessionInfoKv.ContainsKey("HostName") ? (string)sessionInfoKv["HostName"] : "";
                        sessionData.Port = sessionInfoKv.ContainsKey("PortNumber") ? Int32.Parse((string)sessionInfoKv["PortNumber"]) : 22;
                        sessionData.Proto = (ConnectionProtocol)Enum.Parse(typeof(ConnectionProtocol), sessionInfoKv.ContainsKey("Protocol") ? ((string)sessionInfoKv["Protocol"]).ToUpper() : "SSH");
                        sessionData.PuttySession = sessionName;
                        sessionData.SessionName = sessionName;
                        sessionData.SessionId = sessionName;
                        sessionData.Username = sessionInfoKv.ContainsKey("UserName") ? (string)sessionInfoKv["UserName"] : "";
                        sessionData.LastDockstate = DockState.Document;
                        sessionData.AutoStartSession = false;
                        sessionData.RemotePath = "";
                        sessionData.LocalPath = "";
                        sessionData.Note = "";
                        sessions.Add(sessionData);
                    }
                    catch (Exception)
                    {
                        Log.WarnFormat("Could not load session {0}", sessionName);
                    }
                }
                Log.InfoFormat("Loaded {0} sessions from {1}", sessions.Count, folderName);
            }
            else
            {
                Log.WarnFormat("Could not load sessions, folder doesn't exist.  folder={0}", folderName);
            }
            return sessions;
        }

        static void WorkaroundCygwinBug()
        {
            try
            {
                // work around known bug with cygwin
                Dictionary<string, string> envVars = new Dictionary<string, string>();
                foreach (DictionaryEntry de in Environment.GetEnvironmentVariables())
                {
                    string envVar = (string) de.Key;
                    if (envVars.ContainsKey(envVar.ToUpper()))
                    {
                        // duplicate found... (e.g. TMP and tmp)
                        Log.DebugFormat("Clearing duplicate envVariable, {0}", envVar);
                        Environment.SetEnvironmentVariable(envVar, null);
                        continue;
                    }
                    envVars.Add(envVar.ToUpper(), envVar);
                }

            }
            catch (Exception ex)
            {
                Log.WarnFormat("Error working around cygwin issue: {0}", ex.Message);
            }
        }

        /// <summary>Save session configuration to the specified XML file</summary>
        /// <param name="sessions">A List containing the session configuration data</param>
        /// <param name="fileName">A path to a filename to save the data in</param>
        public static void SaveSessionsToFile(List<SessionData> sessions, string fileName)
        {
            Log.InfoFormat("Saving {0} sessions to {1}", sessions.Count, fileName);

            BackUpFiles(fileName, 20);

            // sort and save file
            sessions.Sort();
            XmlSerializer s = new XmlSerializer(sessions.GetType());
            using (TextWriter w = new StreamWriter(fileName))
            {
                s.Serialize(w, sessions);
            }
        }

        private static void BackUpFiles(string fileName, int count)
        {
            if (File.Exists(fileName) && count > 0)
            {
                try
                {
                    // backup
                    string fileBaseName = Path.GetFileNameWithoutExtension(fileName);
                    string dirName = Path.GetDirectoryName(fileName);
                    string backupName = Path.Combine(dirName, string.Format("{0}.{1:yyyyMMdd_hhmmss}.XML", fileBaseName, DateTime.Now));
                    File.Copy(fileName, backupName, true);

                    // limit last count saves
                    List<string> oldFiles = new List<string>(Directory.GetFiles(dirName, fileBaseName + ".*.XML"));
                    oldFiles.Sort();
                    oldFiles.Reverse();
                    if (oldFiles.Count > count)
                    {
                        for (int i = 20; i < oldFiles.Count; i++)
                        {
                            Log.InfoFormat("Cleaning up old file, {0}", oldFiles[i]);
                            File.Delete(oldFiles[i]);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("Error backing up files", ex);
                }
            }
        }

        public int CompareTo(object obj)
        {
            SessionData s = obj as SessionData;
            return s == null ? 1 : this.SessionId.CompareTo(s.SessionId);
        }

        public static string CombineSessionIds(string parent, string child) 
        {
            if (parent == null && child == null)
            {
                return null;
            } 
            else if (child == null) 
            {
                return parent;
            }
            else if (parent == null)
            {
                return child;
            }
            else
            {
                return parent + "/" + child;
            }
        }

        public static string GetSessionNameFromId(string sessionId)
        {
            string[] parts = GetSessionNameParts(sessionId);
            return parts.Length > 0 ? parts[parts.Length - 1] : sessionId;
        }

        /// <summary>Split the SessionID into its parent/child parts</summary>
        /// <param name="sessionId">The SessionID</param>
        /// <returns>A string array containing the individual path components</returns>
        public static string[] GetSessionNameParts(string sessionId)
        {
            return sessionId.Split('/');
        }

        /// <summary>Get the parent ID of the specified session</summary>
        /// <param name="sessionId">the ID of the session</param>
        /// <returns>A string containing the parent sessions ID</returns>
        public static string GetSessionParentId(string sessionId)
        {
            string parentPath = null;
            if (sessionId != null)
            {
                int idx = sessionId.LastIndexOf('/');
                if (idx != -1)
                {
                    parentPath = sessionId.Substring(0, idx);
                }
            }
            return parentPath;
        }

        /// <summary>Create a deep copy of the SessionData object</summary>
        /// <returns>A clone of the <seealso cref="SessionData"/> object</returns>
        public object Clone()
        {
            SessionData session = new SessionData();
            session.CopyFrom(this);
            
            return session;
        }

        public void CopyFrom(SessionData SessionToCopy)
        {
            if (SessionToCopy == null)
                return;

            foreach (PropertyInfo pi in SessionToCopy.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (pi.CanWrite)
                {
                    pi.SetValue(this, pi.GetValue(SessionToCopy, null), null);
                }
            }
        }

        /// <summary>Return a string containing a uri to the protocol://host:port of this sesssions defined host</summary>
        /// <returns>A string in uri format containing connection information to this sessions host</returns>
        public override string ToString()
        {
            if (this.Proto == ConnectionProtocol.Cygterm || this.Proto == ConnectionProtocol.Mintty)
            {
                return string.Format("{0}://{1}", this.Proto.ToString().ToLower(), this.Host);
            }

            if (this.Proto == ConnectionProtocol.VNC || this.Proto == ConnectionProtocol.RDP)
            {
                if (this.Port == 0)
                    return string.Format("{0}://{1}", this.Proto.ToString().ToLower(), this.Host);
                else
                    return string.Format("{0}://{1}::{2}", this.Proto.ToString().ToLower(), this.Host, this.Port);
            }

            StringBuilder builder = new StringBuilder();
            builder.Append(this.Proto.ToString().ToLower());
            builder.Append("://");
            builder.Append(this.Username.Length > 0 ? this.Username + "@": "");
            builder.Append(this.Host);
            builder.Append(":");
            builder.Append(this.Port);

            if (this.Note != null && this.Note.Length > 0)
            {
                builder.Append(Environment.NewLine);
                builder.Append(this.Note);
            }

            return builder.ToString();
        }

        class PuttySessionConverter : StringConverter
        {
            public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
            {
                return true;
            }
            public override TypeConverter.StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
            {
                return new StandardValuesCollection(PuttyDataHelper.GetSessionNames());
            }

            public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
            {
                return true;
            }
        }

        class ImageKeyConverter : StringConverter
        {
            public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
            {
                return true;
            }
            public override TypeConverter.StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
            {
                return new StandardValuesCollection(SuperPuTTY.Images.Images.Keys);
            }

            public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
            {
                return true;
            }
            
        }

        class ImageKeyEditor : UITypeEditor
        {
            public override bool GetPaintValueSupported(ITypeDescriptorContext context)
            {
                return true;
            }

            public override void PaintValue(PaintValueEventArgs e)
            {
                string ImageKey = e.Value.ToString();
                Image img = SuperPuTTY.Images.Images[ImageKey];

                if (img == null)
                    return;

                Rectangle destRect = new Rectangle(e.Bounds.X, e.Bounds.Y, e.Bounds.Height, e.Bounds.Height);
                e.Graphics.DrawImage(img, destRect);
                e.Graphics.ExcludeClip(e.Bounds);
            }
        }
    }
}

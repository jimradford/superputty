/*
 * https://github.com/jimradford/superputty/blob/master/License.txt
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using log4net;
using SuperPutty;
using SuperPutty.Data;
using SuperPutty.Utils;

namespace SuperPuTTY.Scripting
{
    /// <summary>SuperPuTTY Scripting Language</summary>
    public class SPSL
    {
        private static readonly ILog Log = LogManager.GetLogger(typeof(SPSL));

        /// <summary>Holds the Key and associate Key entry</summary>
        private class SPSLFunction
        {
            internal string command;
            internal Func<string, CommandData> function;

            public SPSLFunction(string cmd, Func<string, CommandData> func)
            {
                command = cmd;
                function = func;
            }
        }

        /// <summary>Available SPSL Functions and their associated handlers</summary>
        private static SPSLFunction[] keywords = new SPSLFunction[]
        {
            new SPSLFunction("SENDKEY", Commands.SendKeyHandler),
            new SPSLFunction("OPENSESSION", Commands.OpenSessionHandler),
            new SPSLFunction("CLOSESESSION", Commands.CloseSessionHandler),
            new SPSLFunction("SENDCHAR", Commands.SendCharHandler),
            new SPSLFunction("SENDLINE", Commands.SendLineHandler),
            new SPSLFunction("SLEEP", Commands.SleepHandler),
            new SPSLFunction("PROMPT", Commands.PromptHandler),
            new SPSLFunction("PWDPROMPT", Commands.PrivatePromptHandler)
        };

        /// <summary>Try to parse a script line into commands and arguments</summary>
        /// <param name="line">The line to parse</param>
        /// <param name="commandData">A <seealso cref="CommandData"/> object with commands and keystrokes</param>
        /// <returns>true on success, false on failure, CommandData will be null for commands not requiring data to be sent</returns>        
        public static bool TryParseScriptLine(String line, out CommandData commandData)
        {
            commandData = null;
            if (string.IsNullOrEmpty(line)
                || line.StartsWith("#")) // a comment line, ignore
            {
                return false;
            }


            string command = string.Empty;
            string args = string.Empty;

            int index = line.IndexOf(' ');
            if (index > 0)
            {
                command = line.Substring(0, index);
                args = line.Substring(index + 1).TrimEnd();
            }
            else
            {
                command = line.ToUpperInvariant().TrimEnd();
            }

            // lookup command and execute action associated with it.                
            Func<String, CommandData> spslCommand = MatchCommand(command);
            if (spslCommand != null)
            {
                commandData = spslCommand(args);
                return true;
            }
            else
            {
                Log.WarnFormat("Command {0} Not Supported", command);
                return false;
            }
        }

        private static readonly Regex VarPattern = new Regex(@"<%=?\s*Var\((.+?)\)\s*%>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SplitSuffixPattern = new Regex(@"^(?<key>.+?)\.Split\((?<delim>[^)]+)\)\[(?<index>\d+)\]$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static string GetSessionProperty(SessionData session, string key)
        {
            switch (key.Trim().ToLowerInvariant())
            {
                case "session.name":
                    return session.SessionName ?? string.Empty;
                case "session.id":
                    return session.SessionId ?? string.Empty;
                case "session.hostname":
                case "session.host":
                    return session.Host ?? string.Empty;
                case "session.port":
                    return session.Port.ToString();
                case "session.proto":
                case "session.protocol":
                    return session.Proto.ToString();
                case "session.username":
                    return session.Username ?? string.Empty;
                case "session.puttysession":
                    return session.PuttySession ?? string.Empty;
                default:
                    return null;
            }
        }

        /// <summary>Resolve SPSL placeholders such as &lt;%Var(Session.Name)%&gt; or &lt;%Var(Session.Name.Split(--)[1])%&gt; against a session.</summary>
        public static string ResolveVariables(string text, SessionData session)
        {
            if (string.IsNullOrEmpty(text) || session == null)
            {
                return text;
            }

            return VarPattern.Replace(text, match =>
            {
                string expr = match.Groups[1].Value.Trim();
                Match splitMatch = SplitSuffixPattern.Match(expr);
                if (splitMatch.Success)
                {
                    string baseValue = GetSessionProperty(session, splitMatch.Groups["key"].Value);
                    if (baseValue == null)
                    {
                        return match.Value;
                    }

                    string delim = splitMatch.Groups["delim"].Value;
                    int index;
                    if (!int.TryParse(splitMatch.Groups["index"].Value, out index))
                    {
                        return match.Value;
                    }

                    string[] parts = baseValue.Split(new[] { delim }, StringSplitOptions.None);
                    return (index >= 0 && index < parts.Length) ? parts[index] : string.Empty;
                }

                string value = GetSessionProperty(session, expr);
                return value ?? match.Value;
            });
        }

        private sealed class IfFrame
        {
            public bool ParentActive;
            public bool BranchMatched;
            public bool CurrentActive;
        }

        private static string StripQuotes(string s)
        {
            s = s.Trim();
            if (s.Length >= 2 && ((s[0] == '"' && s[s.Length - 1] == '"') || (s[0] == '\'' && s[s.Length - 1] == '\'')))
            {
                return s.Substring(1, s.Length - 2);
            }
            return s;
        }

        private static bool EvaluateAtom(string atom)
        {
            atom = atom.Trim();
            Match m;

            m = Regex.Match(atom, @"^(?<left>.+?)\s+NOT\s+CONTAINS\s+(?<right>.+)$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string left = StripQuotes(m.Groups["left"].Value);
                string right = StripQuotes(m.Groups["right"].Value);
                return left.IndexOf(right, StringComparison.OrdinalIgnoreCase) < 0;
            }

            m = Regex.Match(atom, @"^(?<left>.+?)\s+CONTAINS\s+(?<right>.+)$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string left = StripQuotes(m.Groups["left"].Value);
                string right = StripQuotes(m.Groups["right"].Value);
                return left.IndexOf(right, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            m = Regex.Match(atom, @"^(?<left>.+?)\s+NOT\s+IN\s*\((?<list>[^)]*)\)$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string left = StripQuotes(m.Groups["left"].Value);
                string[] items = m.Groups["list"].Value.Split(',');
                return !items.Any(item => string.Equals(left, StripQuotes(item), StringComparison.OrdinalIgnoreCase));
            }

            m = Regex.Match(atom, @"^(?<left>.+?)\s+IN\s*\((?<list>[^)]*)\)$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string left = StripQuotes(m.Groups["left"].Value);
                string[] items = m.Groups["list"].Value.Split(',');
                return items.Any(item => string.Equals(left, StripQuotes(item), StringComparison.OrdinalIgnoreCase));
            }

            m = Regex.Match(atom, @"^(?<left>.+?)\s*!=\s*(?<right>.+)$");
            if (m.Success)
            {
                return !string.Equals(StripQuotes(m.Groups["left"].Value), StripQuotes(m.Groups["right"].Value), StringComparison.OrdinalIgnoreCase);
            }

            m = Regex.Match(atom, @"^(?<left>.+?)\s*==\s*(?<right>.+)$");
            if (m.Success)
            {
                return string.Equals(StripQuotes(m.Groups["left"].Value), StripQuotes(m.Groups["right"].Value), StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        /// <summary>Evaluate an IF/ELIF condition expression against a session.</summary>
        public static bool EvaluateCondition(string condition, SessionData session)
        {
            string resolved = ResolveVariables(condition, session);
            string[] orParts = Regex.Split(resolved, @"\s+OR\s+", RegexOptions.IgnoreCase);
            foreach (string orPart in orParts)
            {
                string[] andParts = Regex.Split(orPart, @"\s+AND\s+", RegexOptions.IgnoreCase);
                if (andParts.All(EvaluateAtom))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Execute parsed SPSL lines with IF/ELIF/ELSE/ENDIF and variable substitution.</summary>
        public static void ExecuteLines(string[] scriptlines, SessionData session, Action<CommandData> dispatch)
        {
            Stack<IfFrame> stack = new Stack<IfFrame>();
            foreach (string rawLine in scriptlines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
                {
                    continue;
                }

                if (line.StartsWith("IF ", StringComparison.OrdinalIgnoreCase))
                {
                    bool parentActive = stack.Count == 0 || stack.Peek().CurrentActive;
                    bool cond = parentActive && EvaluateCondition(line.Substring(3), session);
                    stack.Push(new IfFrame { ParentActive = parentActive, BranchMatched = cond, CurrentActive = cond });
                    continue;
                }

                if (line.StartsWith("ELIF ", StringComparison.OrdinalIgnoreCase))
                {
                    if (stack.Count > 0)
                    {
                        IfFrame top = stack.Peek();
                        if (!top.ParentActive || top.BranchMatched)
                        {
                            top.CurrentActive = false;
                        }
                        else
                        {
                            bool cond = EvaluateCondition(line.Substring(5), session);
                            top.BranchMatched = cond;
                            top.CurrentActive = cond;
                        }
                    }
                    continue;
                }

                if (string.Equals(line, "ELSE", StringComparison.OrdinalIgnoreCase))
                {
                    if (stack.Count > 0)
                    {
                        IfFrame top = stack.Peek();
                        top.CurrentActive = top.ParentActive && !top.BranchMatched;
                        top.BranchMatched = true;
                    }
                    continue;
                }

                if (string.Equals(line, "ENDIF", StringComparison.OrdinalIgnoreCase))
                {
                    if (stack.Count > 0)
                    {
                        stack.Pop();
                    }
                    continue;
                }

                if (stack.Count == 0 || stack.Peek().CurrentActive)
                {
                    CommandData command;
                    TryParseScriptLine(line, out command);
                    if (command != null)
                    {
                        dispatch(command.WithResolvedVariables(session));
                    }
                }
            }
        }

        /// <summary>Execute a SPSL script Async</summary>
        /// <param name="scriptArgs">A <seealso cref="ExecuteScriptEventArgs"/> object containing the script to execute and parameters</param>
        public static void BeginExecuteScript(ExecuteScriptEventArgs scriptArgs)
        {
            string[] scriptlines = scriptArgs.Script.Split('\n');
            if (scriptlines.Length > 0
                && scriptArgs.IsSPSL)
            {
                new System.Threading.Thread(delegate ()
                {
                    int handle = scriptArgs.Handle.ToInt32();
                    ExecuteLines(scriptlines, scriptArgs.Session, command => command.SendToTerminal(handle));
                }).Start();
            }
        }

        /// <summary>Find Valid spsl script commands from lookup table and retrieve the Function to execute</summary>
        /// <param name="command">the SPSL command to lookup</param>
        /// <returns>The Function associated with the command or null of the command is invalid</returns>
        private static Func<string, CommandData> MatchCommand(string command)
        {
            return (from t 
                    in keywords
                    where String.Equals(t.command, command, StringComparison.OrdinalIgnoreCase)
                    select t.function).FirstOrDefault();
        }
    }
}

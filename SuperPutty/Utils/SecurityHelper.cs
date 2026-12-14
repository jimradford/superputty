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
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SuperPutty.Utils
{
    /// <summary>Helper methods for quoting process arguments and validating session input</summary>
    public static class SecurityHelper
    {
        private static readonly Regex HostRegex = new Regex(@"^[A-Za-z0-9._:\[\]\-]+$", RegexOptions.Compiled);

        /// <summary>Reject control characters (NUL, CR, LF, etc.)</summary>
        public static void EnsureNoControlCharacters(string value, string parameterName)
        {
            if (value == null)
            {
                return;
            }
            foreach (char c in value)
            {
                if (c < 0x20 || c == 0x7f)
                {
                    throw new ArgumentException("Invalid control character in " + parameterName + ".");
                }
            }
        }

        /// <summary>Validate a host name or IP before passing it to an external process</summary>
        public static string ValidateHost(string host)
        {
            if (string.IsNullOrEmpty(host))
            {
                return host;
            }
            // reject option-like values and anything that isn't a valid host/IP
            if (host.StartsWith("-") || !HostRegex.IsMatch(host))
            {
                throw new ArgumentException("Invalid host name or address: " + host);
            }
            return host;
        }

        /// <summary>Validate a user name before passing it to an external process</summary>
        public static string ValidateUsername(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                return username;
            }
            EnsureNoControlCharacters(username, "username");
            if (username.StartsWith("-") ||
                username.IndexOf('"') >= 0 ||
                username.IndexOf('@') >= 0 ||
                username.IndexOf('%') >= 0 ||
                username.IndexOf(' ') >= 0 ||
                username.IndexOf('\t') >= 0)
            {
                throw new ArgumentException("Invalid user name: " + username);
            }
            return username;
        }

        /// <summary>Quote an argument using the standard Windows command line rules</summary>
        public static string Quote(string value)
        {
            if (value == null)
            {
                value = string.Empty;
            }
            EnsureNoControlCharacters(value, "argument");

            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in value)
            {
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    if (backslashes > 0)
                    {
                        sb.Append('\\', backslashes);
                        backslashes = 0;
                    }
                    sb.Append(c);
                }
            }
            if (backslashes > 0)
            {
                sb.Append('\\', backslashes * 2);
            }
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>Validate and quote an argument</summary>
        public static string QuoteChecked(string value, string parameterName)
        {
            EnsureNoControlCharacters(value, parameterName);
            return Quote(value);
        }

        /// <summary>Check if the path is a UNC/network path</summary>
        public static bool IsUncPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }
            string trimmed = path.TrimStart();
            if (trimmed.StartsWith(@"\\") || trimmed.StartsWith("//"))
            {
                return true;
            }
            return false;
        }

        /// <summary>Check if the location is an http/https URL</summary>
        public static bool IsHttpUrl(string location)
        {
            return !string.IsNullOrEmpty(location) &&
                Regex.IsMatch(location, @"^https?:\/\/", RegexOptions.IgnoreCase);
        }

        /// <summary>Check if the name is a valid layout file name</summary>
        public static bool IsValidLayoutName(string name, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(name) || name.Trim().Length == 0)
            {
                error = "Layout name cannot be empty";
                return false;
            }
            if (name != name.Trim())
            {
                error = "Layout name cannot start or end with whitespace";
                return false;
            }
            if (name == "." || name == ".." || name.EndsWith("."))
            {
                error = "Invalid layout name";
                return false;
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in name)
            {
                if (c < 0x20 || c == 0x7f || Array.IndexOf(invalid, c) >= 0 ||
                    c == '/' || c == '\\' || c == ':' || c == '*' || c == '?' ||
                    c == '"' || c == '<' || c == '>' || c == '|')
                {
                    error = "Layout name contains invalid characters";
                    return false;
                }
            }

            // reject Windows reserved device names
            string baseName = name.Split('.')[0].ToUpperInvariant();
            if (baseName == "CON" || baseName == "PRN" || baseName == "AUX" || baseName == "NUL" ||
                Regex.IsMatch(baseName, @"^(COM|LPT)[1-9]$"))
            {
                error = "Layout name is a reserved device name";
                return false;
            }
            return true;
        }
    }
}

using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace RustysExternalPopup.Core
{
    public static class MessageParser
    {
        public static bool TryParseJson(string json, out PopupMessage message, out string error)
        {
            message = null;
            error = String.Empty;

            if (String.IsNullOrWhiteSpace(json))
            {
                error = "JSON body is empty.";
                return false;
            }

            try
            {
                var serializer = new DataContractJsonSerializer(typeof(PopupMessage));
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    message = (PopupMessage)serializer.ReadObject(stream);
                }
            }
            catch (Exception ex)
            {
                error = "Invalid JSON: " + ex.Message;
                return false;
            }

            return Validate(message, out error);
        }

        public static bool TryParseGetMessage(string target, out PopupMessage message, out string error)
        {
            message = null;
            error = String.Empty;

            if (String.IsNullOrEmpty(target))
            {
                error = "Request target is empty.";
                return false;
            }

            int queryStart = target.IndexOf('?');
            if (queryStart < 0 || queryStart == target.Length - 1)
            {
                error = "Missing msg query parameter.";
                return false;
            }

            string query = target.Substring(queryStart + 1);
            string[] parts = query.Split('&');
            for (int i = 0; i < parts.Length; i++)
            {
                string[] pair = parts[i].Split(new[] { '=' }, 2);
                string key = UrlDecode(pair[0]);
                if (!String.Equals(key, "msg", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string value = pair.Length > 1 ? UrlDecode(pair[1]) : String.Empty;
                message = new PopupMessage { Message = value };
                return Validate(message, out error);
            }

            error = "Missing msg query parameter.";
            return false;
        }

        private static bool Validate(PopupMessage message, out string error)
        {
            if (message == null)
            {
                error = "Message payload is empty.";
                return false;
            }

            if (String.IsNullOrWhiteSpace(message.Message))
            {
                error = "The message field is required.";
                return false;
            }

            error = String.Empty;
            return true;
        }

        private static string UrlDecode(string value)
        {
            if (value == null)
            {
                return String.Empty;
            }

            return Uri.UnescapeDataString(value.Replace("+", " "));
        }
    }
}

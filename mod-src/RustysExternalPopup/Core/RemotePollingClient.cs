using System;
using System.IO;
using System.Net;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;

namespace RustysExternalPopup.Core
{
    public sealed class RemotePollingClient : IDisposable
    {
        private readonly string _url;
        private readonly int _intervalSeconds;
        private readonly string _authToken;
        private readonly Action<PopupMessage> _onMessage;
        private readonly Action<string> _log;
        private readonly DeduplicationCache _deduplicationCache = new DeduplicationCache(256);
        private Thread _thread;
        private volatile bool _running;

        public RemotePollingClient(string url, int intervalSeconds, string authToken, Action<PopupMessage> onMessage, Action<string> log)
        {
            _url = url;
            _intervalSeconds = Math.Max(1, intervalSeconds);
            _authToken = authToken;
            _onMessage = onMessage;
            _log = log;
        }

        public void Start()
        {
            if (_running)
            {
                return;
            }

            if (String.IsNullOrWhiteSpace(_url))
            {
                throw new InvalidOperationException("Remote polling URL is empty.");
            }

            _running = true;
            _thread = new Thread(PollLoop);
            _thread.IsBackground = true;
            _thread.Name = "RustysExternalPopup.RemotePollingClient";
            _thread.Start();
        }

        public void Stop()
        {
            _running = false;
        }

        public void Dispose()
        {
            Stop();
        }

        public static bool TryParseResponse(string json, out PopupMessage[] messages, out string error)
        {
            messages = new PopupMessage[0];
            error = String.Empty;

            if (String.IsNullOrWhiteSpace(json))
            {
                return true;
            }

            string trimmed = json.TrimStart();
            try
            {
                if (trimmed.StartsWith("[", StringComparison.Ordinal))
                {
                    var serializer = new DataContractJsonSerializer(typeof(PopupMessage[]));
                    using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        messages = (PopupMessage[])serializer.ReadObject(stream);
                    }
                }
                else
                {
                    PopupMessage message;
                    if (!MessageParser.TryParseJson(json, out message, out error))
                    {
                        messages = new PopupMessage[0];
                        return false;
                    }

                    messages = new[] { message };
                }
            }
            catch (Exception ex)
            {
                error = "Invalid remote response: " + ex.Message;
                return false;
            }

            for (int i = 0; i < messages.Length; i++)
            {
                if (messages[i] == null || String.IsNullOrWhiteSpace(messages[i].Message))
                {
                    error = "Remote response contains a message without message text.";
                    messages = new PopupMessage[0];
                    return false;
                }
            }

            return true;
        }

        private void PollLoop()
        {
            while (_running)
            {
                try
                {
                    PollOnce();
                }
                catch (Exception ex)
                {
                    Log("Remote polling error: " + ex.Message);
                }

                SleepInterval();
            }
        }

        private void PollOnce()
        {
            using (var client = new WebClient())
            {
                client.Encoding = Encoding.UTF8;
                if (!String.IsNullOrWhiteSpace(_authToken))
                {
                    client.Headers[HttpRequestHeader.Authorization] = "Bearer " + _authToken;
                }

                string json = client.DownloadString(_url);
                PopupMessage[] messages;
                string error;
                if (!TryParseResponse(json, out messages, out error))
                {
                    Log(error);
                    return;
                }

                for (int i = 0; i < messages.Length; i++)
                {
                    if (_deduplicationCache.ShouldAccept(messages[i]) && _onMessage != null)
                    {
                        _onMessage(messages[i]);
                    }
                }
            }
        }

        private void SleepInterval()
        {
            int total = _intervalSeconds * 10;
            for (int i = 0; i < total && _running; i++)
            {
                Thread.Sleep(100);
            }
        }

        private void Log(string message)
        {
            if (_log != null)
            {
                _log(message);
            }
        }
    }
}

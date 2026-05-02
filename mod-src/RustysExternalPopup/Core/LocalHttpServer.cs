using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace RustysExternalPopup.Core
{
    public sealed class LocalHttpServer : IDisposable
    {
        private readonly string _host;
        private readonly int _port;
        private readonly Action<PopupMessage> _onMessage;
        private readonly Action<string> _log;
        private TcpListener _listener;
        private Thread _thread;
        private volatile bool _running;

        public LocalHttpServer(string host, int port, Action<PopupMessage> onMessage, Action<string> log)
        {
            _host = host;
            _port = port;
            _onMessage = onMessage;
            _log = log;
        }

        public void Start()
        {
            if (_running)
            {
                return;
            }

            IPAddress address;
            if (!IPAddress.TryParse(_host, out address))
            {
                throw new InvalidOperationException("Invalid local HTTP host: " + _host);
            }

            _listener = new TcpListener(address, _port);
            _listener.Start();
            _running = true;
            _thread = new Thread(ListenLoop);
            _thread.IsBackground = true;
            _thread.Name = "RustysExternalPopup.LocalHttpServer";
            _thread.Start();
        }

        public void Stop()
        {
            _running = false;

            try
            {
                if (_listener != null)
                {
                    _listener.Stop();
                }
            }
            catch
            {
            }
        }

        public void Dispose()
        {
            Stop();
        }

        public static bool TryParsePopupRequest(string requestText, out PopupMessage message, out int statusCode, out string responseText)
        {
            message = null;
            statusCode = 400;
            responseText = "bad request";

            if (String.IsNullOrEmpty(requestText))
            {
                responseText = "empty request";
                return false;
            }

            int headerEnd = requestText.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            string headerText = headerEnd >= 0 ? requestText.Substring(0, headerEnd) : requestText;
            string body = headerEnd >= 0 ? requestText.Substring(headerEnd + 4) : String.Empty;
            string[] headerLines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
            if (headerLines.Length == 0)
            {
                responseText = "missing request line";
                return false;
            }

            string[] requestParts = headerLines[0].Split(' ');
            if (requestParts.Length < 2)
            {
                responseText = "invalid request line";
                return false;
            }

            string method = requestParts[0];
            string target = requestParts[1];
            string path = target;
            int queryStart = path.IndexOf('?');
            if (queryStart >= 0)
            {
                path = path.Substring(0, queryStart);
            }

            if (!String.Equals(path, "/popup", StringComparison.OrdinalIgnoreCase))
            {
                statusCode = 404;
                responseText = "not found";
                return false;
            }

            string error;
            if (String.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                bool parsed = MessageParser.TryParseGetMessage(target, out message, out error);
                statusCode = parsed ? 200 : 400;
                responseText = parsed ? "ok" : error;
                return parsed;
            }

            if (String.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
            {
                bool parsed = MessageParser.TryParseJson(body, out message, out error);
                statusCode = parsed ? 200 : 400;
                responseText = parsed ? "ok" : error;
                return parsed;
            }

            statusCode = 405;
            responseText = "method not allowed";
            return false;
        }

        private void ListenLoop()
        {
            while (_running)
            {
                try
                {
                    using (TcpClient client = _listener.AcceptTcpClient())
                    {
                        HandleClient(client);
                    }
                }
                catch (SocketException)
                {
                    if (_running)
                    {
                        Log("Local HTTP socket stopped unexpectedly.");
                    }
                }
                catch (Exception ex)
                {
                    Log("Local HTTP error: " + ex.Message);
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            client.ReceiveTimeout = 3000;
            client.SendTimeout = 3000;

            string requestText = ReadRequest(client.GetStream());
            PopupMessage message;
            int statusCode;
            string responseText;
            bool ok = TryParsePopupRequest(requestText, out message, out statusCode, out responseText);
            if (ok && _onMessage != null)
            {
                _onMessage(message);
            }

            byte[] response = BuildHttpResponse(statusCode, responseText);
            client.GetStream().Write(response, 0, response.Length);
        }

        private static string ReadRequest(NetworkStream stream)
        {
            var buffer = new byte[4096];
            var data = new MemoryStream();
            int contentLength = 0;

            while (true)
            {
                int count = stream.Read(buffer, 0, buffer.Length);
                if (count <= 0)
                {
                    break;
                }

                data.Write(buffer, 0, count);
                string text = Encoding.UTF8.GetString(data.ToArray());
                int headerEnd = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                if (headerEnd < 0)
                {
                    continue;
                }

                if (contentLength == 0)
                {
                    contentLength = ParseContentLength(text.Substring(0, headerEnd));
                }

                int bodyLength = Encoding.UTF8.GetByteCount(text.Substring(headerEnd + 4));
                if (bodyLength >= contentLength)
                {
                    return text;
                }
            }

            return Encoding.UTF8.GetString(data.ToArray());
        }

        private static int ParseContentLength(string headerText)
        {
            string[] lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }

                string name = lines[i].Substring(0, colon).Trim();
                if (!String.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int value;
                if (Int32.TryParse(lines[i].Substring(colon + 1).Trim(), out value))
                {
                    return value;
                }
            }

            return 0;
        }

        private static byte[] BuildHttpResponse(int statusCode, string responseText)
        {
            string reason = statusCode == 200 ? "OK" : "Error";
            string body = responseText ?? String.Empty;
            byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
            string header = "HTTP/1.1 " + statusCode + " " + reason + "\r\n"
                + "Content-Type: text/plain; charset=utf-8\r\n"
                + "Content-Length: " + bodyBytes.Length + "\r\n"
                + "Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            byte[] response = new byte[headerBytes.Length + bodyBytes.Length];
            Buffer.BlockCopy(headerBytes, 0, response, 0, headerBytes.Length);
            Buffer.BlockCopy(bodyBytes, 0, response, headerBytes.Length, bodyBytes.Length);
            return response;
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

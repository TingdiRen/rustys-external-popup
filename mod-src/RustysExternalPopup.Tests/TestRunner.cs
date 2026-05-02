using System;
using RustysExternalPopup.Core;

namespace RustysExternalPopup.Tests
{
    internal static class TestRunner
    {
        private static int _passed;
        private static int _failed;

        private static void Main()
        {
            Run("ParseJson accepts a valid popup message", ParseJsonAcceptsValidPopupMessage);
            Run("ParseJson accepts target", ParseJsonAcceptsTarget);
            Run("ParseJson rejects missing message", ParseJsonRejectsMissingMessage);
            Run("ParseJson rejects invalid JSON", ParseJsonRejectsInvalidJson);
            Run("ParseGetMessage decodes msg query value", ParseGetMessageDecodesMsgQueryValue);
            Run("LocalHttpServer parses raw GET popup request", LocalHttpServerParsesRawGetPopupRequest);
            Run("LocalHttpServer parses raw POST popup request", LocalHttpServerParsesRawPostPopupRequest);
            Run("LocalHttpServer rejects unsupported path", LocalHttpServerRejectsUnsupportedPath);
            Run("DeduplicationCache rejects repeated ids", DeduplicationCacheRejectsRepeatedIds);
            Run("RemotePollingClient parses single message response", RemotePollingClientParsesSingleMessageResponse);
            Run("RemotePollingClient parses array response", RemotePollingClientParsesArrayResponse);

            Console.WriteLine("Passed: " + _passed);
            Console.WriteLine("Failed: " + _failed);

            if (_failed > 0)
            {
                Environment.Exit(1);
            }
        }

        private static void ParseJsonAcceptsValidPopupMessage()
        {
            PopupMessage message;
            string error;

            bool ok = MessageParser.TryParseJson(
                "{\"title\":\"Warning\",\"message\":\"Server detected an issue\",\"level\":\"warning\",\"id\":\"abc-123\"}",
                out message,
                out error);

            AssertTrue(ok, error);
            AssertEquals("Warning", message.Title, "title");
            AssertEquals("Server detected an issue", message.Message, "message");
            AssertEquals("warning", message.Level, "level");
            AssertEquals("abc-123", message.Id, "id");
            AssertEquals("", message.Target ?? "", "target default");
        }

        private static void ParseJsonAcceptsTarget()
        {
            PopupMessage message;
            string error;

            bool ok = MessageParser.TryParseJson("{\"message\":\"hello\",\"target\":\"rusty\"}", out message, out error);

            AssertTrue(ok, error);
            AssertEquals("rusty", message.Target, "target");
        }

        private static void ParseJsonRejectsMissingMessage()
        {
            PopupMessage message;
            string error;

            bool ok = MessageParser.TryParseJson("{\"title\":\"Warning\"}", out message, out error);

            AssertFalse(ok, "missing message should be rejected");
            AssertTrue(error.IndexOf("message", StringComparison.OrdinalIgnoreCase) >= 0, "error should mention message");
        }

        private static void ParseJsonRejectsInvalidJson()
        {
            PopupMessage message;
            string error;

            bool ok = MessageParser.TryParseJson("{not json", out message, out error);

            AssertFalse(ok, "invalid JSON should be rejected");
            AssertTrue(error.Length > 0, "error should be populated");
        }

        private static void ParseGetMessageDecodesMsgQueryValue()
        {
            PopupMessage message;
            string error;

            bool ok = MessageParser.TryParseGetMessage("/popup?msg=hello%20world", out message, out error);

            AssertTrue(ok, error);
            AssertEquals("hello world", message.Message, "message");
        }

        private static void LocalHttpServerParsesRawGetPopupRequest()
        {
            PopupMessage message;
            int statusCode;
            string responseText;

            bool ok = LocalHttpServer.TryParsePopupRequest(
                "GET /popup?msg=hello%20from%20http HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n",
                out message,
                out statusCode,
                out responseText);

            AssertTrue(ok, responseText);
            AssertEquals("200", statusCode.ToString(), "status");
            AssertEquals("hello from http", message.Message, "message");
        }

        private static void LocalHttpServerParsesRawPostPopupRequest()
        {
            PopupMessage message;
            int statusCode;
            string responseText;

            bool ok = LocalHttpServer.TryParsePopupRequest(
                "POST /popup HTTP/1.1\r\nHost: 127.0.0.1\r\nContent-Length: 23\r\n\r\n{\"message\":\"post hello\"}",
                out message,
                out statusCode,
                out responseText);

            AssertTrue(ok, responseText);
            AssertEquals("200", statusCode.ToString(), "status");
            AssertEquals("post hello", message.Message, "message");
        }

        private static void LocalHttpServerRejectsUnsupportedPath()
        {
            PopupMessage message;
            int statusCode;
            string responseText;

            bool ok = LocalHttpServer.TryParsePopupRequest(
                "GET /nope?msg=hello HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n",
                out message,
                out statusCode,
                out responseText);

            AssertFalse(ok, "unsupported path should be rejected");
            AssertEquals("404", statusCode.ToString(), "status");
            AssertTrue(responseText.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0, "response should explain not found");
        }

        private static void DeduplicationCacheRejectsRepeatedIds()
        {
            var cache = new DeduplicationCache(3);

            AssertTrue(cache.ShouldAccept(new PopupMessage { Id = "one", Message = "first" }), "first id should be accepted");
            AssertFalse(cache.ShouldAccept(new PopupMessage { Id = "one", Message = "again" }), "repeated id should be rejected");
            AssertTrue(cache.ShouldAccept(new PopupMessage { Message = "no id" }), "messages without id should be accepted");
        }

        private static void RemotePollingClientParsesSingleMessageResponse()
        {
            PopupMessage[] messages;
            string error;

            bool ok = RemotePollingClient.TryParseResponse("{\"message\":\"remote hello\",\"id\":\"r1\"}", out messages, out error);

            AssertTrue(ok, error);
            AssertEquals("1", messages.Length.ToString(), "message count");
            AssertEquals("remote hello", messages[0].Message, "message");
            AssertEquals("r1", messages[0].Id, "id");
        }

        private static void RemotePollingClientParsesArrayResponse()
        {
            PopupMessage[] messages;
            string error;

            bool ok = RemotePollingClient.TryParseResponse("[{\"message\":\"one\"},{\"message\":\"two\"}]", out messages, out error);

            AssertTrue(ok, error);
            AssertEquals("2", messages.Length.ToString(), "message count");
            AssertEquals("one", messages[0].Message, "first message");
            AssertEquals("two", messages[1].Message, "second message");
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name);
                Console.WriteLine(ex.Message);
            }
        }

        private static void AssertTrue(bool value, string message)
        {
            if (!value)
            {
                throw new Exception(message);
            }
        }

        private static void AssertFalse(bool value, string message)
        {
            if (value)
            {
                throw new Exception(message);
            }
        }

        private static void AssertEquals(string expected, string actual, string label)
        {
            if (!String.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new Exception(label + ": expected '" + expected + "' but got '" + actual + "'");
            }
        }
    }
}

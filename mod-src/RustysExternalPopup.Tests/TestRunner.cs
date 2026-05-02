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
            Run("ParseJson rejects missing message", ParseJsonRejectsMissingMessage);
            Run("ParseJson rejects invalid JSON", ParseJsonRejectsInvalidJson);
            Run("ParseGetMessage decodes msg query value", ParseGetMessageDecodesMsgQueryValue);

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

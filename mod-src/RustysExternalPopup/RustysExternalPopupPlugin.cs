using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using RustysExternalPopup.Core;

[BepInPlugin("local.rustysretirement.externalpopup", "Rusty's External Popup", "0.1.0")]
public sealed class RustysExternalPopupPlugin : BaseUnityPlugin
{
    private readonly object _queueLock = new object();
    private readonly Queue<PopupMessage> _pendingMessages = new Queue<PopupMessage>();
    private ConfigEntry<bool> _localHttpEnabled;
    private ConfigEntry<string> _localHttpHost;
    private ConfigEntry<int> _localHttpPort;
    private ConfigEntry<bool> _remotePollingEnabled;
    private ConfigEntry<string> _remotePollingUrl;
    private ConfigEntry<int> _remotePollingIntervalSeconds;
    private ConfigEntry<string> _remoteAuthToken;
    private LocalHttpServer _localServer;
    private RemotePollingClient _remotePollingClient;

    private void Awake()
    {
        _localHttpEnabled = Config.Bind("Local HTTP", "Enabled", true, "Enable the local loopback HTTP popup endpoint.");
        _localHttpHost = Config.Bind("Local HTTP", "Host", "127.0.0.1", "Local bind address. Keep this on 127.0.0.1 unless you know you want LAN exposure.");
        _localHttpPort = Config.Bind("Local HTTP", "Port", 17890, "Local popup HTTP port.");
        _remotePollingEnabled = Config.Bind("Remote Polling", "Enabled", false, "Enable outbound remote alert polling.");
        _remotePollingUrl = Config.Bind("Remote Polling", "Url", "", "HTTPS endpoint returning a popup JSON object or array.");
        _remotePollingIntervalSeconds = Config.Bind("Remote Polling", "IntervalSeconds", 10, "Remote polling interval in seconds.");
        _remoteAuthToken = Config.Bind("Remote Polling", "AuthToken", "", "Optional bearer token for the remote polling endpoint.");

        StartLocalHttpIfEnabled();
        StartRemotePollingIfEnabled();
    }

    private void Update()
    {
        if (ErrorMessage.ins == null)
        {
            return;
        }

        for (int i = 0; i < 8; i++)
        {
            PopupMessage message = DequeueMessage();
            if (message == null)
            {
                return;
            }

            ErrorMessage.ins.ShowMessage(FormatForGame(message));
        }
    }

    private void OnDestroy()
    {
        if (_localServer != null)
        {
            _localServer.Stop();
            _localServer = null;
        }

        if (_remotePollingClient != null)
        {
            _remotePollingClient.Stop();
            _remotePollingClient = null;
        }
    }

    private void StartLocalHttpIfEnabled()
    {
        if (!_localHttpEnabled.Value)
        {
            Logger.LogInfo("Local HTTP popup endpoint is disabled.");
            return;
        }

        try
        {
            _localServer = new LocalHttpServer(_localHttpHost.Value, _localHttpPort.Value, EnqueueMessage, LogCoreMessage);
            _localServer.Start();
            Logger.LogInfo("Local popup endpoint listening at http://" + _localHttpHost.Value + ":" + _localHttpPort.Value + "/popup");
        }
        catch (Exception ex)
        {
            Logger.LogError("Could not start local popup endpoint: " + ex.Message);
        }
    }

    private void StartRemotePollingIfEnabled()
    {
        if (!_remotePollingEnabled.Value)
        {
            Logger.LogInfo("Remote popup polling is disabled.");
            return;
        }

        try
        {
            _remotePollingClient = new RemotePollingClient(
                _remotePollingUrl.Value,
                _remotePollingIntervalSeconds.Value,
                _remoteAuthToken.Value,
                EnqueueMessage,
                LogCoreMessage);
            _remotePollingClient.Start();
            Logger.LogInfo("Remote popup polling started.");
        }
        catch (Exception ex)
        {
            Logger.LogError("Could not start remote popup polling: " + ex.Message);
        }
    }

    private void EnqueueMessage(PopupMessage message)
    {
        if (message == null)
        {
            return;
        }

        lock (_queueLock)
        {
            while (_pendingMessages.Count >= 50)
            {
                _pendingMessages.Dequeue();
            }

            _pendingMessages.Enqueue(message);
        }
    }

    private PopupMessage DequeueMessage()
    {
        lock (_queueLock)
        {
            if (_pendingMessages.Count == 0)
            {
                return null;
            }

            return _pendingMessages.Dequeue();
        }
    }

    private static string FormatForGame(PopupMessage message)
    {
        string body = message.Message ?? String.Empty;
        if (!String.IsNullOrWhiteSpace(message.Title))
        {
            return message.Title.Trim() + "\n" + body;
        }

        return body;
    }

    private void LogCoreMessage(string message)
    {
        Logger.LogInfo(message);
    }
}

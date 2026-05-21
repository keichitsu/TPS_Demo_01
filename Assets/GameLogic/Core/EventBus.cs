// Desc: 网络上下文感知的事件总线
// Func : Server 层和 Client 层各自独立的事件通道，PublishServer/SubscribeServer 只在 IsServer 时触发，
//        PublishClient/SubscribeClient 只在 IsClient 时触发。解决 Host 模式下 Server 和 Client 共享进程导致的双重触发问题
// Time: 2026-05-21

using System;
using System.Collections.Generic;
using Unity.Netcode;

public static class EventBus
{
    private static Dictionary<Type, Delegate> _serverEvents = new();
    private static Dictionary<Type, Delegate> _clientEvents = new();

    // ==================== Server 层 ====================

    public static void SubscribeServer<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (_serverEvents.ContainsKey(type))
            _serverEvents[type] = Delegate.Combine(_serverEvents[type], handler);
        else
            _serverEvents[type] = handler;
    }

    public static void UnsubscribeServer<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (_serverEvents.ContainsKey(type))
            _serverEvents[type] = Delegate.Remove(_serverEvents[type], handler);
    }

    /// <summary>发布服务器端事件。内部检查 IsServer，非 Server 环境下静默忽略</summary>
    public static void PublishServer<T>(T eventData) where T : struct
    {
        if (!NetworkManager.Singleton.IsServer) return;
        var type = typeof(T);
        if (_serverEvents.TryGetValue(type, out var del))
            (del as Action<T>)?.Invoke(eventData);
    }

    // ==================== Client 层 ====================

    public static void SubscribeClient<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (_clientEvents.ContainsKey(type))
            _clientEvents[type] = Delegate.Combine(_clientEvents[type], handler);
        else
            _clientEvents[type] = handler;
    }

    public static void UnsubscribeClient<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (_clientEvents.ContainsKey(type))
            _clientEvents[type] = Delegate.Remove(_clientEvents[type], handler);
    }

    /// <summary>发布客户端事件。内部检查 IsClient，非 Client 环境下静默忽略</summary>
    public static void PublishClient<T>(T eventData) where T : struct
    {
        if (!NetworkManager.Singleton.IsClient) return;
        var type = typeof(T);
        if (_clientEvents.TryGetValue(type, out var del))
            (del as Action<T>)?.Invoke(eventData);
    }
}

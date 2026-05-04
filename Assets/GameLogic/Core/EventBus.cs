// Desc: 全局事件总线
// Func: 提供 Subscribe/Unsubscribe/Publish 方法，支持各系统间基于泛型结构体事件的解耦通信
// Time: 2026-05-04

using System;
using System.Collections.Generic;

public static class EventBus
{
    private static Dictionary<Type, Delegate> _events = new();

    public static void Subscribe<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (_events.ContainsKey(type))
            _events[type] = Delegate.Combine(_events[type], handler);
        else
            _events[type] = handler;
    }

    public static void Unsubscribe<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (_events.ContainsKey(type))
            _events[type] = Delegate.Remove(_events[type], handler);
    }

    public static void Publish<T>(T eventData) where T : struct
    {
        var type = typeof(T);
        if (_events.TryGetValue(type, out var del))
            (del as Action<T>)?.Invoke(eventData);
    }
}

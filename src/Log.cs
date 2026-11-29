using System;
using System.Collections.Generic;
using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 统一日志前缀与一次性错误记录：补丁位于 Validate/Update 这类高频入口，
    /// 同一个异常不能每帧刷屏。
    /// </summary>
    internal static class Log
    {
        private static readonly HashSet<string> onceKeys = new HashSet<string>();

        internal static void Info(string message)
        {
            Debug.Log(ModEntry.LogPrefix + message);
        }

        internal static void Error(string context, Exception exception)
        {
            string key = context + "|" + exception.GetType().Name + "|" + exception.Message;
            if (onceKeys.Add(key))
            {
                Debug.LogError(ModEntry.LogPrefix + context + ": " + exception);
            }
        }

        internal static void WarnOnce(string key, string message)
        {
            if (onceKeys.Add(key))
            {
                Debug.LogWarning(ModEntry.LogPrefix + message);
            }
        }
    }
}

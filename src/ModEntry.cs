using System;
using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 模组入口。加载器对本程序集自动 PatchAll，因此这里不注册补丁。
    /// </summary>
    public sealed class ModEntry : IMod
    {
        internal const string LogPrefix = "[FoldPages] ";
        internal const string ModId = "fold_pages";

        private static GameObject hoverObject;

        public void Init(ModManifest manifest)
        {
            Debug.Log(LogPrefix + "Init v" + manifest.ModVersion + " id=" + manifest.ID);
            try
            {
                EnsureHoverObject();
            }
            catch (Exception e)
            {
                Debug.LogError(LogPrefix + "could not create hover driver: " + e);
            }
        }

        public void OnEnable()
        {
        }

        public void OnDisable()
        {
            if (hoverObject != null)
            {
                UnityEngine.Object.Destroy(hoverObject);
                hoverObject = null;
            }
        }

        /// <summary>
        /// 原版没有可供每帧悬停判定使用的钩子，因此自建一个 DontDestroyOnLoad 的驱动对象。
        /// </summary>
        internal static void EnsureHoverObject()
        {
            if (hoverObject != null)
            {
                return;
            }

            hoverObject = new GameObject("FoldPagesHoverDriver");
            UnityEngine.Object.DontDestroyOnLoad(hoverObject);
            hoverObject.AddComponent<FoldHoverBehaviour>();
        }
    }

    public sealed class FoldHoverBehaviour : MonoBehaviour
    {
        private void Update()
        {
            try
            {
                FoldRegistry.TickHover();
            }
            catch (Exception e)
            {
                Log.Error("hover tick", e);
            }
        }
    }
}

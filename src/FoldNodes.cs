using UnityEngine;

namespace FoldPages
{
    /// <summary>折叠 UI 自建节点的通用操作：创建、显示、隐藏。</summary>
    internal static class FoldNodes
    {
        internal static TreeNodeRender NewNode(TreeNodeRender parent, string name)
        {
            TreeNodeRender node = TreeNodeRender.Instantiate();
            if (node == null)
            {
                return null;
            }

            if (parent != null)
            {
                node.SetParent(parent);
            }

            node.gameObject.name = name;
            return node;
        }

        internal static void Show(TreeNodeRender node)
        {
            if (node != null && node.gameObject != null && !node.gameObject.activeSelf)
            {
                node.gameObject.SetActive(true);
            }
        }

        internal static void Hide(TreeNodeRender node)
        {
            if (node != null && node.gameObject != null && node.gameObject.activeSelf)
            {
                node.gameObject.SetActive(false);
            }
        }
    }
}

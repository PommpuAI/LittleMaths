using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared drag &amp; drop plumbing for layout-group containers.
/// While an item is dragged, an invisible placeholder keeps its slot reserved so
/// siblings don't re-flow; on an invalid drop the item returns INTO that slot and
/// the layout group positions it — no world-space tweens fighting the layout.
/// </summary>
public static class DragDropUtil {
    /// <summary>Reserve the item's current layout slot. Call before re-parenting to canvas.</summary>
    public static GameObject CreatePlaceholder(RectTransform item) {
        var ph = new GameObject("~slot", typeof(RectTransform), typeof(LayoutElement));
        var rt = (RectTransform)ph.transform;
        rt.SetParent(item.parent, false);
        rt.SetSiblingIndex(item.GetSiblingIndex());
        var le = ph.GetComponent<LayoutElement>();
        le.preferredWidth  = le.minWidth  = item.rect.width;
        le.preferredHeight = le.minHeight = item.rect.height;
        return ph;
    }

    /// <summary>Put the item back into its reserved slot; the layout group takes over.</summary>
    public static void ReturnToSlot(RectTransform item, ref GameObject placeholder) {
        if (placeholder == null) return;
        var parent = placeholder.transform.parent;
        int idx    = placeholder.transform.GetSiblingIndex();
        Object.Destroy(placeholder);
        placeholder = null;
        item.SetParent(parent, false);
        item.SetSiblingIndex(idx);
        item.localScale = Vector3.one;
        item.anchoredPosition = Vector2.zero;
    }

    /// <summary>The slot is no longer needed (item landed somewhere valid).</summary>
    public static void ClearPlaceholder(ref GameObject placeholder) {
        if (placeholder != null) {
            Object.Destroy(placeholder);
            placeholder = null;
        }
    }

    /// <summary>Give a drop container a grid so dropped items arrange instead of stacking.</summary>
    public static void EnsureGrid(Transform container, Vector2 cellSize, Vector2 spacing) {
        if (container.GetComponent<LayoutGroup>() != null) return;
        var g = container.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize       = cellSize;
        g.spacing        = spacing;
        g.padding        = new RectOffset(8, 8, 8, 8);
        g.childAlignment = TextAnchor.MiddleCenter;
    }
}

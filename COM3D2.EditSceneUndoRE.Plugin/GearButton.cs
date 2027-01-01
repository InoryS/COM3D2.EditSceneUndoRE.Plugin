using System;
using UnityEngine;

namespace COM3D2.EditSceneUndoRE.Plugin;

internal sealed class GearButton
{
    private GameObject button;
    private UIGrid grid;
    private UISprite background;
    private int addedWidth;

    internal void Add(Action toggle)
    {
        Transform shortcut = GameMain.Instance.SysShortcut.transform;
        grid = shortcut.Find("Base/Grid").GetComponent<UIGrid>();
        background = grid.transform.parent.GetComponent<UISprite>();
        button = NGUITools.AddChild(grid.gameObject, grid.transform.Find("Config").gameObject);
        button.name = "EditSceneUndoRE";
        EventDelegate.Set(button.GetComponent<UIButton>().onClick, () => toggle());
        var trigger = button.GetComponent<UIEventTrigger>();
        trigger.onHoverOver.Clear();
        trigger.onHoverOut.Clear();
        trigger.onDragStart.Clear();

        var sprite = button.GetComponent<UISprite>();
        sprite.type = (UIBasicSprite.Type)Enum.Parse(typeof(UIBasicSprite.Type), nameof(UIBasicSprite.Type.Filled));
        sprite.fillAmount = 0f;
        var label = NGUITools.AddWidget<UILabel>(button);
        label.ambigiousFont = shortcut.Find("Explanation/Value").GetComponent<UILabel>().ambigiousFont;
        label.width = (int)grid.cellWidth;
        label.height = sprite.height;
        label.fontSize = 14;
        label.color = new Color(0.17f, 0.33f, 0.46f);
        label.text = "Undo";
        addedWidth = (int)grid.cellWidth;
        background.width += addedWidth;
        Reposition();
    }

    internal void Remove()
    {
        if (button == null) return;
        button.transform.SetParent(null, false);
        UnityEngine.Object.Destroy(button);
        if (background != null) background.width -= addedWidth;
        if (grid != null) Reposition();
    }

    private void Reposition()
    {
        // GearMenu plugins switch the grid to CellSnap and provide their own layout.
        object handler = grid.onReposition?.Target;
        try
        {
            handler?.GetType().GetMethod("PreOnReposition", Type.EmptyTypes)?.Invoke(handler, null);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"EditSceneUndoRE: GearMenu layout failed. {ex}");
        }
        grid.Reposition();
    }
}

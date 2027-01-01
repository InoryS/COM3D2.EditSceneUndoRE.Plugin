using BepInEx.Configuration;
using UnityEngine;

namespace COM3D2.EditSceneUndoRE.Plugin;

internal sealed class UndoSettings
{
    // Quick slots survive leaving the editor, just like the original plugin.
    internal readonly Snapshot[] Slots = new Snapshot[4];
    internal readonly ConfigEntry<bool> ShowWindow;
    internal readonly ConfigEntry<float> WindowX, WindowY, WindowWidth, WindowHeight;

    private readonly ConfigEntry<KeyboardShortcut> toggle, undo, redo, undoAlt, redoAlt, reset;
    internal KeyboardShortcut ToggleKey => toggle.Value;
    private readonly ConfigEntry<KeyboardShortcut>[] save = new ConfigEntry<KeyboardShortcut>[4];
    private readonly ConfigEntry<KeyboardShortcut>[] load = new ConfigEntry<KeyboardShortcut>[4];

    internal UndoSettings(ConfigFile config)
    {
        ShowWindow = config.Bind("Window", "Visible", false);
        WindowX = config.Bind("Window", "X", 300f);
        WindowY = config.Bind("Window", "Y", 80f);
        WindowWidth = config.Bind("Window", "Width", 280f);
        WindowHeight = config.Bind("Window", "Height", 210f);

        toggle = BindKey("ToggleWindow", new KeyboardShortcut(KeyCode.F8, KeyCode.LeftControl));
        undo = BindKey("Undo", new KeyboardShortcut(KeyCode.Z, KeyCode.LeftControl));
        redo = BindKey("Redo", new KeyboardShortcut(KeyCode.Y, KeyCode.LeftControl));
        undoAlt = BindKey("UndoAlt", new KeyboardShortcut(KeyCode.Z, KeyCode.RightControl));
        redoAlt = BindKey("RedoAlt", new KeyboardShortcut(KeyCode.Y, KeyCode.RightControl));
        reset = BindKey("Reset");
        for (int i = 0; i < Slots.Length; i++)
        {
            save[i] = BindKey("QuickStore" + (i + 1));
            load[i] = BindKey("QuickLoad" + (i + 1));
        }

        ConfigEntry<KeyboardShortcut> BindKey(string key, KeyboardShortcut shortcut = default)
        {
            return config.Bind("Shortcuts", key, shortcut);
        }
    }

    internal void HandleKeys(EditSession editor)
    {
        if (toggle.Value.IsDown()) editor.ToggleWindow();
        else if (undo.Value.IsDown() || undoAlt.Value.IsDown()) editor.Undo();
        else if (redo.Value.IsDown() || redoAlt.Value.IsDown()) editor.Redo();
        else if (reset.Value.IsDown()) editor.ResetToStart();
        else
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                if (save[i].Value.IsDown())
                {
                    editor.SaveSlot(i);
                    return;
                }
                if (load[i].Value.IsDown())
                {
                    editor.LoadSlot(i);
                    return;
                }
            }
        }
    }
}

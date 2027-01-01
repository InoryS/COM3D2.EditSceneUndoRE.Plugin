using System;
using System.Collections.Generic;
using UnityEngine;

namespace COM3D2.EditSceneUndoRE.Plugin;

internal sealed class EditSession : MonoBehaviour
{
    private const int HistoryLimit = 100;
    private readonly List<Snapshot> history = new List<Snapshot>(HistoryLimit);
    private int cursor;
    private UndoSettings settings;
    private UndoWindow window;
    private GearButton button;

    internal SceneEdit Scene { get; private set; }
    internal Maid Maid { get; private set; }
    internal bool Dirty { get; set; }
    internal bool CanUndo => cursor > 0;
    internal bool CanRedo => cursor + 1 < history.Count;
    internal bool Ready => Scene != null && Scene.isActiveAndEnabled && Maid != null &&
                           ReferenceEquals(Scene.maid, Maid) && !Maid.IsAllProcPropBusy;

    internal void Initialize(UndoSettings owner, SceneEdit scene)
    {
        settings = owner;
        Scene = scene;
        StartHistory(scene.maid);
        window = gameObject.AddComponent<UndoWindow>();
        window.Initialize(this, owner);
        settings.ShowWindow.SettingChanged += UpdateVisibility;
        UpdateVisibility(null, EventArgs.Empty);
        try
        {
            button = new GearButton();
            button.Add(ToggleWindow);
        }
        catch (Exception ex)
        {
            button?.Remove();
            Debug.LogWarning($"EditSceneUndoRE: gear button unavailable. Use {settings.ToggleKey}. {ex}");
        }
    }

    private void StartHistory(Maid maid)
    {
        Maid = maid;
        history.Clear();
        history.Add(new Snapshot(maid));
        cursor = 0;
        Dirty = false;
    }

    private void LateUpdate()
    {
        if (Scene == null || Scene.maid == null)
        {
            enabled = false;
            Destroy(this);
            return;
        }
        if (!ReferenceEquals(Maid, Scene.maid))
        {
            if (Scene.maid.IsAllProcPropBusy) return;
            StartHistory(Scene.maid);
        }
        bool keyDown = Input.anyKeyDown;
        bool checkChanges = Dirty || Input.GetMouseButtonUp(0);
        if (!checkChanges && !keyDown) return;
        if (Input.GetMouseButton(0) || !Ready) return;

        // Menu scripts can update several properties over multiple frames. Commit
        // only when the game and the mouse gesture are both finished.
        if (checkChanges) RecordChanges();
        if (keyDown && !UICamera.inputHasFocus) settings.HandleKeys(this);
    }

    private void RecordChanges()
    {
        Dirty = false;
        if (!history[cursor].CompatibleWith(Maid))
        {
            StartHistory(Maid);
            return;
        }
        if (history[cursor].Matches(Maid)) return;

        var next = new Snapshot(Maid);
        if (CanRedo) history.RemoveRange(cursor + 1, history.Count - cursor - 1);
        // Keep the first snapshot available for reset through long sessions.
        if (history.Count == HistoryLimit) history.RemoveAt(1);
        history.Add(next);
        cursor = history.Count - 1;
    }

    internal void Undo()
    {
        if (!Ready) return;
        RecordChanges();
        if (CanUndo) Restore(history[cursor - 1], cursor - 1);
    }

    internal void Redo()
    {
        if (!Ready) return;
        RecordChanges();
        if (CanRedo) Restore(history[cursor + 1], cursor + 1);
    }

    internal void ResetToStart()
    {
        if (!Ready) return;
        RecordChanges();
        Restore(history[0]);
    }

    internal void SaveSlot(int slot)
    {
        if (!Ready) return;
        RecordChanges();
        settings.Slots[slot] = history[cursor];
    }

    internal bool CanLoad(int slot) => settings.Slots[slot]?.CompatibleWith(Maid) == true;

    internal void LoadSlot(int slot)
    {
        if (!Ready || !CanLoad(slot)) return;
        RecordChanges();
        Restore(settings.Slots[slot]);
    }

    private void Restore(Snapshot target, int index = -1)
    {
        try
        {
            bool menuChanged = target.Apply(Maid);
            Scene.UpdateSliders();
            if (menuChanged && Scene.customViewWindow != null)
            {
                Scene.UpdateCurrentItemPanel(false);
                Scene.customViewWindow.UpdateAllItem();
            }
            if (index < 0)
            {
                // A reset or a slot load is a new edit, so it can itself be undone.
                RecordChanges();
            }
            else
            {
                // The game can normalize a value or substitute a missing menu.
                history[index] = target.Matches(Maid) ? target : new Snapshot(Maid);
                cursor = index;
            }
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            RecordChanges();
        }
        finally
        {
            Dirty = false;
        }
    }

    internal void ToggleWindow() => settings.ShowWindow.Value = !settings.ShowWindow.Value;

    private void UpdateVisibility(object sender, EventArgs args)
    {
        window.enabled = settings.ShowWindow.Value && isActiveAndEnabled;
    }

    private void OnEnable()
    {
        if (window != null) UpdateVisibility(null, EventArgs.Empty);
    }

    private void OnDisable()
    {
        if (window != null) window.enabled = false;
    }

    private void OnDestroy()
    {
        if (settings != null)
        {
            settings.ShowWindow.SettingChanged -= UpdateVisibility;
            EditSceneUndoPlugin.SessionEnded(this);
        }
        if (window != null) Destroy(window);
        button?.Remove();
    }
}

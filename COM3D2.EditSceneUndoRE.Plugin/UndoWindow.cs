using UnityEngine;

namespace COM3D2.EditSceneUndoRE.Plugin;

internal sealed class UndoWindow : MonoBehaviour
{
    private static readonly string[] SlotLabels = { "A", "B", "C", "D" };
    private EditSession editor;
    private UndoSettings settings;
    private GUI.WindowFunction draw;
    private Rect rect;
    private bool resizing;
    private Vector2 resizeOffset;
    private bool dragStartedOutside;
    private bool blockedUi;
    private CameraMain blockedCamera;

    internal void Initialize(EditSession session, UndoSettings owner)
    {
        editor = session;
        settings = owner;
        useGUILayout = false;
        draw = DrawWindow;
        rect = new Rect(owner.WindowX.Value, owner.WindowY.Value, owner.WindowWidth.Value, owner.WindowHeight.Value);
    }

    private void OnGUI()
    {
        if (editor == null || editor.Scene == null || !editor.Scene.isActiveAndEnabled) return;
        rect.width = Mathf.Clamp(rect.width, 240f, Screen.width);
        rect.height = Mathf.Clamp(rect.height, 190f, Screen.height);
        rect.x = Mathf.Clamp(rect.x, 0f, Screen.width - rect.width);
        rect.y = Mathf.Clamp(rect.y, 0f, Screen.height - rect.height);
        rect = GUI.Window(GetInstanceID(), rect, draw, "EditSceneUndo RE");
    }

    private void DrawWindow(int id)
    {
        if (GUI.Button(new Rect(rect.width - 24f, 2f, 21f, 18f), "×")) editor.ToggleWindow();
        float width = rect.width - 24f;
        float row = (rect.height - 46f) / 4f;
        float half = (width - 6f) / 2f;
        bool enabledBefore = GUI.enabled;
        bool ready = enabledBefore && editor.Ready;
        GUI.enabled = ready && editor.CanUndo;
        if (GUI.Button(new Rect(12f, 27f, half, row - 5f), "撤销")) editor.Undo();
        GUI.enabled = ready && editor.CanRedo;
        if (GUI.Button(new Rect(18f + half, 27f, half, row - 5f), "重做")) editor.Redo();
        GUI.enabled = ready;
        GUI.Label(new Rect(12f, 27f + row, 50f, row), "暂存");
        GUI.Label(new Rect(12f, 27f + row * 2, 50f, row), "读取");
        float cell = (width - 40f) / SlotLabels.Length;
        for (int i = 0; i < SlotLabels.Length; i++)
        {
            float x = 56f + i * cell;
            if (GUI.Button(new Rect(x, 27f + row, cell - 4f, row - 5f), SlotLabels[i])) editor.SaveSlot(i);
            GUI.enabled = ready && editor.CanLoad(i);
            if (GUI.Button(new Rect(x, 27f + row * 2, cell - 4f, row - 5f), SlotLabels[i])) editor.LoadSlot(i);
            GUI.enabled = ready;
        }
        if (GUI.Button(new Rect(12f, 27f + row * 3, width, row - 5f), "恢复初始状态（可撤销）"))
            editor.ResetToStart();
        GUI.enabled = enabledBefore;
        Resize();
        GUI.DragWindow(new Rect(0f, 0f, rect.width - 25f, 22f));
    }

    private void Resize()
    {
        var handle = new Rect(rect.width - 19f, rect.height - 21f, 19f, 21f);
        GUI.Label(handle, "//");
        Event ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0 && handle.Contains(ev.mousePosition))
        {
            resizing = true;
            resizeOffset = rect.size - ev.mousePosition;
            ev.Use();
        }
        if (ev.type == EventType.MouseUp) resizing = false;
    }

    private void Update()
    {
        Vector2 mouse = Input.mousePosition;
        mouse.y = Screen.height - mouse.y;
        // A slider drag must reach NGUI even when it ends over our window.
        if (Input.GetMouseButtonDown(0)) dragStartedOutside = !rect.Contains(mouse);
        if (!Input.GetMouseButton(0)) resizing = false;
        if (dragStartedOutside)
        {
            dragStartedOutside = Input.GetMouseButton(0);
            ReleaseInput();
            return;
        }
        if (resizing) rect.size = mouse - rect.position + resizeOffset;
        if (editor == null || !editor.Ready || (!resizing && !rect.Contains(mouse)))
        {
            ReleaseInput();
            return;
        }

        if (UICamera.InputEnable)
        {
            UICamera.InputEnable = false;
            blockedUi = true;
        }
        CameraMain camera = GameMain.Instance.MainCamera;
        if (camera != null && camera.GetControl())
        {
            camera.SetControl(false);
            blockedCamera = camera;
        }
    }

    private void ReleaseInput()
    {
        if (blockedUi) UICamera.InputEnable = true;
        blockedUi = false;
        if (blockedCamera != null) blockedCamera.SetControl(true);
        blockedCamera = null;
    }

    private void OnDisable()
    {
        ReleaseInput();
        resizing = false;
        dragStartedOutside = false;
        if (settings == null) return;
        settings.WindowX.Value = rect.x;
        settings.WindowY.Value = rect.y;
        settings.WindowWidth.Value = rect.width;
        settings.WindowHeight.Value = rect.height;
    }
}

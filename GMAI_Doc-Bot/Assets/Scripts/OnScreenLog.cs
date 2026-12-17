using System.Collections.Generic;
using UnityEngine;

// The FSM reports everything through Debug.Log, which a WebGL visitor never sees.
// This mirrors the last few log lines and the inventory onto the screen.
// It creates itself at load, so the scene needs no changes.
public class OnScreenLog : MonoBehaviour
{
    const int MaxLines = 12;
    readonly Queue<string> lines = new Queue<string>();
    InventoryManager inventory;
    GUIStyle style;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        new GameObject("OnScreenLog").AddComponent<OnScreenLog>();
    }

    void OnEnable() { Application.logMessageReceived += Add; }
    void OnDisable() { Application.logMessageReceived -= Add; }
    void Start() { inventory = FindObjectOfType<InventoryManager>(); }

    void Add(string message, string stackTrace, LogType type)
    {
        if (message == "Entered a new state") return; // base-class noise
        lines.Enqueue(message);
        while (lines.Count > MaxLines) lines.Dequeue();
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 15 };
            style.normal.textColor = Color.white;
        }
        string stock = inventory == null ? "" :
            $"Stock  Motor {inventory.Motor}  CPU {inventory.CPU}  Sensor {inventory.Sensor}  Camera {inventory.Cam}\n" +
            "Keys: Y / N answer prompts, C collect, D dispose, R restart\n\n";
        float w = Mathf.Min(520, Screen.width * 0.45f);
        GUI.Box(new Rect(Screen.width - w - 10, 10, w, Screen.height - 20), stock + string.Join("\n", lines), style);
    }
}

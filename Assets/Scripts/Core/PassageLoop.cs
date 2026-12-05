using UnityEngine;

public sealed class PassageLoop : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private LoopGate[] gates;
    [SerializeField] private PassageDecisions decisions;

    [SerializeField, Min(.5f)] private float streetSeconds = 2.5f;

    private float showEndingAt = float.PositiveInfinity;
    private Transform streetExit;
    private bool endingScreen;
    private float endingShownAt;
    private bool restarting;
    private LoopGate queuedAt;
    private Vector3 previousPosition;

    private void OnEnable()
    {
        previousPosition = player.transform.position;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f)
            return;

        Vector3 position = player.transform.position;
        if (queuedAt != null && !queuedAt.InSharedTurn(position))
        {
            decisions.ApplyNextPass();
            queuedAt = null;
        }

        if (decisions.Won)
        {
            if (float.IsPositiveInfinity(showEndingAt) &&
                Vector3.Dot(position - streetExit.position, -streetExit.forward) >= 0f)
                showEndingAt = Time.time + streetSeconds;
            if (!endingScreen && Time.time >= showEndingAt)
            {
                endingScreen = true;
                endingShownAt = Time.unscaledTime;
                player.enabled = false;
            }
            return;
        }

        foreach (LoopGate gate in gates)
        {
            if (!gate.Crossed(previousPosition, position) || !decisions.CanLeaveThrough(gate))
                continue;

            decisions.FinishPass(gate);
            if (decisions.Won)
            {
                streetExit = gate.StreetExit;
                queuedAt = gate;
            }
            else
            {
                gate.Transfer(player);
                // Leave the active anomaly in place until the shared bend is out of view.
                queuedAt = gate.ArrivalGate;
            }
            break;
        }

        previousPosition = player.transform.position;
    }

    private void OnGUI()
    {
        if (decisions.Won)
            DrawEnding();
    }

    private void DrawEnding()
    {
        GUI.depth = -100;
        if (!endingScreen)
        {
            StationUI.Caption("03:34","ВЫХОД НА ПОВЕРХНОСТЬ","Поднимись по лестнице и выйди на улицу.");
            return;
        }

        float shade = Mathf.SmoothStep(0f, .43f, (Time.unscaledTime - endingShownAt) / .38f);
        StationUI.Fill(new Rect(0f, 0f, StationUI.Width, StationUI.Height),
            new Color(.023f, .035f, .043f, shade));

        float left = Mathf.Clamp(StationUI.Width * .085f, 24f, 124f);
        float width = Mathf.Min(494f, StationUI.Width - left - 24f);
        var panel = new Rect(left, StationUI.Height - 260f, width, 196f);
        StationUI.Fill(new Rect(panel.x + 3f, panel.y + 4f, panel.width, panel.height),
            new Color(0f, 0f, 0f, .36f));
        StationUI.Fill(panel, new Color32(86, 109, 116, 255));
        StationUI.Fill(new Rect(panel.x + 1f, panel.y + 1f, panel.width - 2f, panel.height - 2f),
            new Color32(19, 37, 47, 255));
        StationUI.Fill(new Rect(panel.x + 1f, panel.y + 1f, panel.width - 2f, 3f), StationUI.Amber);

        float x = panel.x + 20f;
        float y = panel.y;
        float row = panel.width - 40f;
        StationUI.Text(new Rect(x, y + 12f, row - 94f, 24f),
            "ПОДЗЕМНЫЙ ПЕРЕХОД", 14, StationUI.Muted, TextAnchor.MiddleLeft, true);
        StationUI.Text(new Rect(panel.xMax - 106f, y + 9f, 86f, 29f),
            "03:34", 22, StationUI.Amber, TextAnchor.MiddleRight, true);
        StationUI.Fill(new Rect(x, y + 46f, row, 1f), new Color32(83, 101, 105, 255));
        StationUI.Text(new Rect(x, y + 54f, row, 50f),
            "Выход на улицу", 37, StationUI.Ivory, TextAnchor.MiddleLeft, true);
        StationUI.Text(new Rect(x, y + 105f, row, 26f),
            "Переход остался позади.", 18, StationUI.Muted);

        bool pressed = StationUI.Button(new Rect(x, y + 140f, 224f, 42f), "Пройти снова", true);
        Event key = Event.current;
        if (key.type == EventType.KeyDown &&
            (key.keyCode == KeyCode.Return || key.keyCode == KeyCode.KeypadEnter))
        {
            key.Use();
            pressed = true;
        }

        if (pressed)
            Restart();
    }

    private void Restart()
    {
        if (restarting)
            return;
        restarting = true;
        GameMenu.SkipTitleOnce();
        UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
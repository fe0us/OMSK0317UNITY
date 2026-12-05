using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Omsk0317
{
    [DisallowMultipleComponent]
    public sealed class OmskMainMenu : MonoBehaviour
    {
        private const string Title = "Переход 03:33";
        private const string PlayText = "Играть";
        private const string ExitText = "Выход";

        [SerializeField] private Texture2D nightEntrance;
        [SerializeField] private Font menuFont;
        [Min(0f)]
        [SerializeField] private float fadeSeconds = 0.45f;

        [Header("Звук меню")]
        [SerializeField] private AudioClip menuAmbience;
        [SerializeField] private AudioClip buttonClick;
        private AudioSource ambienceEmitter, buttonEmitter;

        private static readonly Color32 Ivory = new Color32(230, 219, 194, 255);
        private static readonly Color32 MutedIvory = new Color32(188, 180, 161, 255);
        private static readonly Color32 Amber = new Color32(237, 177, 80, 255);
        private static readonly Color SelectedFill = new Color(.075f, .067f, .054f, .84f);

        private GUIStyle titleStyle;
        private GUIStyle itemStyle;
        private GUIStyle statusStyle;
        private int selected;
        private Vector2 lastPointer;
        private bool hasPointer;
        private bool changingScene;
        private float darkness;
        private string status = "";

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioListener.volume = PlayerPrefs.GetFloat("Metro.Volume", 1f);
            if (menuAmbience != null)
            {
                ambienceEmitter = MetroAudioEmitter.Create(transform, "Атмосфера меню");
                ambienceEmitter.clip = menuAmbience;
                ambienceEmitter.loop = true;
                ambienceEmitter.volume = .18f;
                ambienceEmitter.Play();
            }
            if (buttonClick != null)
                buttonEmitter = MetroAudioEmitter.Create(transform, "Щелчок кнопки");
        }

        private void OnGUI()
        {
            float width = Screen.width;
            float height = Screen.height;
            if (width <= 0f || height <= 0f)
                return;

            InitializeStyles();
            float scale = Mathf.Min(width / 1920f, height / 1080f);
            float left = width * .077f;
            float buttonWidth = 374f * scale;
            float buttonHeight = 79f * scale;
            var play = new Rect(left, height * .527f, buttonWidth, buttonHeight);
            var exit = new Rect(left, play.yMax + 8f * scale, buttonWidth, buttonHeight);
            Event e = Event.current;

            if (!changingScene)
            {
                HandlePointer(e, play, exit);
                HandleKeys(e);
            }

            Color previous = GUI.color;
            GUI.color = Color.white;
            if (e.type == EventType.Repaint)
            {
                Rect display = new Rect(0f, 0f, width, height);
                if (nightEntrance != null)
                    GUI.DrawTexture(display, nightEntrance, ScaleMode.ScaleAndCrop, false);
                else
                    Fill(display, new Color(.048f, .055f, .059f));

                titleStyle.fontSize = Mathf.Max(19, Mathf.RoundToInt(84f * scale));
                titleStyle.wordWrap = false;
                var content = new GUIContent(Title);
                float titleWidth = width - left - 12f;
                float measured = titleStyle.CalcSize(content).x;
                if (measured > titleWidth) titleStyle.fontSize = Mathf.Max(1, Mathf.FloorToInt(titleStyle.fontSize * titleWidth / measured));
                var title = new Rect(left, height * .339f, titleWidth, Mathf.Max(100f * scale, titleStyle.CalcSize(content).y + 6f));
                GUI.Label(title, Title, titleStyle);

                itemStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(54f * scale));
                DrawItem(play, PlayText, selected == 0, scale);
                DrawItem(exit, ExitText, selected == 1, scale);

                if (status.Length > 0)
                {
                    statusStyle.fontSize = Mathf.Max(13, Mathf.RoundToInt(25f * scale));
                    var message = new Rect(left, exit.yMax + 27f * scale, 600f * scale, 85f * scale);
                    Fill(message, new Color(.047f, .044f, .041f, .86f));
                    GUI.Label(message, status, statusStyle);
                }
            }

            if (!changingScene)
            {
                if (GUI.Button(play, GUIContent.none, GUIStyle.none))
                    Play();
                if (GUI.Button(exit, GUIContent.none, GUIStyle.none))
                    Quit();
            }

            if (e.type == EventType.Repaint && darkness > 0f)
                Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, darkness));
            GUI.color = previous;
        }

        private void InitializeStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = menuFont,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };
            titleStyle.normal.textColor = Ivory;
            itemStyle = new GUIStyle(titleStyle);
            statusStyle = new GUIStyle(titleStyle)
            {
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(12, 12, 4, 4)
            };
            statusStyle.normal.textColor = Ivory;
        }

        private void DrawItem(Rect r, string label, bool active, float scale)
        {
            if (active)
            {
                Fill(r, SelectedFill);
                float border = Mathf.Max(1f, 2.4f * scale);
                Fill(new Rect(r.x, r.y, r.width, border), Amber);
                Fill(new Rect(r.x, r.yMax - border, r.width, border), Amber);
                Fill(new Rect(r.x, r.y, border, r.height), Amber);
                Fill(new Rect(r.xMax - border, r.y, border, r.height), Amber);
            }

            itemStyle.normal.textColor = active ? Amber : MutedIvory;
            var labelArea = new Rect(r.x + 23f * scale, r.y, r.width - 23f * scale, r.height);
            GUI.Label(labelArea, label, itemStyle);
        }

        private static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void HandlePointer(Event e, Rect play, Rect exit)
        {
            if (e.type != EventType.Repaint && e.type != EventType.MouseMove)
                return;

            Vector2 mouse = e.mousePosition;
            if (hasPointer && (mouse - lastPointer).sqrMagnitude > .25f)
            {
                if (play.Contains(mouse))
                    selected = 0;
                else if (exit.Contains(mouse))
                    selected = 1;
            }
            lastPointer = mouse;
            hasPointer = true;
        }

        private void HandleKeys(Event e)
        {
            if (e.type != EventType.KeyDown)
                return;

            switch (e.keyCode)
            {
                case KeyCode.UpArrow:
                case KeyCode.DownArrow:
                case KeyCode.W:
                case KeyCode.S:
                case KeyCode.Tab:
                    selected = 1 - selected;
                    e.Use();
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                case KeyCode.Space:
                    e.Use();
                    if (selected == 0)
                        Play();
                    else
                        Quit();
                    break;
                case KeyCode.Escape:
                    selected = 1;
                    e.Use();
                    break;
            }
        }

        private int ResolveGameScene()
        {
            string self = gameObject.scene.path;
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (!string.IsNullOrEmpty(path) && path != self)
                    return i;
            }
            return -1;
        }

        private void Play()
        {
            if (changingScene)
                return;

            int index = ResolveGameScene();
            if (index < 0)
            {
                status = "Подключи сцену карты в списке сцен сборки.";
                return;
            }

            status = "";
            changingScene = true;
            PlayButtonClick();
            StartCoroutine(LoadGame(index));
        }

        private IEnumerator LoadGame(int index)
        {
            while (darkness < 1f && fadeSeconds > 0f)
            {
                darkness = Mathf.MoveTowards(darkness, 1f, Time.unscaledDeltaTime / fadeSeconds);
                if (ambienceEmitter != null)
                    ambienceEmitter.volume = .18f * (1f - darkness);
                yield return null;
            }

            darkness = 1f;
            if (ambienceEmitter != null)
                ambienceEmitter.volume = 0f;
            Time.timeScale = 1f;
            AsyncOperation operation = null;
            try
            {
                GameMenu.SkipTitleOnce();
                operation = SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
            }

            if (operation != null)
            {
                yield return operation;
                yield break;
            }

            darkness = 0f;
            if (ambienceEmitter != null)
                ambienceEmitter.volume = .18f;
            changingScene = false;
            status = "Не удалось открыть сцену карты.";
        }

        private void PlayButtonClick()
        {
            if (buttonEmitter != null)
                buttonEmitter.PlayOneShot(buttonClick, .36f);
        }

        private void Quit()
        {
            if (changingScene)
                return;
            changingScene = true;
            PlayButtonClick();
            StartCoroutine(QuitAfterClick());
        }

        private IEnumerator QuitAfterClick()
        {
            if (buttonClick != null)
                yield return new WaitForSecondsRealtime(Mathf.Min(.20f, buttonClick.length));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            yield break;
        }
    }
}

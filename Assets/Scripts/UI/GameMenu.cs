using UnityEngine;

public sealed class GameMenu : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private PassageDecisions decisions;
    private enum ScreenMode { Playing, Pause, Settings }
    private ScreenMode mode;
    [SerializeField] private Font stationFont;
    private int selected;
    private Vector2 lastPointer;
    private GUIStyle sliderThumb;

    private void Awake() => StationUI.Font = stationFont;
    private static bool skipTitle;
    private bool dirty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => skipTitle = false;
    public static void SkipTitleOnce() => skipTitle = true;

    private void Start()
    {
        if (!skipTitle)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Omsk0317_MainMenu");
            return;
        }
        AudioListener.volume = PlayerPrefs.GetFloat("Metro.Volume", 1f);
        player.Sensitivity = PlayerPrefs.GetFloat("Metro.Mouse", player.Sensitivity);
        player.StepHeight = PlayerPrefs.GetFloat("Metro.Bob", player.StepHeight);
        Show(ScreenMode.Playing);
        skipTitle = false;
    }

    private void Show(ScreenMode next)
    {
        selected = next == ScreenMode.Pause && mode == ScreenMode.Settings ? 1 : 0;
        lastPointer = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        mode = next;
        bool playing = next == ScreenMode.Playing;
        Time.timeScale = playing ? 1f : 0f;
        AudioListener.pause = !playing;
        player.enabled = playing;
    }

    private void Update()
    {
        if (decisions.Won || !Input.GetKeyDown(KeyCode.Escape)) return;
        if (mode == ScreenMode.Settings) CloseSettings();
        else if (mode == ScreenMode.Playing) Show(ScreenMode.Pause);
        else if (mode == ScreenMode.Pause) Show(ScreenMode.Playing);
    }

    private void CloseSettings()
    {
        SaveSettings();
        Show(ScreenMode.Pause);
    }

    private void SaveSettings()
    {
        if (!dirty) return;
        PlayerPrefs.SetFloat("Metro.Volume", AudioListener.volume);
        PlayerPrefs.SetFloat("Metro.Mouse", player.Sensitivity);
        PlayerPrefs.SetFloat("Metro.Bob", player.StepHeight);
        PlayerPrefs.Save();
        dirty = false;
    }

    private void OnDestroy()
    {
        SaveSettings();
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void OnGUI()
    {
        if (mode == ScreenMode.Playing) return;
        GUI.depth = -200;
        var e = Event.current;
        bool settings = mode == ScreenMode.Settings;
        int count = settings ? 4 : 3;
        bool activate = false;
        int adjust = 0;
        if (e.type == EventType.KeyDown)
        {
            switch (e.keyCode)
            {
                case KeyCode.UpArrow: selected = (selected + count - 1) % count; break;
                case KeyCode.DownArrow: selected = (selected + 1) % count; break;
                case KeyCode.Return: case KeyCode.KeypadEnter: case KeyCode.Space: activate = true; break;
                case KeyCode.LeftArrow: adjust = -1; break;
                case KeyCode.RightArrow: adjust = 1; break;
                default: break;
            }
            if (activate || adjust != 0 || e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow) e.Use();
        }
        float w = Mathf.Min(424, StationUI.Width-40);
        float h = settings ? 415 : 350;
        float x = Mathf.Clamp(StationUI.Width*.075f,20,104);
        float y = (StationUI.Height-h)/2;
        StationUI.Fill(new Rect(0,0,StationUI.Width,StationUI.Height),new Color(.025f,.042f,.045f,.57f));
        StationUI.Plate(new Rect(x,y,w,h));
        x += 24; w -= 48;
        StationUI.Text(new Rect(x,y+15,w-90,26),"ПЕРЕХОД",15,StationUI.Muted,TextAnchor.MiddleLeft,true);
        StationUI.Text(new Rect(x+w-80,y+15,80,26),"03:33",19,StationUI.Amber,TextAnchor.MiddleRight,true);
        StationUI.Fill(new Rect(x,y+48,w,1),StationUI.Rule);
        StationUI.Text(new Rect(x,y+53,w,66),settings ? "Настройки" : "Пауза",44,StationUI.Ivory,TextAnchor.MiddleLeft,true);
        bool pointerMoved = (e.mousePosition-lastPointer).sqrMagnitude > .5f || e.type == EventType.MouseDown;
        if (pointerMoved) lastPointer = e.mousePosition;
        if (settings)
        {
            AudioListener.volume = Slider(0,"Громкость",AudioListener.volume,0,1,"P0",x,y+124,w,pointerMoved,adjust);
            player.Sensitivity = Slider(1,"Чувствительность мыши",player.Sensitivity,.1f,8,"0.0",x,y+186,w,pointerMoved,adjust);
            player.StepHeight = Slider(2,"Покачивание камеры",player.StepHeight,0,.08f,"P0",x,y+248,w,pointerMoved,adjust,true);
            var row = new Rect(x,y+312,w,48);
            Hover(row,3,pointerMoved);
            if (StationUI.Button(row,"Назад",selected==3) || (activate && selected==3)) CloseSettings();
        }
        else
        {
            for(int i=0;i<3;i++)
            {
                var row=new Rect(x,y+124+54*i,w,48);
                Hover(row,i,pointerMoved);
                string label=i==0 ? "Продолжить" : i==1 ? "Настройки" : "Выйти из игры";
                if (StationUI.Button(row,label,selected==i) || (activate && selected==i))
                {
                    if(i==0) Show(ScreenMode.Playing);
                    else if(i==1) Show(ScreenMode.Settings);
                    else Quit();
                    return;
                }
            }
        }
        StationUI.Fill(new Rect(x,y+h-49,w,1),StationUI.Rule);
        StationUI.Text(new Rect(x,y+h-43,w,32),settings ? "Esc   Назад" : "Esc   Вернуться в переход",14,StationUI.Muted);
    }

    private void Hover(Rect r, int index, bool moved)
    {
        if(moved && StationUI.Pixels(r).Contains(Event.current.mousePosition)) selected=index;
    }

    private float Slider(int index,string label,float value,float min,float max,string format,
        float x,float y,float width,bool moved,int adjust,bool normalized=false)
    {
        var row=new Rect(x,y,width,58);
        Hover(row,index,moved);
        var color = selected==index ? StationUI.Amber : StationUI.Muted;
        float previous=value;
        if(selected==index) value=Mathf.Clamp(value+adjust*(max-min)/50f,min,max);
        var track=new Rect(x,y+30,width,23);
        if(sliderThumb==null) sliderThumb=new GUIStyle();
        sliderThumb.fixedWidth=8*StationUI.Scale;
        sliderThumb.fixedHeight=18*StationUI.Scale;
        value=GUI.HorizontalSlider(StationUI.Pixels(track),value,min,max,GUIStyle.none,sliderThumb);
        float t=Mathf.InverseLerp(min,max,value);
        StationUI.Text(new Rect(x,y,width-67,29),label,19,StationUI.Ivory);
        string reading=format=="P0" ? Mathf.RoundToInt((normalized?t:value)*100)+" %" : value.ToString(format);
        StationUI.Text(new Rect(x+width-65,y,65,29),reading,17,color,TextAnchor.MiddleRight);
        StationUI.Fill(new Rect(x+4,y+40,width-8,3),StationUI.Rule);
        StationUI.Fill(new Rect(x+4,y+40,(width-8)*t,3),color);
        StationUI.Fill(new Rect(x+(width-8)*t,y+34,8,15),color);
        dirty |= !Mathf.Approximately(previous,value);
        return value;
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
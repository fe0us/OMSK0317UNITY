using UnityEngine;

// All layout coordinates are in station-sign units. Fonts rasterize at the final pixel size.
internal static class StationUI
{
    internal static readonly Color Ink = new Color32(19, 25, 26, 250);
    internal static readonly Color Ivory = new Color32(236, 228, 209, 255);
    internal static readonly Color Muted = new Color32(184, 185, 172, 255);
    internal static readonly Color Amber = new Color32(237, 177, 80, 255);
    internal static readonly Color Rule = new Color32(76, 80, 75, 255);
    internal static Font Font;
    private static GUIStyle textStyle;
    internal static float Scale => Mathf.Min(Mathf.Clamp(Screen.height / 780f, .8f, 2f),
        Mathf.Min(Screen.width / 500f, Screen.height / 460f));
    internal static float Width => Screen.width / Scale;
    internal static float Height => Screen.height / Scale;
    internal static Rect Pixels(Rect r)
    {
        float s = Scale;
        return Rect.MinMaxRect(Mathf.Round(r.xMin*s), Mathf.Round(r.yMin*s),
            Mathf.Round(r.xMax*s), Mathf.Round(r.yMax*s));
    }
    internal static void Fill(Rect area, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        var old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(Pixels(area), Texture2D.whiteTexture);
        GUI.color = old;
    }
    internal static void Text(Rect area, string value, int size, Color color,
        TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (textStyle == null) textStyle = new GUIStyle();
        textStyle.font = Font;
        textStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * Scale));
        textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        textStyle.normal.textColor = color;
        textStyle.alignment = align;
        textStyle.wordWrap = wrap;
        textStyle.clipping = TextClipping.Clip;
        GUI.Label(Pixels(area), value, textStyle);
    }
    internal static void Plate(Rect r)
    {
        Fill(new Rect(r.x + 3, r.y + 4, r.width, r.height), new Color(0,0,0,.32f));
        Fill(r, Rule);
        Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2), Ink);
        Fill(new Rect(r.x,r.y,46,3), Amber);
    }
    internal static bool Button(Rect r, string label, bool selected)
    {
        Fill(r, selected ? Amber : new Color32(37,44,44,255));
        Text(new Rect(r.x+18,r.y,r.width-62,r.height),label,22,selected ? Ink : Ivory);
        if (selected)
        {
            float x=r.xMax-29, y=r.center.y;
            Fill(new Rect(x-7,y,12,2),Ink);
            for (int i=0;i<5;i++)
            {
                Fill(new Rect(x+i,y-4+i,2,2),Ink);
                Fill(new Rect(x+i,y+4-i,2,2),Ink);
            }
        }
        return GUI.Button(Pixels(r), GUIContent.none, GUIStyle.none);
    }
    internal static void Caption(string time, string heading, string message, string count = null)
    {
        float w = Mathf.Min(700, Width - 32);
        float h = w < 580 ? 99 : 80;
        var r = new Rect((Width-w)/2,Height-h-18,w,h);
        Plate(r);
        Text(new Rect(r.x+17,r.y+7,66,23),time,17,Amber,TextAnchor.MiddleLeft,true);
        Fill(new Rect(r.x+77,r.y+13,1,13),Rule);
        Text(new Rect(r.x+90,r.y+7,w-220,23),heading,13,Muted,TextAnchor.MiddleLeft,true);
        if(count!=null) Text(new Rect(r.xMax-134,r.y+7,117,23),count,14,Ivory,TextAnchor.MiddleRight);
        Fill(new Rect(r.x+17,r.y+33,w-34,1),Rule);
        Text(new Rect(r.x+17,r.y+36,w-34,h-41),message,19,Ivory,TextAnchor.MiddleLeft,false,true);
    }
}

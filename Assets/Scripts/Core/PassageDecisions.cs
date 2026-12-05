using UnityEngine;

public sealed class PassageDecisions : MonoBehaviour
{
    [SerializeField] private LoopGate startingEntrance;
    [SerializeField] private PassageAnomalies anomalies;
    private readonly System.Collections.Generic.List<PassageAnomalies.Effect> remaining = new System.Collections.Generic.List<PassageAnomalies.Effect>();
    private PassageAnomalies.Effect DrawEffect()
    {
        if (remaining.Count == 0)
        {
            foreach (PassageAnomalies.Effect effect in System.Enum.GetValues(typeof(PassageAnomalies.Effect)))
            {
                if (effect != PassageAnomalies.Effect.Normal)
                    remaining.Add(effect);
            }
        }

        int index = Random.Range(0, remaining.Count);
        var chosen = remaining[index];
        remaining.RemoveAt(index);
        return chosen;
    }
    [SerializeField, Range(0f, 1f)] private float anomalyChance = .65f;
    [SerializeField, Min(.5f)] private float feedbackSeconds = 4f;

    [SerializeField, Min(1)] private int requiredStreak = 7;

    public bool Won { get; private set; }

    private LoopGate entrance;
    private PassageAnomalies.Effect nextEffect;
    private bool learning;
    private int streak;
    private string feedback;
    private float showUntil;
    private string feedbackHeading;

    private void Awake()
    {
        learning = true;
        entrance = startingEntrance;
    }

    public bool CanLeaveThrough(LoopGate gate)
    {
        // During the tour, walking back onto the starting plaza just lets you explore it.
        return !learning || gate != entrance;
    }

    public void FinishPass(LoopGate gate)
    {
        bool nextAnomaly;
        if (learning)
        {
            learning = false;
            feedbackHeading = "ПЕРВЫЙ ПРОХОД";
            feedback = "Теперь сравни переход с тем, каким ты его запомнил.";
            nextAnomaly = true;
        }
        else
        {
            bool returned = gate == entrance;
            bool correct = returned == (anomalies.Current != PassageAnomalies.Effect.Normal);
            streak = correct ? streak + 1 : 0;
            feedbackHeading = correct ? "ВЕРНО" : "СЕРИЯ ПРЕРВАНА";
            if (correct)
                feedback = returned ? "В переходе была аномалия. Ты вовремя вернулся." : "Всё было на своих местах. Ты выбрал верный выход.";
            else
                feedback = returned ? "Переход не изменился. Можно было идти дальше." : "В переходе была аномалия. Нужно было вернуться ко входу.";
            if (streak >= requiredStreak)
            {
                Won = true;
                nextEffect = PassageAnomalies.Effect.Normal;
                return;
            }
            nextAnomaly = anomalyChance >= 1f || Random.value < anomalyChance;
        }
        entrance = gate.ArrivalGate;
        nextEffect = nextAnomaly ? DrawEffect() : PassageAnomalies.Effect.Normal;
        showUntil = Time.time + feedbackSeconds;
    }

    public void ApplyNextPass() => anomalies.SetEffect(nextEffect);

    private void OnGUI()
    {
        if (Time.timeScale == 0f || Won || Event.current.type != EventType.Repaint)
            return;
        GUI.depth = 1;
        if (learning)
        {
            StationUI.Caption("03:33","ПЕРВЫЙ ПРОХОД","Запомни переход. Пройди до дальнего поворота.");
            return;
        }

        bool result = Time.time < showUntil;
        StationUI.Caption("03:33",result ? feedbackHeading : "МАРШРУТ",
            result ? feedback : "Заметил изменение? Вернись ко входу. Всё знакомо? Иди дальше.",
            "Подряд   " + streak + " / " + requiredStreak);
    }
}

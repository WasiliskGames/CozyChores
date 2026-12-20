using TMPro;
using UnityEngine;

[RequireComponent(typeof(YardGoals))]
public sealed class YardGoalsUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text label;

    private YardGoals _goals;

    private void Awake()
    {
        _goals = GetComponent<YardGoals>();
    }

    private void OnEnable()
    {
        _goals.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        _goals.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (label == null)
            return;

        int built = Mathf.Min(_goals.SnowmenBuilt, _goals.RequiredSnowmen);
        string slide = _goals.SlideRidden ? "Done" : "0/1";
        string task = _goals.SlideBuilt ? "Ride the tube" : "Build a slide";
        HearthActivity hearth = _goals.Hearth;
        string wood = "";
        if (hearth != null)
        {
            if (hearth.Lit)
                wood = "\nLight the stove   Done";
            else if (hearth.Loaded)
                wood = "\nLight the stove   0/1";
            else if (hearth.Logs == hearth.RequiredLogs)
                wood = "\nDeliver firewood   0/1";
            else
                wood = $"\nChop firewood   {hearth.Logs}/{hearth.RequiredLogs}";
        }

        string tea = _goals.Tea == null ? "" : _goals.Tea.HasHadTea ? "\nHave tea   Done" : "\nHave tea   0/1";
        string snow = _goals.YardZones == null ? "" : $"\nClear the yard   {_goals.YardZones.Percent}%";
        label.text = $"Build snowmen   {built}/{_goals.RequiredSnowmen}\n{task}   {slide}{wood}{tea}{snow}";
    }
}

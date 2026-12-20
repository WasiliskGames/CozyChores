using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
public sealed class YardMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private GameObject overlay;
    [SerializeField] private GameObject help;
    [SerializeField] private GameObject tasks;
    [SerializeField] private GameObject pause;
    [SerializeField] private GameObject corner;
    [SerializeField] private GameObject yardGoals;
    [SerializeField] private Button closeHelp;
    [SerializeField] private Button closeTasks;
    [SerializeField] private Button resume;

    public PlayerInputReader Player => input;
    public event System.Action<bool> MenuChanged;

    private float _previousTimeScale;
    private bool _open;

    private void OnEnable()
    {
        closeHelp.onClick.AddListener(Close);
        closeTasks.onClick.AddListener(Close);
        resume.onClick.AddListener(Close);
    }

    private void Update()
    {
        if (input == null)
            return;

        if (input.PausePressed)
        {
            if (_open)
                Close();
            else
                OpenHelp(false);
        }
        else if (input.HelpPressed && !pause.activeSelf)
        {
            if (_open)
                Close();
            else
                OpenHelp(true);
        } else if (input.TasksPressed && !pause.activeSelf)
        {
            if (_open)
                Close();
            else
                OpenTasks(true);
        }
    }

    private void OpenHelp(bool showHelp)
    {
        _previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        _open = true;
        input.SetMenuOpen(true);
        corner.SetActive(false);
        help.SetActive(showHelp);
        pause.SetActive(!showHelp);
        overlay.SetActive(true);
        MenuChanged?.Invoke(true);
    }
    
    private void OpenTasks(bool showTasks)
    {
        yardGoals.SetActive(false);
        _previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        _open = true;
        input.SetMenuOpen(true);
        corner.SetActive(false);
        tasks.SetActive(showTasks);
        pause.SetActive(!showTasks);
        overlay.SetActive(true);
        MenuChanged?.Invoke(true);
    }

    private void Close()
    {
        if (!_open)
            return;

        _open = false;
        Time.timeScale = _previousTimeScale;
        if (input != null)
            input.SetMenuOpen(false);

        overlay.SetActive(false);
        pause.SetActive(false);
        help.SetActive(false);
        tasks.SetActive(false);
        yardGoals.SetActive(true);
        corner.SetActive(true);
        MenuChanged?.Invoke(false);
    }

    private void OnDisable()
    {
        Close();
        closeHelp.onClick.RemoveListener(Close);
        resume.onClick.RemoveListener(Close);
    }
}

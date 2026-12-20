using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
public sealed class YardMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private GameObject overlay;
    [SerializeField] private GameObject help;
    [SerializeField] private GameObject tasks;
    [SerializeField] private GameObject gameCompleted;
    [SerializeField] private GameObject pause;
    [SerializeField] private GameObject corner;
    [SerializeField] private GameObject yardGoals;
    [SerializeField] private Button closeHelp;
    [SerializeField] private Button closeTasks;
    [SerializeField] private Button resume;
    [SerializeField] private Button restartGame;
    
    private YardGoals _goals;

    public PlayerInputReader Player => input;
    public YardGoals Goals => _goals;
    public event Action<bool> MenuChanged;

    private float _previousTimeScale;
    private bool _open;
    private bool _gameCompleted = false;
    private bool _gameCompletedOpen = false;

    private void Awake()
    {
        YardGoals goals = yardGoals.GetComponentInChildren<YardGoals>(true);
        if (goals == null)
            return;

        _goals = goals;
    }

    private void OnEnable()
    {
        closeHelp.onClick.AddListener(Close);
        closeTasks.onClick.AddListener(Close);
        restartGame.onClick.AddListener(RestartGame);
        resume.onClick.AddListener(Close);
        
        if (_goals != null)
            _goals.Changed += OnGoalsChanged;
    }

    private void Update()
    {
        if (input == null || _gameCompletedOpen)
            return;

        if (_gameCompleted)
        {
            Debug.Log("1");
            if (_open && !_gameCompletedOpen)
            {
                Close();
            }
            OpenGameCompleted(true);
            return;
        }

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

    private void OpenGameCompleted(bool showCompletedGame)
    {
        _previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        _gameCompletedOpen = true;
        input.SetMenuOpen(true);
        corner.SetActive(false);
        gameCompleted.SetActive(showCompletedGame);
        pause.SetActive(!showCompletedGame);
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

    private void RestartGame()
    {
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

        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }
    
    private void OnGoalsChanged()
    {
        if (_goals.AllComplete)
        {
            _gameCompleted = true;
        }
    }

    private void OnDisable()
    {
        Close();
        if (_goals != null)
            _goals.Changed -= OnGoalsChanged;

        closeTasks.onClick.RemoveListener(Close);
        restartGame.onClick.RemoveListener(RestartGame);
        closeHelp.onClick.RemoveListener(Close);
        resume.onClick.RemoveListener(Close);
    }
}

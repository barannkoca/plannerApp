using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace plannerApp;

public partial class MainPage : ContentPage, INotifyPropertyChanged
{
    private ObservableCollection<PlannerTask> _tasks = new ObservableCollection<PlannerTask>();
    private ObservableCollection<PlannerTask> _filteredTasks = new ObservableCollection<PlannerTask>();
    private TaskFilter _currentFilter = TaskFilter.All;

    public ObservableCollection<PlannerTask> Tasks
    {
        get => _tasks;
        set
        {
            _tasks = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<PlannerTask> FilteredTasks
    {
        get => _filteredTasks;
        set
        {
            _filteredTasks = value;
            OnPropertyChanged();
        }
    }

    private string _allButtonColor = "#4A90E2";
    public string AllButtonColor
    {
        get => _allButtonColor;
        set
        {
            _allButtonColor = value;
            OnPropertyChanged();
        }
    }

    private string _pendingButtonColor = "#95A5A6";
    public string PendingButtonColor
    {
        get => _pendingButtonColor;
        set
        {
            _pendingButtonColor = value;
            OnPropertyChanged();
        }
    }

    private string _completedButtonColor = "#95A5A6";
    public string CompletedButtonColor
    {
        get => _completedButtonColor;
        set
        {
            _completedButtonColor = value;
            OnPropertyChanged();
        }
    }

    public ICommand AddTaskCommand { get; }
    public ICommand DeleteTaskCommand { get; }
    public ICommand ClearAllCommand { get; }
    public ICommand ShowAllCommand { get; }
    public ICommand ShowPendingCommand { get; }
    public ICommand ShowCompletedCommand { get; }

    public MainPage()
    {
        InitializeComponent();

        AddTaskCommand = new Command(OnAddTask);
        DeleteTaskCommand = new Command<PlannerTask>(OnDeleteTask);
        ClearAllCommand = new Command(OnClearAll);
        ShowAllCommand = new Command(OnShowAll);
        ShowPendingCommand = new Command(OnShowPending);
        ShowCompletedCommand = new Command(OnShowCompleted);

        BindingContext = this;

        UpdateCurrentDate();
        PriorityPicker.SelectedIndex = 1;

        Tasks.CollectionChanged += (s, e) =>
        {
            UpdateStatistics();
            ApplyFilter();
        };
    }

    private void UpdateCurrentDate()
    {
        CurrentDateLabel.Text = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
    }

    private void OnAddTask()
    {
        if (string.IsNullOrWhiteSpace(TaskTitleEntry.Text))
        {
            DisplayAlert("⚠️ Validation", "Please enter a task title", "OK");
            return;
        }

        var newTask = new PlannerTask
        {
            Id = Guid.NewGuid().ToString(),
            Title = TaskTitleEntry.Text.Trim(),
            Time = TaskTimePicker.Time,
            Priority = PriorityPicker.SelectedItem?.ToString() ?? "🟡 Medium",
            IsImportant = IsImportantCheckBox.IsChecked,
            CreatedAt = DateTime.Now,
            IsCompleted = false
        };

        Tasks.Add(newTask);

        if (Tasks.Count > 7)
        {
            Tasks.RemoveAt(0);
        }

        TaskTitleEntry.Text = string.Empty;
        TaskTimePicker.Time = DateTime.Now.TimeOfDay;
        PriorityPicker.SelectedIndex = 1;
        IsImportantCheckBox.IsChecked = false;

        UpdateStatistics();
    }

    private void OnDeleteTask(PlannerTask? task)
    {
        if (task != null && Tasks.Contains(task))
        {
            Tasks.Remove(task);
            UpdateStatistics();
        }
    }

    private async void OnClearAll()
    {
        if (Tasks.Count == 0)
        {
            await DisplayAlert("ℹ️ Info", "No tasks to clear", "OK");
            return;
        }

        bool answer = await DisplayAlert("⚠️ Confirm",
            $"Are you sure you want to delete all {Tasks.Count} tasks?",
            "Yes", "No");

        if (answer)
        {
            Tasks.Clear();
            UpdateStatistics();
        }
    }

    private void OnShowAll()
    {
        _currentFilter = TaskFilter.All;
        UpdateFilterButtons();
        ApplyFilter();
        TasksSectionTitle.Text = "📋 All Tasks";
        EmptyViewLabel.Text = "No tasks yet!";
    }

    private void OnShowPending()
    {
        _currentFilter = TaskFilter.Pending;
        UpdateFilterButtons();
        ApplyFilter();
        TasksSectionTitle.Text = "⏳ Pending Tasks";
        EmptyViewLabel.Text = "No pending tasks!";
    }

    private void OnShowCompleted()
    {
        _currentFilter = TaskFilter.Completed;
        UpdateFilterButtons();
        ApplyFilter();
        TasksSectionTitle.Text = "✅ Completed Tasks";
        EmptyViewLabel.Text = "No completed tasks yet!";
    }

    private void UpdateFilterButtons()
    {
        AllButtonColor = _currentFilter == TaskFilter.All ? "#4A90E2" : "#95A5A6";
        PendingButtonColor = _currentFilter == TaskFilter.Pending ? "#E67E22" : "#95A5A6";
        CompletedButtonColor = _currentFilter == TaskFilter.Completed ? "#27AE60" : "#95A5A6";
    }

    private void ApplyFilter()
    {
        FilteredTasks.Clear();

        var tasksToShow = _currentFilter switch
        {
            TaskFilter.Pending => Tasks.Where(t => !t.IsCompleted),
            TaskFilter.Completed => Tasks.Where(t => t.IsCompleted),
            _ => Tasks
        };

        foreach (var task in tasksToShow)
        {
            FilteredTasks.Add(task);
        }

        UpdateTaskCount();
    }

    private void UpdateTaskCount()
    {
        int count = FilteredTasks.Count;
        TaskCountLabel.Text = $"{count} task{(count != 1 ? "s" : "")}";
    }

    private void OnTaskCompletedChanged(object? sender, CheckedChangedEventArgs e)
    {
        UpdateStatistics();

        // Eğer tamamlanan veya bekleyen filtresi aktifse listeyi güncelle
        if (_currentFilter != TaskFilter.All)
        {
            // Kısa bir gecikme ile filtreyi uygula (animasyon için)
            Task.Delay(300).ContinueWith(_ =>
            {
                MainThread.BeginInvokeOnMainThread(() => ApplyFilter());
            });
        }
    }

    private void UpdateStatistics()
    {
        var completedCount = Tasks.Count(t => t.IsCompleted);
        var pendingCount = Tasks.Count - completedCount;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            CompletedCountLabel.Text = completedCount.ToString();
            PendingCountLabel.Text = pendingCount.ToString();
        });
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected new virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public enum TaskFilter
{
    All,
    Pending,
    Completed
}

public class PlannerTask : INotifyPropertyChanged
{
    private bool _isCompleted;

    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public TimeSpan Time { get; set; }
    public string Priority { get; set; } = string.Empty;
    public bool IsImportant { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool IsCompleted
    {
        get => _isCompleted;
        set
        {
            _isCompleted = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TitleColor));
            OnPropertyChanged(nameof(TitleDecoration));
        }
    }

    public string TimeDisplay => Time.ToString(@"hh\:mm");
    public string ImportantBadge => "⭐ Important";
    public string CreatedAtDisplay => CreatedAt.ToString("MMM dd, HH:mm");

    // Tamamlanan görevler için renk ve stil değişiklikleri
    public Color TitleColor => IsCompleted ? Color.FromArgb("#95A5A6") : Color.FromArgb("#2C3E50");
    public TextDecorations TitleDecoration => IsCompleted ? TextDecorations.Strikethrough : TextDecorations.None;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
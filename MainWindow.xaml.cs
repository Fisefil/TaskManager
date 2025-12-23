using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using TaskManager.handlers;
using TaskManager.tools.DB;

public class RelayCommand<T> : ICommand
{
    private readonly Action<T> _execute;
    private readonly Func<T, bool>? _canExecute;

    public RelayCommand(Action<T> execute, Func<T, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
        => parameter is T t && (_canExecute?.Invoke(t) ?? true);

    public void Execute(object? parameter)
    {
        if (parameter is T t)
            _execute(t);
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}
namespace TaskManager
{
    public class TaskRow : INotifyPropertyChanged
    {
        public ICommand RenameCommand { get; }
        public ICommand DeleteCommand { get; }

        public TaskRow(MainWindow owner)
        {
            RenameCommand = new RelayCommand<TaskRow>(_ => owner.RenameTask(this));
            DeleteCommand = new RelayCommand<TaskRow>(_ => owner.DeleteTask(this));

            Tags.CollectionChanged += (_, __) =>
                OnPropertyChanged(nameof(VisibleTags));
        }

        public int Id { get; set; }

        private string _name = "";
        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged(nameof(Name));
            }
        }

        public ObservableCollection<string> Tags { get; } = new();

        public IEnumerable<string> VisibleTags => Tags.Take(5);

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public TaskRow()
        {
            Tags.CollectionChanged += (_, __) =>
                OnPropertyChanged(nameof(VisibleTags));
        }
        public string Status { get; set; } = "";
        public string Date { get; set; } = "";
    }
    public partial class MainWindow : Window
    {
        private TaskCollector _coll;
        private DataAccess _access;
        private ICollectionView _tasksView;

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                ApplyFilter();
            }
        }

        public ObservableCollection<TaskRow> LoadTask { get; } = new();

        public ICommand RenameCommand { get; }
        public ICommand DeleteCommand { get; }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            RenameCommand = new RelayCommand<TaskRow>(RenameTask);
            DeleteCommand = new RelayCommand<TaskRow>(DeleteTask);

            LoadTasks();

            _tasksView = CollectionViewSource.GetDefaultView(LoadTask);
            _tasksView.Filter = FilterTask;
        }

        private bool FilterTask(object obj)
        {
            if (obj is not TaskRow task)
                return false;

            if (string.IsNullOrWhiteSpace(SearchText))
                return true;

            var text = SearchText.Trim().ToLower();

            if (task.Tags.Any(t => t.ToLower().Contains(text)))
                return true;

            return task.Name.ToLower().Contains(text);
        }


        private void LoadTasks()
        {
            _coll = new TaskCollector();

            LoadTask.Clear();
            foreach (var task in _coll.TasksList())
            {
                var row = new TaskRow(this)
                {
                    Id = task.Id,
                    Name = task.Name,
                    Status = task.Status,
                    Date = task.Date
                };

                foreach (var tag in task.Tags)
                    row.Tags.Add(tag);

                LoadTask.Add(row);
            }
        }
        private void ApplyFilter()
        {
            _tasksView?.Refresh();
        }


        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            _access = new DataAccess("tasks.db");
            _access.AddTask("New Task");
            LoadTasks();
        }

        private void TagButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            var task = (TaskRow)button.CommandParameter;
            var tagName = (string)button.Content;

            var db = new DataAccess("tasks.db");
            db.RemoveTagFromTask(task.Id, tagName);

            task.Tags.Remove(tagName);
            LoadTasks();
        }


        private void AddTag_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;
            var task = (TaskRow)button.DataContext;

            var db = new DataAccess("tasks.db");
            var allTags = db.AllTags();

            var cm = new ContextMenu();

            foreach (var t in allTags)
            {
                var mi = new MenuItem
                {
                    Header = t.Name,
                    Tag = t
                };
                mi.Click += (s, ev) =>
                {
                    var menuItem = (MenuItem)s;
                    var tag = (Tag)menuItem.Tag;
                    db.AddTagToTask(task.Id, tag.Id);
                    if (!task.Tags.Contains(tag.Name))
                        task.Tags.Add(tag.Name);
                };

                cm.Items.Add(mi);
            }

            cm.Items.Add(new Separator());

            var createMi = new MenuItem { Header = "Create new tag..." };
            createMi.Click += (s, ev) =>
            {
                var dlg = new InputDialog("New tag name:");
                if (dlg.ShowDialog() == true)
                {
                    var newName = dlg.Value?.Trim();
                    if (!string.IsNullOrEmpty(newName))
                    {
                        int TagId = db.AddTag(newName);
                        db.AddTagToTask(task.Id, TagId);
                        if (!task.Tags.Contains(newName))
                            task.Tags.Add(newName);
                    }
                }
            };
            cm.Items.Add(createMi);
            cm.PlacementTarget = button;
            cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            cm.IsOpen = true;
        }
        public void RenameTask(TaskRow task)
        {
            var dlg = new InputDialog("New name:");
            if (dlg.ShowDialog() == true)
            {
                var name = dlg.Value?.Trim();
                if (string.IsNullOrEmpty(name)) return;

                new DataAccess("tasks.db").RenameTask(task.Id, name);
                task.Name = name;
            }
        }

        public void DeleteTask(TaskRow task)
        {
            new DataAccess("tasks.db").DeleteTask(task.Id);
            LoadTask.Remove(task);
        }

        private void RowContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            var cm = (ContextMenu)sender;
            var row = cm.PlacementTarget as DataGridRow;

            if (row == null) return;

            foreach (MenuItem mi in cm.Items)
                mi.Tag = row.DataContext;
        }

        private void TaskRow_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is not DataGridRow row)
                return;

            if (row.DataContext is not TaskRow task)
                return;

            if (task == null)
                return;

            OpenSubtasks(task);
        }
        private void OpenSubtasks(TaskRow task)
        {
            var wnd = new SubtasksWindow(task.Id, task.Name);
            wnd.Owner = this;
            wnd.Closed += (_, __) =>
            {
                LoadTasks();
            };
            wnd.ShowDialog();
        }
    }

}

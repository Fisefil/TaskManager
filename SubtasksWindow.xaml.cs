using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskManager.handlers;
using TaskManager.tools.DB;


namespace TaskManager
{
    public class SubtaskColl : INotifyPropertyChanged
    {
        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                _isExpanded = value;
                OnPropertyChanged(nameof(IsExpanded));
                OnPropertyChanged(nameof(ExpandIcon));
            }
        }
        public string ExpandIcon => IsExpanded ? "v" : ">";

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public SubtaskColl(SubtasksWindow subtasksWindow)
        {
            SubtasksWindow = subtasksWindow;
        }

        public int Num { get; set; }
        public int Id { get; set; }

        private string _name;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                OnPropertyChanged(nameof(Name));
            }
        }

        public int TaskId { get; set; }

        private string? _description;
        public string? Description
        {
            get => _description;
            set
            {
                if (_description == value) return;
                _description = value;
                OnPropertyChanged(nameof(Description));
            }
        }

        private DateTime? _date;
        public DateTime? Date
        {
            get => _date;
            set
            {
                if (_date == value) return;
                _date = value;
                OnPropertyChanged(nameof(Date));
                OnPropertyChanged(nameof(TextDate));
            }
        }

        public string TextDate => Date?.ToString("dd.MM.yyyy") ?? "-";

        private string _status;
        public string Status
        {
            get => _status;
            set
            {
                if (_status == value) return;
                _status = value;
                OnPropertyChanged(nameof(Status));
            }
        }

        public SubtasksWindow SubtasksWindow { get; }
    }
    public partial class SubtasksWindow : Window
    {
        public ObservableCollection<SubtaskColl> subtaskColls { get; } = new();

        private int numeration = 0;
        private readonly int _taskId;
        private DataAccess _access;

        public SubtasksWindow(int taskId, string taskName)
        {
            InitializeComponent();
            DataContext = this;
            _taskId = taskId;
            Title = $"Subtasks: {taskName}";
            LoadSubtasks();
        }

        private void LoadSubtasks()
        {
            _access = new("tasks.db");
            var needSubtasks = _access.AllSubtasks()
                            .Where(s => s.TaskId == _taskId)
                            .OrderBy(s => s.Date == null)
                            .ThenBy(s => s.Date)
                            .ToList();

            subtaskColls.Clear();
            numeration = 0;

            foreach (var subtask in needSubtasks)
            {
                numeration++;
                var row = new SubtaskColl(this)
                {
                    Num = numeration,
                    Id = subtask.Id,
                    Name = subtask.Name,
                    Description = subtask.Description,
                    Date = subtask.Date,
                    Status = subtask.Status == 1 ? "Done" : "Incomplete"
                };
                subtaskColls.Add(row);
            }

        }

        private void DescriptionBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (button.DataContext is not SubtaskColl row)
                return;

            row.IsExpanded = !row.IsExpanded;
        }
        private void AddSubtask_Click(object sender, RoutedEventArgs e)
        {
            const string defaultName = "New subtask";

            int newId = _access.AddSubtask(_taskId, defaultName);

            var row = new SubtaskColl(this)
            {
                Id = newId,
                TaskId = _taskId,
                Name = defaultName,
                Description = null,
                Date = null,
                Status = "Incomplete",
                IsExpanded = true
            };

            subtaskColls.Insert(0, row);
        }
        private void DataGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            if (e.EditAction != DataGridEditAction.Commit)
                return;

            if (e.Row.Item is not SubtaskColl row)
                return;

            _access.UpdateSubtaskName(row.Id, row.Name);
        }

        private void StatusSwap_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (button.DataContext is not SubtaskColl row)
                return;

            bool isDone = row.Status == "Done";
            row.Status = isDone ? "Incomplete" : "Done";

            _access.UpdateSubtaskStatus(row.Id, row.Status == "Done");
        }
        private void Description_MouseClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is not TextBlock tb)
                return;

            tb.ContextMenu.PlacementTarget = tb;
            tb.ContextMenu.IsOpen = true;
        }
        private void Date_MouseClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is not TextBlock tb)
                return;

            tb.ContextMenu.PlacementTarget = tb;
            tb.ContextMenu.IsOpen = true;
        }

        private void EditDescription_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuItem mi)
                return;

            if (mi.Parent is not ContextMenu cm)
                return;

            if (cm.PlacementTarget is not TextBlock tb)
                return;

            if (tb.DataContext is not SubtaskColl row)
                return;

            var dlg = new InputDialog("Edit description:");
            if (dlg.ShowDialog() != true)
                return;

            var newDesc = dlg.Value?.Trim();
            if (string.IsNullOrEmpty(newDesc))
                return;

            row.Description = newDesc;

            _access.UpdateSubtaskDescription(row.Id, newDesc);
        }

        private void EditDate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuItem mi)
                return;

            if (mi.Parent is not ContextMenu cm)
                return;

            if (cm.PlacementTarget is not TextBlock tb)
                return;

            if (tb.DataContext is not SubtaskColl row)
                return;

            var dlg = new InputDialog("Enter date (dd.MM.yyyy):");
            if (dlg.ShowDialog() != true)
                return;

            var text = dlg.Value?.Trim();
            if (string.IsNullOrEmpty(text))
                return;

            if (!DateTime.TryParseExact(
                    text,
                    "dd.MM.yyyy",
                    null,
                    System.Globalization.DateTimeStyles.None,
                    out var date))
            {
                MessageBox.Show("Invalid date format. Use dd.MM.yyyy");
                return;
            }

            row.Date = date;

            _access.UpdateSubtaskDate(row.Id, date);
        }


    }
}

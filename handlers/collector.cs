using TaskManager.tools.DB;

public class TaskInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public required string Status { get; set; }
    public required string Date { get; set; }
    public required List<string> Tags { get; set; }

    public string TagsText => Tags == null || Tags.Count == 0 ? "+" : string.Join(" #", Tags);
}

namespace TaskManager.handlers
{
    public class TaskCollector
    {
        public List<TaskInfo> TasksList()
        {
            DataAccess db = new("tasks.db");

            var tasks = db.AllTasks();
            var subtasks = db.AllSubtasks();
            var tagTasks = db.AllTagsTasks();
            var tags = db.AllTags();

            var colTasks = new List<TaskInfo>();

            foreach (var t in tasks)
            {
                var sts = subtasks.Where(s => s.TaskId == t.Id).ToList();
                int done = sts.Count(s => s.Status == 1);
                int total = sts.Count;
                DateTime? maxDate = sts.Count > 0 ? sts.Max(s => s.Date) : null;

                var taskTags = tagTasks
                    .Where(tt => tt.TaskId == t.Id)
                    .Join(tags, tt => tt.TagId, tag => tag.Id, (tt, tag) => tag.Name)
                    .ToList();

                colTasks.Add(new TaskInfo
                {
                    Id = t.Id,
                    Name = t.Name,
                    Status = $"{done}/{total}",
                    Date = maxDate?.ToString("dd.MM.yyyy") ?? "-",
                    Tags = taskTags
                });
            }
            return colTasks;
        }
        public List<string> TagsById(int Id)
        {
            DataAccess db = new("tasks.db");
            var tagTasks = db.AllTagsTasks();
            var tags = db.AllTags();

            var taskTags = tagTasks
                .Where(tt => tt.TaskId == Id)
                .Join(tags, tt => tt.TagId, tag => tag.Id, (tt, tag) => tag.Name)
                .ToList();

            return taskTags;
        }

    }
}
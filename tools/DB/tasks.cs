using Microsoft.Data.Sqlite;

public class DbTask
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

public class Subtask
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int TaskId { get; set; }
    public string? Description { get; set; }
    public DateTime? Date { get; set; }
    public int Status { get; set; } = 0;
}

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class TagTask
{
    public int Id { get; set; }
    public int TagId { get; set; }
    public int TaskId { get; set; }
}
namespace TaskManager.tools.DB
{
    public class DataAccess
    {
        private readonly string _connectionString;

        public DataAccess(string dbFile)
        {
            _connectionString = $"Data Source={dbFile}";
            InitializeDatabase();
        }

        public void InitializeDatabase()
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                PRAGMA foreign_keys = ON;

                CREATE TABLE IF NOT EXISTS TASKS (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    NAME TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS SUBTASKS (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    NAME TEXT NOT NULL,
                    TASK_ID INTEGER NOT NULL,
                    DESCRIPTION TEXT,
                    DATE TEXT,
                    STATUS INTEGER DEFAULT 0,
                    FOREIGN KEY (TASK_ID) REFERENCES TASKS(ID) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS TAGS (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    NAME TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS TAGS_TASKS (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    TAG_ID INTEGER NOT NULL,
                    TASK_ID INTEGER NOT NULL,
                    FOREIGN KEY (TAG_ID) REFERENCES TAGS(ID) ON DELETE CASCADE,
                    FOREIGN KEY (TASK_ID) REFERENCES TASKS(ID) ON DELETE CASCADE
            );";

            cmd.ExecuteNonQuery();
        }

        public void AddTask(string Name)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO TASKS (NAME) VALUES ($name)";
            cmd.Parameters.AddWithValue("$name", Name);
            cmd.ExecuteNonQuery();
        }
        public int AddSubtask(int taskId, string name)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Subtasks (TASK_ID, NAME, DESCRIPTION, DATE, STATUS)
                VALUES (@taskId, @name, NULL, NULL, 0);
                SELECT last_insert_rowid();
            ";

            cmd.Parameters.AddWithValue("@taskId", taskId);
            cmd.Parameters.AddWithValue("@name", name);

            return Convert.ToInt32(cmd.ExecuteScalar());
        }
        public void RemoveTagFromTask(int taskId, string tagName)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                DELETE FROM TAGS_TASKS
                WHERE TASK_ID = $taskId
                    AND TAG_ID = (SELECT ID FROM TAGS WHERE NAME = $tagName);
            ";

            cmd.Parameters.AddWithValue("$taskId", taskId);
            cmd.Parameters.AddWithValue("$tagName", tagName);

            cmd.ExecuteNonQuery();
        }


        public List<DbTask> AllTasks()
        {
            var tasks = new List<DbTask>();
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ID, NAME FROM TASKS";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tasks.Add(new DbTask
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }

            return tasks;
        }

        public List<Subtask> AllSubtasks()
        {
            var subtasks = new List<Subtask>();
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ID, NAME, TASK_ID, DESCRIPTION, DATE, STATUS FROM SUBTASKS";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                subtasks.Add(new Subtask
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    TaskId = reader.GetInt32(2),
                    Description = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Date = reader.IsDBNull(4) ? null : DateTime.Parse(reader.GetString(4)),
                    Status = reader.GetInt32(5)
                });
            }

            return subtasks;
        }

        public List<Tag> AllTags()
        {
            var tags = new List<Tag>();
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ID, NAME FROM TAGS";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tags.Add(new Tag
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }

            return tags;
        }

        public List<TagTask> AllTagsTasks()
        {
            var tagsTasks = new List<TagTask>();
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ID, TAG_ID, TASK_ID FROM TAGS_TASKS";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tagsTasks.Add(new TagTask
                {
                    Id = reader.GetInt32(0),
                    TagId = reader.GetInt32(1),
                    TaskId = reader.GetInt32(2)
                });
            }

            return tagsTasks;
        }

        public int AddTag(string tagName)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO TAGS (NAME) VALUES ($name);";
            cmd.Parameters.AddWithValue("$name", tagName);
            cmd.ExecuteNonQuery();

            cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ID FROM TAGS WHERE NAME = $name;";
            cmd.Parameters.AddWithValue("$name", tagName);

            using var rdr = cmd.ExecuteReader();
            if (rdr.Read())
                return rdr.GetInt32(0);

            throw new InvalidOperationException("Failed to create or find tag.");
        }
        public void AddTagToTask(int taskId, int tagId)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT OR IGNORE INTO TAGS_TASKS (TAG_ID, TASK_ID)
                VALUES ($tagId, $taskId);";
            cmd.Parameters.AddWithValue("$tagId", tagId);
            cmd.Parameters.AddWithValue("$taskId", taskId);

            cmd.ExecuteNonQuery();
        }
        public void DeleteTask(int taskId)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM TASKS WHERE ID = $id";
            cmd.Parameters.AddWithValue("$id", taskId);
            cmd.ExecuteNonQuery();
        }

        public void RenameTask(int taskId, string newName)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE TASKS SET NAME = $name WHERE ID = $id";
            cmd.Parameters.AddWithValue("$name", newName);
            cmd.Parameters.AddWithValue("$id", taskId);
            cmd.ExecuteNonQuery();
        }

        public void UpdateSubtaskName(int id, string name)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                    UPDATE Subtasks
                    SET NAME = $name
                    WHERE ID = $id
                 """;

            cmd.Parameters.AddWithValue("$name", name);
            cmd.Parameters.AddWithValue("$id", id);

            cmd.ExecuteNonQuery();
        }
        public void UpdateSubtaskStatus(int id, bool isDone)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE SUBTASKS
                SET STATUS = $status
                WHERE ID = $id
             """;

            cmd.Parameters.AddWithValue("$status", isDone ? 1 : 0);
            cmd.Parameters.AddWithValue("$id", id);

            cmd.ExecuteNonQuery();
        }
        public void UpdateSubtaskDescription(int id, string description)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE SUBTASKS
                SET DESCRIPTION = $desc
                WHERE ID = $id
             """;

            cmd.Parameters.AddWithValue("$desc", description);
            cmd.Parameters.AddWithValue("$id", id);

            cmd.ExecuteNonQuery();
        }
        public void UpdateSubtaskDate(int id, DateTime? date)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE SUBTASKS
                SET DATE = $date
                WHERE ID = $id
             """;

            cmd.Parameters.AddWithValue("$id", id);
            cmd.Parameters.AddWithValue("$date", date == null ? DBNull.Value : date);

            cmd.ExecuteNonQuery();
        }

    }
}

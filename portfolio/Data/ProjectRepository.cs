using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

// Every SQL statement about projects lives in this one class.
public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;

    // ASP.NET Core hands in the data source that Program.cs registered.
    public ProjectRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // One SELECT list for every query, so ReadProject can read by position 0 to 10.
    // The last column is the address of the project's first image, or NULL when it has none.
    private const string SelectProject =
        "SELECT p.project_id, p.course_id, p.title, p.summary, p.started_on, p.finished_on, " +
        "       p.video_url, p.repo_url, c.course_code, c.title, " +
        "       (SELECT i.image_url FROM portfolio.project_image i " +
        "         WHERE i.project_id = p.project_id ORDER BY i.sort_order, i.image_id LIMIT 1) " +
        "FROM portfolio.project p " +
        "JOIN portfolio.course c ON p.course_id = c.course_id ";

    // Copies the current row of the reader into a Project.
    private static Project ReadProject(NpgsqlDataReader reader)
    {
        return new Project
        {
            ProjectId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Summary = reader.IsDBNull(3) ? null : reader.GetString(3),
            StartedOn = reader.GetFieldValue<DateOnly>(4),
            FinishedOn = reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5),
            VideoUrl = reader.IsDBNull(6) ? null : reader.GetString(6),
            RepoUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
            CourseCode = reader.GetString(8),
            CourseTitle = reader.GetString(9),
            CoverUrl = reader.IsDBNull(10) ? null : reader.GetString(10)
        };
    }

    // READ: every project, newest first.
    public async Task<List<Project>> GetAllAsync()
    {
        const string sql = SelectProject + "ORDER BY p.started_on DESC, p.project_id DESC;";
        var projects = new List<Project>();
        await using var command = _dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: the projects of one course, newest first.
    public async Task<List<Project>> GetByCourseAsync(long courseId)
    {
        const string sql = SelectProject + "WHERE p.course_id = @course_id ORDER BY p.started_on DESC, p.project_id DESC;";
        var projects = new List<Project>();
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("course_id", courseId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: projects whose title or summary contains the text. ILIKE ignores capital letters.
    public async Task<List<Project>> SearchAsync(string text)
    {
        const string sql = SelectProject +
            "WHERE p.title ILIKE @pattern OR p.summary ILIKE @pattern " +
            "ORDER BY p.started_on DESC, p.project_id DESC;";
        var projects = new List<Project>();
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("pattern", "%" + text + "%");
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: one project, or null when no project has that id.
    public async Task<Project?> GetByIdAsync(long id)
    {
        const string sql = SelectProject + "WHERE p.project_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadProject(reader) : null;
    }

    // CREATE, inside one transaction: the project and every one of its images, or nothing at all.
    // If any statement fails (for example the same image address twice), the transaction is rolled back.
    public async Task<long> AddWithImagesAsync(Project project, List<string> imageUrls)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            const string insertProject =
                "INSERT INTO portfolio.project (course_id, title, summary, started_on, finished_on, video_url, repo_url) " +
                "VALUES (@course_id, @title, @summary, @started_on, @finished_on, @video_url, @repo_url) " +
                "RETURNING project_id;";
            long projectId;
            await using (var command = new NpgsqlCommand(insertProject, connection, transaction))
            {
                command.Parameters.AddWithValue("course_id", project.CourseId);
                command.Parameters.AddWithValue("title", project.Title);
                command.Parameters.AddWithValue("summary", (object?)project.Summary ?? DBNull.Value);
                command.Parameters.AddWithValue("started_on", project.StartedOn);
                command.Parameters.AddWithValue("finished_on", (object?)project.FinishedOn ?? DBNull.Value);
                command.Parameters.AddWithValue("video_url", (object?)project.VideoUrl ?? DBNull.Value);
                command.Parameters.AddWithValue("repo_url", (object?)project.RepoUrl ?? DBNull.Value);
                projectId = (long)(await command.ExecuteScalarAsync())!;
            }

            int order = 1;
            foreach (var url in imageUrls)
            {
                await using var imageCommand = new NpgsqlCommand(
                    "INSERT INTO portfolio.project_image (project_id, image_url, sort_order) " +
                    "VALUES (@project_id, @image_url, @sort_order);",
                    connection, transaction);
                imageCommand.Parameters.AddWithValue("project_id", projectId);
                imageCommand.Parameters.AddWithValue("image_url", url);
                imageCommand.Parameters.AddWithValue("sort_order", order);
                await imageCommand.ExecuteNonQueryAsync();
                order++;
            }

            await transaction.CommitAsync(); // everything worked: make it permanent
            return projectId;
        }
        catch
        {
            await transaction.RollbackAsync(); // something failed: undo everything
            throw;
        }
    }

    // UPDATE: change the project's own columns. Its images have their own page.
    public async Task<int> UpdateAsync(Project project)
    {
        const string sql =
            "UPDATE portfolio.project " +
            "SET course_id = @course_id, title = @title, summary = @summary, started_on = @started_on, " +
            "    finished_on = @finished_on, video_url = @video_url, repo_url = @repo_url " +
            "WHERE project_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("course_id", project.CourseId);
        command.Parameters.AddWithValue("title", project.Title);
        command.Parameters.AddWithValue("summary", (object?)project.Summary ?? DBNull.Value);
        command.Parameters.AddWithValue("started_on", project.StartedOn);
        command.Parameters.AddWithValue("finished_on", (object?)project.FinishedOn ?? DBNull.Value);
        command.Parameters.AddWithValue("video_url", (object?)project.VideoUrl ?? DBNull.Value);
        command.Parameters.AddWithValue("repo_url", (object?)project.RepoUrl ?? DBNull.Value);
        command.Parameters.AddWithValue("id", project.ProjectId);
        return await command.ExecuteNonQueryAsync();
    }

    // DELETE: remove one project. Its images go with it (ON DELETE CASCADE). Returns the rows deleted.
    public async Task<int> DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project WHERE project_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync();
    }
}
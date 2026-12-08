using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

// Every SQL statement about courses lives in this one class.
public class CourseRepository
{
    private readonly NpgsqlDataSource _dataSource;

    // ASP.NET Core hands in the data source that Program.cs registered.
    public CourseRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // Copies the current row of the reader into a Course.
    // The positions 0 to 5 match the column order in every SELECT in this class.
    private static Course ReadCourse(NpgsqlDataReader reader)
    {
        return new Course
        {
            CourseId = reader.GetInt64(0),
            CourseCode = reader.GetString(1),
            Title = reader.GetString(2),
            SchoolYear = reader.GetString(3),
            Semester = reader.GetInt16(4),
            Description = reader.IsDBNull(5) ? null : reader.GetString(5)
        };
    }

    // READ: every course with its number of projects, newest first. LEFT JOIN keeps courses with none.
    public async Task<List<Course>> GetAllAsync()
    {
        const string sql =
            "SELECT c.course_id, c.course_code, c.title, c.school_year, c.semester, c.description, " +
            "       COUNT(p.project_id) " +
            "FROM portfolio.course c " +
            "LEFT JOIN portfolio.project p ON p.course_id = c.course_id " +
            "GROUP BY c.course_id " +
            "ORDER BY c.school_year DESC, c.semester DESC, c.course_code;";
        var courses = new List<Course>();
        await using var command = _dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var course = ReadCourse(reader);
            course.ProjectCount = (int)reader.GetInt64(6);
            courses.Add(course);
        }
        return courses;
    }

    // READ: one course, or null when no course has that id.
    public async Task<Course?> GetByIdAsync(long id)
    {
        const string sql =
            "SELECT course_id, course_code, title, school_year, semester, description " +
            "FROM portfolio.course WHERE course_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCourse(reader) : null;
    }

    // CREATE: insert a new course. The database chooses its course_id.
    public async Task AddAsync(Course course)
    {
        const string sql =
            "INSERT INTO portfolio.course (course_code, title, school_year, semester, description) " +
            "VALUES (@course_code, @title, @school_year, @semester, @description);";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("course_code", course.CourseCode);
        command.Parameters.AddWithValue("title", course.Title);
        command.Parameters.AddWithValue("school_year", course.SchoolYear);
        command.Parameters.AddWithValue("semester", course.Semester);
        command.Parameters.AddWithValue("description", (object?)course.Description ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    // UPDATE: change every editable column of one course.
    public async Task<int> UpdateAsync(Course course)
    {
        const string sql =
            "UPDATE portfolio.course " +
            "SET course_code = @course_code, title = @title, school_year = @school_year, " +
            "    semester = @semester, description = @description " +
            "WHERE course_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("course_code", course.CourseCode);
        command.Parameters.AddWithValue("title", course.Title);
        command.Parameters.AddWithValue("school_year", course.SchoolYear);
        command.Parameters.AddWithValue("semester", course.Semester);
        command.Parameters.AddWithValue("description", (object?)course.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("id", course.CourseId);
        return await command.ExecuteNonQueryAsync();
    }

    // DELETE: remove one course. The database refuses if it still has projects. Returns the rows deleted.
    public async Task<int> DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.course WHERE course_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync();
    }
}
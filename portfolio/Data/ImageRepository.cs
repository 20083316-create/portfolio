using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

// Every SQL statement about project images lives in this one class.
public class ImageRepository
{
    private readonly NpgsqlDataSource _dataSource;

    // ASP.NET Core hands in the data source that Program.cs registered.
    public ImageRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // Copies the current row of the reader into a ProjectImage (positions 0 to 3).
    private static ProjectImage ReadImage(NpgsqlDataReader reader)
    {
        return new ProjectImage
        {
            ImageId = reader.GetInt64(0),
            ProjectId = reader.GetInt64(1),
            ImageUrl = reader.GetString(2),
            SortOrder = reader.GetInt32(3)
        };
    }

    // READ: the images of one project, in order.
    public async Task<List<ProjectImage>> GetByProjectAsync(long projectId)
    {
        const string sql =
            "SELECT image_id, project_id, image_url, sort_order FROM portfolio.project_image " +
            "WHERE project_id = @project_id ORDER BY sort_order, image_id;";
        var images = new List<ProjectImage>();
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", projectId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            images.Add(ReadImage(reader));
        }
        return images;
    }

    // CREATE: add one image at the end of the project's list.
    public async Task AddAsync(long projectId, string imageUrl)
    {
        const string sql =
            "INSERT INTO portfolio.project_image (project_id, image_url, sort_order) " +
            "SELECT @project_id, @image_url, COALESCE(MAX(sort_order), 0) + 1 " +
            "FROM portfolio.project_image WHERE project_id = @project_id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", projectId);
        command.Parameters.AddWithValue("image_url", imageUrl);
        await command.ExecuteNonQueryAsync();
    }

    // UPDATE: change the address of one image. Returns the rows changed.
    public async Task<int> UpdateAsync(long imageId, string imageUrl)
    {
        const string sql = "UPDATE portfolio.project_image SET image_url = @image_url WHERE image_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("image_url", imageUrl);
        command.Parameters.AddWithValue("id", imageId);
        return await command.ExecuteNonQueryAsync();
    }

    // DELETE: remove one image. Returns the rows deleted.
    public async Task<int> DeleteAsync(long imageId)
    {
        const string sql = "DELETE FROM portfolio.project_image WHERE image_id = @id;";
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", imageId);
        return await command.ExecuteNonQueryAsync();
    }

    // UPDATE, inside one transaction: replace the whole list of images of a project.
    // If any insert fails (for example the same address twice), the old images are kept.
    public async Task ReplaceAllAsync(long projectId, List<string> imageUrls)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await using (var delete = new NpgsqlCommand(
                "DELETE FROM portfolio.project_image WHERE project_id = @project_id;",
                connection, transaction))
            {
                delete.Parameters.AddWithValue("project_id", projectId);
                await delete.ExecuteNonQueryAsync();
            }

            int order = 1;
            foreach (var url in imageUrls)
            {
                await using var insert = new NpgsqlCommand(
                    "INSERT INTO portfolio.project_image (project_id, image_url, sort_order) " +
                    "VALUES (@project_id, @image_url, @sort_order);",
                    connection, transaction);
                insert.Parameters.AddWithValue("project_id", projectId);
                insert.Parameters.AddWithValue("image_url", url);
                insert.Parameters.AddWithValue("sort_order", order);
                await insert.ExecuteNonQueryAsync();
                order++;
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
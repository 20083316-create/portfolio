using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// One Project object holds one row of portfolio.project.
public class Project
{
    public long ProjectId { get; set; }                 // project_id BIGINT, the primary key

    [Range(1, long.MaxValue, ErrorMessage = "Choose a course.")]
    public long CourseId { get; set; }                  // course_id BIGINT NOT NULL, foreign key

    [StringLength(100, ErrorMessage = "The title can be at most 100 characters.")]
    public string Title { get; set; } = "";             // title VARCHAR(100) NOT NULL

    public string? Summary { get; set; }                // summary TEXT, may be NULL

    public DateOnly StartedOn { get; set; }             // started_on DATE NOT NULL

    public DateOnly? FinishedOn { get; set; }           // finished_on DATE, may be NULL

    [StringLength(200, ErrorMessage = "The link can be at most 200 characters.")]
    [RegularExpression(Patterns.VideoUrl, ErrorMessage = "Enter a YouTube link such as https://youtu.be/aqz-KE-bpKQ.")]
    public string? VideoUrl { get; set; }               // video_url VARCHAR(200), may be NULL

    [StringLength(200, ErrorMessage = "The link can be at most 200 characters.")]
    [RegularExpression(Patterns.RepoUrl, ErrorMessage = "Enter a GitHub address such as https://github.com/name/repository.")]
    public string? RepoUrl { get; set; }                // repo_url VARCHAR(200), may be NULL

    // The next four are never columns of portfolio.project. They are filled by joins or by the form.
    // They are nullable so that a form that does not send them is still valid.
    public string? CourseCode { get; set; }
    public string? CourseTitle { get; set; }
    public string? CoverUrl { get; set; }
    public string? ImageUrls { get; set; }              // one image address per line, on the add form
}
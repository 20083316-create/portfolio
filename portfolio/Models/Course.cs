using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// One Course object holds one row of portfolio.course.
public class Course
{
    public long CourseId { get; set; }                  // course_id BIGINT, the primary key

    [StringLength(12, ErrorMessage = "The code can be at most 12 characters.")]
    [RegularExpression(Patterns.CourseCode, ErrorMessage = "Use capital letters then numbers, such as DBMWEB1.")]
    public string CourseCode { get; set; } = "";        // course_code VARCHAR(12) NOT NULL, UNIQUE

    [StringLength(100, ErrorMessage = "The title can be at most 100 characters.")]
    public string Title { get; set; } = "";             // title VARCHAR(100) NOT NULL

    [RegularExpression(Patterns.SchoolYear, ErrorMessage = "Write the school year as 2026-2027.")]
    public string SchoolYear { get; set; } = "";        // school_year VARCHAR(9) NOT NULL

    [Range(1, 3, ErrorMessage = "The semester must be 1, 2 or 3.")]
    public short Semester { get; set; } = 1;            // semester SMALLINT NOT NULL, CHECK 1 to 3

    public string? Description { get; set; }            // description TEXT, may be NULL

    public int ProjectCount { get; set; }              // filled by the list query only, never saved
}
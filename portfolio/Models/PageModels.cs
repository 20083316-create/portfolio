namespace portfolio.Models;

// What each page needs, bundled into one object. None of these is a table.

public class HomePage
{
    public List<Course> Courses { get; set; } = new();
    public List<Project>? Results { get; set; }         // null unless the visitor searched
    public string? Query { get; set; }
}

public class CourseDetails
{
    public Course Course { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
}

public class ProjectDetails
{
    public Project Project { get; set; } = new();
    public List<ProjectImage> Images { get; set; } = new();
}

public class EditorHome
{
    public List<Course> Courses { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
}

public class ImagesPage
{
    public Project Project { get; set; } = new();
    public List<ProjectImage> Images { get; set; } = new();
    public string ImageUrls { get; set; } = "";         // the whole list as text, one address per line
}
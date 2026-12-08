namespace portfolio.Models;

// The regular expressions used by the model attributes, the controller and the browser.
public static class Patterns
{
    // One image address: https, a host name, then a path, with no spaces.
    public const string ImageUrl = @"^https://[A-Za-z0-9.-]+\.[A-Za-z]{2,}/[^\s]+$";

    // A YouTube link: watch?v=, youtu.be/ or shorts/ followed by the 11-character video id.
    public const string VideoUrl = @"^(?:https?://)?(?:www\.)?(?:youtube\.com/(?:watch\?v=|shorts/)|youtu\.be/)[A-Za-z0-9_-]{11}(?:[&?][^\s]*)?$";

    // A GitHub repository address.
    public const string RepoUrl = @"^https://github\.com/[A-Za-z0-9-]+/[A-Za-z0-9._-]+/?$";

    // A course code: capital letters then digits, such as DBMWEB1.
    public const string CourseCode = @"^[A-Z]{2,8}[0-9]{1,3}$";

    // A school year such as 2026-2027.
    public const string SchoolYear = @"^[0-9]{4}-[0-9]{4}$";
}
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

// The viewer side: what a visitor sees. Nothing here changes data.
public class HomeController : Controller
{
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;
    private readonly ImageRepository _images;

    // ASP.NET Core hands in the repositories, because Program.cs registered them.
    public HomeController(CourseRepository courses, ProjectRepository projects, ImageRepository images)
    {
        _courses = courses;
        _projects = projects;
        _images = images;
    }

    // GET / and /Home?q=text : every course, or the projects that match a search.
    public async Task<IActionResult> Index(string? q)
    {
        var page = new HomePage { Query = q, Courses = await _courses.GetAllAsync() };
        if (!string.IsNullOrWhiteSpace(q))
        {
            page.Results = await _projects.SearchAsync(q.Trim());
        }
        return View(page);
    }

    // GET /Home/Course/3 : one course and its projects.
    public async Task<IActionResult> Course(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        var details = new CourseDetails { Course = course, Projects = await _projects.GetByCourseAsync(id) };
        return View(details);
    }

    // GET /Home/Project/7 : one project with its images and video.
    public async Task<IActionResult> Project(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        var details = new ProjectDetails { Project = project, Images = await _images.GetByProjectAsync(id) };
        return View(details);
    }

    // GET /Home/Status?code=404 : the friendly page for a missing address.
    public IActionResult Status(int code)
    {
        ViewBag.Code = code;
        return View();
    }

    // The friendly page for anything unexpected.
    public IActionResult Error()
    {
        return View();
    }
}
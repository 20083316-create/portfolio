using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers;

// The editor side: add, change and remove courses, projects and images.
// [Authorize] sends a visitor who is not signed in to the sign-in page.
[Authorize]
public class EditorController : Controller
{
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;
    private readonly ImageRepository _images;

    // ASP.NET Core hands in the repositories, because Program.cs registered them.
    public EditorController(CourseRepository courses, ProjectRepository projects, ImageRepository images)
    {
        _courses = courses;
        _projects = projects;
        _images = images;
    }

    // GET /Editor : both lists, with their buttons.
    public async Task<IActionResult> Index()
    {
        var page = new EditorHome
        {
            Courses = await _courses.GetAllAsync(),
            Projects = await _projects.GetAllAsync()
        };
        return View(page);
    }

    // ===================== Helpers =====================

    // True for the three refusals this application knows how to explain.
    private static bool IsHandled(PostgresException ex)
    {
        return ex.SqlState is PostgresErrorCodes.UniqueViolation
                           or PostgresErrorCodes.ForeignKeyViolation
                           or PostgresErrorCodes.CheckViolation;
    }

    // Cuts a text box into lines: one image address per line, blank lines ignored.
    private static List<string> SplitLines(string? text)
    {
        return (text ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    // Checks every line against the image pattern and adds one message per bad line.
    private void CheckImageUrls(List<string> urls)
    {
        for (int i = 0; i < urls.Count; i++)
        {
            if (!Regex.IsMatch(urls[i], Patterns.ImageUrl))
            {
                ModelState.AddModelError("ImageUrls", $"Line {i + 1} is not a valid https image address.");
            }
        }
    }

    // Fills the course dropdown of the project form.
    private async Task FillCoursesAsync()
    {
        var courses = await _courses.GetAllAsync();
        ViewBag.Courses = courses
            .Select(c => new SelectListItem($"{c.CourseCode} {c.Title}", c.CourseId.ToString()))
            .ToList();
    }

    // Turns a refusal from the database into a message under the right box.
    private void AddCourseError(PostgresException ex)
    {
        switch (ex.SqlState)
        {
            case PostgresErrorCodes.UniqueViolation:
                ModelState.AddModelError(nameof(Course.CourseCode), "Another course already uses this code.");
                break;
            case PostgresErrorCodes.CheckViolation:
                ModelState.AddModelError(nameof(Course.Semester), "The semester must be 1, 2 or 3.");
                break;
            default:
                ModelState.AddModelError("", "The database refused this course.");
                break;
        }
    }

    private void AddProjectError(PostgresException ex)
    {
        switch (ex.SqlState)
        {
            case PostgresErrorCodes.UniqueViolation when ex.ConstraintName == "uq_image_project_url":
                ModelState.AddModelError(nameof(Project.ImageUrls), "The same image address appears more than once. Nothing was saved.");
                break;
            case PostgresErrorCodes.UniqueViolation:
                ModelState.AddModelError(nameof(Project.Title), "This course already has a project with that title.");
                break;
            case PostgresErrorCodes.ForeignKeyViolation:
                ModelState.AddModelError(nameof(Project.CourseId), "That course no longer exists.");
                break;
            case PostgresErrorCodes.CheckViolation:
                ModelState.AddModelError(nameof(Project.FinishedOn), "The finish date cannot be before the start date.");
                break;
            default:
                ModelState.AddModelError("", "The database refused this project.");
                break;
        }
    }

    // The same, as one sentence, for the image buttons that redirect instead of showing a form.
    private static string ImageErrorText(PostgresException ex)
    {
        return ex.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => "This project already has an image with that address.",
            PostgresErrorCodes.ForeignKeyViolation => "That project no longer exists.",
            _ => "The database refused this image."
        };
    }

    // ===================== Courses =====================

    // GET /Editor/CourseCreate : an empty form.
    public IActionResult CourseCreate()
    {
        return View("CourseForm", new Course());
    }

    // POST /Editor/CourseCreate : the form was submitted.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CourseCreate(Course course)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _courses.AddAsync(course);
                TempData["Message"] = "Course added.";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex) when (IsHandled(ex))
            {
                AddCourseError(ex);
            }
        }
        return View("CourseForm", course);
    }

    // GET /Editor/CourseEdit/5 : the form, filled with course 5.
    public async Task<IActionResult> CourseEdit(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View("CourseForm", course);
    }

    // POST /Editor/CourseEdit : the changed form was submitted.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CourseEdit(Course course)
    {
        if (ModelState.IsValid)
        {
            try
            {
                int rows = await _courses.UpdateAsync(course);
                if (rows == 0)
                {
                    return NotFound();
                }
                TempData["Message"] = "Course saved.";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex) when (IsHandled(ex))
            {
                AddCourseError(ex);
            }
        }
        return View("CourseForm", course);
    }

    // POST /Editor/CourseDelete/5 : the delete button, after the browser asked "are you sure?"
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CourseDelete(long id)
    {
        try
        {
            int rows = await _courses.DeleteAsync(id);
            if (rows == 0)
            {
                return NotFound();
            }
            TempData["Message"] = "Course deleted.";
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            TempData["Error"] = "This course still has projects, so the database will not delete it. Delete or move its projects first.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ===================== Projects =====================

    // GET /Editor/ProjectCreate : an empty form, starting today.
    public async Task<IActionResult> ProjectCreate()
    {
        await FillCoursesAsync();
        return View("ProjectForm", new Project { StartedOn = DateOnly.FromDateTime(DateTime.Today) });
    }

    // POST /Editor/ProjectCreate : the project and its images are saved in one transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProjectCreate(Project project)
    {
        var urls = SplitLines(project.ImageUrls);
        CheckImageUrls(urls);
        if (ModelState.IsValid)
        {
            try
            {
                await _projects.AddWithImagesAsync(project, urls);
                TempData["Message"] = "Project added.";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex) when (IsHandled(ex))
            {
                AddProjectError(ex);
            }
        }
        await FillCoursesAsync();
        return View("ProjectForm", project);
    }

    // GET /Editor/ProjectEdit/7 : the form, filled with project 7.
    public async Task<IActionResult> ProjectEdit(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        await FillCoursesAsync();
        return View("ProjectForm", project);
    }

    // POST /Editor/ProjectEdit : the changed form was submitted.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProjectEdit(Project project)
    {
        if (ModelState.IsValid)
        {
            try
            {
                int rows = await _projects.UpdateAsync(project);
                if (rows == 0)
                {
                    return NotFound();
                }
                TempData["Message"] = "Project saved.";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex) when (IsHandled(ex))
            {
                AddProjectError(ex);
            }
        }
        await FillCoursesAsync();
        return View("ProjectForm", project);
    }

    // POST /Editor/ProjectDelete/7 : the project and, through CASCADE, its images.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProjectDelete(long id)
    {
        int rows = await _projects.DeleteAsync(id);
        if (rows == 0)
        {
            return NotFound();
        }
        TempData["Message"] = "Project deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== Images =====================

    // Builds the page model of the images page.
    private async Task<ImagesPage> BuildImagesPageAsync(Project project, string? text = null)
    {
        var images = await _images.GetByProjectAsync(project.ProjectId);
        return new ImagesPage
        {
            Project = project,
            Images = images,
            ImageUrls = text ?? string.Join("\n", images.Select(i => i.ImageUrl))
        };
    }

    // GET /Editor/Images?projectId=7 : the images of one project, with all their forms.
    public async Task<IActionResult> Images(long projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null)
        {
            return NotFound();
        }
        return View(await BuildImagesPageAsync(project));
    }

    // POST /Editor/ImagesReplace?projectId=7 : replace the whole list in one transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImagesReplace(long projectId, string? imageUrls)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null)
        {
            return NotFound();
        }

        var urls = SplitLines(imageUrls);
        CheckImageUrls(urls);
        if (ModelState.IsValid)
        {
            try
            {
                await _images.ReplaceAllAsync(projectId, urls);
                TempData["Message"] = "Images saved.";
                return RedirectToAction(nameof(Images), new { projectId });
            }
            catch (PostgresException ex) when (IsHandled(ex))
            {
                AddProjectError(ex);
            }
        }
        return View("Images", await BuildImagesPageAsync(project, imageUrls));
    }

    // POST /Editor/ImageAdd : add one image to the end of the list.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImageAdd(long projectId, string? imageUrl)
    {
        var url = (imageUrl ?? "").Trim();
        if (!Regex.IsMatch(url, Patterns.ImageUrl))
        {
            TempData["Error"] = "Enter a valid https image address.";
        }
        else
        {
            try
            {
                await _images.AddAsync(projectId, url);
                TempData["Message"] = "Image added.";
            }
            catch (PostgresException ex) when (IsHandled(ex))
            {
                TempData["Error"] = ImageErrorText(ex);
            }
        }
        return RedirectToAction(nameof(Images), new { projectId });
    }

    // POST /Editor/ImageUpdate : change the address of one image.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImageUpdate(long imageId, long projectId, string? imageUrl)
    {
        var url = (imageUrl ?? "").Trim();
        if (!Regex.IsMatch(url, Patterns.ImageUrl))
        {
            TempData["Error"] = "Enter a valid https image address.";
        }
        else
        {
            try
            {
                int rows = await _images.UpdateAsync(imageId, url);
                if (rows == 0)
                {
                    return NotFound();
                }
                TempData["Message"] = "Image saved.";
            }
            catch (PostgresException ex) when (IsHandled(ex))
            {
                TempData["Error"] = ImageErrorText(ex);
            }
        }
        return RedirectToAction(nameof(Images), new { projectId });
    }

    // POST /Editor/ImageDelete : remove one image.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImageDelete(long imageId, long projectId)
    {
        int rows = await _images.DeleteAsync(imageId);
        if (rows == 0)
        {
            return NotFound();
        }
        TempData["Message"] = "Image deleted.";
        return RedirectToAction(nameof(Images), new { projectId });
    }
}
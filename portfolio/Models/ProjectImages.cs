namespace portfolio.Models;

// One ProjectImage object holds one row of portfolio.project_image.
public class ProjectImage
{
    public long ImageId { get; set; }                   // image_id BIGINT, the primary key
    public long ProjectId { get; set; }                 // project_id BIGINT NOT NULL, foreign key
    public string ImageUrl { get; set; } = "";          // image_url VARCHAR(300) NOT NULL
    public int SortOrder { get; set; }                  // sort_order INTEGER NOT NULL
}
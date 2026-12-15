namespace University.Api.Domain;

public sealed class Professor
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

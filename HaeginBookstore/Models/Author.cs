namespace HaeginBookstore.Models;

public class Author
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Nationality { get; set; } = string.Empty;
    public int BirthYear { get; set; } = 1980;
    public string Biography { get; set; } = string.Empty;

    public override string ToString() => FullName;
}

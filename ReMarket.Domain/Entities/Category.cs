namespace ReMarket.Domain.Entities;

public class Category
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    private Category() { }

    public static Category Create(string name, string description = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new() { Name = name.Trim(), Description = description.Trim() };
    }
}

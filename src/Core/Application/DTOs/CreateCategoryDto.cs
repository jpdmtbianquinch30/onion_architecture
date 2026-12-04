namespace OnionArchitecture.Application.DTOs;

// CORRECTION : cette classe etait dans le meme fichier que CategoryDto.
// Un fichier = un type public (regle de style, evite les surprises a la relecture).
public class CreateCategoryDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

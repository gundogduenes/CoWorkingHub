namespace CoWorkingHub.Services.Files;

// Saves photos under wwwroot/uploads and returns their URL.
public interface IPhotoStorage
{
    // Returns an error message, or null if the file is a valid photo.
    string? Validate(IFormFile file);

    Task<string> SaveAsync(IFormFile file, string folder);

    // Copies a saved photo to another folder (application -> venue).
    string Copy(string url, string folder);

    void Delete(string url);
}

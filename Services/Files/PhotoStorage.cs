namespace CoWorkingHub.Services.Files;

public class PhotoStorage(IWebHostEnvironment environment) : IPhotoStorage
{
    public const int MaxFileSizeMb = 5;
    private const long MaxFileSize = MaxFileSizeMb * 1024 * 1024;
    private const string UrlRoot = "/uploads/";

    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private string UploadsRoot => Path.Combine(environment.WebRootPath, "uploads");

    public string? Validate(IFormFile file)
    {
        if (file.Length == 0)
        {
            return $"\"{file.FileName}\" is empty.";
        }

        if (file.Length > MaxFileSize)
        {
            return $"\"{file.FileName}\" is larger than {MaxFileSizeMb} MB.";
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !HasImageSignature(file))
        {
            return $"\"{file.FileName}\" is not a JPG, PNG or WebP image.";
        }

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, string folder)
    {
        // Random file name; the user's file name is never used
        var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        var directory = Path.Combine(UploadsRoot, folder);
        Directory.CreateDirectory(directory);

        await using var stream = File.Create(Path.Combine(directory, fileName));
        await file.CopyToAsync(stream);

        return $"{UrlRoot}{folder}/{fileName}";
    }

    public string Copy(string url, string folder)
    {
        var source = ToPhysicalPath(url) ?? throw new InvalidOperationException("The photo is not an uploaded file.");
        var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(source);
        var directory = Path.Combine(UploadsRoot, folder);
        Directory.CreateDirectory(directory);

        File.Copy(source, Path.Combine(directory, fileName));
        return $"{UrlRoot}{folder}/{fileName}";
    }

    public void Delete(string url)
    {
        var path = ToPhysicalPath(url);
        if (path is not null && File.Exists(path))
        {
            File.Delete(path);
        }
    }

    // Only paths inside wwwroot/uploads
    private string? ToPhysicalPath(string url)
    {
        if (!url.StartsWith(UrlRoot, StringComparison.Ordinal))
        {
            return null;
        }

        var root = Path.GetFullPath(UploadsRoot) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(UploadsRoot, url[UrlRoot.Length..]));
        return path.StartsWith(root, StringComparison.Ordinal) ? path : null;
    }

    // Checks the file signature, not only the extension
    private static bool HasImageSignature(IFormFile file)
    {
        var header = new byte[12];
        using var stream = file.OpenReadStream();
        var read = stream.Read(header, 0, header.Length);
        if (read < header.Length)
        {
            return false;
        }

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isWebp = header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
            && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P';

        return isJpeg || isPng || isWebp;
    }
}

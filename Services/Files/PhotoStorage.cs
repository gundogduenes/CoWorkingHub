using SkiaSharp;

namespace CoWorkingHub.Services.Files;

public class PhotoStorage(IWebHostEnvironment environment) : IPhotoStorage
{
    public const int MaxFileSizeMb = 5;
    private const long MaxFileSize = MaxFileSizeMb * 1024 * 1024;
    private const string UrlRoot = "/uploads/";

    // Saved photos fit in 1600 x 1600 and are stored as JPEG
    private const int MaxImageSize = 1600;
    private const int JpegQuality = 80;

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
        if (!AllowedExtensions.Contains(extension) || !HasImageSignature(file) || !CanDecode(file))
        {
            return $"\"{file.FileName}\" is not a JPG, PNG or WebP image.";
        }

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, string folder)
    {
        // Random file name; the user's file name is never used
        var fileName = Guid.NewGuid().ToString("N") + ".jpg";
        var directory = Path.Combine(UploadsRoot, folder);
        Directory.CreateDirectory(directory);

        using var input = file.OpenReadStream();
        using var photo = ResizeToJpeg(input);

        await using var stream = File.Create(Path.Combine(directory, fileName));
        photo.SaveTo(stream);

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

    // Makes the photo smaller, turns phone photos upright and drops the EXIF data
    private static SKData ResizeToJpeg(Stream input)
    {
        using var codec = SKCodec.Create(input);
        using var bitmap = SKBitmap.Decode(codec);

        var scale = Math.Min(1f, (float)MaxImageSize / Math.Max(bitmap.Width, bitmap.Height));
        var width = (int)Math.Round(bitmap.Width * scale);
        var height = (int)Math.Round(bitmap.Height * scale);

        var degrees = codec.EncodedOrigin switch
        {
            SKEncodedOrigin.RightTop => 90,
            SKEncodedOrigin.BottomRight => 180,
            SKEncodedOrigin.LeftBottom => 270,
            _ => 0
        };
        var isTurned = degrees == 90 || degrees == 270;
        var info = new SKImageInfo(isTurned ? height : width, isTurned ? width : height);

        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;

        // JPEG has no transparency, so transparent PNG parts become white
        canvas.Clear(SKColors.White);
        canvas.Translate(info.Width / 2f, info.Height / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-width / 2f, -height / 2f);

        using var image = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(image, new SKRect(0, 0, width, height), new SKSamplingOptions(SKCubicResampler.Mitchell));

        using var result = surface.Snapshot();
        return result.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
    }

    private static bool CanDecode(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        using var codec = SKCodec.Create(stream);
        return codec is not null && codec.Info.Width > 0 && codec.Info.Height > 0;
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

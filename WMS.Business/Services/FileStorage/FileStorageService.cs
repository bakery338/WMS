
using System;
using System.IO;
using System.Threading.Tasks;

namespace WMS.Business.Services.FileStorage
{
    public class FileStorageService : IFileStorageService
    {
        private readonly string _webRootPath;

        public FileStorageService(string webRootPath)
        {
            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                throw new ArgumentException(
                    "Web root path is required.",
                    nameof(webRootPath));
            }

            _webRootPath = Path.GetFullPath(webRootPath);
        }

        public async Task<string> SaveImageAsync(
            Stream fileStream,
            string productNumber,
            string fileExtension)
        {
            if (fileStream == null || !fileStream.CanRead)
            {
                throw new ArgumentException("Invalid file stream.");
            }

            if (string.IsNullOrWhiteSpace(productNumber) ||
                !System.Text.RegularExpressions.Regex.IsMatch(
                    productNumber, @"\A[A-Za-z0-9_-]+\z"))
            {
                throw new InvalidOperationException(
                    "Invalid product number.");
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if (string.IsNullOrWhiteSpace(fileExtension) ||
                !Array.Exists(
                    allowedExtensions,
                    extension => extension.Equals(
                        fileExtension,
                        StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    "Invalid image extension.");
            }

            fileExtension = fileExtension.ToLowerInvariant();

            var productFolder = Path.Combine(
                _webRootPath,
                "uploads",
                "products",
                productNumber);

            Directory.CreateDirectory(productFolder);

            var fileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(productFolder, fileName);

            using (var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await fileStream.CopyToAsync(stream);
            }

            return $"/uploads/products/{productNumber}/{fileName}";
        }

        public Task DeleteImageAsync(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                return Task.CompletedTask;
            }

            if (imagePath.Contains('\\') ||
                imagePath.Contains("..") ||
                imagePath.Contains(':') ||
                !imagePath.StartsWith(
                    "/uploads/products/",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Invalid image path.");
            }

            var relativePath = imagePath.TrimStart('/')
                .Replace('/', Path.DirectorySeparatorChar);

            var uploadsPath = Path.GetFullPath(
                Path.Combine(_webRootPath, "uploads", "products"));

            var fullPath = Path.GetFullPath(
                Path.Combine(_webRootPath, relativePath));

            var normalizedUploadsPath =
                uploadsPath + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(
                normalizedUploadsPath,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Invalid image path.");
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.CompletedTask;
        }
    }
}

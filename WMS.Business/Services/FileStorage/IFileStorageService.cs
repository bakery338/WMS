namespace WMS.Business.Services.FileStorage
{
    public interface IFileStorageService
    {
        Task<string> SaveImageAsync(
            Stream fileStream,
            string productNumber,
            string fileExtension);

        Task DeleteImageAsync(string imagePath);
    }
}
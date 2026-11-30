using Clinic.Domain.Interfaces;
using Microsoft.Extensions.FileProviders;

namespace Clinic.Infrastructure.Repositories
{
    public class ImageServices : IImageServices
    {
        private readonly IFileProvider _fileProvider;
        //  private List<string> allowedExtensionsImage = new() { ".jpg", ".png", ".jpeg" };
        //  private int maxSizeForImage = 2097152;

        public ImageServices(IFileProvider fileProvider)
        {
            _fileProvider = fileProvider;
        }
        public async Task<(bool IsUploaded, string? result)> loadImage(IFormFile file, string folder)
        {
            var src = "";

            if (file is null)
            {
                src = "/images/Default/avatar.png";
                return (true, src);
            }
            //if (!allowedExtensionsImage.Contains(Path.GetExtension(file.FileName)))
            //{
            //    return (false, "The extentions .jpg , .png and .jpeg are only allowed");
            //}

            //if (file.Length > maxSizeForImage)
            //{
            //    return (false, "Cannot allow size for image more than 2 MG");
            //}

            var rootpsth = $"/images/{folder}/";
            if (!Directory.Exists("wwwroot" + rootpsth))
                Directory.CreateDirectory("wwwroot" + rootpsth);

            var productName = $"{Guid.NewGuid()}" + file.FileName;
            src = rootpsth + productName;
            var pictureInfo = _fileProvider.GetFileInfo(src);
            var root = pictureInfo.PhysicalPath;

            using var fileStreem = new FileStream(root, FileMode.Create);
            await file.CopyToAsync(fileStreem);

            return (true, src);
        }

        public void Delete(string imagePath)
        {
            var correctedImagePath = $"\\wwwroot{imagePath}";
            var oldPath = $"{Directory.GetCurrentDirectory()}{correctedImagePath}";
            if (File.Exists(oldPath))
                File.Delete(oldPath);
        }
    }

}

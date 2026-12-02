
using WMS.Business.Services.FileStorage;
using WMS.Business.Services.ProductImages;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;

namespace WMS.Web.ViewModels
{
    public class ProductImageViewModel
    {
        public int ProductId { get; set; }

        public List<IFormFile> Images { get; set; } = new List<IFormFile>();
    }
}


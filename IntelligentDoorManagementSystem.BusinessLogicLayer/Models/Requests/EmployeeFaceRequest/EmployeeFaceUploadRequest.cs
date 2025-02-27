using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.EmployeeFaceRequest
{
    public class EmployeeFaceUploadRequest
    {
        public List<IFormFile> FaceImages { get; set; }
    }
}

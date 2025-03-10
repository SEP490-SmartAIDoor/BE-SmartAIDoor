using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Responses.CompanyModelResponse
{
    public class TrainingModelInfo
    {
        public Guid Id { get; set; }
        public string Status { get; set; }
        public DateTime TrainedDate { get; set; }
        public int? TotalFaces { get; set; }
        public int? TotalEmployees { get; set; }
    }
}

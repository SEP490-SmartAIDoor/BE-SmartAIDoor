using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.OrganizationMemberRequest
{
    public class CreateOrganizationMemberRequest
    {
        public Guid OrganizationId { get; set; }
        public Guid UserId { get; set; }
        public string? Position { get; set; }
        public string? Department { get; set; }
        public bool IsActive { get; set; } = true;
    }
}

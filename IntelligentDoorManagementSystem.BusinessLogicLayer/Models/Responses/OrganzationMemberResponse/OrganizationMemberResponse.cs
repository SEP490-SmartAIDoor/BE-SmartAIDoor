using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Responses.OrganzationMemberResponse
{
    public class OrganizationMemberResponse
    {
        public Guid Id { get; set; }
        public Guid OrganizationId { get; set; }
        public Guid UserId { get; set; }
        public string? Position { get; set; }
        public string? Department { get; set; }
        public bool IsActive { get; set; }
        public DateTime JoinedDate { get; set; }
        public string? Code { get; set; }

        // Related data
        public string OrganizationName { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
    }
}

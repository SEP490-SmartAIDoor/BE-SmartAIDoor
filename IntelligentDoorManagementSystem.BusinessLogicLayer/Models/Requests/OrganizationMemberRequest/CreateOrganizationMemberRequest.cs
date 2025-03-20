using DataAccessLayer.Enums;
using System.ComponentModel.DataAnnotations;

namespace BusinessLogicLayer.Models.Requests.OrganizationMemberRequest
{
    public class CreateOrganizationMemberRequest
    {
        public string Email { get; set; }

        public Guid OrganizationId { get; set; }

        public string? Position { get; set; }

        public string? Department { get; set; }

        public OrganizationMemberRole MemberRole { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
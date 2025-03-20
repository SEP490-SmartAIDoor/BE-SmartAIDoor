using DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests.OrganizationMemberRequest
{
    public class UpdateOrganizationMemberRequest
    {
        public string? Position { get; set; }

        public string? Department { get; set; }

        public OrganizationMemberRole MemberRole { get; set; }

        public bool IsActive { get; set; }
    }
}
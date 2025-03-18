using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Entities
{
    public class OrganizationMember : BaseEntity
    {
        public Guid OrganizationId { get; set; }
        public Guid UserId { get; set; }
        public string? Position { get; set; }
        public string? Department { get; set; }
        public OrganizationMemberRole MemberRole { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime JoinedDate { get; set; }

        // Navigation properties
        public virtual Organization Organization { get; set; }
        public virtual ApplicationUser User { get; set; }
    }
}

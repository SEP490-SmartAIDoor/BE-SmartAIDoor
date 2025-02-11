using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests.CompanyTypeRequest
{
    public class CreateOrUpdateCompanyTypeRequest : BaseRequest
    {
        public TypeName TypeName { get; set; }
    }
}

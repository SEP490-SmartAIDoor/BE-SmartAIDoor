using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services
{
    public class OrganizationService
        : BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>,
            IOrganizationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<
            BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>
        > _logger;
        private readonly IBaseRepository<CompanyType> _companyTypeRepository;

        public OrganizationService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<
                BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>
            > logger,
            IDistributedCache cache
        )
            : base(unitOfWork, mapper, logger, cache)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _companyTypeRepository = _unitOfWork.GetRepositoryByEntity<CompanyType>();
        }
    }
}

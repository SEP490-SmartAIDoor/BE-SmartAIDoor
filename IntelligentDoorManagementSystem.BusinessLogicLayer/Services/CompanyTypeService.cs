using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using BusinessLogicLayer.Models.Requests.CompanyTypeRequest;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.CompanyType;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services
{
    public class CompanyTypeService
        : BaseService<CompanyType, CompanyTypeResponse, CreateOrUpdateCompanyTypeRequest>,
            ICompanyTypeService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        private readonly ILogger<BaseService<CompanyType, CompanyTypeResponse, CreateOrUpdateCompanyTypeRequest>>
            _logger;

        public CompanyTypeService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<BaseService<CompanyType, CompanyTypeResponse, CreateOrUpdateCompanyTypeRequest>> logger,
            IDistributedCache cache
        )
            : base(unitOfWork, mapper, logger, cache)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }
    }
}
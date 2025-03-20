using AutoMapper;
using DataAccessLayer.Entities;
using DataAccessLayer.RepositoryContracts;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Repositories.OrganizationMemberRepo
{
    public class OrganizationMemberRepository : BaseRepository<OrganizationMember>, IOrganizationMemberRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public OrganizationMemberRepository(ApplicationDbContext dbContext)
            : base(dbContext)
        {
            _context = dbContext;
        }

        public OrganizationMemberRepository(ApplicationDbContext dbContext, IMapper mapper)
            : base(dbContext, mapper)
        {
            _context = dbContext;
            _mapper = mapper;
        }
    }
}

using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace DataAccessLayer.Repositories.SubscriptionRepo;

public class SubscriptionRepository : BaseRepository<Subscription>, ISubscriptionRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;

    public SubscriptionRepository(ApplicationDbContext dbContext)
        : base(dbContext)
    {
        _context = dbContext;
    }

    public SubscriptionRepository(ApplicationDbContext dbContext, IMapper mapper)
        : base(dbContext, mapper)
    {
        _context = dbContext;
        _mapper = mapper;
    }
}

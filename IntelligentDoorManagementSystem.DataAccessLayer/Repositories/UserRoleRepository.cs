using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

public class UserRoleRepository : BaseRepository<UserRole>, IUserRoleRepository
{
    private readonly ApplicationDbContext _context;

    public UserRoleRepository(ApplicationDbContext context) : base(context)
    {
        _context = context;
    }
}
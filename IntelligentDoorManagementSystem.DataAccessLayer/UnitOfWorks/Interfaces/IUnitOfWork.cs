using DataAccessLayer.RepositoryContracts;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

public interface IUnitOfWork : IBaseUnitOfWork
{
    public IUserRepository UserRepository { get; }
    public IRoleRepository RoleRepository { get; }
    public IUserRoleRepository UserRoleRepository { get; }
    public IRefreshTokenRepository RefreshTokenRepository { get; }
    public IDeviceRepository DeviceRepository { get; }
    public IGateRepository GateRepository { get; }
    public IRoomRepository RoomRepository { get; }
    public IGateAssignmentRepository GateAssignmentRepository { get; }
}
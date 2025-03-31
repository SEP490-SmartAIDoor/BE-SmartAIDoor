namespace BusinessLogicLayer.ServiceContracts;

public interface IRequestApprovalService
{
    Task ApproveRequestAsync(int requestId);
    Task RejectRequestAsync(int requestId, string reason = null);
}
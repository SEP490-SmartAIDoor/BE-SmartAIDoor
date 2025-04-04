namespace BusinessLogicLayer.ServiceContracts;

public interface IRequestApprovalService
{
    Task<BaseResponse<string>> ApproveRequestAsync(int requestId);
    Task<BaseResponse<string>> RejectRequestAsync(int requestId, string reason = null);
}
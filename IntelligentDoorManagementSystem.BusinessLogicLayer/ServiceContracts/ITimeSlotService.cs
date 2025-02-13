using BusinessLogicLayer.Models.Requests.TimeSlotRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;

namespace BusinessLogicLayer.ServiceContracts;

public interface ITimeSlotService
{
    Task<BaseResponse<List<TimeSlotLocationResponse>>> CreateBatchAsync(
        List<CreateTimeSlotLocationRequest> requests);

    Task<BaseResponse<TimeSlotLocationResponse>> UpdateAsync(
        Guid id,
        UpdateTimeSlotLocationRequest request);

    Task<BaseResponse<bool>> DeleteAsync(Guid timeSlotId);
}
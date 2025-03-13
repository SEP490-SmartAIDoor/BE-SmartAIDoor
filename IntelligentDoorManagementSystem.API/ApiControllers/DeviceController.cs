using BusinessLogicLayer.Models.Requests.DeviceRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ADMIN")]
public class DeviceController : BaseController<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest, IDeviceService>
{
    private readonly IDeviceService _deviceService;

    public DeviceController(
        IDeviceService deviceService,
        ILogger<BaseController<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest, IDeviceService>> logger) :
        base(deviceService, logger)
    {
        _deviceService = deviceService;
    }

    [HttpGet("gate")]
    public async Task<ActionResult<BaseResponse<List<DeviceAssignmentResponse>>>> GetAvailableGates()
    {
        try
        {
            var response = await _deviceService.GetAllActiveGatesAsync();
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving available gates");
            return StatusCode(500, BaseResponse<List<DeviceAssignmentResponse>>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost]
    public override async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> Create(
        [FromBody] CreateOrUpdateDeviceRequest request)
    {
        try
        {
            var response = await _service.CreateAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return StatusCode(201, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating device");
            return StatusCode(500, BaseResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPut("{id}")]
    public override async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> Update(
        Guid id,
        [FromBody] CreateOrUpdateDeviceRequest request)
    {
        try
        {
            var response = await _deviceService.UpdateAsync(id, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating device with ID {Id}", id);
            return StatusCode(500, BaseResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("{id}/batch")]
    public async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> AssignDeviceBatchToGate(
        Guid id,
        [FromBody] List<AssignDeviceBatchRequest> batchRequest)
    {
        try
        {
            var response = await _deviceService.AssignBatchToGateAsync(id, batchRequest);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning device with ID {Id} to gate", id);
            return StatusCode(500, BaseResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }
}
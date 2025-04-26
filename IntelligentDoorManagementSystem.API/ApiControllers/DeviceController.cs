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
public class DeviceController : BaseController<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>
{
    private readonly IDeviceService _deviceService;

    public DeviceController(
        IDeviceService deviceService,
        ILogger<BaseController<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>> logger) :
        base(deviceService, logger)
    {
        _deviceService = deviceService;
    }

    [HttpGet("assignment/customer")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<BaseResponse<List<DeviceAssignedByAdminResponse>>>> GetDevicesAssignedToCustomer()
    {
        try
        {
            var response = await _deviceService.GetDevicesAssignedToCustomerAsync();

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving devices assigned to customers");
            return StatusCode(500,
                BaseResponse<List<DeviceAssignedByAdminResponse>>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("customers")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<BaseResponse<List<CustomerSubscriptionInfo>>>> GetCustomersWithActiveSubscription()
    {
        try
        {
            var response = await _deviceService.GetCustomersWithActiveSubscriptionAsync();

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving customers with active subscription");
            return StatusCode(500, BaseResponse<List<CustomerSubscriptionInfo>>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("assignment/gate")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<ActionResult<BaseResponse<UnassignDeviceFromGateResponse>>> UnassignDeviceFromGate(
        [FromBody] UnassignDeviceFromGateRequest request)
    {
        try
        {
            var response = await _deviceService.UnassignDeviceFromGateAsync(request);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unassigning device from gate");
            return StatusCode(500, BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("assignment/customer")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<BaseResponse<UnassignDeviceFromCustomerResponse>>> UnassignDeviceFromCustomer(
        [FromBody] UnassignDeviceFromCustomerRequest request)
    {
        try
        {
            var response = await _deviceService.UnassignDeviceFromCustomerAsync(request);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unassigning device from customer");
            return StatusCode(500,
                BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("customer")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<ActionResult<BaseResponse<List<DeviceDetailResponse>>>> GetCustomerDevices()
    {
        try
        {
            var response = await _deviceService.GetCustomerDevicesAsync();
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving customer's devices");
            return StatusCode(500, BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet]
    [Authorize(Roles = "ADMIN")]
    public override async Task<ActionResult<BaseResponse<List<DeviceDetailResponse>>>> GetAll(
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var response = await _service.GetAllAsync(cancellationToken);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving devices");
            return StatusCode(
                500,
                BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Internal server error")
            );
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "ADMIN")]
    public override async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> GetById(Guid id)
    {
        try
        {
            var response = await _service.GetByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving devices");
            return StatusCode(
                500,
                BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Internal server error")
            );
        }
    }

    [HttpGet("paged")]
    [Authorize(Roles = "ADMIN")]
    public override async Task<ActionResult<BaseListResponse<DeviceDetailResponse>>> GetPaged(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string searchTerm = "",
        [FromQuery] string orderBy = "",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _service.GetPagedListAsync(
                searchTerm: searchTerm,
                orderBy: orderBy,
                pageIndex: pageIndex,
                pageSize: pageSize,
                cancellationToken: cancellationToken
            );

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged devices");
            return StatusCode(500, BaseListResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("gate")]
    [Authorize(Roles = "CUSTOMER")]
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

    [HttpPost("batch")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> Create(
        [FromBody] List<CreateOrUpdateDeviceRequest> request)
    {
        try
        {
            var response = await _deviceService.CreateBatchAsync(request);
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
    [Authorize(Roles = "ADMIN")]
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
    
    [HttpPut("{id}/confirm-installation")]
    [Authorize(Roles = "ADMIN,CUSTOMER")]
    public async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> ConfirmDeviceInstallation(
        Guid id)
    {
        try
        {
            var response = await _deviceService.ConfirmDeviceInstallationAsync(id);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming installation for device with ID {Id}", id);
            return StatusCode(500, BaseResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }
    
    [HttpPut("{id}/maintenance")]
    public async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> MoveToMaintenance(Guid id)
    {
        try
        {
            var result = await _deviceService.MoveDeviceToMaintenanceAsync(id);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming maintenance for device with ID {Id}", id);
            return StatusCode(500, BaseResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPut("{id}/restore-maintenance")]
    public async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> RestoreFromMaintenance(Guid id)
    {
        try
        {
            var result = await _deviceService.RestoreDeviceFromMaintenanceAsync(id);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restore maintenance for device with ID {Id}", id);
            return StatusCode(500, BaseResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("{id}/batch/gate")]
    [Authorize(Roles = "CUSTOMER")]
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

    [HttpPost("batch/customer")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<BaseResponse<DeviceDetailResponse>>> AssignDevicesToCustomer(
        [FromBody] List<AssignDeviceToCustomerRequest> requests)
    {
        try
        {
            var response = await _deviceService.AssignDevicesToCustomerAsync(requests);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning devices to customer");
            return StatusCode(500, BaseResponse<DeviceDetailResponse>.ErrorResult("Internal server error"));
        }
    }
}
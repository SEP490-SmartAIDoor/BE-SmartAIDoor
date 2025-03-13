using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using BusinessLogicLayer.Validators.Subscription;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubscriptionController
        : BaseController<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>
    {
        private readonly ISubscriptionService _service;
        private readonly CreateOrUpdateSubscriptionValidator _validator;

        public SubscriptionController(
            ISubscriptionService service,
            ILogger<
                BaseController<
                    Subscription,
                    SubscriptionResponse,
                    CreateOrUpdateSubscriptionRequest
                >
            > logger
        )
            : base(service, logger)
        {
            _service = service;
            _validator = new CreateOrUpdateSubscriptionValidator();
        }

        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public override async Task<ActionResult<BaseResponse<SubscriptionResponse>>> Create(
            [FromBody] CreateOrUpdateSubscriptionRequest request
        )
        {
            try
            {
                var validationResult = await _validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return BadRequest(
                        BaseResponse<SubscriptionResponse>.ErrorResult(
                            "Validation failed",
                            validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                        )
                    );
                }

                var response = await _service.CreateAsync(request);
                if (!response.Success)
                    return BadRequest(response);

                return CreatedAtAction(nameof(GetById), new { id = response.Data.Id }, response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating subscription");
                return StatusCode(
                    500,
                    BaseResponse<SubscriptionResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpPost("bulk")]
        [Authorize(Roles = "ADMIN")]
        public override async Task<
            ActionResult<BaseResponse<List<SubscriptionResponse>>>
        > CreateRange([FromBody] List<CreateOrUpdateSubscriptionRequest> requests)
        {
            try
            {
                foreach (var request in requests)
                {
                    var validationResult = await _validator.ValidateAsync(request);
                    if (!validationResult.IsValid)
                    {
                        return BadRequest(
                            BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                                "Validation failed",
                                validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                            )
                        );
                    }
                }

                var response = await _service.CreateRangeAsync(requests);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating subscriptions in bulk");
                return StatusCode(
                    500,
                    BaseResponse<List<SubscriptionResponse>>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "ADMIN")]
        public override async Task<ActionResult<BaseResponse<SubscriptionResponse>>> Update(
            Guid id,
            [FromBody] CreateOrUpdateSubscriptionRequest request
        )
        {
            try
            {
                var validationResult = await _validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return BadRequest(
                        BaseResponse<SubscriptionResponse>.ErrorResult(
                            "Validation failed",
                            validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                        )
                    );
                }

                var response = await _service.UpdateAsync(id, request);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating subscription with ID {Id}", id);
                return StatusCode(
                    500,
                    BaseResponse<SubscriptionResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "ADMIN")]
        public override async Task<ActionResult<BaseResponse<bool>>> Delete(Guid id)
        {
            try
            {
                var response = await _service.DeleteAsync(id);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting subscription with ID {Id}", id);
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
            }
        }

        [HttpDelete("bulk")]
        [Authorize(Roles = "ADMIN")]
        public override async Task<ActionResult<BaseResponse<bool>>> DeleteRange(
            [FromBody] List<Guid> ids
        )
        {
            try
            {
                var response = await _service.DeleteRangeAsync(ids);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
            }
        }

        [HttpGet("package")]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<ActionResult<BaseResponse<List<SubscriptionResponse>>>> GetSubscriptionsByPackageType(
            [FromQuery] PackageType packageType)
        {
            try
            {
                var response = await _service.GetSubscriptionByPackageTypeAsync(packageType);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                        "Lỗi máy chủ khi lấy danh sách gói Subscription.")
                );
            }
        }
        
        [HttpGet("child")]
        [Authorize(Roles = "ADMIN")]
        public async Task<ActionResult<BaseResponse<List<SubscriptionResponse>>>> GetSubscriptionsByParentsubscription(
            [FromQuery] Guid id)
        {
            try
            {
                var response = await _service.GetSubscriptionsByParentSubscription(id);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                        "Lỗi máy chủ khi lấy danh sách gói Subscription.")
                );
            }
        }
        
        [HttpGet("parent")]
        [Authorize(Roles = "ADMIN")]
        public async Task<ActionResult<BaseResponse<List<SubscriptionResponse>>>> GetSubscriptionsByParentsubscription()
        {
            try
            {
                var response = await _service.GetParentSubscriptions();
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                        "Lỗi máy chủ khi lấy danh sách gói Subscription.")
                );
            }
        }
    }
}
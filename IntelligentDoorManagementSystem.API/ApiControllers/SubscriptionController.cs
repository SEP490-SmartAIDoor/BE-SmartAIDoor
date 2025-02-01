using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using BusinessLogicLayer.Validators.Subscription;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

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

        [HttpPut("{id}")]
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
    }
}

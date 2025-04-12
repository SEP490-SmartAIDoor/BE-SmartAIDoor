using BusinessLogicLayer.Models.Requests.OrganizationMemberRequest;
using BusinessLogicLayer.Models.Responses.OrganzationMemberResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OrganizationMemberController : ControllerBase
    {
        private readonly IOrganizationMemberService _service;
        private readonly ILogger<OrganizationMemberController> _logger;

        public OrganizationMemberController(
            IOrganizationMemberService service,
            ILogger<OrganizationMemberController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet("organization/{organizationId}")]
        public async Task<ActionResult<BaseResponse<List<OrganizationMemberResponse>>>> GetAllByOrganizationId(
            Guid organizationId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _service.GetAllByOrganizationIdAsync(organizationId, cancellationToken);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organization members");
                return StatusCode(
                    500,
                    BaseResponse<List<OrganizationMemberResponse>>.ErrorResult("Lỗi hệ thống")
                );
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BaseResponse<OrganizationMemberResponse>>> GetById(Guid id)
        {
            try
            {
                var response = await _service.GetByIdAsync(id);
                if (!response.Success)
                {
                    if (response.Message == "Không tìm thấy thành viên")
                        return NotFound(response);
                    return BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organization member with ID {Id}", id);
                return StatusCode(
                    500,
                    BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi hệ thống")
                );
            }
        }

        [HttpGet("organization/{organizationId}/paged")]
        public async Task<ActionResult<BaseListResponse<OrganizationMemberResponse>>> GetPagedByOrganizationId(
            Guid organizationId,
            [FromQuery] string searchTerm = "",
            [FromQuery] string orderBy = null,
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _service.GetPagedListByOrganizationIdAsync(
                    organizationId,
                    searchTerm,
                    orderBy,
                    pageIndex,
                    pageSize,
                    cancellationToken);

                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving paged organization members");
                return StatusCode(
                    500,
                    BaseListResponse<OrganizationMemberResponse>.ErrorResult("Lỗi hệ thống")
                );
            }
        }

        [HttpPost]
        public async Task<ActionResult<BaseResponse<OrganizationMemberResponse>>> AddMember(
            [FromBody] CreateOrganizationMemberRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(
                        BaseResponse<OrganizationMemberResponse>.ErrorResult(
                            "Yêu cầu không hợp lệ",
                            ModelState
                                .Values.SelectMany(v => v.Errors)
                                .Select(e => e.ErrorMessage)
                                .ToList()
                        )
                    );
                }

                var response = await _service.AddMemberAsync(request);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding member to organization");
                return StatusCode(
                    500,
                    BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi hệ thống")
                );
            }
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<BaseResponse<OrganizationMemberResponse>>> UpdateMember(
            Guid id,
            [FromBody] UpdateOrganizationMemberRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(
                        BaseResponse<OrganizationMemberResponse>.ErrorResult(
                            "Yêu cầu không hợp lệ",
                            ModelState
                                .Values.SelectMany(v => v.Errors)
                                .Select(e => e.ErrorMessage)
                                .ToList()
                        )
                    );
                }

                var response = await _service.UpdateMemberAsync(id, request);
                if (!response.Success)
                {
                    if (response.Message == "Không tìm thấy thành viên")
                        return NotFound(response);
                    return BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating organization member with ID {Id}", id);
                return StatusCode(
                    500,
                    BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi hệ thống")
                );
            }
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<BaseResponse<bool>>> RemoveMember(Guid id)
        {
            try
            {
                var response = await _service.RemoveMemberAsync(id);
                if (!response.Success)
                {
                    if (response.Message == "Không tìm thấy thành viên")
                        return NotFound(response);
                    return BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing organization member with ID {Id}", id);
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Lỗi hệ thống"));
            }
        }

        [HttpDelete("bulk")]
        public async Task<ActionResult<BaseResponse<bool>>> RemoveMembers([FromBody] List<Guid> ids)
        {
            try
            {
                if (ids == null || !ids.Any())
                {
                    return BadRequest(BaseResponse<bool>.ErrorResult("Danh sách ID không hợp lệ"));
                }

                var response = await _service.RemoveMembersAsync(ids);
                if (!response.Success)
                {
                    if (response.Message == "Không tìm thấy thành viên nào")
                        return NotFound(response);
                    return BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk removing organization members");
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Lỗi hệ thống"));
            }
        }
    }
}
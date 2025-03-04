using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace BusinessLogicLayer.Helpers
{
    public static class UserHelper
    {
        public static string GetCurrentUserId(HttpContext httpContext)
        {
            var userIdClaim = httpContext.User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                throw new UnauthorizedAccessException("User ID not found in token.");
            }

            return userIdClaim;
        }

        public static string GetCurrentUserEmail(HttpContext httpContext)
        {
            var emailClaim = httpContext.User.FindFirst(ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(emailClaim))
            {
                throw new UnauthorizedAccessException("Email not found in token.");
            }

            return emailClaim;
        }
        
        public static string GetCurrentEmployeeId(HttpContext httpContext)
        {
            var userIdClaim = httpContext.User.FindFirst("empId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                throw new UnauthorizedAccessException("Employee ID not found in token.");
            }

            return userIdClaim;
        }
    }
}

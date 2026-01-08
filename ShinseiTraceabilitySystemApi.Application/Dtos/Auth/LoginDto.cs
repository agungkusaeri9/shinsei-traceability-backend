using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Dtos.Auth
{

    public class LoginRequestDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponseDto
    {
        public UserSimpleDto User { get; set; } = new UserSimpleDto();
        public AccessTokenResponseDto AccessToken { get; set; } = new AccessTokenResponseDto();
    }


    public class AccessTokenResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string Type { get; set; } = string.Empty;
    }


}

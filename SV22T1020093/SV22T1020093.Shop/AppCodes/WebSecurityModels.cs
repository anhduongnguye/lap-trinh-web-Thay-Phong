using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace SV22T1020093.Shop
{
    public class WebUserData
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? DisplayName { get; set; }
        public string? Email { get; set; }
        public string? Photo { get; set; }
        public List<string>? Roles { get; set; }

        private List<Claim> Claims
        {
            get
            {
                var claims = new List<Claim>()
                {
                    new Claim(nameof(UserId), UserId ?? ""),
                    new Claim(nameof(UserName), UserName ?? ""),
                    new Claim(nameof(DisplayName), DisplayName ?? ""),
                    new Claim(nameof(Email), Email ?? ""),
                    new Claim(nameof(Photo), Photo ?? "")
                };
                if (Roles != null)
                    foreach (var role in Roles)
                        claims.Add(new Claim(ClaimTypes.Role, role));
                return claims;
            }
        }

        public ClaimsPrincipal CreatePrincipal()
        {
            var claimIdentity = new ClaimsIdentity(Claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(claimIdentity);
        }
    }

    public static class WebUserRoles
    {
        public const string Customer = "customer";
    }

    public static class WebUserExtensions
    {
        public static WebUserData? GetUserData(this ClaimsPrincipal principal)
        {
            try
            {
                if (principal.Identity == null || !principal.Identity.IsAuthenticated)
                    return null;

                var userData = new WebUserData
                {
                    UserId = principal.FindFirstValue(nameof(WebUserData.UserId)),
                    UserName = principal.FindFirstValue(nameof(WebUserData.UserName)),
                    DisplayName = principal.FindFirstValue(nameof(WebUserData.DisplayName)),
                    Email = principal.FindFirstValue(nameof(WebUserData.Email)),
                    Photo = principal.FindFirstValue(nameof(WebUserData.Photo)),
                    Roles = new List<string>()
                };
                foreach (var claim in principal.FindAll(ClaimTypes.Role))
                    userData.Roles.Add(claim.Value);
                return userData;
            }
            catch
            {
                return null;
            }
        }
    }
}

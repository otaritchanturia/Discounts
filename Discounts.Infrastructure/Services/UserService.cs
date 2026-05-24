using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Discounts.Application.Exceptions.Auth;
using Discounts.Application.Models.Auth;
using Discounts.Application.Models.Auth.Register;
using Discounts.Application.Models.Auth.Result;
using Discounts.Application.Services.Abstractions;
using Discounts.Domain.User;
using Discounts.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Discounts.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;
        private readonly JWTConfiguration _jwtSettings;

        public UserService(UserManager<AppUser> userManager, IOptions<JWTConfiguration> jwtOptions, RoleManager<IdentityRole<int>> roleManager)
        {
            _userManager = userManager;
            _jwtSettings = jwtOptions.Value;
            _roleManager = roleManager;
        }

        public Task<AppUser?> GetUserByIdAsync(int id,CancellationToken cancellationToken)
        {
            return _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture));
        }

        public async Task<bool> CheckUserNameAsync(string userName, CancellationToken cancellationToken)
        {
            var existingUser = await _userManager.FindByNameAsync(userName).ConfigureAwait(false);

            return existingUser != null;
        }

        public async Task AddClaimsAsync(int id,string claim,string value)
        {
            var user = await _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            if (user == null)
            {
                throw new UserNotFoundException(id);
            }

            await _userManager.AddClaimAsync(user, new Claim(claim, value)).ConfigureAwait(false);
        }

        public async Task<bool> ChangeEmailAsync(string email,int id,CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            if (user == null)
            {
                throw new UserNotFoundException(id);
            }

            var token = await _userManager.GenerateChangeEmailTokenAsync(user,email).ConfigureAwait(false);
            var result = await _userManager.ChangeEmailAsync(user,email,token).ConfigureAwait(false);

            return result.Succeeded;
        }

        public async Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            if (user == null)
            {
                throw new UserNotFoundException(id);
            }
            var token = await _userManager.GeneratePasswordResetTokenAsync(user).ConfigureAwait(false);
            var result = await _userManager.ResetPasswordAsync(user,token,newPassword).ConfigureAwait(false);
            //var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword).ConfigureAwait(false);

            return result.Succeeded;
        }

        public async Task BlockUserAsync(int id,CancellationToken cancellationToken,DateTime? blockUntil = null)
        {
            var user = await _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            if (user == null)
            {
                throw new UserNotFoundException(id);
            }

            user.LockoutEnabled = true;

            DateTimeOffset lockoutEnd;

            if (blockUntil.HasValue)
            {
                lockoutEnd = new DateTimeOffset(blockUntil.Value.ToUniversalTime());
            }
            else
            {
                lockoutEnd = DateTimeOffset.MaxValue;
            }

            var result = await _userManager.SetLockoutEndDateAsync(user, lockoutEnd).ConfigureAwait(false);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new UserBlockFailureException($"Failed to block user: {errors}");
            }
        }

        public async Task UnblockUserAsync(int id, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            if (user == null)
            {
                throw new UserNotFoundException(id);
            }

            var result = await _userManager.SetLockoutEndDateAsync(user, null).ConfigureAwait(false);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new UserBlockFailureException($"Failed to block user: {errors}");
            }

            await _userManager.ResetAccessFailedCountAsync(user).ConfigureAwait(false);
        }

        public async Task DeleteUserByIdAsync(int id,CancellationToken cancellationToken)
        {
            var userEntity = await _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            if(userEntity == null)
            {
                throw new UserNotFoundException(id);
            }
            await _userManager.DeleteAsync(userEntity).ConfigureAwait(false);
        }

        public async Task<string> LoginAsync(UserLoginRequestModel model, CancellationToken cancellationToken)
        {

            var user = await _userManager.FindByNameAsync(model.Username).ConfigureAwait(false);
            
            if (user == null)
            {
                throw new LoginFailureException("Username or password was incorrect");
            }

            if (user.LockoutEnd != null)
            {
                throw new LoginFailureException("User is blocked, contact customer service for more details.");
            }

            var passwordValid = await _userManager.CheckPasswordAsync(user, model.Password).ConfigureAwait(false);
            if (!passwordValid)
            {
                throw new LoginFailureException("Username or password was incorrect");
            }

            var claims = await _userManager.GetClaimsAsync(user).ConfigureAwait(false);
            var profileId = claims.FirstOrDefault(c => c.Type == "ProfileId")?.Value;

            var userRoles = await _userManager.GetRolesAsync(user).ConfigureAwait(false);
            var jwtToken = GenerateJwtToken(user, userRoles, profileId);

            return jwtToken;
        }

        public async Task<bool> ChangePhoneNumberAsync(string phoneNumber,int id,CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);

            if (user == null)
            {
                throw new LoginFailureException("Username or password was incorrect");
            }
            var phoneExists = await _userManager.Users.AnyAsync(x => x.PhoneNumber == phoneNumber, cancellationToken).ConfigureAwait(false);
            if (phoneExists)
            {
                throw new PhoneNotUniqueException(phoneNumber);
            }

            var token = await _userManager.GenerateChangePhoneNumberTokenAsync(user,phoneNumber).ConfigureAwait(false);
            var result = await _userManager.ChangePhoneNumberAsync(user,phoneNumber,token).ConfigureAwait(false);

            return result.Succeeded; 
        }

        public async Task<int> RegisterAsync(UserRegisterRequestModel model,string roleName,CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = new AuthServiceResult();

            var emailExists = await _userManager.FindByEmailAsync(model.Email).ConfigureAwait(false);
            if (emailExists != null)
            {
                throw new RegistrationFailureException("Cannot register, current email is already in use");
            }

            var usernameExists = await _userManager.FindByNameAsync(model.UserName).ConfigureAwait(false);
            if (usernameExists != null)
            {
                throw new RegistrationFailureException("Cannot register, current username is already in use");
            }

            var phoneExists = await _userManager.Users.AnyAsync(x => x.PhoneNumber == model.PhoneNumber,cancellationToken).ConfigureAwait(false);
            if (phoneExists)
            {
                throw new RegistrationFailureException("Cannot register, current phone number is already in use");
            }

            var roleExists = await _roleManager.RoleExistsAsync(roleName).ConfigureAwait(false);
            if (!roleExists)
            {
                throw new RegistrationFailureException($"Cannot register, {roleName} does not exist");
            }

            var user = new AppUser
            {
                UserName = model.UserName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber
            };

            var identityResult = await _userManager.CreateAsync(user, model.Password).ConfigureAwait(false);
            if (!identityResult.Succeeded)
            {
                throw new RegistrationFailureException($"Registration failed, see details : {identityResult.Errors.Select(e => e.Description)}");
            }

            var assignRoleResult = await _userManager.AddToRoleAsync(user, roleName).ConfigureAwait(false);
            if (!assignRoleResult.Succeeded)
            {
                throw new RegistrationFailureException($"Registration failed, see details : {assignRoleResult.Errors.Select(e => e.Description)}");
            }

            return user.Id;
        }

        private string GenerateJwtToken(AppUser user, IList<string> roles,string? profileId)
        {

            var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
                    new Claim(ClaimTypes.Name, user.UserName!),
                    new Claim(ClaimTypes.Email, user.Email ?? ""),
                };

            if(profileId != null)
            {
                claims.Add(new Claim("ProfileId", profileId));
            }

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes),
                signingCredentials: creds
            );

            Console.WriteLine($"Token generated at UTC: {DateTime.UtcNow}");

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

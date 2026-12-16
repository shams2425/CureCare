
using AuthService.BusinessLogicLayer.DTOs;
using AuthService.BusinessLogicLayer.ServiceContracts;
using AuthService.DataAccessLayer.Entities;
using AuthService.DataAccessLayer.RepositoriesContracts;
using AutoMapper;
using Microsoft.AspNetCore.Identity;

namespace AuthService.BusinessLogicLayer.Services;

public class AuthServices : IAuthServices
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _password;
    private readonly IMapper _mapper;

    public AuthServices(
        IUserRepository userRepository,
        IPasswordHasher<User> password,
        IMapper mapper)
    {
        _userRepository = userRepository;
        _password = password;
        _mapper = mapper;
    }

    // Login using email and password.
    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto loginRequestDto)
    {
        User? user = await _userRepository
            .GetByEmailAsync(loginRequestDto.Email!);

        if (user == null)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        PasswordVerificationResult result =
            _password.VerifyHashedPassword(
                user,
                user.PasswordHash!,
                loginRequestDto.Password!);

        if (result == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        var roles = await _userRepository
            .GetRolesByUserIdAsync(user.Id);

        return new LoginResponseDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Roles = roles
        };
    }

    // Register a new Admin account.
    public async Task RegisterAdminAsync(RegisterRequestDto registerRequestDto)
    {
        User? existingUser = await _userRepository
            .GetByEmailAsync(registerRequestDto.Email!);

        if (existingUser != null)
        {
            throw new InvalidOperationException(
                "An account with this email already exists.");
        }

        User user = _mapper.Map<User>(registerRequestDto);

        user.PasswordHash = _password.HashPassword(
            user,
            registerRequestDto.Password!);

        User savedUser = await _userRepository.AddAsync(user);

        await _userRepository.AddRoleAsync(new UserRole
        {
            UserId = savedUser.Id,
            Role = "Admin"
        });
    }

    // Register a normal Patient account.
    public async Task RegisterAsync(RegisterRequestDto registerRequestDto)
    {
        User? existingUser = await _userRepository
            .GetByEmailAsync(registerRequestDto.Email!);

        if (existingUser != null)
        {
            throw new InvalidOperationException(
                "An account with this email already exists.");
        }

        User user = _mapper.Map<User>(registerRequestDto);

        user.PasswordHash = _password.HashPassword(
            user,
            registerRequestDto.Password!);

        User savedUser = await _userRepository.AddAsync(user);

        await _userRepository.AddRoleAsync(new UserRole
        {
            UserId = savedUser.Id,
            Role = "Patient"
        });
    }

    // Register a Doctor or add Doctor role to an existing account.
    public async Task<int> RegisterDoctorAsync(RegisterRequestDto registerRequestDto)
    {
        User? existingUser = await _userRepository.GetByEmailAsync(registerRequestDto.Email!);

        if (existingUser != null)
        {
            // Verify the password of the existing account.
            PasswordVerificationResult result =
                _password.VerifyHashedPassword(
                    existingUser,
                    existingUser.PasswordHash!,
                    registerRequestDto.Password!);

            if (result == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            // Prevent duplicate Doctor role assignment.
            var roles = await _userRepository.GetRolesByUserIdAsync(existingUser.Id);

            // Admin accounts cannot be converted into Doctor accounts.
            if (roles.Contains("Admin"))
            {
                throw new InvalidOperationException("Admin account cannot be registered as a Doctor.");
            }

            // If Doctor role already exists, return the same UserId.
            // This allows DoctorService to retry profile creation.
            if (roles.Contains("Doctor"))
            {
                return existingUser.Id;
            }

            // Add Doctor role to the existing account.
            await _userRepository.AddRoleAsync(new UserRole
            {
                UserId = existingUser.Id,
                Role = "Doctor"
            });

            return existingUser.Id;
        }

        // Create a new account when email does not exist.
        User user = _mapper.Map<User>(registerRequestDto);

        user.PasswordHash = _password.HashPassword(
            user,
            registerRequestDto.Password!);

        User savedUser = await _userRepository.AddAsync(user);

        // Assign Doctor role to the new account.
        await _userRepository.AddRoleAsync(new UserRole
        {
            UserId = savedUser.Id,
            Role = "Doctor"
        });

        return savedUser.Id;
    }
}

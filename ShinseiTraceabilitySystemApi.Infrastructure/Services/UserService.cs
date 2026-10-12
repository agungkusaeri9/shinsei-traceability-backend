
using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;


namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasherService _passwordHasher;
        public UserService(IUserRepository userRepository, IPasswordHasherService passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }


        public async Task<PaginatedList<UserPinSimpleDto>> GetAllAsync(BaseFilter filter)
        {
            var data = await _userRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => string.IsNullOrEmpty(filter.Search) ||
                             x.Name.Contains(filter.Search) ||
                             x.Code.Contains(filter.Search) ||
                             x.Username.Contains(filter.Search),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Role"
            );

            var dtoList = data.Items
                .Select(u => u.ToUserPinSimpleDto())
                .ToList();

            // var dtoList = data.Items.Adapt<List<UserPinSimpleDto>>();
            return new PaginatedList<UserPinSimpleDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }


        public async Task<UserSimpleDto> CreateAsync(UserCreateDto dto)
        {
            var userEntity = dto.Adapt<User>();
            var check = await _userRepository.GetByAsync(x => x.Username == userEntity.Username || x.Code == userEntity.Code);
            if (check != null) throw new InvalidCastException("Username or Code already exists.");
            userEntity.Password = _passwordHasher.HashPassword(userEntity.Password);
            var savedEntity = await _userRepository.AddAsync(userEntity);
            var user = await _userRepository.GetByAsync(x => x.Id == savedEntity.Id, includeProperties: "Role");
            if (user == null) throw new InvalidOperationException("User creation failed.");
            var resultDto = new UserSimpleDto
            {
                Name = user.Name,
                Code = user.Code,
                Username = user.Username,
                Role = user.Role != null ? user.Role.Name : null
            };

            return resultDto;
        }

        public async Task<UserSimpleDto?> GetByIdAsync(int id)
        {
            var result = await _userRepository.GetByAsync(u => u.Id == id, includeProperties: "Role");
            if (result == null) throw new KeyNotFoundException("User not found.");
            var resultDto = new UserSimpleDto
            {
                Name = result.Name,
                Code = result.Code,
                Username = result.Username,
                Role = result.Role != null ? result.Role.Name : null,
            };

            return resultDto;
        }

        public async Task<UserSimpleDto?> UpdateAsync(int id, UserUpdateDto dto)
        {
            var existing = await _userRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("User not found.");
            var duplicate = await _userRepository.GetByAsync(x =>
                (x.Username == dto.Username || x.Code == dto.Code) &&
                x.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("Username or Code already exists.");

            var currentPassword = existing.Password;
            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(dto.Password))
            {
                existing.Password = _passwordHasher.HashPassword(dto.Password);
            }
            else
            {
                existing.Password = currentPassword;
            }
            var updatedEntity = await _userRepository.UpdateAsync(existing);


            var user = await _userRepository.GetByAsync(x => x.Id == updatedEntity.Id, includeProperties: "Role");
            if (user == null) throw new InvalidOperationException("User update failed.");
            var resultDto = new UserSimpleDto
            {
                Name = user.Name,
                Code = user.Code,
                Username = user.Username,
                Role = user.Role != null ? user.Role.Name : null
            };

            return resultDto;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _userRepository.GetByAsync(x => x.Id == id);
            if (existing == null) throw new KeyNotFoundException("User not found.");
            await _userRepository.DeleteAsync(existing);
            return true;
        }
    }
}

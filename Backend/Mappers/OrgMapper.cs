using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.DTOs;

namespace DbptcSpms.Api.Mappers;

public static class OrgMapper
{
    public static UserResponse ToUserResponse(User user) => new(
        user.Id,
        user.Username,
        user.Email,
        user.FullName,
        user.FatherName,
        user.Role,
        user.DepartmentId,
        user.Department?.Code,
        user.Department?.Name,
        user.StreamId,
        user.Stream?.Code,
        user.Stream?.Name,
        user.Active,
        user.IsLocked,
        user.MustChangePassword,
        user.CreatedAt,
        user.UpdatedAt);

    public static DepartmentResponse ToDepartmentResponse(Department department) => new(
        department.Id,
        department.Code,
        department.Name,
        department.Description,
        department.StaffCount,
        department.Active,
        department.CreatedAt,
        department.UpdatedAt);

    public static StreamResponse ToStreamResponse(AcademicStream stream) => new(
        stream.Id,
        stream.DepartmentId,
        stream.Department.Code,
        stream.Department.Name,
        stream.Code,
        stream.Name,
        stream.Description,
        stream.Active,
        stream.CreatedAt,
        stream.UpdatedAt);
}

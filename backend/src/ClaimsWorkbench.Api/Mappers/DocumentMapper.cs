using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Mappers;

public static class DocumentMapper
{
    public static DocumentDto ToDto(DocumentRow row) => new(
        row.Id,
        row.FileName,
        row.ContentType,
        row.SizeBytes,
        row.Category,
        new UserRef(row.UploadedById, row.UploadedByName),
        row.UploadedAt);
}

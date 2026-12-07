using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Mappers;

public static class MessageMapper
{
    public static MessageDto ToDto(MessageRow row) => new(
        row.Id,
        new RepairerRef(row.RepairerId, row.RepairerName),
        row.Direction,
        row.Body,
        row.SentById is { } id ? new UserRef(id, row.SentByName ?? "") : null,
        row.SentAt,
        row.Status,
        row.ReadAt);
}

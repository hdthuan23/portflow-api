using Dapper;

using PortFlow.Customer.Api;
using PortFlow.Shared.Persistence;
namespace PortFlow.Customer;

public sealed class CustomerQueryAdapter(DbSession session) : ICustomerQuery
{
    private const string Summary = """
 SELECT id,code,name,tax_code AS "TaxCode",status,owner_department_id AS "OwnerDepartmentId",address,
 representative ->> 'fullName' AS "RepresentativeName",representative ->> 'position' AS "RepresentativePosition" FROM customer.customer
 """;
    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default) => await GetSummaryAsync(id, ct) is not null;
    public async Task<bool> IsActiveAsync(Guid id, CancellationToken ct = default) => (await GetSummaryAsync(id, ct))?.Active == true;
    public async Task<CustomerSummary?> GetSummaryAsync(Guid id, CancellationToken ct = default) => await (await session.OpenAsync(ct)).QuerySingleOrDefaultAsync<CustomerSummary>(new CommandDefinition(Summary + " WHERE id=@id", new { id }, session.Transaction, cancellationToken: ct));
    public async Task<IReadOnlyDictionary<Guid, CustomerSummary>> GetSummariesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) { if (ids.Count == 0) return new Dictionary<Guid, CustomerSummary>(); var rows = await (await session.OpenAsync(ct)).QueryAsync<CustomerSummary>(new CommandDefinition(Summary + " WHERE id=ANY(@ids)", new { ids = ids.ToArray() }, session.Transaction, cancellationToken: ct)); return rows.ToDictionary(c => c.Id); }
}
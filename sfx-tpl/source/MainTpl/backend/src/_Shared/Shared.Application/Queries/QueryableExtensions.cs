using Shared.Application.Queries;

namespace QueryX;

public static class QueryableExtensions
{
    public static IQueryable<TModel> ApplyQuery<TModel, TQueryModel>(
        this IQueryable<TModel> queryable, TQueryModel queryModel, bool applyOrderingAndPaging = true)
        where TModel : class
        where TQueryModel : IQueryModel
    {
        var filtered = queryable.ApplyQuery(new QueryRequest { Filter = queryModel.Filter });
        return applyOrderingAndPaging ? filtered.ApplyOrderingAndPaging(queryModel) : filtered;
    }

    public static IQueryable<TModel> ApplyOrderingAndPaging<TModel>(
        this IQueryable<TModel> queryable, IQueryModel queryModel)
        where TModel : class
    {
        return queryable.ApplyOrderingAndPaging(new QueryRequest
        {
            OrderBy = queryModel.OrderBy,
            Skip = queryModel.Offset,
            Take = queryModel.Limit
        });
    }
}

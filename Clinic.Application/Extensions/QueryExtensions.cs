
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Reflection;
using Clinic.Domain.Bases;
using Microsoft.Extensions.Primitives;

namespace Clinic.Application.Extensions;

public static class QueryExtensions
{
    public static int? ToIntOrNull(this StringValues value)
    {
        if (int.TryParse(value.ToString(), out var result))
            return result;

        return null;
    }

    public static IQueryable<T> ApplySort<T>(this IQueryable<T> query, string? sortColumn, string? sortDirection, Dictionary<string, string> columnMappings) where T : EntityBase
    {
        if (string.IsNullOrWhiteSpace(sortColumn) || !columnMappings.TryGetValue(sortColumn, out var sortField))
            return query.OrderByDescending(e => e.Id);

        var direction = sortDirection?.Equals("desc", StringComparison.OrdinalIgnoreCase) == true
            ? "descending"
            : "ascending";

        return query.OrderBy($"{sortField} {direction}").ThenByDescending(e => e.Id);
    }

    public static IQueryable<T> ApplySearch<T>(this IQueryable<T> query, string? searchValue, params Expression<Func<T, string?>>[] stringProperties)
    {
        if (string.IsNullOrWhiteSpace(searchValue))
            return query;

        var search = searchValue.Trim();
        var parameter = Expression.Parameter(typeof(T), "e");
        Expression? predicate = null;

        foreach (var propertyExpr in stringProperties)
        {
            var propertyAccess = RebindParameter(propertyExpr.Body, parameter);
            var nullCheck = Expression.NotEqual(propertyAccess, Expression.Constant(null, typeof(string)));
            var containsMethod = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
            var containsCall = Expression.Call(propertyAccess, containsMethod, Expression.Constant(search));
            var propertyCondition = Expression.AndAlso(nullCheck, containsCall);
            predicate = predicate == null ? propertyCondition : Expression.OrElse(predicate, propertyCondition);
        }

        if (predicate == null)
            return query;

        var lambda = Expression.Lambda<Func<T, bool>>(predicate, parameter);
        return query.Where(lambda);
    }

    public static IQueryable<T> ApplySearchWithInt<T>(this IQueryable<T> query, string? searchValue, Expression<Func<T, int>> intProperty, params Expression<Func<T, string?>>[] stringProperties)
    {
        if (string.IsNullOrWhiteSpace(searchValue))
            return query;

        var search = searchValue.Trim();
        
        if (int.TryParse(search, out var intValue))
        {
            var parameter = Expression.Parameter(typeof(T), "e");
            Expression? predicate = null;

            foreach (var propertyExpr in stringProperties)
            {
                var propertyAccess = RebindParameter(propertyExpr.Body, parameter);
                var nullCheck = Expression.NotEqual(propertyAccess, Expression.Constant(null, typeof(string)));
                var containsMethod = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
                var containsCall = Expression.Call(propertyAccess, containsMethod, Expression.Constant(search));
                var propertyCondition = Expression.AndAlso(nullCheck, containsCall);
                predicate = predicate == null ? propertyCondition : Expression.OrElse(predicate, propertyCondition);
            }

            var intPropertyAccess = RebindParameter(intProperty.Body, parameter);
            var intEquals = Expression.Equal(intPropertyAccess, Expression.Constant(intValue));
            predicate = predicate == null ? intEquals : Expression.OrElse(predicate, intEquals);

            var lambda = Expression.Lambda<Func<T, bool>>(predicate!, parameter);
            return query.Where(lambda);
        }

        return query.ApplySearch(search, stringProperties);
    }

    private static Expression RebindParameter(Expression expression, ParameterExpression newParameter)
    {
        return new ParameterRebinder(newParameter).Visit(expression)!;
    }

    private class ParameterRebinder : ExpressionVisitor
    {
        private readonly ParameterExpression _newParameter;

        public ParameterRebinder(ParameterExpression newParameter)
        {
            _newParameter = newParameter;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            return _newParameter;
        }
    }
}

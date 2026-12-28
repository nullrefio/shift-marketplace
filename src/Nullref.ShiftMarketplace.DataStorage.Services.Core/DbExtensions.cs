using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core;

/// <summary>Query helpers shared by the feature slices (standards.md section 11).</summary>
public static class DbExtensions
{
    /// <summary>
    /// Case-insensitive "contains", OR'd across one or more string columns, for use inside EF
    /// Core queries. Every string column carries <c>DatabaseConstantValues.CollationName</c> (ci_collation),
    /// the non-deterministic ICU collation <c>DataContext.ConfigureConventions</c> applies to every
    /// string property, and Postgres refuses <c>ILIKE</c> against a non-deterministic collation
    /// outright - "nondeterministic collations are not supported for LIKE" - so each column is
    /// re-collated to the deterministic <c>C</c> collation just for the comparison (it does not
    /// need to be case-insensitive itself, because <c>ILIKE</c> does its own case-folding
    /// independent of collation). Built as a single expression tree via <see cref="Expression"/>
    /// rather than a plain string extension method, because EF Core can translate
    /// <c>EF.Functions</c> calls embedded directly in a query but cannot translate a call out to
    /// an ordinary C# method - a plain C# helper fails with
    /// "Translation of method ... failed".
    /// </summary>
    /// <remarks>
    /// <paramref name="database"/> picks the translation: <c>ILIKE</c> over a <c>C</c>-collated
    /// column on a relational provider, and an ordinal-ignore-case <c>Contains</c> on the in-memory
    /// test provider, which can translate neither <c>Collate</c> nor <c>ILike</c>. Only the relational
    /// branch runs in production; the in-memory one exists so the search paths are testable at all.
    /// </remarks>
    public static IQueryable<T> WhereContainsCi<T>(this IQueryable<T> source, DatabaseFacade database, string? term, params Expression<Func<T, string?>>[] selectors)
    {
        if (string.IsNullOrEmpty(term))
            return source;

        if (!database.IsRelational())
            return source.WhereContainsIgnoreCaseInMemory(term, selectors);

        var parameter = Expression.Parameter(typeof(T), "x");
        var termConstant = Expression.Constant($"%{term}%");

        Expression? body = null;
        foreach (var selector in selectors)
        {
            var member = new ParameterReplacer(selector.Parameters[0], parameter).Visit(selector.Body)!;

            var collated = Expression.Call(
                typeof(RelationalDbFunctionsExtensions),
                nameof(RelationalDbFunctionsExtensions.Collate),
                new[] { typeof(string) },
                Expression.Constant(EF.Functions),
                member,
                Expression.Constant("C"));
            var ilike = Expression.Call(
                typeof(NpgsqlDbFunctionsExtensions),
                nameof(NpgsqlDbFunctionsExtensions.ILike),
                Type.EmptyTypes,
                Expression.Constant(EF.Functions),
                collated,
                termConstant);
            var notNull = Expression.NotEqual(member, Expression.Constant(null, typeof(string)));
            var clause = Expression.AndAlso(notNull, ilike);

            body = body == null ? clause : Expression.OrElse(body, clause);
        }

        var predicate = Expression.Lambda<Func<T, bool>>(body!, parameter);
        return source.Where(predicate);
    }

    private static IQueryable<T> WhereContainsIgnoreCaseInMemory<T>(this IQueryable<T> source, string term, Expression<Func<T, string?>>[] selectors)
    {
        var parameter = Expression.Parameter(typeof(T), "x");
        var contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string), typeof(StringComparison)])!;

        Expression? body = null;
        foreach (var selector in selectors)
        {
            var member = new ParameterReplacer(selector.Parameters[0], parameter).Visit(selector.Body)!;
            var clause = Expression.AndAlso(
                Expression.NotEqual(member, Expression.Constant(null, typeof(string))),
                Expression.Call(member, contains, Expression.Constant(term), Expression.Constant(StringComparison.OrdinalIgnoreCase)));
            body = body == null ? clause : Expression.OrElse(body, clause);
        }

        return source.Where(Expression.Lambda<Func<T, bool>>(body!, parameter));
    }

    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }
}

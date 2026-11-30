// AsSplitQuery and AsSingleQuery only change how collections are loaded, by a collection Include or a collection in
// a projection. A query that loads no collection is a single query either way. A single collection is enough for
// AsSplitQuery to have an effect, since it then avoids repeating the parent columns for each child row.
// An entity the query returns also brings collections with it, that EF loads without an Include: those it owns, and
// those configured with AutoInclude, unless the query uses IgnoreAutoIncludes.
// The check leans towards not throwing: any collection in a lambda, even one only used to filter, counts as loaded.
static class IgnoredQuerySplittingDetector
{
    public static void ThrowIfIgnored(Expression query, IModel model)
    {
        MethodCallExpression? splitting = null;
        var finder = new CollectionFinder(model);

        // the operators applied to the query, from the outermost inwards
        var calls = new List<MethodCallExpression>();
        var expression = query;
        while (expression is
               MethodCallExpression
               {
                   Method.IsStatic: true,
                   Arguments.Count: > 0
               } call)
        {
            calls.Add(call);
            if (IsSplitting(call.Method))
            {
                splitting ??= call;
            }
            // a string Include can not be checked without resolving the path, so it is assumed to be a collection
            else if (IsInclude(call.Method) &&
                     call.Arguments[1].Unquote() is not LambdaExpression)
            {
                return;
            }
            else
            {
                foreach (var argument in call.Arguments.Skip(1))
                {
                    finder.Visit(argument.Unquote());
                }
            }

            if (finder.Found)
            {
                return;
            }

            expression = call.Arguments[0];
        }

        if (splitting == null ||
            ReturnsEntityWithCollection(calls, expression, model))
        {
            return;
        }

        throw new(
            $"""
             {splitting.Describe()} is ignored, since the query loads no collection.
             Query splitting only changes how collection Includes and collections in a projection are loaded.
             Remove it.
             """);
    }

    static bool IsSplitting(MethodInfo method) =>
        method.DeclaringType == typeof(RelationalQueryableExtensions) &&
        method.Name is
            nameof(RelationalQueryableExtensions.AsSplitQuery) or
            nameof(RelationalQueryableExtensions.AsSingleQuery);

    static bool IsInclude(MethodInfo method) =>
        method.DeclaringType == typeof(EntityFrameworkQueryableExtensions) &&
        method.Name is
            nameof(EntityFrameworkQueryableExtensions.Include) or
            nameof(EntityFrameworkQueryableExtensions.ThenInclude);

    static bool IsIgnoreAutoIncludes(MethodInfo method) =>
        method.DeclaringType == typeof(EntityFrameworkQueryableExtensions) &&
        method.Name == nameof(EntityFrameworkQueryableExtensions.IgnoreAutoIncludes);

    // Whether an entity the query returns brings a collection with it. What is returned is decided by the outermost
    // operator that does not keep the elements of its source: by its result selector, for example of Select or Join,
    // and otherwise by its type. A query with no such operator returns the elements of its root.
    static bool ReturnsEntityWithCollection(List<MethodCallExpression> calls, Expression root, IModel model)
    {
        var ignoresAutoIncludes = calls.Any(_ => IsIgnoreAutoIncludes(_.Method));

        bool Brings(Type type) =>
            BringsCollection(type, model, ignoresAutoIncludes);

        foreach (var call in calls)
        {
            // operators like Where, OrderBy, Take, and First return elements of the source. A Select is decided by its
            // selector, even when it returns the type of its source, since it can create new instances of an entity type.
            if (!IgnoredEntityOperatorDetector.IsSelect(call.Method) &&
                IgnoredEntityOperatorDetector.ElementOrSelf(call.Type) == IgnoredEntityOperatorDetector.ElementOrSelf(call.Arguments[0].Type))
            {
                continue;
            }

            var selector = IgnoredEntityOperatorDetector.Selector(call);
            if (selector == null)
            {
                return Brings(call.Type);
            }

            return IgnoredEntityOperatorDetector.EntityFinder.Find(selector.Body, Brings);
        }

        return Brings(root.Type);
    }

    // Whether an entity of a type brings a collection with it: one it owns, one configured with AutoInclude, or one that
    // an entity it brings does. The type can also be one an entity can be assigned to, for example a base type, since
    // what is returned can be any entity that is.
    static bool BringsCollection(Type type, IModel model, bool ignoresAutoIncludes)
    {
        type = IgnoredEntityOperatorDetector.ElementOrSelf(type);
        var visited = new HashSet<IEntityType>();
        var pending = new Stack<IEntityType>(
            model
                .GetEntityTypes()
                .Where(_ => type.IsAssignableFrom(_.ClrType)));
        while (pending.TryPop(out var entityType))
        {
            if (!visited.Add(entityType))
            {
                continue;
            }

            var navigations = entityType
                .GetNavigations()
                .Cast<INavigationBase>()
                .Concat(entityType.GetSkipNavigations());
            foreach (var navigation in navigations)
            {
                if (!IsBrought(navigation, ignoresAutoIncludes))
                {
                    continue;
                }

                if (navigation.IsCollection)
                {
                    return true;
                }

                // a navigation can hold a derived type, which brings its own
                foreach (var target in navigation.TargetEntityType.GetDerivedTypesInclusive())
                {
                    pending.Push(target);
                }
            }
        }

        return false;
    }

    // EF always loads an owned type with its owner, and loads a navigation configured with AutoInclude unless the query
    // uses IgnoreAutoIncludes. An owned type that is mapped to JSON is a column of its owner, which query splitting
    // does not change how it is loaded.
    static bool IsBrought(INavigationBase navigation, bool ignoresAutoIncludes)
    {
        if (navigation.TargetEntityType.IsMappedToJson())
        {
            return false;
        }

        if (navigation is INavigation { ForeignKey.IsOwnership: true, IsOnDependent: false })
        {
            return true;
        }

        return !ignoresAutoIncludes &&
               navigation.IsEagerLoaded;
    }

    // finds an expression that is a collection of entities, for example _.Employees or _.Employees.Where(...)
    class CollectionFinder(IModel model) :
        ExpressionVisitor
    {
        public bool Found { get; private set; }

        public override Expression? Visit(Expression? node)
        {
            if (Found ||
                node == null)
            {
                return node;
            }

            if (IsEntityCollection(node.Type))
            {
                Found = true;
                return node;
            }

            return base.Visit(node);
        }

        // the parameters of a lambda are single entities, not collections
        protected override Expression VisitLambda<T>(Expression<T> node)
        {
            Visit(node.Body);
            return node;
        }

        bool IsEntityCollection(Type type)
        {
            if (type == typeof(string))
            {
                return false;
            }

            var enumerable = type
                .GetInterfaces()
                .Append(type)
                .FirstOrDefault(_ => _.IsGenericType &&
                                     _.GetGenericTypeDefinition() == typeof(IEnumerable<>));

            // FindEntityTypes, since a type that is owned by more than one type has an entity type for each owner, which
            // FindEntityType does not return
            return enumerable != null &&
                   model.FindEntityTypes(enumerable.GetGenericArguments()[0]).Any();
        }
    }
}
